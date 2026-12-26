using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using static System.IO.Path;

class Mod {
 public string path,source,id,name,author,version,picture,issue="";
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
class Library {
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
  mods.Clear();Guard(root);
  var pics=new Dictionary<string,string>();
  var folder=Combine(root,"mod-pictures");
  if(Directory.Exists(folder)&&!Linked(folder))foreach(var f in Directory.GetFiles(folder,"*-p1.jpg").OrderBy(File.GetLastWriteTimeUtc)){
   if(!Linked(f))pics[Regex.Replace(GetFileName(f),@"-[a-fA-F0-9]+-p1.jpg$","")]=f;
  }
  foreach(var pair in new[]{("mods","Local"),("Pitstop-disabled","Parked"),("workshop-mods","Workshop"),("remote-mods","Remote")}){
   var dir=Combine(root,pair.Item1);
   if(Directory.Exists(dir)&&!Linked(dir))foreach(var sub in Directory.GetDirectories(dir))
    if(!Linked(sub))mods.Add(new Mod(sub,pair.Item2,pics));
  }
  var available=mods.Where(x=>x.source=="Local"||x.source=="Workshop").ToLookup(x=>x.id);
  foreach(var m in mods.Where(x=>x.source!="Remote"&&x.source!="Parked")){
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
 public void Import(string src){
  Guard(src);Guard(Parked);Scan();
  var m=new Mod(src,"Local",new Dictionary<string,string>());
  if(!Regex.IsMatch(m.id??"",@"^[A-Za-z0-9_-]{1,100}$")||mods.Any(x=>string.Equals(x.id,m.id,StringComparison.OrdinalIgnoreCase)&&x.source!="Remote"))
   throw new IOException("Missing, unsupported or duplicate mod ID. Check mod.toml and your library.");
  var dst=Combine(Parked,m.id);
  if(Directory.Exists(dst)||GetFullPath(dst).StartsWith(GetFullPath(src)+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a separate source folder.");
  var files=Files(src).ToArray();
  var tmp=Combine(root,"Pitstop-import-"+Guid.NewGuid().ToString("N"));
  foreach(var file in files){
   if(Regex.IsMatch(file,@"\.(dll|exe|ps1|cmd|bat|com|scr|lnk|vbs|msi)$",RegexOptions.IgnoreCase))throw new IOException("Import accepts content mods only. Check "+GetFileName(file));
  }
  foreach(var file in files){
   var target=Combine(tmp,file.Substring(src.Length+1));Directory.CreateDirectory(GetDirectoryName(target));File.Copy(file,target);
  }
  Directory.CreateDirectory(Parked);Directory.Move(tmp,dst);
 }
 public string[] Snapshot(bool crew)=>new[]{crew?"Big Crew 1.1.0":"Standard"}.Concat(mods.Where(x=>x.source=="Local").Select(Key).OrderBy(x=>x)).ToArray();
 public static string Key(Mod m)=>GetFileName(m.path)+" | "+m.id+" | "+m.version;
 public void Apply(string[] profile,Crew c){
  c.Check();if(c.Busy)throw new IOException("Close Dirt Town first.");
  Scan();bool enable=profile.FirstOrDefault()=="Big Crew 1.1.0";
  if(!enable&&profile.FirstOrDefault()!="Standard")throw new IOException("Invalid profile.");
  var local=mods.Where(x=>x.local).ToArray();
  if(profile.Skip(1).Any(k=>local.Count(x=>Key(x)==k)!=1))throw new IOException("A local mod is missing or changed version. Check the profile.");
  var moves=new Stack<(string from,string to)>();
  try{
   foreach(var m in local){
    bool on=profile.Skip(1).Contains(Key(m));if(on==(m.source=="Local"))continue;
    var parent=on?Active:Parked;Guard(parent);Guard(m.path);Directory.CreateDirectory(parent);
    var target=Combine(parent,GetFileName(m.path));Directory.Move(m.path,target);moves.Push((m.path,target));
   }
   if(enable&&(!c.Managed||c.State=="Update available"))c.Change(false);
   else if(!enable&&c.Managed)c.Change(true);
   else if(enable&&(!c.Ready||c.State!="Installed"))throw new IOException(c.Hint);
  }catch{foreach(var move in moves)Directory.Move(move.to,move.from);throw;}
 }
}
