using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

static partial class NativeMods {
 public const string Repo="joshcarterky/dirt-town-mods";
 public const string Releases="https://github.com/"+Repo+"/releases";
 const string AssetName="DirtTown-Mods-27535554.zip";
 public const int Limit=16*1024*1024;
 public static Version Active {get;private set;}=new Version(1,0,0);
 static Dictionary<string,byte[]> installed;
 static Dictionary<string,byte[]> CurrentFiles=>installed??Files.Value;
 static Version ParseTag(string tag){
  if(!Regex.IsMatch(tag??"", @"\Av[0-9]{1,6}\.[0-9]{1,6}\.[0-9]{1,6}\z"))
   throw new IOException("Invalid mod release version.");
  return new Version(tag.Substring(1));
 }
 public static Pit.Asset Upgrade(Pit.Release r){
  if(r==null||r.draft||r.prerelease)throw new IOException("Expected a stable mod release.");
  if(ParseTag(r.tag_name)<=Active)return null;
  var matches=r.assets?.Where(x=>x?.name==AssetName).ToArray();
  if(matches?.Length!=1)throw new IOException("Missing or duplicate mod pack.");
  var a=matches[0];
  if(a.browser_download_url!=Releases+"/download/"+r.tag_name+"/"+AssetName||
     a.size<=0||a.size>Limit||!Regex.IsMatch(a.digest??"", @"\Asha256:[0-9a-fA-F]{64}\z"))
   throw new IOException("Invalid mod download details.");
  return a;
 }
 static Dictionary<string,byte[]> Validate(byte[] data,string digest){
  if(data.Length>Limit||!string.Equals("sha256:"+Crew.Hash(new MemoryStream(data)),digest,StringComparison.OrdinalIgnoreCase))
   throw new IOException("Mod pack checksum mismatch.");
  // The launcher owns version.dll. Only replace the existing plugin slots.
  var result=new Dictionary<string,byte[]>{{"version.dll",Files.Value["version.dll"]}};
  using(var zip=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read)){
   if(zip.Entries.Count!=Files.Value.Count)throw new IOException("Unexpected mod pack layout.");
   foreach(var entry in zip.Entries){
    var key=entry.FullName.Replace('/','\\');
    if(entry.Length<=0||entry.Length>8388608||result.ContainsKey(key)||
       (key!="LICENSE.txt"&&!Files.Value.ContainsKey(key)))throw new IOException("Unexpected mod file.");
    var bytes=new byte[(int)entry.Length];
    using(var stream=entry.Open()){
     for(int pos=0;pos<bytes.Length;){
      int n=stream.Read(bytes,pos,bytes.Length-pos);
      if(n==0)throw new IOException("Incomplete mod file.");
      pos+=n;
     }
     if(stream.ReadByte()!=-1)throw new IOException("Oversized mod file.");
    }
    if(key.EndsWith(".dll")&&(bytes.Length<64||bytes[0]!=77||bytes[1]!=90))
     throw new IOException("Invalid plugin header.");
    result.Add(key,bytes);
   }
  }
  result.Remove("LICENSE.txt");
  return result;
 }
 static void Activate(Version version,Dictionary<string,byte[]> files){
  Crew.UsePayload(files[@"mods\big-crew\BigCrew.dll"]);
  installed=files;Active=version;
 }
 static string Cache(string app){
  Library.Guard(app);
  var path=Path.Combine(app,"Mods-27535554.pack");
  if(File.Exists(path)&&Library.Linked(path))throw new IOException("Linked mod cache blocked.");
  return path;
 }
 public static void Load(string app){
  var path=Cache(app);
  if(!File.Exists(path))return;
  using(var reader=new BinaryReader(File.OpenRead(path))){
   if(reader.BaseStream.Length>Limit+256)throw new IOException("Invalid mod cache size.");
   var version=ParseTag(reader.ReadString());
   if(version<=Active)return;
   var digest=reader.ReadString();
   Activate(version,Validate(reader.ReadBytes(Limit+1),digest));
  }
 }
