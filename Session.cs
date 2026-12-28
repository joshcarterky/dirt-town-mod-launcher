using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using static System.IO.Path;

partial class Pit {
 LaunchImage image;
 Crew running;
 Library staged;
 DateTime waiting;
 DateTime nextCheck;
 bool Tracking=>staged!=null||running!=null;
 static bool ProcessOpen(string name){
  var ps=Process.GetProcessesByName(name);foreach(var p in ps)p.Dispose();return ps.Length>0;
 }
 void FinishSession(){
  if(staged!=null)staged.Restore();
  if(running!=null)image.Release();
  running=null;staged=null;waiting=DateTime.MinValue;
  timer.Interval=TimeSpan.FromSeconds(5);
  Scan();ShowPage(tab);
 }
 void Recover(){
  if(c==null||Tracking)return;
  LaunchImage.Separate(c.Root,app);
  if(lib!=null)LaunchImage.Separate(c.Root,lib.root);
  var tools=new LaunchImage(app,true);
  image=File.Exists(Combine(tools.Root,"version.dll"))?tools:new LaunchImage(app);
  bool cached=File.Exists(Combine(image.Root,"version.dll"));
  if(c.Busy){
   if(lib?.Pending==true)staged=lib;
   if(cached)running=new Crew(image.Root);
   if(Tracking)timer.Interval=TimeSpan.FromSeconds(1);
   return;
  }
  if(lib?.Pending==true){lib.Restore();lib.Scan();}
  if(cached)image.Release();
  if(!image.WithLoader)tools.Release();
 }
 void Tick(){
  if(packing||c==null)return;
  try{
   Observe(ProcessOpen("dirttown"));
  }catch(Exception ex){foot.Text="Session cleanup pending. "+ex.Message;}
 }
 void Observe(bool busy){
   if(Tracking){
    if(busy)waiting=DateTime.MinValue;
    else if(DateTime.UtcNow>=waiting){
     bool timeout=waiting!=DateTime.MinValue;
     FinishSession();
     if(timeout)Info("Dirt Town did not start in time. Temporary mods have been returned to storage.");
     return;
    }
   }
   c.Busy=busy||Tracking;
   if(watch&&running!=null&&busy&&DateTime.UtcNow>=nextCheck){
    nextCheck=DateTime.UtcNow.AddSeconds(5);
    running.Check(true);
   }
   if(tab=="Garage")Status();
 }
 bool sourceIsSteam()=>string.Equals(GetFullPath(Crew.Discover()??"."),c.Root,StringComparison.OrdinalIgnoreCase);
 void Launch(){
  ClosedGame();
  if(lib==null){
   if(!sourceIsSteam()||c.Managed)throw new IOException("Choose a clean Steam installation or start the game once from Steam.");
   Open("steam://rungameid/5275590");return;
  }
  var source=c;var library=lib;
  LaunchImage.Separate(source.Root,app);LaunchImage.Separate(source.Root,library.root);
  if(!sourceIsSteam())
   throw new IOException("Choose the installed Steam copy of Dirt Town in Settings.");
  if(!ProcessOpen("steam"))throw new IOException("Start Steam and sign in first.");
  if(downloading)throw new IOException("Wait for the mod download to finish.");
  NativeMods.Require(library);
  library.Scan();bool useCache=library.Big||library.NeedsLoader;
  if(useCache&&!source.Ready)throw new IOException("Native mods require build 27535554. Disable them for the Steam launch.");
  if(!useCache&&source.Managed)throw new IOException("A standalone 8-player mod installation is in your Steam folder. The launcher will leave it untouched. Remove it with the original installer before standard play.");
  if(confirm&&library.mods.Any(x=>x.issue!=""&&x.source!="Parked")&&!Yes("Some content needs review. See Library → Issues. Launch anyway?"))return;
  Work("Preparing Dirt Town",async ()=>{
   var runtime=new LaunchImage(app,library.NeedsLoader);
   try{
    if(backup)await Task.Run(()=>library.Backup());
    if(useCache)running=await Task.Run(()=>runtime.Prepare(source,library));
    image=runtime;
    source.Check();if(source.Busy||useCache&&!source.Ready)throw new IOException("Steam changed or Dirt Town is already running.");
    library.Stage();staged=library.Pending?library:null;
    waiting=DateTime.UtcNow.AddSeconds(90);
    if(useCache){
     using(var gameProcess=Process.Start(image.Command())){
      if(gameProcess==null)throw new IOException("Could not start the private game copy.");
     }
    }else Open("steam://rungameid/5275590");
   }catch(Exception error){
    Crew.Log("Launch failed: "+error.Message);
    if(!ProcessOpen("dirttown")){
     library.Restore();if(useCache)runtime.Release();running=null;staged=null;
    }
    throw;
   }
   if(Tracking)timer.Interval=TimeSpan.FromSeconds(1);
   source.Busy=true;Status();
   if(mini)WindowState=WindowState.Minimized;
  });
 }
 void Session(){
  if(c==null){Browse();return;}
  if(running==null||lib?.Big!=true){Info(lib?.Big==true?"8-player mod is selected for your next launch.":"8-player mod is off. Steam game files are read-only.");return;}
  running.Check();Status();
  var msg=running.State+"\n\n"+running.Hint;
  if(!running.Busy||running.State=="Installed")msg="Waiting for the private game process. If Steam started its original copy, 8-player mod is not active.";
  if(!running.Live)Info(msg);else if(Yes(msg+"\n\nCopy 8-player mod comparison code?\n"+running.Code))Copy(running.Code);
 }
}
