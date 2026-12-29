using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using static System.IO.Path;

class Mod {
 public string path,source,id,name,author,version,picture,issue="";
 public bool map;
 static string MapField(string file,string field){
  if(!File.Exists(file)||Library.Linked(file))return null;
  using(var input=File.OpenRead(file)){
   var bytes=new byte[4096];
   string header=System.Text.Encoding.UTF8.GetString(bytes,0,input.Read(bytes,0,bytes.Length)).TrimStart('\uFEFF');
   var match=Regex.Match(header,@"(?m)^\s*"+field+@"\s*=\s*[""']([^\r\n""']+)[""']");
   return match.Success?match.Groups[1].Value:null;
  }
 }
 public Mod(string dir){
  path=dir;source="Workshop";map=true;id=GetFileName(dir);name="Map "+id;
  try{
   var metadata=Combine(dir,"workshop.toml");
   author=MapField(metadata,"author");
   var site=Directory.EnumerateFiles(dir,"*.toml").FirstOrDefault(f=>!f.Equals(metadata,StringComparison.OrdinalIgnoreCase)&&!Library.Linked(f));
   if(site!=null)name=MapField(site,"name")??GetFileNameWithoutExtension(site);
   else issue="Missing map file";
  }catch(IOException){issue="Map details unavailable";}catch(UnauthorizedAccessException){issue="Map details unavailable";}
 }
 public bool local=>source=="Local"||source=="Parked";
 public List<(string id,int min)> needs=new List<(string,int)>();
 public Mod(string dir,string type,Dictionary<string,string> pics){
  path=dir; source=type; name=GetFileName(dir);
  var file=Combine(dir,"mod.toml");
  if(!File.Exists(file)||new FileInfo(file).Length>2097152||Library.Linked(file)){issue="Check mod.toml";return;}
  string section="",dep=""; int min=0;
  void Finish(){if(section=="[[requires]]"&&dep!="")needs.Add((dep,min));min=0;dep="";}
  foreach(var line in File.ReadLines(file)){
   var s=line.Trim();
   if(s.StartsWith("[")){Finish();section=s.Split('#')[0].Trim();continue;}
   var m=Regex.Match(s,@"^(\w+)\s*=\s*(?:""([^""]*)""|'([^']*)'|(\d+))");
   if(!m.Success)continue;
   var k=m.Groups[1].Value;var v=m.Groups[2].Value+m.Groups[3].Value+m.Groups[4].Value;
   if(section==""){
    if(k=="id")id=v;if(k=="name")name=v;if(k=="author")author=v;if(k=="version")version=v;
   }else if(section=="[[requires]]"){
    if(k=="id")dep=v;if(k=="min_version")int.TryParse(v,out min);
   }else if(section=="[[item]]"&&k=="id"&&picture==null)pics.TryGetValue(v,out picture);
  }
  Finish();if(string.IsNullOrWhiteSpace(id))issue="Missing mod ID";
 }
}
partial class Library {
 public string root,store;
 public List<Mod> mods=new List<Mod>();
 public string Active=>Combine(root,"mods");
 public string Parked=>Combine(root,"Pitstop-disabled");
 public string Saves=>Combine(root,"saves");
 public string Backups=>Combine(store,"Backups",GetFileName(root));
 public string Profiles=>Combine(store,"Profiles",GetFileName(root));
 public static bool Linked(string path)=>(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;
 public static void Guard(string p){
  for(var d=new DirectoryInfo(p);d!=null;d=d.Parent)if(d.Exists&&Linked(d.FullName))throw new IOException("Linked folder skipped: "+d.FullName);
 }
 public Library(string account,string app){root=account;store=app;Scan();}
 public void Scan(){
  mods.Clear();Guard(root);Load();
  var pics=new Dictionary<string,string>();
  var folder=Combine(root,"mod-pictures");
  if(Directory.Exists(folder)&&!Linked(folder))foreach(var f in Directory.GetFiles(folder,"*-p1.jpg").OrderBy(File.GetLastWriteTimeUtc)){
   if(!Linked(f))pics[Regex.Replace(GetFileName(f),@"-[a-fA-F0-9]+-p1.jpg$","")]=f;
  }
  foreach(var pair in new[]{("mods","Game"),("Pitstop-disabled","Parked"),("workshop-mods","Workshop"),("remote-mods","Remote")}){
   var dir=Combine(root,pair.Item1);
   if(Directory.Exists(dir)&&!Linked(dir))foreach(var sub in Directory.GetDirectories(dir))
    if(!Linked(sub)){
     var item=new Mod(sub,pair.Item2,pics);
     if(item.source=="Parked"&&Selected.Contains(Key(item)))item.source="Local";
     mods.Add(item);
    }
  }
  // Dirt Town keeps Workshop sites separate. Count each published file ID once.
  var sites=Combine(root,"workshop");
  if(Directory.Exists(sites)&&!Linked(sites)){
   var seen=new HashSet<string>(mods.Where(x=>x.source=="Workshop").Select(x=>GetFileName(x.path)));
   foreach(var dir in Directory.EnumerateDirectories(sites)){
    var key=GetFileName(dir);
    if(ulong.TryParse(key,out var number)&&number>0&&seen.Add(key)&&!Linked(dir))mods.Add(new Mod(dir));
   }
  }
  var available=mods.Where(x=>!x.map&&(x.source=="Game"||x.source=="Local"||x.source=="Workshop")).ToLookup(x=>x.id);
  foreach(var m in mods.Where(x=>!x.map&&x.source!="Remote"&&x.source!="Parked")){
   if(m.id!=null&&available[m.id].Count()>1)m.issue+=" Duplicate ID: "+m.id;
   foreach(var n in m.needs)if(!available[n.id].Any(x=>n.min==0||int.TryParse(x.version,out var v)&&v>=n.min))m.issue+=" Needs "+n.id+" v"+n.min+"+";
  }
 }
 public static IEnumerable<string> Files(string p){
  if(Linked(p))throw new IOException("Linked folder skipped: "+p);
  foreach(var f in Directory.GetFiles(p)){
   if(Linked(f))throw new IOException("Linked file skipped: "+f);
   yield return f;
  }
  foreach(var d in Directory.GetDirectories(p))foreach(var f in Files(d))yield return f;
 }
 public string Backup(){
  Guard(Saves);Guard(Backups);
  if(!Directory.Exists(Saves))throw new IOException("No saves folder yet. Start a world first.");
  var files=Files(Saves).ToArray();if(files.Length==0)throw new IOException("No saves found.");
  Directory.CreateDirectory(Backups);
  var dest=Combine(Backups,DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")+".zip");
  var tmp=dest+"."+Guid.NewGuid().ToString("N")+".partial";
  using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create))
   foreach(var f in files)zip.CreateEntryFromFile(f,f.Substring(Saves.Length+1).Replace('\\','/'),CompressionLevel.Fastest);
  using(var zip=ZipFile.OpenRead(tmp)){
   if(zip.Entries.Count!=files.Length)throw new IOException("Incomplete ZIP.");
   foreach(var e in zip.Entries)using(var s=e.Open())s.CopyTo(Stream.Null);
  }
  File.Move(tmp,dest);return dest;
 }
 public bool CanDeleteImport(Mod item){
  return item!=null&&item.local&&Regex.IsMatch(item.id??"",@"\A[A-Za-z0-9_-]{1,100}\z")&&
   string.Equals(item.path,Combine(Parked,item.id),StringComparison.OrdinalIgnoreCase);
 }
 public void DeleteImport(Mod item,Crew source,Action<string> recycle){
  if(!CanDeleteImport(item))throw new IOException("Only imported library copies can be deleted.");
  source.Check(true);
  Guard(SessionDir);Guard(item.path);
  if(source.Busy||Pending)throw new IOException("Finish the current game session first.");
  Scan();
  var current=mods.SingleOrDefault(m=>m.path==item.path&&CanDeleteImport(m)&&Key(m)==Key(item)&&m.source==item.source);
  if(current==null)throw new IOException("The imported mod changed. Refresh the library and try again.");
  // Validate the entire directory before passing it to the Windows shell.
  foreach(var file in Files(current.path)){}
  var previous=Snapshot(Big);
  bool enabled=Selected.Contains(Key(current));
  if(enabled)Apply(previous.Where(k=>!string.Equals(k,Key(current),StringComparison.OrdinalIgnoreCase)).ToArray(),source);
  try{
   Guard(current.path);
   recycle(current.path);
   if(Directory.Exists(current.path))throw new IOException("Windows did not remove the imported folder.");
  }catch{
   if(enabled&&Directory.Exists(current.path))Apply(previous,source);
   throw;
  }
  Scan();
 }
 public void Import(string src){using(var pack=new Pack(root)){pack.AddFolder(src);pack.Install(this);}}
}
