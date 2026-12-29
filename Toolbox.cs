using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using static System.IO.Path;

// Keep profile keys stable across mod pack updates.
static partial class NativeMods {
 public static bool RuntimeFile(string rel)=>
  rel==@"mods\.cache\rock.toml" || rel==@"mods\modloader_notices.txt" ||
  rel==@"mods\modloader.log" || (GetDirectoryName(rel)=="mod_configs" && GetExtension(rel)==".ini");

 static readonly Lazy<byte[]> Loader=new Lazy<byte[]>(()=>{
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Loader.zip"))
  using(var zip=new ZipArchive(stream,ZipArchiveMode.Read))
  using(var input=zip.GetEntry("version.dll").Open())
  using(var output=new MemoryStream()){input.CopyTo(output);return output.ToArray();}
 });
 public static void Require(Library lib){
  var missing=lib.Snapshot(lib.Big).Where(k=>(IsOption(k)||Library.IsEightPlayer(k))&&!Local.ContainsKey(k)).ToList();
  if(missing.Any(Imported))throw new IOException("A local plugin in your selection is missing. Reimport the same package, or clear the selection in Profiles and choose your mods again.");
  if(missing.Count>0)throw new IOException("Download these mods in Garage before playing, or clear the selection in Profiles.\n"+string.Join("\n",missing));
 }
 static IEnumerable<KeyValuePair<string,byte[]>> Files(Library lib=null){
  var keys=lib==null?null:new HashSet<string>(lib.Snapshot(lib.Big));
  foreach(var item in Local.Values)
   if(keys==null||keys.Contains(item.Key))
    foreach(var pair in item.Files)yield return pair;
  yield return new KeyValuePair<string,byte[]>("version.dll",Loader.Value);
 }
 public static void Stage(string root,Library lib){
  Require(lib);
  foreach(var pair in Files(lib)){
   string rel=pair.Key;
   string path=Combine(root,rel),dir=GetDirectoryName(path);
   Library.Guard(dir);Directory.CreateDirectory(dir);
   string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    File.WriteAllBytes(tmp,pair.Value);
    File.Move(tmp,path);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
 }
 public static void Release(string root){
  if(!Directory.Exists(Combine(root,"mods"))&&!File.Exists(Combine(root,"version.dll")))return;
  foreach(var pair in Files()){
   var path=Combine(root,pair.Key);
   Library.Guard(GetDirectoryName(path));
   if(!File.Exists(path))continue;
   if(Library.Linked(path))throw new IOException("Linked native file blocked: "+path);
   if(new FileInfo(path).Length==pair.Value.Length&&File.ReadAllBytes(path).SequenceEqual(pair.Value))File.Delete(path);
  }
 }
}
