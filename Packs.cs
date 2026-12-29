using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using static System.IO.Path;

// Stage every input privately. Neither archive paths nor pack names select the install directory.
sealed class Pack : IDisposable {
 const long MaxBytes=1073741824;
 const int MaxFiles=12000;
 static readonly StringComparer Same=StringComparer.OrdinalIgnoreCase;
 static readonly Regex Reserved=new Regex(@"^(con|prn|aux|nul|com[0-9¹²³]|lpt[0-9¹²³])(\.|$)",RegexOptions.IgnoreCase);
 static readonly Regex Dangerous=new Regex(@"\.(exe|msi|msix|msp|dll|sys|cpl|com|scr|bat|cmd|ps1|psm1|vbs|vbe|js|jse|hta|wsf|wsh|lnk|url|reg|pif|jar|chm|iso|zip|rar|7z|save|key|pem|pfx|env)$",RegexOptions.IgnoreCase);
 public readonly List<Mod> Items=new List<Mod>();
 readonly string stage;
 long total;
 int count;
 public string Summary=>Items.Count+" mod(s)  •  "+count+" files  •  "+(total/1048576d).ToString("0.##")+" MB\n\n"+
  string.Join("\n",Items.Take(12).Select(x=>x.name+"   /   "+x.id+"   v"+(x.version??"?")))+(Items.Count>12?"\n… and "+(Items.Count-12)+" more":"");
 public static string SafeName(string value){
  if(!Regex.IsMatch(value??"",@"\A[A-Za-z0-9][A-Za-z0-9 _.-]{0,63}\z")||Reserved.IsMatch(value)||value.EndsWith(".")||value.EndsWith(" "))
   throw new IOException("Use a pack name up to 64 characters, starting with a letter or digit. Spaces, dots, hyphens and underscores are allowed.");
  return value;
 }
 readonly ImportCheck report;
 public Pack(string root,ImportCheck diagnostics=null){
  report=diagnostics;
  Library.Guard(root);
  stage=Combine(root,"Pitstop-stage-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
 }
 public void Dispose(){if(Directory.Exists(stage))Directory.Delete(stage,true);}
 static string Relative(string path){
  var parts=path.Replace('\\','/').Split('/');
  if(parts.Length>24||parts.Any(s=>s.Length==0||s.StartsWith(".")||s.EndsWith(".")||s.EndsWith(" ")||Reserved.IsMatch(s)||s.IndexOfAny(GetInvalidFileNameChars())>=0))
   throw new IOException("Unsafe or hidden path in mod: "+path);
  if(path.EndsWith(".dll",StringComparison.OrdinalIgnoreCase))throw new IOException(path+" is a native DLL. Import mod accepts content only. Use a compatible release in Garage or ask the author for loader instructions. Renaming the file will not convert it.");
  if(Regex.IsMatch(path,@"\.(zip|7z|rar)$",RegexOptions.IgnoreCase))throw new IOException(path+" is a nested archive. Extract it first and import the mod folder or its ZIP separately.");
  if(Dangerous.IsMatch(path))throw new IOException("Content mods only. Remove installers, loaders, private files or nested archives: "+path);
  return string.Join("\\",parts);
 }
 void Copy(Stream input,string target,long size){
  if(++count>MaxFiles||size<0||size>MaxBytes-total)throw new IOException("Limit per pack: 12,000 files and 1 GiB expanded.");
  total+=size;Directory.CreateDirectory(GetDirectoryName(target));
  using(var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   var buf=new byte[81920];int got;
   while((got=input.Read(buf,0,buf.Length))>0){
    if(got>size)throw new IOException("Invalid file length.");
    output.Write(buf,0,got);size-=got;
   }
   if(size!=0)throw new IOException("Incomplete mod file.");
  }
 }
 void Register(string dir,string manifest){
  var mod=new Mod(dir,"Parked",new Dictionary<string,string>());
  report?.Inspect(mod,manifest);
  if(!Regex.IsMatch(mod.id??"",@"\A[A-Za-z0-9_-]{1,100}\z")||Reserved.IsMatch(mod.id)){
   string problem=string.IsNullOrEmpty(mod.id)?"Missing top-level id.":"Invalid or reserved id '"+mod.id+"'.";
   string help="Put id = \"my_truck\" before any [section]. Use 1–100 letters A–Z, digits, _ or - and avoid Windows device names.";
   if(report==null)throw new IOException(manifest+" • "+problem+" "+help);
   report.Error(manifest,problem+" "+help);return;
  }
  if(Items.Any(x=>Same.Equals(x.id,mod.id)))throw new IOException(manifest+" repeats ID "+mod.id+". Give each mod a unique id or remove the duplicate folder.");
  Items.Add(mod);
 }
 public void AddFolder(string folder){
  Library.Guard(folder);
  if(stage.StartsWith(GetFullPath(folder).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("Select only the mod folder.");
  string dest=Combine(stage,Items.Count.ToString());
  if(report!=null){
   var dlls=Library.Files(folder).Take(MaxFiles+1).Where(ImportCheck.IsDll).Where(f=>!Same.Equals(GetFileName(f),"version.dll"))
    .Take(2).ToList();
   if(dlls.Count>1)throw new IOException("Use a separate folder for each plugin.");
   var dll=dlls.FirstOrDefault();
   if(dll!=null){
    if(GetDirectoryName(dll)!=folder)throw new IOException("Choose the individual plugin folder containing both mod.toml and the DLL.");
    report.NativePath=GetFileName(dll);
    report.Plugin=NativeMods.FolderPlugin(folder,dll);
    return;
   }
  }
  foreach(var path in Library.Files(folder)){
   var rel=Relative(path.Substring(folder.Length+1));
   if(Same.Equals(rel,"mod.toml")==false&&Same.Equals(GetFileName(rel),"mod.toml"))throw new IOException("Choose an individual mod folder.");
   using(var input=File.OpenRead(path))Copy(input,Combine(dest,rel),input.Length);
  }
  Register(dest,"mod.toml");
 }
 public void ReadZip(string path){
  Library.Guard(GetDirectoryName(path));
  if(Library.Linked(path)||new FileInfo(path).Length>MaxBytes+16777216)throw new IOException("Choose a local ZIP up to 1 GiB.");
  using(var archive=ZipFile.OpenRead(path)){
   if(archive.Entries.Count>MaxFiles)throw new IOException("Too many archive entries.");
   if(report?.NativeZip(archive)==true)return;
   var paths=new Dictionary<string,ZipArchiveEntry>(Same);
   foreach(var entry in archive.Entries){
    if(((entry.ExternalAttributes>>16)&0xf000)==0xa000||(entry.ExternalAttributes&1024)!=0)throw new IOException("Archive links are unsupported.");
    var raw=entry.FullName.Replace('\\','/');
    if(raw.EndsWith("/")){Relative(raw.Substring(0,raw.Length-1));continue;}
    string key=Relative(raw);
    if(paths.ContainsKey(key))throw new IOException("Duplicate archive path: "+key);
    paths.Add(key,entry);
   }
   var dirs=paths.Keys.Where(k=>Same.Equals(GetFileName(k),"mod.toml")).Select(k=>k.Substring(0,k.Length-8)).ToArray();
   if(dirs.Length==0)throw new IOException(paths.Keys.Any(p=>Same.Equals(GetFileName(p),"mod.toml.txt"))?"Found mod.toml.txt. Show file extensions and rename it to mod.toml.":"Missing mod.toml. Include a Dirt Town content manifest beside the mod files in the ZIP.");
   if(dirs.Length>100)throw new IOException("More than 100 mods. Split the archive into smaller packs.");
   foreach(var dir in dirs){
    if(dirs.Any(d=>d.Length<dir.Length&&dir.StartsWith(d,StringComparison.OrdinalIgnoreCase)))throw new IOException(dir+"mod.toml sits inside another mod. Move the mod folders side by side, each with its own mod.toml.");
    var dest=Combine(stage,Items.Count.ToString());
    foreach(var pair in paths.Where(p=>p.Key.StartsWith(dir,StringComparison.OrdinalIgnoreCase))){
     using(var input=pair.Value.Open())Copy(input,Combine(dest,pair.Key.Substring(dir.Length)),pair.Value.Length);
    }
    Register(dest,dir+"mod.toml");
   }
  }
 }
 public void Install(Library library){
  if(report?.Plugin!=null)throw new IOException("Install native plugins through Import mod.");
  if(report?.Blocked==true)throw new IOException("Fix the reported import errors first.");
  Library.Guard(library.Parked);library.Scan();
  foreach(var item in Items){
   if(library.mods.Any(m=>m.source!="Remote"&&Same.Equals(m.id,item.id))||Directory.Exists(Combine(library.Parked,item.id)))
    throw new IOException("Already in your library: "+item.id+". No mods were replaced.");
  }
  Directory.CreateDirectory(library.Parked);
  var done=new Stack<Mod>();
  try{
   foreach(var m in Items){Directory.Move(m.path,Combine(library.Parked,m.id));done.Push(m);}
  }catch{foreach(var m in done)Directory.Move(Combine(library.Parked,m.id),m.path);throw;}
 }
 public string Save(string shelf,string name){
  if(Items.Count==0||Items.Count>100)throw new IOException("Select 1–100 local content mods.");
  string target=Combine(shelf,SafeName(name)+".zip");
  Library.Guard(shelf);Directory.CreateDirectory(shelf);
  string tmp=target+"."+Guid.NewGuid().ToString("N")+".partial";
  try{
   using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create)){
    foreach(var mod in Items)foreach(var file in Library.Files(mod.path))
     zip.CreateEntryFromFile(file,"mods/"+mod.id+"/"+file.Substring(mod.path.Length+1).Replace('\\','/'),CompressionLevel.Fastest);
   }
   File.Move(tmp,target);return target;
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
