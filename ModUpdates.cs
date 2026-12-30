using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using static System.IO.Path;

static partial class NativeMods {
 public const string Repo="joshcarterky/dirt-town-mods";
 public const string Releases="https://github.com/"+Repo+"/releases";
 public const string PackName="DirtTown-Mods-27535554.zip";
 public const int Limit=16*1024*1024;
 // Legacy profile and download IDs are permanent. Release versions belong in Item.Version.
 public const string Menu="Toolbox 1.0",Scale="Blade Scale 1.2",View="Long View 1.0",Bang="Big Bang 1.0";
 public static bool Extra(string key)=>Imported(key)||Regex.IsMatch(key??"",@"\Arepo:[a-z0-9][a-z0-9-]{0,47}\z");
 public static bool IsOption(string key)=>key==Menu||key==Scale||key==View||key==Bang||Extra(key);
 public class Item {
  public string Key,Name,Folder,Detail;
  public Version Version;
  public Pit.Asset Asset;
  public Dictionary<string,byte[]> Files;
  public bool Installed=>Local.ContainsKey(Key);
  public Version InstalledVersion=>Installed?Local[Key].Version:null;
  public bool Update=>Installed&&InstalledVersion<Version;
  public string ModVersion;
  public string InstalledBang=>Key==Bang&&Installed?Local[Key].ModVersion:null;
  public string VersionLabel=>InstalledBang!=null?"v"+InstalledBang+(Update?" → Pack "+Version:""):(Extra(Key)?"v":"Pack ")+(InstalledVersion??Version)+(Update?" → "+Version:"");
  public Item(string key,string name,string folder,string detail){
   Key=key;Name=name;Folder=folder;Detail=detail;
  }
 }
 public static string Summary(){
  int total=Local.Keys.Count(k=>!Imported(k));
  if(total==0&&Local.Count>0&&Remote.Count==0)return "Local plugins only";
  if(total==0)return Remote.Count==0?"No compatible releases":Remote.Count+" available to download";
  int unknown=Local.Keys.Count(k=>!Imported(k)&&!Remote.ContainsKey(k));
  int available=Remote.Values.Count(x=>x.Update);
  string result=available>0?available+(available==1?" update available":" updates available"):
   unknown>0?"No updates found":total+" up to date";
  return unknown==0?result:unknown==total?total+" without a matching release":result+"  /  "+unknown+" unmatched";
 }
 static IEnumerable<Item> PackItems(){
  yield return new Item(Library.EightPlayer,"8-player mod","big-crew","Experimental co-op for up to eight players");
  yield return new Item(Bang,"Big Bang","BigBang","Experimental dynamite limit");
  yield return new Item(View,"Long View","LongView","Zoom out to 300% in chase view");
  yield return new Item(Menu,"Toolbox","Toolbox","Edit mod settings in the game menu");
  yield return new Item(Scale,"Blade Scale","PushHUD","Dozer HUD • Requires Toolbox");
 }
 static readonly Dictionary<string,Item> Local=new Dictionary<string,Item>();
 static Dictionary<string,Item> Remote=new Dictionary<string,Item>();
 public static IEnumerable<Item> Catalog=>Remote.Values.Concat(Local.Values.Where(x=>!Remote.ContainsKey(x.Key)));
 static IEnumerable<Item> Parse(Pit.Release r){
  if(r==null||r.draft||r.prerelease||r.assets==null)yield break;
  var tag=Regex.Match(r.tag_name??"",@"\A(?:([a-z0-9][a-z0-9-]{0,47})-)?v(\d{1,6}\.\d{1,6}(?:\.\d{1,6})?)\z");
  if(!tag.Success||!Version.TryParse(tag.Groups[2].Value,out var v))yield break;
  var slug=tag.Groups[1].Value;
  var assets=r.assets.Where(a=>a!=null&&Regex.IsMatch(a.name??"",@"\A[A-Za-z0-9][A-Za-z0-9_.-]{0,100}\.zip\z")&&
    a.size>0&&a.size<=Limit&&Regex.IsMatch(a.digest??"",@"\Asha256:[0-9a-fA-F]{64}\z")&&
    a.browser_download_url==Releases+"/download/"+r.tag_name+"/"+a.name).ToList();
  if(assets.Count!=1)yield break;
  var asset=assets[0];
  if((slug=="")!=(asset.name==PackName))yield break;
  var name=Regex.Replace(asset.name,@"[-_.]v?"+Regex.Escape(v.ToString())+@"\.zip$","").Replace('-',' ').Replace('_',' ');
  var items=slug==""?PackItems():new[]{new Item("repo:"+slug,name,null,slug=="true-mph"?"Measured ground speed on the vehicle HUD":"Standalone mod")};
  foreach(var i in items){i.Version=v;i.Asset=asset;yield return i;}
 }
 public static void Discover(string json){
  var items=new JavaScriptSerializer().Deserialize<Pit.Release[]>(json).SelectMany(Parse);
  Remote=items.GroupBy(i=>i.Key).ToDictionary(g=>g.Key,g=>g.OrderByDescending(i=>i.Version).First());
 }
 public static void Verify(Item i,byte[] data){
  if(data.Length!=i.Asset.size||!string.Equals("sha256:"+Crew.Hash(new MemoryStream(data)),i.Asset.digest,StringComparison.OrdinalIgnoreCase))
   throw new IOException("Mod download size or SHA-256 mismatch.");
 }
 static void ReadFiles(Item item,byte[] data){
  var files=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
  using(var zip=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read)){
   if(zip.Entries.Count>128)throw new IOException("Too many mod files.");
   foreach(var entry in zip.Entries){
    var path=entry.FullName;
    if(!path.StartsWith("mods/",StringComparison.Ordinal))continue;
    var m=Regex.Match(path,@"\Amods/([a-zA-Z0-9_-]{1,64})/(mod\.toml|[a-zA-Z0-9_-]{1,64}\.dll)\z");
    if(!m.Success)throw new IOException("Unexpected mod path.");
    var folder=m.Groups[1].Value;
    if(Extra(item.Key)){
     if(folder.Replace("-","").Replace("_","").ToLowerInvariant()!=item.Key.Substring(5).Replace("-","")||
        PackItems().Any(x=>x.Folder.Equals(folder,StringComparison.OrdinalIgnoreCase)))throw new IOException("Wrong standalone mod folder.");
     item.Folder=folder;
    }
    if(folder!=item.Folder)continue;
    if(entry.Length<=0||entry.Length>8388608||files.Count>=2||files.ContainsKey(path.Replace('/','\\')))throw new IOException("Unexpected mod layout.");
    var bytes=new byte[(int)entry.Length];
    using(var stream=entry.Open()){
     for(int pos=0;pos<bytes.Length;){
      int n=stream.Read(bytes,pos,bytes.Length-pos);
      if(n==0)throw new IOException("Incomplete mod file.");
      pos+=n;
     }
     if(stream.ReadByte()!=-1)throw new IOException("Oversized mod file.");
    }
    if(path.EndsWith(".dll")&&(bytes.Length<64||bytes[0]!=77||bytes[1]!=90))throw new IOException("Invalid plugin.");
    files.Add(path.Replace('/','\\'),bytes);
   }
  }
  var root=@"mods\"+item.Folder+@"\";
  if(!files.TryGetValue(root+"mod.toml",out var manifest))throw new IOException("Missing mod manifest.");
  string text=System.Text.Encoding.UTF8.GetString(manifest);
  if(!text.Contains("loader = \"4.1.7\"")||(text.Contains("game =")&&!text.Contains("8bc760ee0dcf")))throw new IOException("Unsupported game or loader.");
  if(item.Key==Bang){
   var version=Regex.Match(text,@"(?m)^version\s*=\s*""(\d+\.\d+)""\s*$");
   item.ModVersion=version.Success?version.Groups[1].Value:null;
   if(item.ModVersion=="2.0"){
    if(files.Count!=2||!files.ContainsKey(root+"BigBang.dll")||
       !text.Contains("needs = [\"BigBang.dll\"]")||!text.Contains("events = [\"tick\"]")||
       text.Contains("site_edit")||text.Contains("rock.toml"))
     throw new IOException("Big Bang 2.0 requires its native plugin without data edits.");
   }else if(files.Count!=1||item.ModVersion!=null&&item.ModVersion!="1.0"&&item.ModVersion!="1.1")
    throw new IOException("Unsupported Big Bang package.");
  }else{
   string dll=item.Key==Library.EightPlayer?"BigCrew.dll":item.Folder+".dll";
   if(!files.ContainsKey(root+dll)||!text.Contains("\""+dll+"\""))throw new IOException("Missing expected plugin.");
  }
  item.Files=files;
 }
 static string Store(string app)=>Combine(app,"Downloads","27535554");
 static string Filename(Item i)=>Crew.Hash(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(i.Key)))+".mod";
 static void Activate(Item i){
  if(i.Key==Library.EightPlayer)Crew.UsePayload(i.Files[@"mods\big-crew\BigCrew.dll"]);
  Local[i.Key]=i;
 }
 public static void Install(string app,Item i,byte[] data){
  Verify(i,data);
  ReadFiles(i,data);
  if(Local.Values.Any(other=>Imported(other.Key)&&string.Equals(other.Folder,i.Folder,StringComparison.OrdinalIgnoreCase)))
   throw new IOException("Remove the matching local plugin from Garage before downloading this release.");
  SaveFiles(app,i);
 }
 static void SaveFiles(string app,Item i){
  // Cache only this mod. Never extract an installer, script or loader from a download.
  var folder=Store(app);Library.Guard(folder);Directory.CreateDirectory(folder);
  var path=Combine(folder,Filename(i));
  if(File.Exists(path)&&Library.Linked(path))throw new IOException("Linked download blocked.");
  var temp=path+"."+Guid.NewGuid().ToString("N");
  try{
   using(var output=new MemoryStream()){
    using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true)){
     foreach(var file in i.Files)
      using(var stream=zip.CreateEntry(file.Key.Replace('\\','/')).Open())stream.Write(file.Value,0,file.Value.Length);
    }
    var bytes=output.ToArray();
    using(var w=new BinaryWriter(File.Open(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))){
     w.Write(i.Key);w.Write(i.Version.ToString());w.Write(i.Name);w.Write(Crew.Hash(new MemoryStream(bytes)));w.Write(bytes);
    }
   }
   if(!Imported(i.Key)&&File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
   Activate(i);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static void Load(string app){
  var dir=Store(app);Library.Guard(dir);if(!Directory.Exists(dir))return;
  int failed=0;
  foreach(var path in Directory.EnumerateFiles(dir,"*.mod")){
   try{
    if(Library.Linked(path)||new FileInfo(path).Length>Limit)throw new IOException();
    using(var reader=new BinaryReader(File.OpenRead(path))){
     var key=reader.ReadString();var version=Version.Parse(reader.ReadString());var name=reader.ReadString();
     var item=Extra(key)?new Item(key,name,null,"Standalone mod"):PackItems().Single(x=>x.Key==key);
     if(GetFileName(path)!=Filename(item))throw new IOException();
     item.Version=version;
     var digest=reader.ReadString();var bytes=reader.ReadBytes((int)(reader.BaseStream.Length-reader.BaseStream.Position));
     if(Crew.Hash(new MemoryStream(bytes))!=digest)throw new IOException();
     if(Imported(key)){
      using(var zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read))item=ParsePlugin(zip);
      if(item.Key!=key)throw new IOException("Local plugin fingerprint changed.");
     }else ReadFiles(item,bytes);
     if(!Local.ContainsKey(key))CheckLocal(item);
     Activate(item);
    }
   }catch(Exception){failed++;}
  }
  if(failed>0)throw new IOException("Redownload "+failed+" damaged mod(s).");
 }
}

