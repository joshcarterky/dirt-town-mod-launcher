using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Windows;

partial class Pit {
 const string Repository="joshcarterky/dirt-town-mod-launcher";
 const string ReleasePage="https://github.com/"+Repository+"/releases";
 const string SetupAsset="Pitstop-Setup-x64.exe";
 static readonly Version CurrentVersion=typeof(Pit).Assembly.GetName().Version;
 static readonly string DisplayVersion=CurrentVersion.ToString(3);
 enum UpdateMode { Manual, Ask, Automatic }
 UpdateMode updates;
 bool checking;
 static UpdateMode ReadUpdates(string[] prefs)=>prefs.ElementAtOrDefault(7)!="True"?UpdateMode.Manual:
  prefs.ElementAtOrDefault(8)=="True"?UpdateMode.Automatic:UpdateMode.Ask;
 static bool InstalledCopy=>string.Equals(typeof(Pit).Assembly.Location,
  Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Pitstop","Pitstop.exe"),StringComparison.OrdinalIgnoreCase);
 static bool Unattended(UpdateMode choice,bool startup,bool installed)=>startup&&installed&&choice==UpdateMode.Automatic;
 static bool CanContinue(UpdateMode original,UpdateMode current,bool startup,bool busy)=>
  !busy&&(!startup||(original!=UpdateMode.Manual&&original==current));
 const string AutomaticArgs="/SILENT /NORESTART /PITSTOPUPDATE=1";
 void StartupUpdates(object sender,EventArgs e){
  ContentRendered-=StartupUpdates;
  if(updates!=UpdateMode.Manual&&!Environment.GetCommandLineArgs().Contains("--updated"))CheckUpdates(true);
 }
 public class Asset {
  public string name{get;set;}
  public string digest{get;set;}
  public string browser_download_url{get;set;}
  public long size{get;set;}
  public void Verify(string file){
   if(new FileInfo(file).Length!=size || !string.Equals("sha256:"+Crew.Digest(file),digest,StringComparison.OrdinalIgnoreCase))
    throw new IOException("Update verification failed. The installer will not run.");
  }
 }
 public class Release {
  public string tag_name{get;set;}
  public Asset[] assets{get;set;}
  public bool draft{get;set;}
  public bool prerelease{get;set;}
  public Asset Upgrade(){
   if(draft||prerelease||!Regex.IsMatch(tag_name??"",@"^v\d+\.\d+\.\d+$")||
     !Version.TryParse(tag_name.Substring(1)+".0",out var version))throw new IOException("Invalid stable release tag.");
   if(version<=CurrentVersion)return null;
   var a=assets?.SingleOrDefault(x=>x.name==SetupAsset);
   if(a==null||a.browser_download_url!=ReleasePage+"/download/"+tag_name+"/"+SetupAsset||
      a.size<=0||a.size>67108864||!Regex.IsMatch(a.digest??"",@"^sha256:[0-9a-fA-F]{64}$"))
    throw new IOException("No verifiable Windows setup file in this release.");
   return a;
  }
 }
 async void CheckUpdates(bool silent){
  if(checking){if(!silent)Info("Already checking GitHub.");return;}
  var original=updates;
  bool automatic=Unattended(original,silent,InstalledCopy);
  bool Ready(){
   bool busy=!IsVisible||packing||Tracking||ProcessOpen("dirttown")||
    (automatic&&(tab!="Garage"||!IsEnabled||!IsActive));
   if(busy&&IsVisible&&!silent)Info("Close Dirt Town and finish any mod changes before updating.");
   return CanContinue(original,updates,silent,busy);
  }
  checking=true;
  bool checkMods=false;
  string pending=null;
  try{
   if(!Ready())return;
   ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
   using(var http=new HttpClient{Timeout=TimeSpan.FromSeconds(60),MaxResponseContentBufferSize=67108864}){
    http.DefaultRequestHeaders.UserAgent.ParseAdd("DirtTownModLauncher/"+DisplayVersion);
    using(var response=await http.GetAsync("https://api.github.com/repos/"+Repository+"/releases/latest")){
    if(!Ready())return;
    if(response.StatusCode==HttpStatusCode.NotFound){
     if(!silent&&Yes("No public release is available. Open GitHub Releases in your browser?"))Open(ReleasePage);
     return;
    }
    response.EnsureSuccessStatusCode();
    var release=new JavaScriptSerializer().Deserialize<Release>(await response.Content.ReadAsStringAsync());
    var asset=release.Upgrade();
    if(asset==null){checkMods=silent;if(!silent)Info("Dirt Town Mod Launcher "+DisplayVersion+" is up to date.");return;}
    if(!automatic&&!Yes("Download Dirt Town Mod Launcher "+release.tag_name+" from "+Repository+" on GitHub?\n\nAfter verification, the launcher will close and open Windows Setup. The setup is unsigned. A portable copy will stay in place."))return;
    foot.Text="Downloading "+release.tag_name+" from GitHub…";
    var bytes=await http.GetByteArrayAsync(asset.browser_download_url);
    if(!Ready())return;
    var dir=Path.Combine(app,"Updates",Guid.NewGuid().ToString("N"));
    Library.Guard(dir);
    Directory.CreateDirectory(dir);
    var file=Path.Combine(dir,SetupAsset);
    using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){pending=file;stream.Write(bytes,0,bytes.Length);}
    using(var held=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
     asset.Verify(file);
     if(!Ready())return;
     using(var setup=Process.Start(new ProcessStartInfo(file,automatic?AutomaticArgs:""){WorkingDirectory=dir,UseShellExecute=false})){
      if(setup==null)throw new IOException("Windows could not start Setup.");
     }
     pending=null;
     Application.Current.Shutdown();
    }
    }
   }
  }catch(Exception ex){if(IsVisible&&(!silent||pending!=null))Info("Update check failed.\n"+ex.Message);}
  finally{
   checking=false;
   if(checkMods)CheckMods(true);
   if(pending!=null)try{File.Delete(pending);}catch(IOException){}catch(UnauthorizedAccessException){}
   if(foot.Text.StartsWith("Downloading "))foot.Text="Update postponed. Use Settings to try again.";
  }
 }
}
