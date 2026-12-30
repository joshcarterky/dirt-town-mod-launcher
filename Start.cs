using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;
using static System.IO.Path;
partial class Pit {

 [STAThread] static void Main(string[] args){
  try{
#if TESTS
   if(!args.Contains("--test"))return;
   {
    Crew.Logs=Combine(app=Combine(GetTempPath(),"PitstopTest-"+Guid.NewGuid().ToString("N")),"Logs");
    if(args.Contains("--isolated")){
     string source=Environment.GetEnvironmentVariable("GAME");
     if(!File.Exists(source)||!GetFileName(source).Equals("dirttown.exe",StringComparison.OrdinalIgnoreCase))
      throw new IOException("Set GAME to the supported dirttown.exe.");
     data=Combine(app,"accounts");
     var accountRoot=Directory.CreateDirectory(Combine(data,"1")).FullName;
     File.WriteAllLines(config,new[]{GetDirectoryName(GetFullPath(source)),accountRoot});
    }
    NativeMods.TestCatalog();
    var window=new Pit();window.catalogStatus=NativeMods.Summary();window.timer.Stop();window.Width=1130;window.Height=842;
    var dock=(UIElement)window.Content;window.Content=null;window.Content=new Border{Child=dock,Background=B(bg)};
    foreach(var screen in new[]{"Garage","Library","Packs","Settings","Profiles","Backups","Logs"}){
     window.ShowPage(screen);var panel=(FrameworkElement)window.Content;
     panel.Measure(new Size(1114,803));panel.Arrange(new Rect(0,0,1114,803));panel.UpdateLayout();
     var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(1114,803,96,96,PixelFormats.Pbgra32);
     var visual=new DrawingVisual();using(var dc=visual.RenderOpen()){dc.DrawRectangle(new VisualBrush(panel){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,1114,803)},null,new Rect(0,0,1114,803));}
     bmp.Render(visual);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));using(var f=File.Create(screen+".png"))enc.Save(f);
    }
    var feedback=window.FeedbackPanel(NativeMods.Catalog.First(x=>x.Key==NativeMods.Menu),null);
    var sample=new Border{Background=B(bg),Child=feedback};
    sample.Measure(new Size(700,700));sample.Arrange(new Rect(0,0,700,700));sample.UpdateLayout();
    var screenshot=new System.Windows.Media.Imaging.RenderTargetBitmap(700,700,96,96,PixelFormats.Pbgra32);
    screenshot.Render(sample);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(screenshot));
    using(var f=File.Create("Feedback.png"))png.Save(f);
    window.Test();return;
   }
#else
   using(var mutex=new System.Threading.Mutex(true,@"Local\Pitstop.DirtTown",out var first)){
    if(!first){MessageBox.Show("Dirt Town Mod Launcher is already running.");return;}
    new Application().Run(new Pit());
   }
#endif
  }catch(Exception ex){
#if TESTS
   File.WriteAllText("test.log",ex.ToString());Environment.ExitCode=1;
#else
   MessageBox.Show(ex.Message,"Dirt Town Mod Launcher");
#endif
  }
 }
