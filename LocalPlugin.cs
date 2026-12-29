using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using static System.IO.Path;

// Player-supplied plugins have their own content-addressed keys. A different DLL
// or manifest cannot inherit a prior build's enabled state or GitHub identity.
static partial class NativeMods {
 public static bool Imported(string key)=>Regex.IsMatch(key??"",@"\Afile:[0-9A-F]{64}\z");
 public static string ExtraName(string key)=>Local.TryGetValue(key,out var value)?value.Name:
  Imported(key)?"Missing local plugin "+key.Substring(5,8):key.Substring(5);
 const int DllLimit=8*1024*1024,ManifestLimit=65536;
 static string DigestBytes(byte[] data)=>Crew.Hash(new MemoryStream(data));
 static byte[] ReadPluginFile(Stream input,int limit){
  using(input)using(var buffer=new MemoryStream()){
   byte[] block=new byte[32768];int n;
   while((n=input.Read(block,0,block.Length))>0){
    if(buffer.Length+n>limit)throw new IOException("Plugin exceeds the 8 MiB DLL or 64 KiB manifest limit.");
    buffer.Write(block,0,n);
   }
   return buffer.ToArray();
  }
 }
 static void CheckImage(byte[] bytes){
  if(bytes.Length>=256&&bytes[0]=='M'&&bytes[1]=='Z'){
   int pe=BitConverter.ToInt32(bytes,60);
   if(pe>=64&&pe<=bytes.Length-264&&BitConverter.ToUInt32(bytes,pe)==0x4550&&
      BitConverter.ToUInt16(bytes,pe+4)==0x8664&&(BitConverter.ToUInt16(bytes,pe+22)&0x2000)!=0&&
      BitConverter.ToUInt16(bytes,pe+24)==0x20b)return;
  }
  throw new IOException("Expected a Windows x64 DLL. Ask the author for a 64-bit Dirt Town plugin.");
 }
 static string Value(string header,string field){
  var found=Regex.Matches(header,@"(?m)^[ \t]*"+field+@"[ \t]*=[ \t]*(.*)$");
  if(found.Count>1)throw new IOException("Duplicate "+field+" in mod.toml.");
  return found.Count==0?"":found[0].Groups[1].Value.Trim();
 }
 static string Scalar(string header,string field){
  var m=Regex.Match(Value(header,field),@"^[""']([^""'\r\n]+)[""']\s*(?:#.*)?$");
  return m.Groups[1].Value;
 }
 static Item Plugin(string folder,string dll,byte[] manifest,byte[] binary){
  if(!Regex.IsMatch(folder,@"\A[A-Za-z0-9_-]{1,64}\z")||
     !Regex.IsMatch(dll,@"\A[A-Za-z0-9_-]{1,64}\.[dD][lL][lL]\z")||
     dll.Equals("version.dll",StringComparison.OrdinalIgnoreCase))throw new IOException("Use a simple plugin folder and DLL name. A replacement version.dll is not supported.");
  if(Regex.IsMatch(folder,@"(?i)^(con|aux|prn|nul|com\d|lpt\d)$")||Regex.IsMatch(dll,@"(?i)^(con|aux|prn|nul|com\d|lpt\d)\."))throw new IOException("Reserved Windows filename.");
  if(PackItems().Any(x=>string.Equals(x.Folder,folder,StringComparison.OrdinalIgnoreCase)))throw new IOException("This folder belongs to a Garage mod. Download that mod from Garage.");
  string header=Regex.Split(new UTF8Encoding(false,true).GetString(manifest).TrimStart('\uFEFF'),@"(?m)^[ \t]*\[+[a-zA-Z_]")[0];
  var name=Scalar(header,"name");var version=Scalar(header,"version");
  if(string.IsNullOrWhiteSpace(name)||name.Length>80||name.Any(char.IsControl))throw new IOException("Set a short quoted name in mod.toml.");
  if(!Version.TryParse(version,out var v))throw new IOException("Use a quoted numeric version such as \"1.0\" in mod.toml.");
  if(Scalar(header,"loader")!="4.1.7")throw new IOException("This launcher requires a plugin built for Dirt Town Mod Loader 4.1.7. Ask the author to verify the loader version.");
  var game=Value(header,"game");
  if(game!=""&&!Regex.IsMatch(game.Split('#')[0],@"[""']8bc760ee0dcf[""']"))throw new IOException("The manifest does not list the supported game build 8bc760ee0dcf (Steam 27535554).");
  if(Regex.IsMatch(Value(header,"enabled"),@"^false\b"))throw new IOException("The manifest has enabled = false. Ask the author for an enabled build.");
  if(!Regex.IsMatch(header,@"(?m)^[ \t]*needs[ \t]*=[ \t]*\[\s*[""']"+Regex.Escape(dll)+@"[""']\s*,?\s*\][ \t]*(?:#[^\r\n]*)?\r?$"))
   throw new IOException("Expected needs = [\""+dll+"\"] in mod.toml. Only a single self-contained DLL is supported.");
  CheckImage(binary);
  var key="file:"+DigestBytes(Encoding.UTF8.GetBytes(folder+"/"+dll+"/"+DigestBytes(manifest)+DigestBytes(binary)));
  string root=@"mods\"+folder+@"\";
  return new Item(key,name,folder,"Imported DLL"){Version=v,Files=new Dictionary<string,byte[]>{
   {root+"mod.toml",manifest},{root+dll,binary}}};
 }
 public static Item ParsePlugin(ZipArchive zip){
  var all=new Dictionary<string,ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
  foreach(var e in zip.Entries){
   var path=e.FullName.Replace('\\','/');
   if(((e.ExternalAttributes>>16)&0xf000)==0xa000||(e.ExternalAttributes&1024)!=0||
      path.StartsWith("/")||path.Contains(":")||path.Split('/').Any(x=>x==".."||x=="."))
    throw new IOException("Unsafe or linked plugin entry. Repack using ordinary relative paths.");
   if(path.EndsWith("/"))continue;
   if(all.ContainsKey(path))throw new IOException("Duplicate plugin archive entry.");
   all.Add(path,e);
  }
  var dlls=all.Keys.Where(x=>ImportCheck.IsDll(x)&&!GetFileName(x).Equals("version.dll",StringComparison.OrdinalIgnoreCase)).ToList();
  if(dlls.Count!=1)throw new IOException("Package exactly one plugin DLL with its mod.toml. The launcher provides version.dll.");
  var dll=dlls[0];var dir=dll.Substring(0,dll.LastIndexOf('/')+1);
  var meta=dir+"mod.toml";
  if(!all.ContainsKey(meta))throw new IOException("No mod.toml beside "+dll+". Put the manifest and DLL in the same folder.");
  if(all.Keys.Count(x=>GetFileName(x).Equals("mod.toml",StringComparison.OrdinalIgnoreCase))!=1)
   throw new IOException("Use a separate ZIP for each native mod.");
  string folder=dir.Length==0?GetFileNameWithoutExtension(dll):GetFileName(dir.TrimEnd('/'));
  return Plugin(folder,GetFileName(dll),ReadPluginFile(all[meta].Open(),ManifestLimit),ReadPluginFile(all[dll].Open(),DllLimit));
 }
 public static Item FolderPlugin(string folder,string dll){
  Library.Guard(folder);
  var meta=Combine(folder,"mod.toml");
  if(!File.Exists(meta))throw new IOException("No mod.toml beside this DLL. Select the plugin folder containing both files.");
  if(Library.Linked(meta)||Library.Linked(dll))throw new IOException("Linked plugin files are unsupported.");
  return Plugin(GetFileName(folder),GetFileName(dll),ReadPluginFile(File.OpenRead(meta),ManifestLimit),ReadPluginFile(File.OpenRead(dll),DllLimit));
 }
 public static void CheckLocal(Item item){
  if(Local.Values.Any(x=>string.Equals(x.Folder,item.Folder,StringComparison.OrdinalIgnoreCase)))
   throw new IOException("This plugin folder is already installed. Disable and delete the existing copy from Garage before replacing it.");
 }
 public static void SaveLocal(string app,Item item){
  if(!Imported(item.Key))throw new IOException("Invalid local plugin.");
  CheckLocal(item);
  SaveFiles(app,item);
 }
 public static void DeleteLocal(string app,Item item,Action<string> recycle){
  if(!Imported(item.Key)||!Local.TryGetValue(item.Key,out var current)||current!=item)throw new IOException("Refresh Garage first.");
  var dir=Store(app);Library.Guard(dir);string path=Combine(dir,Filename(item));
  if(Library.Linked(path))throw new IOException("Linked plugin cache blocked.");
  recycle(path);
  if(File.Exists(path))throw new IOException("The plugin file was not removed.");
  Local.Remove(item.Key);
 }
}
