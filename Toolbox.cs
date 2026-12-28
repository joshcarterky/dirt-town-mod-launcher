using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using static System.IO.Path;

// Keep profile keys stable across mod pack updates.
static partial class NativeMods {
 public const string Stats="Crew Stats 1.0", Menu="Toolbox 1.0", Scale="Blade Scale 1.2", View="Long View 1.0", Bang="Big Bang 1.0";
 const string BangPath=@"mods\BigBang\mod.toml";
 public static bool IsOption(string key)=>key==Stats||key==Menu||key==Scale||key==View||key==Bang;
 public static bool RuntimeFile(string rel)=>
  rel==@"mods\.cache\rock.toml" || rel==@"mods\modloader_notices.txt" ||
  rel==@"mods\modloader.log" || (GetDirectoryName(rel)=="mod_configs" && GetExtension(rel)==".ini");

 static readonly Lazy<Dictionary<string,byte[]>> Files=new Lazy<Dictionary<string,byte[]>>(()=>{
  var files=new Dictionary<string,byte[]>();
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Toolbox.bundle"))
  using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
   foreach(var entry in zip.Entries){
    var name=entry.FullName.Replace('/','\\');
    if(IsPathRooted(name)||name.Contains("..")||name.Contains(":"))throw new IOException("Invalid native mod path.");
    using(var input=entry.Open())using(var bytes=new MemoryStream()){
     input.CopyTo(bytes);files.Add(name,bytes.ToArray());
    }
   }
  }
  using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("BigBang.toml"))
  using(var bytes=new MemoryStream()){
   input.CopyTo(bytes);files.Add(BangPath,bytes.ToArray());
  }
  return files;
 });
 static readonly Lazy<Dictionary<string,byte[]>> Local=new Lazy<Dictionary<string,byte[]>>(()=>{
  var files=new Dictionary<string,byte[]>();
  var assembly=Assembly.GetExecutingAssembly();
  foreach(var name in new[]{"CrewStats.dll","mod.toml"}){
   using(var stream=assembly.GetManifestResourceStream("CrewStats."+name)){
    if(stream==null)continue;
    using(var buffer=new MemoryStream()){
     stream.CopyTo(buffer);
     files.Add(@"mods\CrewStats\"+name,buffer.ToArray());
    }
   }
  }
  return files;
 });
 public static bool HasStats=>Local.Value.Count==2;
 public static void Stage(string root,Library lib){
  if(lib.Stats&&!HasStats)throw new IOException("This profile needs Crew Stats. Choose another profile or use the local launcher.");
  foreach(var pair in CurrentFiles.Concat(Local.Value).OrderBy(p=>p.Key=="version.dll")){
   string rel=pair.Key;
   if((rel.StartsWith(@"mods\CrewStats\")&&!lib.Stats)||
      (rel==BangPath&&!lib.Bang)||
      (rel.StartsWith(@"mods\Toolbox\")&&!lib.Toolbox)||
      (rel.StartsWith(@"mods\PushHUD\")&&!lib.Blade)||
      (rel.StartsWith(@"mods\LongView\")&&!lib.LongView)||
      (rel.StartsWith(@"mods\big-crew\")&&!lib.Big))continue;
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
  foreach(var pair in CurrentFiles.Concat(Local.Value)){
   var path=Combine(root,pair.Key);
   Library.Guard(GetDirectoryName(path));
   if(!File.Exists(path))continue;
   if(Library.Linked(path))throw new IOException("Linked native file blocked: "+path);
   if(new FileInfo(path).Length==pair.Value.Length&&File.ReadAllBytes(path).SequenceEqual(pair.Value))File.Delete(path);
  }
 }
}