#if TESTS
 public static void TestUpdates(string root,Action<bool,string> check,Action<Action,string> block){
  byte[] Fixture(bool bad){
   using(var buffer=new MemoryStream()){
    using(var zip=new ZipArchive(buffer,ZipArchiveMode.Create,true)){
     foreach(var pair in Files.Value){
      var name=pair.Key=="version.dll"?(bad?"../version.dll":"LICENSE.txt"):pair.Key.Replace('\\','/');
      var data=pair.Key==BangPath?System.Text.Encoding.UTF8.GetBytes("updated"):pair.Value;
      using(var stream=zip.CreateEntry(name).Open())stream.Write(data,0,data.Length);
     }
    }
    return buffer.ToArray();
   }
  }
  var file=Environment.GetEnvironmentVariable("MOD_FIXTURE");
  if(file!=null){
   var published=Validate(File.ReadAllBytes(file),"sha256:a85a01638d6e27b430f0ae94493dd10bc7091a350fd47c98e461c57688828c94");
   check(Files.Value.All(p=>published[p.Key].SequenceEqual(p.Value)),"published baseline matches every built-in file");
  }
  var asset=new Pit.Asset{name=AssetName};
  var release=new Pit.Release{assets=new[]{asset},tag_name="v1.0.0"};
  check(Upgrade(release)==null,"skip current mod version");
  void Set(byte[] bytes,string tag){
   release.tag_name=tag;asset.browser_download_url=Releases+"/download/"+tag+"/"+AssetName;
   asset.size=bytes.Length;asset.digest="sha256:"+Crew.Hash(new MemoryStream(bytes));
  }
  var invalid=Fixture(true);Set(invalid,"v1.0.1");
  block(()=>Install(root,release,invalid),"reject unapproved native paths");
  var good=Fixture(false);Set(good,"v1.0.1");
  asset.browser_download_url+=".other";
  block(()=>Upgrade(release),"reject alternate mod URL");
  Set(good,"v1.0.1");Install(root,release,good);
  var before=Crew.Digest(Cache(root));
  Set(good,"v1.0.2");good[0]^=1;
  block(()=>Install(root,release,good),"reject changed mod ZIP");
  check(Crew.Digest(Cache(root))==before,"preserve previous mod pack");
  good[0]^=1;Install(root,release,good);
  installed=null;Active=new Version(1,0,0);
  Load(root);
  var folder=Path.Combine(root,"offline");
  Stage(folder,new Library(root,root){Bang=true});
  check(Active.ToString()=="1.0.2"&&File.ReadAllText(Path.Combine(folder,BangPath))=="updated","offline mod update staging");
  Release(folder);
  check(!File.Exists(Path.Combine(folder,BangPath)),"updated mod cleanup");
 }
#endif
 public static void Install(string app,Pit.Release release,byte[] data){
  var asset=Upgrade(release);
  if(asset==null||data.LongLength!=asset.size)throw new IOException("Invalid mod update size or version.");
  var files=Validate(data,asset.digest);
  var path=Cache(app);
  Directory.CreateDirectory(app);
  var tmp=path+"."+Guid.NewGuid().ToString("N");
  try{
   using(var writer=new BinaryWriter(File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))){
    writer.Write(release.tag_name);writer.Write(asset.digest);writer.Write(data);
   }
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
  Activate(ParseTag(release.tag_name),files);
 }
}

partial class Pit {
 async void CheckMods(bool startup){
  if(checking){if(!startup)Info("Already checking GitHub.");return;}
  var original=updates;
  bool Ready()=>IsVisible&&!packing&&!Tracking&&!ProcessOpen("dirttown")&&
   (!startup||(updates==original&&updates!=UpdateMode.Manual&&IsActive));
  checking=true;
  bool accepted=false;
  try{
   if(!Ready()){if(!startup)Info("Close Dirt Town and finish mod changes first.");return;}
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   using(var http=new HttpClient{Timeout=TimeSpan.FromSeconds(60),MaxResponseContentBufferSize=NativeMods.Limit}){
    http.DefaultRequestHeaders.UserAgent.ParseAdd("DirtTownModLauncher/"+DisplayVersion);
    var json=await http.GetStringAsync("https://api.github.com/repos/"+NativeMods.Repo+"/releases/latest");
    var release=new JavaScriptSerializer().Deserialize<Release>(json);
    var asset=NativeMods.Upgrade(release);
    if(!Ready())return;
    if(asset==null){if(!startup)Info("Mod pack "+NativeMods.Active+" is up to date.");return;}
    if(!Yes("Update mods from "+NativeMods.Active+" to "+release.tag_name+"?\n\nThis downloads unsigned native plugins from "+NativeMods.Repo+" on GitHub. Only continue if you trust this publisher."))return;
    accepted=true;
    var data=await http.GetByteArrayAsync(asset.browser_download_url);
    if(!Ready()){if(IsVisible)Info("Mod update postponed. Try again in Settings.");return;}
    NativeMods.Install(app,release,data);
    ShowPage(tab);
    Info("Mod pack "+NativeMods.Active+" is ready for your next launch.");
   }
  }catch(Exception ex){if(IsVisible&&(accepted||!startup))Info("Mod update failed.\n"+ex.Message);}
  finally{checking=false;}
 }
}