partial class Pit {
 bool loadingMods,downloading,checkModsOnStart;
 static bool ReadModChecks(string[] prefs)=>prefs.ElementAtOrDefault(9)!="False";
 string catalogStatus="Checking GitHub…";
 static HttpClient ModClient(){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var http=new HttpClient{Timeout=TimeSpan.FromSeconds(45),MaxResponseContentBufferSize=NativeMods.Limit};
  http.DefaultRequestHeaders.UserAgent.ParseAdd("DirtTownModLauncher/"+DisplayVersion);
  return http;
 }
 async void CheckMods(bool startup){
  if(loadingMods||downloading||(startup&&!checkModsOnStart))return;
  loadingMods=true;
  catalogStatus="Checking GitHub…";
  if(tab=="Garage"&&!startup)ShowPage("Garage");
  try{
   using(var http=ModClient()){
    var json=await http.GetStringAsync("https://api.github.com/repos/"+NativeMods.Repo+"/releases?per_page=100");
    NativeMods.Discover(json);
    catalogStatus=NativeMods.Summary();
   }
  }catch(Exception){catalogStatus="Offline  /  Showing saved mods";}
  finally{loadingMods=false;}
  if(IsVisible&&!packing&&(tab=="Garage"||!startup))ShowPage("Garage");
 }
 void SelectMod(string key,bool enable){
  ClosedGame();RequireLibrary();
  var lines=lib.Snapshot(lib.Big).ToList();
  if(key==Library.EightPlayer)lines[0]=enable?key:"Standard";
  else{
   if(enable&&!lines.Contains(key))lines.Add(key);
   if(!enable)lines.Remove(key);
   if(key==NativeMods.Scale&&enable&&!lines.Contains(NativeMods.Menu))lines.Add(NativeMods.Menu);
   if(key==NativeMods.Menu&&!enable)lines.Remove(NativeMods.Scale);
  }
  lib.Apply(lines.ToArray(),c);RefreshAll();
 }
#if TESTS
 bool answer;
 int prompts;
 bool DownloadPrompt(string message){prompts++;return message.StartsWith("Download ")||message.StartsWith("Update ")||answer;}
#else
 bool DownloadPrompt(string message)=>Yes(message);
#endif
 async void DownloadMod(NativeMods.Item item){
  if(downloading||checking||loadingMods){Info("Please wait for the current check to finish.");return;}
  try{
   ClosedGame();RequireLibrary();
   // Install changes item.Installed immediately. Capture the intent before awaiting the download.
   bool updating=item.Installed;
   var dependency=item.Key==NativeMods.Scale?NativeMods.Catalog.First(x=>x.Key==NativeMods.Menu):null;
   bool needMenu=dependency!=null&&!dependency.Installed;
   if(!DownloadPrompt((item.Update?"Update ":"Download ")+item.Name+(item.Update?" ("+item.VersionLabel+")":"")+(needMenu?" and its required Toolbox mod":"")+" from "+NativeMods.Repo+"?"+(updating?"\nYour enabled and disabled mods will stay the same.":"")+"\n\nThese unsigned mods run native code. Continue only if you trust this publisher."))return;
   downloading=true;
   catalogStatus="Downloading "+item.Name+"…";ShowPage("Garage");
   byte[] data;
#if TESTS
   data=NativeMods.DownloadFixture(item);
   if(Tracking||packing)throw new IOException("Test busy.");
#else
   using(var http=ModClient())data=await http.GetByteArrayAsync(item.Asset.browser_download_url);
   if(!IsVisible||Tracking||packing||ProcessOpen("dirttown"))throw new IOException("Download postponed. Close the game and try again.");
#endif
   if(needMenu)NativeMods.Install(app,dependency,data);
   NativeMods.Install(app,item,data);
   downloading=false;
   // Updates replace the shared files only. Never rewrite any player's selection or profiles.
   if(updating)return;
   bool use=DownloadPrompt(item.Name+" downloaded. Use it on the next launch?"+(item.Key==NativeMods.Scale?"\nThis also enables Toolbox.":"")+"\n\nChoose No to keep it downloaded but disabled.");
   SelectMod(item.Key,use);
  }catch(Exception ex){
#if TESTS
   throw new IOException("Test download failed",ex);
#else
   if(IsVisible)Info(ex.Message);
#endif
  }
  finally{
   downloading=false;catalogStatus=NativeMods.Summary();
   if(IsVisible&&!packing&&tab=="Garage")ShowPage("Garage");
  }
 }
}
#if TESTS
static partial class NativeMods {
 static byte[] Fixture(bool standalone){
  string path=Environment.GetEnvironmentVariable(standalone?"MPH_FIXTURE":"MOD_FIXTURE");
  if(!string.IsNullOrEmpty(path))return File.ReadAllBytes(path);
  using(var bytes=new MemoryStream()){
   using(var zip=new ZipArchive(bytes,ZipArchiveMode.Create,true)){
    foreach(var i in standalone?new[]{new Item("repo:true-mph","True MPH","TrueMPH","")}:PackItems()){
     var root="mods/"+i.Folder+"/";var dll=i.Folder=="big-crew"?"BigCrew.dll":i.Folder+".dll";
     if(i.Key!=Bang)using(var s=zip.CreateEntry(root+dll).Open()){
      var fake=new byte[80];fake[0]=77;fake[1]=90;s.Write(fake,0,fake.Length);
     }
     using(var writer=new StreamWriter(zip.CreateEntry(root+"mod.toml").Open()))
      writer.Write("name = \""+i.Name+"\"\nloader = \"4.1.7\"\nneeds = [\""+dll+"\"]\nreplace = \"max_charges = 10\"");
    }
   }
   return bytes.ToArray();
  }
 }
 static byte[] pack,standalone;
 public static byte[] DownloadFixture(Item item)=>Extra(item.Key)?standalone:pack;
 public static void TestCatalog(){
  pack=Fixture(false);standalone=Fixture(true);
  Pit.Release ReleaseFor(string tag,string name,byte[] bytes)=>new Pit.Release{tag_name=tag,assets=new[]{
   new Pit.Asset{name=name,browser_download_url=Releases+"/download/"+tag+"/"+name,size=bytes.Length,digest="sha256:"+Crew.Hash(new MemoryStream(bytes))}}};
  var json=Environment.GetEnvironmentVariable("CATALOG_FIXTURE");
  Discover(json!=null?File.ReadAllText(json):new JavaScriptSerializer().Serialize(new[]{ReleaseFor("v1.0.0",PackName,pack),ReleaseFor("true-mph-v1.0","True-MPH-1.0.zip",standalone)}));
 }
 public static void TestDownloads(string root,Action<bool,string> check,Action<Action,string> block){
  check(Local.Count==0&&Crew.Payload==null,"empty launcher has no mod payloads");
  var bang=Remote[Bang];
  block(()=>Require(new Library(root,root){Bang=true}),"missing profile download blocks launch");
  var bad=(byte[])pack.Clone();bad[0]^=1;
  block(()=>Install(root,bang,bad),"reject changed mod ZIP");
  var asset=bang.Asset;
  var url=asset.browser_download_url;
  asset.browser_download_url="https://example.com/"+PackName;
  check(!Parse(new Pit.Release{tag_name="v1.0.0",assets=new[]{asset}}).Any(),"reject alternate mod URL");
  asset.browser_download_url=url;
  var standaloneItem=Remote["repo:true-mph"];
  var original=standaloneItem.Asset;
  var temp=original.digest;
  original.digest="sha256:"+new string('0',64);
  block(()=>Install(root,standaloneItem,standalone),"reject incorrect standalone digest");
  original.digest=temp;
  Install(root,bang,pack);
  check(Local.Count==1&&bang.Files.Count==1&&!Remote[Menu].Installed,"only requested mod stored");
  var damaged=Combine(Store(root),Filename(bang));
  using(var file=File.Open(damaged,FileMode.Append))file.WriteByte(1);
  Local.Clear();block(()=>Load(root),"reject corrupted offline mod");
  check(Local.Count==0,"damaged mod stays disabled");
  Install(root,bang,pack);
 }
 public static void TestBang20(string root,Action<bool,string> check,Action<Action,string> block){
  var i=PackItems().Single(x=>x.Key==Bang);
  i.Version=new Version(1,0,13);
  const string manifest="version = \"2.0\"\nloader = \"4.1.7\"\nneeds = [\"BigBang.dll\"]\nevents = [\"tick\"]\n";
  byte[] FixtureZip(bool dll,string tail){
   using(var output=new MemoryStream()){
    using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true)){
     using(var writer=new StreamWriter(zip.CreateEntry("mods/BigBang/mod.toml").Open()))writer.Write(manifest+tail);
     if(dll)using(var stream=zip.CreateEntry("mods/BigBang/BigBang.dll").Open()){
      var bytes=new byte[80];bytes[0]=77;bytes[1]=90;stream.Write(bytes,0,80);
     }
    }
    return output.ToArray();
   }
  }
  block(()=>ReadFiles(i,FixtureZip(false,"")),"reject missing Big Bang 2.0 plugin");
  block(()=>ReadFiles(i,FixtureZip(true,"[[site_edit]]")),"reject mixed Big Bang versions");
  ReadFiles(i,FixtureZip(true,""));SaveFiles(root,i);
  Local.Clear();Load(root);
  var card=Catalog.Single(x=>x.Key==Bang);
  check(card.VersionLabel=="v2.0"&&!card.Update,"single Big Bang 2.0 survives restart and older catalog");
  var folder=Combine(root,"bang-stage");var lib=new Library(root,root){Bang=true};
  Stage(folder,lib);
  check(File.Exists(Combine(folder,@"mods\BigBang\BigBang.dll")),"stage native Big Bang");
  Release(folder);
  check(!Directory.GetFiles(folder,"*",SearchOption.AllDirectories).Any(),"remove staged Big Bang files");
 }
 public static void TestUpgradeCatalog(){
  TestCatalog();
  Remote[Menu].Version=new Version(2,0,0);
  Remote[View].Version=new Version(2,0,0);
  Remote["repo:true-mph"].Version=new Version(1,1);
 }
 public static void TestColdStart(){
  Local.Clear();Remote.Clear();
 }
 public static void TestOffline(string root,Action<bool,string> check){
  foreach(var i in Remote.Values.Where(x=>!x.Installed))Install(root,i,DownloadFixture(i));
  Local.Clear();Load(root);
  check(Local.Count==6&&Local["repo:true-mph"].Files.Count==2,"offline reload includes standalone without installer or loader");
  check(Summary()=="6 up to date","verified downloads match releases");
  var mph=Remote["repo:true-mph"];var current=mph.Version;
  mph.Version=new Version(1,10);
  check(Summary()=="1 update available"&&mph.VersionLabel=="v1.0 → 1.10","compare installed and available versions numerically");
  var bang=Remote[Bang];var before=bang.Version;
  bang.Version=new Version(2,0,0);
  check(Summary()=="2 updates available"&&bang.Update,"count pack and standalone updates");
  bang.Version=before;mph.Version=current;
  Remote.Remove(mph.Key);
  check(Summary().Contains("unmatched"),"missing release is not reported as current");
  Remote.Add(mph.Key,mph);
  var folder=Combine(root,"offline");
  var lib=new Library(root,root);lib.Extras.Add("repo:true-mph");
  Stage(folder,lib);
  var dll=Combine(folder,@"mods\TrueMPH\TrueMPH.dll");
  check(File.Exists(dll)&&!File.Exists(Combine(folder,@"mods\BigBang\mod.toml")),"standalone selection isolated");
  Release(folder);check(!File.Exists(dll),"standalone cleanup");
 }
}
#endif
