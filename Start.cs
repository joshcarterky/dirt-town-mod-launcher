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
    var window=new Pit();window.timer.Stop();window.Width=1130;window.Height=842;
    var dock=(UIElement)window.Content;window.Content=null;window.Content=new Border{Child=dock,Background=B(bg)};
    foreach(var screen in new[]{"Garage","Library","Settings","Profiles","Backups"}){
     window.ShowPage(screen);var panel=(FrameworkElement)window.Content;
     panel.Measure(new Size(1114,803));panel.Arrange(new Rect(0,0,1114,803));panel.UpdateLayout();
     var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(1114,803,96,96,PixelFormats.Pbgra32);
     var visual=new DrawingVisual();using(var dc=visual.RenderOpen()){dc.DrawRectangle(new VisualBrush(panel){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,1114,803)},null,new Rect(0,0,1114,803));}
     bmp.Render(visual);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));using(var f=File.Create(screen+".png"))enc.Save(f);
    }
    window.Test();return;
   }
#else
   using(var mutex=new System.Threading.Mutex(true,@"Local\Pitstop.DirtTown",out var first)){
    if(!first){MessageBox.Show("Pitstop is already running.");return;}
    new Application().Run(new Pit());
   }
#endif
  }catch(Exception ex){
#if TESTS
   File.WriteAllText("test.log",ex.ToString());Environment.ExitCode=1;
#else
   MessageBox.Show(ex.Message,"Pitstop");
#endif
  }
 }
#if TESTS
 void Test(){
  File.WriteAllText("test.log","Live scan "+c?.Build+" | "+lib?.mods.Count+" mods | "+lib?.mods.Count(x=>x.issue!="")+" issues | "+lib?.mods.Count(x=>x.picture!=null)+" pictures\n");
  void Check(bool ok,string label){if(!ok)throw new Exception(label);File.AppendAllText("test.log","PASS "+label+"\n");}
  void Block(Action a,string label){try{a();}catch(IOException){Check(true,label);return;}throw new Exception(label);}
  var tmp=Combine(app,"test");Directory.CreateDirectory(tmp);var test=new Crew(tmp);
  File.WriteAllText(test.Game,"unsupported");Block(()=>test.Change(false),"unsupported game blocked");
  File.Copy(c.Game,test.Game,true);Crew.TestProcesses=new[]{Process.GetCurrentProcess()};Block(()=>test.Change(false),"running game blocks changes");Crew.TestProcesses=new Process[0];test.Check();Check(test.Ready,"game copy recognized");
  File.WriteAllText(test.Proxy,"other");Block(()=>test.Change(false),"foreign DLL blocked");Check(File.ReadAllText(test.Proxy)=="other","foreign bytes preserved");File.Delete(test.Proxy);
  var l=new Library(tmp,app);Directory.CreateDirectory(l.Saves);File.WriteAllText(Combine(l.Saves,"test.save"),"world");
  using(var zip=System.IO.Compression.ZipFile.OpenRead(l.Backup()))using(var r=new StreamReader(zip.GetEntry("test.save").Open()))Check(r.ReadToEnd()=="world","save ZIP round trip");
  var src=Combine(tmp,"source");Directory.CreateDirectory(src);File.WriteAllText(Combine(src,"mod.toml"),"id = \"truck\"\nname = \"Truck\"\nversion = 2\n[[requires]]\nid=\"missing\"\nmin_version=3");
  l.Import(src);l.Scan();Check(l.mods.Single().source=="Parked","import parked");Block(()=>l.Import(src),"duplicate blocked");
  var profile=new[]{"Big Crew 1.1.0",Library.Key(l.mods.Single())};
  l.Apply(profile,test);l.Scan();test.Check();Check(test.State=="Installed"&&!test.Live&&l.mods.Single().issue.Contains("missing"),"deployment and missing requirement");
  l.Apply(new[]{"Standard"},test);l.Scan();Check(!File.Exists(test.Proxy)&&l.mods.Single().source=="Parked","switch back");
  File.WriteAllText(test.Proxy,"other");Block(()=>l.Apply(profile,test),"conflicting profile blocked");l.Scan();Check(l.mods.Single().source=="Parked","profile rollback");
  var asset=new Asset{name=SetupAsset,browser_download_url=ReleasePage+"/download/v99.0.0/"+SetupAsset,size=Crew.Payload.Length,digest="sha256:"+Crew.Current};
  var release=new Release{tag_name="v"+DisplayVersion,assets=new[]{asset}};
  Check(release.Upgrade()==null,"skip current release");
  release.tag_name="v99.0.0";Check(release.Upgrade()==asset,"new stable release accepted");
  string fixture=Combine(tmp,"fixture.bin");File.WriteAllBytes(fixture,Crew.Payload);asset.Verify(fixture);
  asset.digest="sha256:"+new string('0',64);Block(()=>asset.Verify(fixture),"altered update blocked");
  asset.browser_download_url="https://example.com/other";Block(()=>release.Upgrade(),"unexpected download URL blocked");
  release.prerelease=true;Block(()=>release.Upgrade(),"preview release blocked");
  Directory.Delete(app,true);
 }
#endif
}
