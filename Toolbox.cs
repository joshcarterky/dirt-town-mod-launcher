using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using static System.IO.Path;

// Only the pinned resources in the launcher may supply native plugins.
static class NativeMods {
 public const string Menu="Toolbox 1.0", Scale="Blade Scale 1.2", View="Long View 1.0", Bang="Big Bang 1.0";
 const string BangPath=@"mods\BigBang\mod.toml";
 public static bool IsOption(string key)=>key==Menu||key==Scale||key==View||key==Bang;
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
 public static void Stage(string root,Library lib){
  foreach(var pair in Files.Value.OrderBy(p=>p.Key=="version.dll")){
   string rel=pair.Key;
   if((rel==BangPath&&!lib.Bang)||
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
  foreach(var pair in Files.Value){
   var path=Combine(root,pair.Key);
   Library.Guard(GetDirectoryName(path));
   if(!File.Exists(path))continue;
   if(Library.Linked(path))throw new IOException("Linked native file blocked: "+path);
   if(new FileInfo(path).Length==pair.Value.Length&&File.ReadAllBytes(path).SequenceEqual(pair.Value))File.Delete(path);
  }
 }
}

partial class Pit {
 void ToolboxCard(){
  bool on=lib?.Toolbox==true;
  void Pick(bool menu,bool scale,bool view,bool? bang=null){
   ClosedGame();RequireLibrary();
   lib.Apply(lib.Snapshot(lib.Big,menu,scale,view,bang),c);
   RefreshAll();
  }
  bool bang=lib?.Bang==true;
  main.Children.Add(Box(Row(Pair(bang?"Big Bang   /   Selected":"Big Bang",
   "Experimental  •  Load up to 10 dynamite charges at once instead of 3."),
   Btn(bang?"Disable Big Bang":"Enable Big Bang",()=>Pick(on,lib?.Blade==true,lib?.LongView==true,!bang),!bang))));
  bool camera=lib?.LongView==true;
  main.Children.Add(Box(Row(Pair(camera?"Long View   /   Selected":"Long View",
   "Zoom out to 300% in vehicle chase view using the wheel or Camera distance."),
   Btn(camera?"Disable Long View":"Enable Long View",()=>Pick(on,lib?.Blade==true,!camera),!camera))));
  var actions=Buttons(Btn(on?"Disable Toolbox":"Enable Toolbox",()=>Pick(!on,false,lib?.LongView==true),!on));
  if(on){
   actions.Children.Add(Btn("Blade Scale "+(lib.Blade?"on":"off"),()=>Pick(true,!lib.Blade,lib.LongView),lib.Blade));
  }
  main.Children.Add(Box(Row(Pair("Toolbox",on?"Open Toolbox on the game’s main menu.":"View native mods and edit settings in game."),actions)));
 }
}