#if TESTS
 void Test(){
  File.WriteAllText("test.log","Live scan "+c?.Build+" | "+lib?.mods.Count+" mods | "+lib?.mods.Count(x=>x.issue!="")+" issues | "+lib?.mods.Count(x=>x.picture!=null)+" pictures\n");
  void Check(bool ok,string label){if(!ok)throw new Exception(label);File.AppendAllText("test.log","PASS "+label+"\n");}
  void Block(Action a,string label){try{a();}catch(IOException){Check(true,label);return;}throw new Exception(label);}
  CheckLogs(Check);
  CheckFeedback(Check);
  ShowPage("Garage");
  var tiles=main.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
  Check(tiles.Children.Count==6,"Garage shows six compatible downloads");
  Check(tiles.Children.Cast<Border>().All(b=>((Grid)b.Child).Children.OfType<StackPanel>().SelectMany(panel=>panel.Children.OfType<Button>()).Any(btn=>System.Windows.Automation.AutomationProperties.GetName(btn).StartsWith("Feedback "))),"feedback on every Garage card");
  NativeMods.TestDownloads(app,Check,Block);
  ShowPage("Garage");
   void Click(string name){
    var grid=main.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
    var button=grid.Children.Cast<Border>().SelectMany(b=>((Grid)b.Child).Children.OfType<StackPanel>().SelectMany(panel=>panel.Children.OfType<Button>()))
     .Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==name);
    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   }
  if(data==Combine(app,"accounts")){
   answer=false;Click("Download Long View");
   Check(prompts==2&&!lib.LongView&&NativeMods.Catalog.Single(i=>i.Key==NativeMods.View).Installed,"decline use keeps download disabled");
   answer=true;Click("Download Blade Scale");
   Check(prompts==4&&NativeMods.Catalog.Single(i=>i.Key==NativeMods.Menu).Installed,"accept use downloads required Toolbox");
   Check(lib.Toolbox&&lib.Blade&&mode.Text.Contains("2 mods selected"),"Garage enables Blade Scale with Toolbox");
   Click("Download True MPH");
   Click("Disable Toolbox");
   Check(!lib.Toolbox&&!lib.Blade&&lib.Extras.Contains("repo:true-mph"),"Garage clears dependent only");
   Click("Disable True MPH");
   Check(mode.Text.Contains("0 mods selected"),"Garage clears mod count");
  }
  NativeMods.TestOffline(app,Check);
  if(data==Combine(app,"accounts")){
   Click("Enable Blade Scale");Click("Enable True MPH");
   var secondRoot=Directory.CreateDirectory(Combine(data,"2")).FullName;
   var secondPlayer=new Library(secondRoot,app);
   secondPlayer.Apply(new[]{"Standard",NativeMods.View},c);
   var firstPath=Combine(app,"Sessions","1","selection.txt");
   var secondPath=Combine(app,"Sessions","2","selection.txt");
   var original=Crew.Digest(firstPath);var otherPlayer=Crew.Digest(secondPath);
   NativeMods.TestUpgradeCatalog();ShowPage("Garage");
   int beforePrompts=prompts;answer=false;
   Click("Update Toolbox");Click("Update Long View");Click("Update True MPH");
   Check(prompts==beforePrompts+3,"updates ask for approval only, never re-prompt for activation");
   Check(Crew.Digest(firstPath)==original&&Crew.Digest(secondPath)==otherPlayer,"updates preserve both players' selections byte for byte");
   NativeMods.TestColdStart();
   var reopened=new Pit();reopened.timer.Stop();
   Check(reopened.account==account&&reopened.lib.Toolbox&&reopened.lib.Blade&&!reopened.lib.LongView&&reopened.lib.Extras.Contains("repo:true-mph"),"offline restart preserves active account, dependencies and disabled mods");
   var restored=new Library(secondRoot,app);
   Check(restored.LongView&&!restored.Toolbox&&!restored.Blade&&restored.Extras.Count==0,"other player keeps independent switches");
   Check(NativeMods.Catalog.Count(i=>i.Installed)==6&&NativeMods.Catalog.Single(i=>i.Key==NativeMods.View).InstalledVersion==new Version(2,0,0),"offline inventory includes disabled mod at updated version");
   NativeMods.TestCatalog();
   Check(!NativeMods.Catalog.Any(i=>i.Update)&&NativeMods.Catalog.All(i=>i.Installed),"older catalog cannot downgrade or hide installed mods");
   NativeMods.Require(reopened.lib);
   RefreshAll();
  }
  var tmp=Combine(app,"test");Directory.CreateDirectory(tmp);var test=new Crew(Directory.CreateDirectory(Combine(tmp,"source-game")).FullName);var cache=new LaunchImage(app);
  File.WriteAllText(test.Game,"unsupported");Block(()=>cache.Prepare(test),"unsupported game blocked");
  File.Copy(c.Game,test.Game,true);Crew.TestProcesses=new[]{Process.GetCurrentProcess()};Block(()=>cache.Prepare(test),"running game blocks changes");Crew.TestProcesses=new Process[0];test.Check();Check(test.Ready,"game copy recognized");
  File.WriteAllText(test.Proxy,"other");Block(()=>cache.Prepare(test),"foreign DLL blocked");Check(File.ReadAllText(test.Proxy)=="other","foreign bytes preserved");File.Delete(test.Proxy);
  var l=new Library(Directory.CreateDirectory(Combine(tmp,"account")).FullName,app);Directory.CreateDirectory(l.Saves);File.WriteAllText(Combine(l.Saves,"test.save"),"world");
  using(var zip=System.IO.Compression.ZipFile.OpenRead(l.Backup()))using(var r=new StreamReader(zip.GetEntry("test.save").Open()))Check(r.ReadToEnd()=="world","save ZIP round trip");
  var src=Combine(tmp,"source");Directory.CreateDirectory(src);File.WriteAllText(Combine(src,"mod.toml"),"id = \"truck\"\nname = \"Truck\"\nversion = 2\n[[requires]]\nid=\"missing\"\nmin_version=3");
  l.Import(src);l.Scan();Check(l.mods.Single().source=="Parked","import parked");Block(()=>l.Import(src),"duplicate blocked");
  var profile=new[]{"Big Crew 1.1.0",Library.Key(l.mods.Single())};
  l.Apply(profile,test);l.Scan();
  Check(l.Big&&l.Snapshot(true)[0]=="8-player mod 1.1.0","legacy profile maps to 8-player mod");
  l.Apply(l.Snapshot(true),test);
  Check(new Library(l.root,app).Big&&l.Selected.Contains(profile[1]),"8-player profile survives reload");
  Check(l.Big&&!File.Exists(test.Proxy)&&!Directory.Exists(l.Active)&&l.mods.Single().issue.Contains("missing"),"selection is deferred until Play");
  l.Stage();Check(l.Pending&&Directory.GetDirectories(l.Active).Length==1,"temporary session staging");
  var recovered=new Library(l.root,app);recovered.Restore();l.Scan();
  Check(!l.Pending&&!Directory.GetDirectories(l.Active).Any()&&l.mods.Single().source=="Local","crash recovery and persistent selection");
  var unmanaged=Directory.CreateDirectory(Combine(l.Active,"unmanaged")).FullName;
  File.WriteAllText(Combine(unmanaged,"mod.toml"),"id=\"base\"");
  l.Stage();l.Restore();Check(File.Exists(Combine(unmanaged,"mod.toml")),"other player mods untouched");
  l.Stage();staged=l;waiting=DateTime.UtcNow.AddSeconds(90);
  Observe(false);Check(l.Pending,"wait for delayed Steam startup");
  Observe(true);Check(l.Pending,"keep selected mods while running");
  Observe(false);Check(!Tracking&&!l.Pending&&File.Exists(Combine(l.Parked,"truck","mod.toml")),"automatic exit cleanup");
  l.Stage();File.WriteAllText(Combine(unmanaged,"keep.txt"),"keep");
  Directory.CreateDirectory(Combine(l.Parked,"truck"));
  Block(()=>l.Restore(),"recovery refuses occupied destination");
  Directory.Delete(Combine(l.Parked,"truck"));l.Restore();
  Check(!l.Pending&&File.ReadAllText(Combine(unmanaged,"keep.txt"))=="keep","recovery retries without touching existing folders");
  l.Apply(new[]{"Standard"},test);l.Scan();Check(!l.Big&&l.Selected.Count==0,"profile clears selection");
  Block(()=>LaunchImage.Separate(test.Root,Combine(test.Root,"nested")),"overlap rejected");
  var timer=Stopwatch.StartNew();
  Crew.TestProcesses=new Process[0];var privateGame=cache.Prepare(c);
  int cold=cache.Copied;long firstMs=timer.ElapsedMilliseconds;timer.Restart();
  Check(Crew.Digest(privateGame.Proxy)==Crew.Current&&cache.Command().FileName==privateGame.Game,"private 8-player image");
  cache.Release();Check(!File.Exists(privateGame.Proxy),"session DLL cleanup");
  cache.Prepare(c);
  Check(cache.Copied==0,"cache reuse, "+cold+" files copied in "+firstMs+" ms cold, zero copied in "+timer.ElapsedMilliseconds+" ms warm");
  cache.Release();
  if(Environment.GetEnvironmentVariable("MOD_FIXTURE")!=null)Check(Crew.Current=="574783EA4913FF339BF96FB783371A840F218528B8C506FA47B3CAE93A525B64","standalone 8-player DLL matches launcher");
  string previous=Environment.GetEnvironmentVariable("PITSTOP_PREVIOUS_DLL");
  if(!string.IsNullOrEmpty(previous)){
   File.Copy(previous,privateGame.Proxy);
   cache.Prepare(c);
   Check(Crew.Digest(privateGame.Proxy)==Crew.Current,"previous private DLL upgraded");
   cache.Release();
  }
  var tools=new LaunchImage(app,true);
  l.Apply(l.Snapshot(true,true,true,true,true),test);
  var chosen=new Library(l.root,app);
  Check(chosen.Toolbox&&chosen.Big&&chosen.Blade&&chosen.LongView&&chosen.Selected.Count==0,"Toolbox profile round trip");
  Block(()=>l.Apply(new[]{"Standard",NativeMods.Scale},test),"orphan add-on blocked");
  var play=tools.Prepare(c,chosen);
  var bangFile=Combine(play.Root,@"mods\BigBang\mod.toml");
  Check(chosen.Bang&&chosen.Snapshot(false).Contains(NativeMods.Bang)&&File.ReadAllText(bangFile).Contains("replace = \"max_charges = 10\""),"Big Bang profile and combined staging");
  var generated=Combine(Directory.CreateDirectory(Combine(play.Root,@"mods\.cache")).FullName,"rock.toml");
  File.WriteAllText(generated,"max_charges = 10");
  var toolbox=Combine(play.Root,@"mods\Toolbox\Toolbox.dll");
  var scale=Combine(play.Root,@"mods\PushHUD\PushHUD.dll");
  var view=Combine(play.Root,@"mods\LongView\LongView.dll");
  Check(File.Exists(toolbox)&&File.Exists(scale)&&File.Exists(view)&&Crew.Digest(play.Plugin)==Crew.Current&&
   Crew.Digest(play.Proxy)=="90115D0D75CC6F46056D542453B0D03FA08B2D05C9FC9C0CB5353668B6A1C473","Toolbox uses one loader and 8-player plugin");
  var ini=Combine(Directory.CreateDirectory(Combine(play.Root,"mod_configs")).FullName,"PushHUD.ini");
  File.WriteAllText(ini,"hud percent = 175");
  File.WriteAllText(Combine(play.Root,@"mods\modloader.log"),"ready toolbox");
  tools.Release();
  Check(!File.Exists(play.Proxy)&&!File.Exists(play.Plugin)&&!File.Exists(scale)&&!File.Exists(view)&&!File.Exists(toolbox),"native payload cleanup");
  Check(!File.Exists(bangFile),"Big Bang cleanup");
  l.Apply(l.Snapshot(false,false,false,false),test);
  timer.Restart();tools.Prepare(c,l);
  Check(l.Bang&&l.NeedsLoader&&tools.Copied==0&&File.Exists(bangFile)&&!File.Exists(toolbox)&&!File.Exists(play.Plugin)&&!File.Exists(view)&&!File.Exists(scale),"Big Bang alone, warm staging "+timer.ElapsedMilliseconds+" ms");
  tools.Release();
  File.WriteAllText(bangFile,"foreign");
  Block(()=>tools.Prepare(c,l),"foreign Big Bang manifest refused");
  Check(File.ReadAllText(bangFile)=="foreign","foreign Big Bang manifest preserved");
  File.Delete(bangFile);
  l.Apply(l.Snapshot(false,true,false,false,false),test);
  Check(!l.Bang&&!File.Exists(bangFile),"Big Bang disabled");
  tools.Prepare(c,l);
  Check(tools.Copied==0&&File.Exists(toolbox)&&!File.Exists(scale)&&!File.Exists(view)&&!File.Exists(play.Plugin)&&File.ReadAllText(ini)=="hud percent = 175","Toolbox warm launch preserves settings and excludes disabled mods");
  tools.Release();
  l.Apply(new[]{"Standard",NativeMods.View,profile[1]},test);
  var reload=new Library(l.root,app);
  Check(reload.LongView&&reload.NeedsLoader&&!reload.Toolbox&&!reload.Big&&reload.Selected.Contains(profile[1]),"Long View profile and content survive reload");
  string plugin=view;
  string manifestPath=Combine(tools.Root,@"mods\LongView\mod.toml");
  tools.Prepare(c,reload);
  Check(tools.Copied==0&&File.Exists(plugin)&&File.ReadAllText(manifestPath).Contains("Long View")&&!File.Exists(play.Plugin)&&!File.Exists(toolbox),"Long View standalone");
  var cfg=Directory.CreateDirectory(Combine(tools.Root,"mod_configs")).FullName;
  File.WriteAllText(Combine(cfg,"mod_loader.ini"),"keep");
  new LaunchImage(app,true).Release();
  Check(!File.Exists(plugin)&&!File.Exists(manifestPath)&&!File.Exists(play.Proxy)&&File.ReadAllText(Combine(cfg,"mod_loader.ini"))=="keep","camera recovery preserves settings");
  l.Apply(l.Snapshot(true),test);
  tools.Prepare(c,l);
  Check(File.Exists(plugin)&&Crew.Digest(play.Plugin)==Crew.Current,"camera and 8-player staged together");
  tools.Release();
  l.Apply(l.Snapshot(true,true,true,true),test);
  tools.Prepare(c,l);
  Check(File.Exists(plugin)&&File.Exists(Combine(tools.Root,@"mods\Toolbox\Toolbox.dll"))&&File.Exists(Combine(tools.Root,@"mods\PushHUD\PushHUD.dll")),"camera with Toolbox and Blade Scale");
  tools.Release();
  l.Apply(l.Snapshot(true,true,true,false),test);
  tools.Prepare(c,l);
  Check(!File.Exists(plugin)&&l.Selected.Contains(profile[1])&&l.Toolbox&&l.Blade&&l.Big,"disable camera preserves other selections");
  tools.Release();
  File.WriteAllText(plugin,"other");
  Block(()=>tools.Prepare(c,reload),"camera conflict refused");
  tools.Release();Check(File.ReadAllText(plugin)=="other","foreign camera file preserved");
  File.Delete(plugin);
  File.WriteAllText(toolbox,"foreign");
  Block(()=>tools.Prepare(c,l),"foreign Toolbox file refused");
  Check(File.ReadAllText(toolbox)=="foreign","foreign Toolbox file preserved");
  l.Apply(new[]{"Standard"},test);
  Check(!l.Toolbox&&!l.Big&&!l.Blade&&!l.LongView,"standard clears native selections");
  File.WriteAllText(privateGame.Proxy,"foreign");
  Block(()=>cache.Prepare(c),"foreign cache DLL refused");
  Check(File.ReadAllText(privateGame.Proxy)=="foreign","foreign cache bytes preserved");
  var legacyPrefs=new string[8];
  Check(ReadModChecks(legacyPrefs),"existing installations keep startup mod checks");
  checkModsOnStart=false;Save();CheckMods(true);
  Check(!loadingMods&&!ReadModChecks(File.ReadAllLines(config)),"disabled startup check saved and skipped");
  checkModsOnStart=true;Save();
  Check(ReadModChecks(File.ReadAllLines(config)),"startup mod checks re-enabled");
  Check(ReadUpdates(legacyPrefs)==UpdateMode.Manual,"default manual updates");
  legacyPrefs[7]="True";
  Check(ReadUpdates(legacyPrefs)==UpdateMode.Ask,"previous startup checks still prompt");
  foreach(var choice in new[]{UpdateMode.Manual,UpdateMode.Ask,UpdateMode.Automatic}){
   updates=choice;Save();
   Check(ReadUpdates(File.ReadAllLines(config))==choice,"update choice saved: "+choice);
   Check(!Unattended(choice,false,true)&&!Unattended(choice,true,false),"manual and portable updates prompt: "+choice);
   Check(Unattended(choice,true,true)==(choice==UpdateMode.Automatic),"unattended opt-in: "+choice);
  }
  Check(!CanContinue(UpdateMode.Automatic,UpdateMode.Manual,true,false),"cancel after disabling automatic updates");
  Check(!CanContinue(UpdateMode.Automatic,UpdateMode.Automatic,true,true),"skip update when busy");
  Check(CanContinue(UpdateMode.Automatic,UpdateMode.Automatic,true,false),"automatic update when idle");
  var asset=new Asset{name=SetupAsset,browser_download_url=ReleasePage+"/download/v99.0.0/"+SetupAsset,size=Crew.Payload.Length,digest="sha256:"+Crew.Current};
  var release=new Release{tag_name="v"+DisplayVersion,assets=new[]{asset}};
  Check(release.Upgrade()==null,"skip current release");
  release.tag_name="v99.0.0";Check(release.Upgrade()==asset,"new stable release accepted");
  Check(asset.browser_download_url=="https://github.com/joshcarterky/dirt-town-mod-launcher/releases/download/v99.0.0/Pitstop-Setup-x64.exe","canonical release URL");
  var goodUrl=asset.browser_download_url;
  asset.browser_download_url=goodUrl.Replace("/dirt-town-mod-launcher/","/pitstop/");
  Block(()=>release.Upgrade(),"renamed client rejects the former repository");
  asset.browser_download_url=goodUrl;
  string fixture=Combine(tmp,"fixture.bin");File.WriteAllBytes(fixture,Crew.Payload);asset.Verify(fixture);
  asset.size++;Block(()=>asset.Verify(fixture),"wrong update size blocked");asset.size--;
  release.draft=true;Block(()=>release.Upgrade(),"draft update blocked");release.draft=false;
  asset.digest="sha256:"+new string('0',64);Block(()=>asset.Verify(fixture),"altered update blocked");
  asset.browser_download_url="https://example.com/other";Block(()=>release.Upgrade(),"unexpected download URL blocked");
  release.prerelease=true;Block(()=>release.Upgrade(),"preview release blocked");
  var shelf=Combine(app,"Packs");
  var second=Combine(tmp,"second");Directory.CreateDirectory(Combine(second,"audio"));
  File.WriteAllText(Combine(second,"mod.toml"),"id=\"loader\"\nversion=3");
  File.WriteAllText(Combine(second,"audio","idle.wav"),"test-content");
  string bundle;
  using(var pack=new Pack(app)){
   pack.AddFolder(second);pack.AddFolder(src);
   bundle=pack.Save(shelf,"Test vehicles");
   Block(()=>pack.Save(shelf,"Test vehicles"),"existing ZIP preserved");
  }
  var player=Directory.CreateDirectory(Combine(app,"player")).FullName;
  var other=new Library(player,app);
  using(var pack=new Pack(player)){
   pack.ReadZip(bundle);
   Check(pack.Items.Count==2,"pack round trip");
   Block(()=>pack.Install(l),"duplicate in multi-mod pack blocked");
   Check(!Directory.Exists(Combine(l.Parked,"loader")),"no partial duplicate import");
   pack.Install(other);
  }
  other.Scan();
  Check(other.mods.Count==2&&other.mods.All(x=>x.source=="Parked"),"pack arrives parked");
  var workshop=Directory.CreateDirectory(Combine(player,"workshop-mods","123456")).FullName;
  var manifest=Combine(workshop,"mod.toml");
  File.WriteAllText(manifest,"id=\"missing\"\nversion=3");
  var stamp=File.GetLastWriteTimeUtc(manifest);var digest=Crew.Digest(manifest);
  other.Scan();
  var subscribed=other.mods.Single(x=>x.source=="Workshop");
  var site=Directory.CreateDirectory(Combine(player,"workshop","987654")).FullName;
  var siteFile=Combine(site,"river.toml");
  File.WriteAllText(siteFile,"name = \"River Quarry\"\nrecipe = []");
  File.WriteAllText(Combine(site,"workshop.toml"),"author = \"Builder\"");
  var siteHash=Crew.Digest(siteFile);
  Directory.CreateDirectory(Combine(player,"workshop","123456"));
  Directory.CreateDirectory(Combine(player,"workshop","temp"));
  other.Scan();
  var map=other.mods.Single(m=>m.map);
  Check(other.mods.Count(m=>m.source=="Workshop")==2&&map.name=="River Quarry"&&map.author=="Builder"&&map.issue=="","Workshop includes maps once and skips non-item folders");
  Check(!map.local&&map.id=="987654","map uses published ID and stays read-only");
  Block(()=>other.Apply(new[]{"Standard",Library.Key(map)},test),"profile cannot deploy Workshop maps");
  Check(!subscribed.local,"Workshop content excluded from pack selection");
  Block(()=>other.Apply(new[]{"Standard",Library.Key(subscribed)},test),"profile cannot deploy Workshop files");
  Block(()=>other.Import(workshop),"duplicate Workshop import refused");
  var truck=other.mods.Single(x=>x.id=="truck");
  other.Apply(new[]{"Standard",Library.Key(truck)},test);
  other.Scan();
  Check(other.mods.Single(x=>x.id=="truck").issue=="","Workshop dependency recognized without copying");
  other.Stage();
  Block(()=>other.DeleteImport(truck,test,path=>{throw new Exception("Unexpected recycle");}),"cannot delete during session");
  Check(Directory.GetDirectories(other.Active).Length==1&&File.Exists(manifest),"only selected local mod staged");
  other.Restore();
  Check(Crew.Digest(siteFile)==siteHash&&Directory.GetFiles(site).Length==2,"map preserved after session cleanup");
  Check(File.GetLastWriteTimeUtc(manifest)==stamp&&Crew.Digest(manifest)==digest&&Directory.GetFiles(workshop).Length==1,"Workshop folder preserved after session cleanup");
  Check(File.ReadAllText(Combine(other.Parked,"loader","audio","idle.wav"))=="test-content","nested assets preserved");
  var bin=Directory.CreateDirectory(Combine(app,"test-bin")).FullName;
  void Recycle(string path)=>Directory.Move(path,Combine(bin,GetFileName(path)));
  Block(()=>other.DeleteImport(subscribed,test,Recycle),"Workshop mod deletion blocked");
  Block(()=>other.DeleteImport(map,test,Recycle),"Workshop map deletion blocked");
  var outside=new Mod(src,"Parked",new System.Collections.Generic.Dictionary<string,string>());
  Block(()=>other.DeleteImport(outside,test,Recycle),"external import source deletion blocked");
  other.Scan();
  var enabledTruck=other.mods.Single(m=>m.id=="truck");
  var parkedLoader=other.mods.Single(m=>m.id=="loader");
  Block(()=>other.DeleteImport(truck,test,Recycle),"stale parked row rejected after enable");
  Block(()=>other.DeleteImport(enabledTruck,test,path=>{throw new IOException("cancelled");}),"failed recycle is reported");
  Check(other.Selected.Contains(Library.Key(enabledTruck))&&Directory.Exists(enabledTruck.path),"failed recycle restores enabled selection");
  try{other.DeleteImport(enabledTruck,test,path=>{throw new OperationCanceledException();});throw new Exception("Expected cancellation");}
  catch(OperationCanceledException){Check(other.Selected.Contains(Library.Key(enabledTruck))&&Directory.Exists(enabledTruck.path),"cancelled recycle restores enabled selection");}
  lib=other;ShowPage("Library");
  int DeleteButtons(DependencyObject parent){
   int count=parent is Button button&&System.Windows.Automation.AutomationProperties.GetName(button).StartsWith("Delete imported ")?1:0;
   foreach(var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())count+=DeleteButtons(child);
   return count;
  }
  Check(DeleteButtons(main)==2,"only selected and parked imports have Delete buttons");
  var originalZip=Crew.Digest(bundle);
  other.DeleteImport(parkedLoader,test,Recycle);
  Check(!Directory.Exists(parkedLoader.path)&&other.Selected.Contains(Library.Key(enabledTruck))&&File.Exists(Combine(bin,"loader","audio","idle.wav")),"delete parked import preserves enabled neighbor");
  other.DeleteImport(enabledTruck,test,Recycle);
  Check(!Directory.Exists(enabledTruck.path)&&new Library(player,app).Selected.Count==0&&other.mods.All(m=>!m.local),"delete enabled import clears saved selection");
  ShowPage("Library");Check(DeleteButtons(main)==0,"no Delete buttons for remaining Workshop content");
  Check(Crew.Digest(bundle)==originalZip&&File.Exists(Combine(src,"mod.toml"))&&Crew.Digest(manifest)==digest&&Crew.Digest(siteFile)==siteHash,"delete preserves original pack, source and Workshop files");
  using(var reimport=new Pack(player)){reimport.ReadZip(bundle);reimport.Install(other);}
  other.Scan();Check(other.mods.Count(m=>m.source=="Parked")==2,"deleted imports can be reimported");
  string Sample(params string[] entries){
   string filename=Combine(app,Guid.NewGuid().ToString("N")+".zip");
   using(var z=System.IO.Compression.ZipFile.Open(filename,System.IO.Compression.ZipArchiveMode.Create))
    foreach(var entry in entries)using(var output=new StreamWriter(z.CreateEntry(entry).Open()))output.Write("id=\"sample\"");
   return filename;
  }
  ImportCheck Diagnose(string path){
   var report=new ImportCheck(GetFileName(path));
   using(var pack=new Pack(app,report)){
    report.Check(pack,path,other.mods.ToArray());
    if(report.Blocked)Block(()=>pack.Install(other),"blocked report prevents install");
   }
   return report;
  }
  var dllReport=Diagnose(Sample("mods/WorldLedger/WorldLedger.dll"));
  Check(dllReport.Blocked&&dllReport.Text.Contains("WorldLedger.dll")&&dllReport.Text.Contains("No mod.toml"),"DLL named and missing native manifest explained");
  // Inert header fixture exercises file handling only. No DLL is loaded by the tests.
  var inert=new byte[512];inert[0]=77;inert[1]=90;inert[60]=128;
  inert[128]=80;inert[129]=69;inert[132]=100;inert[133]=134;inert[151]=32;inert[152]=11;inert[153]=2;
  string PluginFixture(string text,string dir="WorldLedger",byte[] dll=null,params string[] extras){
   var filename=Combine(app,Guid.NewGuid().ToString("N")+".zip");
   using(var z=System.IO.Compression.ZipFile.Open(filename,System.IO.Compression.ZipArchiveMode.Create)){
    foreach(var entry in extras)z.CreateEntry(entry);
    using(var w=new StreamWriter(z.CreateEntry("mods/"+dir+"/mod.toml").Open()))w.Write(text);
    using(var output=z.CreateEntry("mods/"+dir+"/WorldLedger.dll").Open())output.Write(dll??inert,0,(dll??inert).Length);
   }
   return filename;
  }
  var nativeZip=PluginFixture(NativeManifest,"WorldLedger",inert,"version.dll","Install.cmd");
  var namedZip=Combine(app,"WorldLedger-example.zip");File.Move(nativeZip,namedZip);
  var nativeReport=Diagnose(namedZip);
  Check(nativeReport.NativePath=="mods/WorldLedger/WorldLedger.dll"&&!nativeReport.Blocked&&nativeReport.Plugin?.Files.Count==2,"native package isolates plugin and manifest without execution");
  Check(Diagnose(PluginFixture(NativeManifest.Replace("4.1.7","2.0"))).Blocked,"reject incompatible loader");
  Check(Diagnose(PluginFixture(NativeManifest.Replace("8bc760ee0dcf","other"))).Blocked,"reject incompatible game");
  Check(Diagnose(PluginFixture(NativeManifest.Replace("WorldLedger.dll","Other.dll"))).Blocked,"require matching DLL declaration");
  Check(Diagnose(PluginFixture(NativeManifest,"WorldLedger",new byte[40])).Blocked,"reject invalid DLL");
  Check(Diagnose(PluginFixture(NativeManifest,"WorldLedger",inert,"mods/Other/other.dll")).Blocked,"reject mixed DLLs");
  Check(Diagnose(PluginFixture(NativeManifest,"WorldLedger",inert,"../unsafe")).Blocked,"reject unsafe native paths");
  Check(Diagnose(PluginFixture(NativeManifest,"Toolbox")).Blocked,"protect official mod folders");
  var extracted=Directory.CreateDirectory(Combine(tmp,"WorldLedger")).FullName;
  File.WriteAllBytes(Combine(extracted,"WorldLedger.dll"),inert);File.WriteAllText(Combine(extracted,"mod.toml"),NativeManifest);
  var localPlugin=nativeReport.Plugin;
  Check(Diagnose(extracted).Plugin?.Key==localPlugin.Key&&!localPlugin.Installed,"dry run ZIP and folder match without installation");
  NativeMods.SaveLocal(app,localPlugin);
  Check(localPlugin.Installed&&!other.Extras.Contains(localPlugin.Key)&&Diagnose(namedZip).Blocked,"local plugin starts disabled and duplicates refused");
  other.Apply(new[]{"Standard",localPlugin.Key},test);
  NativeMods.TestColdStart();NativeMods.Load(app);
  var currentPlugin=NativeMods.Catalog.Single(x=>NativeMods.Imported(x.Key));
  var persisted=new Library(player,app);
  Check(currentPlugin.Key==localPlugin.Key&&persisted.NeedsLoader&&persisted.Extras.Contains(currentPlugin.Key),"local native selection survives restart");
  var isolated=Combine(tmp,"native-test");
  NativeMods.Stage(isolated,persisted);
  var stagedPlugin=Combine(isolated,@"mods\WorldLedger\WorldLedger.dll");
  Check(File.Exists(stagedPlugin)&&File.Exists(Combine(isolated,@"mods\WorldLedger\mod.toml"))&&Directory.GetFiles(isolated,"*",SearchOption.AllDirectories).Length==3&&Crew.Digest(Combine(isolated,"version.dll"))=="90115D0D75CC6F46056D542453B0D03FA08B2D05C9FC9C0CB5353668B6A1C473","only selected plugin and trusted loader staged");
  NativeMods.Release(isolated);
  Check(!File.Exists(stagedPlugin)&&File.Exists(Combine(extracted,"WorldLedger.dll")),"native cleanup preserves original");
  other.Apply(new[]{"Standard"},test);
  NativeMods.DeleteLocal(app,currentPlugin,path=>File.Move(path,Combine(bin,GetFileName(path))));
  Check(!currentPlugin.Installed&&File.Exists(namedZip),"local plugin removal preserves ZIP");
  Block(()=>NativeMods.Require(persisted),"old profile cannot silently replace deleted DLL");
  var changed=Diagnose(PluginFixture(NativeManifest.Replace("1.0","1.1")));
  Check(changed.Plugin.Key!=localPlugin.Key,"different package cannot inherit selection");
  NativeMods.TestCatalog();
  var guideView=new Border{Background=B(bg),Child=GuidePanel(()=>{})};
  guideView.Measure(new Size(720,720));guideView.Arrange(new Rect(0,0,720,720));guideView.UpdateLayout();
  var guideImage=new System.Windows.Media.Imaging.RenderTargetBitmap(720,720,96,96,PixelFormats.Pbgra32);
  guideImage.Render(guideView);var guideEncoder=new System.Windows.Media.Imaging.PngBitmapEncoder();guideEncoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(guideImage));
  using(var output=File.Create("ModGuide.png"))guideEncoder.Save(output);
  var example=new Border{Background=B(bg),Child=ImportPanel(nativeReport,false,ok=>{})};
  example.Measure(new Size(710,610));example.Arrange(new Rect(0,0,710,610));example.UpdateLayout();
  var picture=new System.Windows.Media.Imaging.RenderTargetBitmap(710,610,96,96,PixelFormats.Pbgra32);
  picture.Render(example);var preview=new System.Windows.Media.Imaging.PngBitmapEncoder();preview.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(picture));
  using(var f=File.Create("ImportCheck.png"))preview.Save(f);
  Check(Diagnose(Sample("mod.toml.txt")).Text.Contains("rename"),"hidden txt extension explained");
  Check(Diagnose(Sample("mod.toml","inner.zip")).Text.Contains("nested archive"),"nested ZIP fix");
  Check(Diagnose(Sample("mod.toml","inner/mod.toml")).Text.Contains("side by side"),"nested manifest fix");
  Check(Diagnose(Sample("vehicle.toml")).Text.Contains("Missing mod.toml"),"missing manifest fix");
  var broken=Combine(app,"broken.zip");File.WriteAllText(broken,"invalid");
  Check(Diagnose(broken).Text.Contains("Unreadable ZIP"),"bad ZIP recovery");
  var folder=Directory.CreateDirectory(Combine(tmp,"diagnostics")).FullName;
  var meta=Combine(folder,"mod.toml");
  File.WriteAllText(meta,"id=\"bad id\"\n[[item]]\nid=\"cab\"\nfile=\"model/cab.toml\"");
  var missing=Diagnose(folder);
  Check(missing.Blocked&&missing.Text.Contains("line 4")&&missing.Text.Contains("model/cab.toml")&&missing.Text.Contains("Invalid or reserved"),"combined ID and missing file diagnostics with line number");
  File.WriteAllText(meta,"id=\"new_truck\"\nversion=1\n[[requires]]\nid=\"base_mod\"\nmin_version=3");
  var needs=Diagnose(folder);
  Check(!needs.Blocked&&needs.Text.Contains("base_mod v3+"),"dependency warns without blocking import");
  File.WriteAllText(meta,"id=\"new_truck\"\nversion=1\n[[item]]\nid=\"cab\"\nfile=\"cab.toml\"");
  File.WriteAllText(Combine(folder,"cab.toml"),"name=\"test\"");
  var valid=Diagnose(folder);
  Check(!valid.Blocked&&valid.Warnings.Count==0&&!Directory.Exists(Combine(other.Parked,"new_truck")),"valid dry run does not install");
  Check(Diagnose(bundle).Text.Contains("already in Library"),"existing mod ID conflict explained");
  var verified=new ImportCheck("test mod");
  using(var checkedPack=new Pack(player,verified)){
   verified.Check(checkedPack,folder,other.mods.ToArray());
   checkedPack.Install(other);
   Check(File.Exists(Combine(other.Parked,"new_truck","cab.toml")),"checked import installs verified folder into Parked");
  }
  foreach(var root in new[]{"","Downloads/Truck Pack-123/mods/sample/"})using(var pack=new Pack(app)){
   pack.ReadZip(Sample(root+"mod.toml",root+"truck.luau"));
   Check(pack.Items.Single().id=="sample","content ZIP "+(root==""?"at root":"in wrapper folders"));
  }
  foreach(var bad in new[]{"../escape","C:/escape","sub\\..\\escape","truck.dll","install.exe","launch.cmd","item:alternate","CON.txt","nested/mod.toml","MOD.TOML"})
   using(var pack=new Pack(app))Block(()=>pack.ReadZip(Sample("mod.toml",bad)),"reject "+bad);
  using(var pack=new Pack(app))Block(()=>pack.ReadZip(Sample("one/mod.toml","two/mod.toml")),"duplicate IDs inside ZIP");
  using(var pack=new Pack(app))Block(()=>pack.ReadZip(Sample("readme.txt")),"missing manifest");
  Check(!Directory.GetDirectories(app,"Pitstop-stage-*").Any(),"staging cleanup");
  Check(Destination("creator")=="creator/pitstop-packs","pack destination separate from launcher");
  Block(()=>Destination("creator/other"),"invalid owner rejected");
  lib=other;ShowPage("Packs");BuildPack();Share(bundle);
  Check(main.Children.Count>=4,"pack screens loaded");
  NativeMods.TestBang20(app,Check,Block);
  Directory.Delete(app,true);
 }
#endif
}
