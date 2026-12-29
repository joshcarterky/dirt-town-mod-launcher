using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using static System.IO.Path;

// Steam is an input only. Never hard-link writable files or deploy beside the Steam executable.
sealed class LaunchImage {
 public readonly string Root;
 public int Copied;
 public readonly bool WithLoader;
 public LaunchImage(string store,bool loader=false){
  WithLoader=loader;
  Root=Combine(store,"Cache","Dirt Town",loader?"27535554-Toolbox":"27535554");
 }
 static bool Inside(string child,string parent)=>GetFullPath(child).TrimEnd('\\').StartsWith(GetFullPath(parent).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
 public static void Separate(string source,string output){
  Library.Guard(source);Library.Guard(output);
  if(Inside(output,source)||Inside(source,output)||string.Equals(GetFullPath(source).TrimEnd('\\'),GetFullPath(output).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))
   throw new IOException("The Steam game folder must be separate from Launcher data.");
 }
 static void Plain(string path){
  if(File.Exists(path)&&Library.Linked(path))throw new IOException("Linked file blocked: "+path);
 }
 public Crew Prepare(Crew source,Library selection=null){
  Separate(source.Root,Root);source.Check();
  if(source.Busy||!source.Ready)throw new IOException("Close Dirt Town and verify Steam build 27535554 before launching native mods.");
  if(source.State=="Mod conflict"||source.State=="Existing DLL"||source.Managed)
   throw new IOException("An existing loader or player-limit mod was detected. The launcher needs an unmodified Steam source for native mods. No Steam files were changed.");
  if(selection!=null)NativeMods.Require(selection);
  if(!WithLoader&&Crew.Payload==null)throw new IOException("Download the 8-player mod in Garage first.");
  var expected=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"dirttown.exe","steam_api64.dll","data.pack","THIRD-PARTY-LICENSES.md"};
  foreach(var f in Library.Files(Combine(source.Root,"shaders")))
   if(GetExtension(f).Equals(".dxil",StringComparison.OrdinalIgnoreCase))expected.Add(f.Substring(source.Root.Length+1));
  if(expected.Count==4)throw new IOException("Steam shaders missing. Verify game files first.");
  Directory.CreateDirectory(Root);
  var target=new Crew(Root);
  if(WithLoader)Release();
  foreach(var f in Library.Files(Root))
   if(!expected.Contains(f.Substring(Root.Length+1))&&(!WithLoader||!NativeMods.RuntimeFile(f.Substring(Root.Length+1)))&&!string.Equals(f,target.Proxy,StringComparison.OrdinalIgnoreCase))
    throw new IOException("Unexpected file in private cache. Review "+f);
  Copied=0;
  foreach(var rel in expected){
   string src=Combine(source.Root,rel),dst=Combine(Root,rel);
   Plain(src);Plain(dst);
   var info=new FileInfo(src);var cached=new FileInfo(dst);
   bool binary=rel=="dirttown.exe"||rel=="steam_api64.dll";
   if(cached.Exists&&cached.Length==info.Length&&cached.LastWriteTimeUtc==info.LastWriteTimeUtc&&(!binary||Crew.Digest(dst)==Crew.Digest(src)))continue;
   Directory.CreateDirectory(GetDirectoryName(dst));
   string tmp=dst+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    File.Copy(src,tmp);
    if(Crew.Digest(tmp)!=Crew.Digest(src))throw new IOException("Steam changed during staging. Try Play again.");
    if(File.Exists(dst))File.Replace(tmp,dst,null);else File.Move(tmp,dst);
    Copied++;
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  target.Check();if(!target.Ready||target.Busy)throw new IOException("Private game image unavailable.");
  // A crash in Pitstop 1.3.0 may have left its verified DLL in this private cache.
  Plain(target.Proxy);
  if(File.Exists(target.Proxy)&&Crew.Digest(target.Proxy)==Crew.Previous){
   string temp=target.Proxy+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    File.WriteAllBytes(temp,Crew.Payload);
    Plain(target.Proxy);
    if(Crew.Digest(temp)!=Crew.Current||Crew.Digest(target.Proxy)!=Crew.Previous)
     throw new IOException("Private cache changed while updating the 8-player mod.");
    File.Replace(temp,target.Proxy,null);
   }finally{if(File.Exists(temp))File.Delete(temp);}
  }
  if(WithLoader){
   if(selection?.NeedsLoader!=true||File.Exists(target.Proxy))throw new IOException("Unexpected Toolbox cache or selection.");
   NativeMods.Stage(Root,selection);
   return target;
  }
  if(!File.Exists(target.Proxy)){
   using(var stream=new FileStream(target.Proxy,FileMode.CreateNew,FileAccess.Write,FileShare.None))stream.Write(Crew.Payload,0,Crew.Payload.Length);
  }
  Plain(target.Proxy);
  if(Crew.Digest(target.Proxy)!=Crew.Current)throw new IOException("Unrecognized private version.dll. Review the cache.");
  return target;
 }
 public void Release(){
  Library.Guard(Root);string f=Combine(Root,"version.dll");Plain(f);
  if(File.Exists(f)&&Crew.Digest(f)==Crew.Current)File.Delete(f);
  if(WithLoader)NativeMods.Release(Root);
 }
 public ProcessStartInfo Command(){
  var cmd=new ProcessStartInfo(Combine(Root,"dirttown.exe")){WorkingDirectory=Root,UseShellExecute=false};
  cmd.EnvironmentVariables["SteamAppId"]="5275590";
  cmd.EnvironmentVariables["SteamGameId"]="5275590";
  return cmd;
 }
}

partial class Library {
 string SessionDir=>Combine(store,"Sessions",GetFileName(root));
 string Selection=>Combine(SessionDir,"selection.txt");
 string Journal=>Combine(SessionDir,"active.txt");
 public bool Pending=>File.Exists(Journal);
 public bool Big;
 public HashSet<string> Selected=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 public static string Key(Mod m)=>GetFileName(m.path)+" | "+m.id+" | "+m.version;
 public const string EightPlayer="8-player mod 1.1.0";
 public static bool IsEightPlayer(string value)=>value==EightPlayer||value=="Big Crew 1.1.0";
 public bool Toolbox,Blade,LongView,Bang;
 public HashSet<string> Extras=new HashSet<string>();
 public string Mode(string fallback){
  var names=new List<string>();
  names.AddRange(Extras.Select(NativeMods.ExtraName));
  if(Big)names.Add("8-player mod");
  if(LongView)names.Add("Long View");
  if(Bang)names.Add("Big Bang");
  if(Toolbox)names.Add("Toolbox");
  return names.Count==0?fallback:string.Join(" + ",names);
 }
 public bool NeedsLoader=>Extras.Count>0||Toolbox||LongView||Bang;
 public string[] Snapshot(bool crew)=>Snapshot(crew,Toolbox,Blade,LongView);
 public string[] Snapshot(bool crew,bool toolbox,bool blade,bool view,bool? bang=null){
  var lines=new List<string>{crew?EightPlayer:"Standard"};
  if(toolbox){
   lines.Add(NativeMods.Menu);
   if(blade)lines.Add(NativeMods.Scale);
  }
  if(view)lines.Add(NativeMods.View);
  lines.AddRange(Extras.OrderBy(x=>x));
  if(bang??Bang)lines.Add(NativeMods.Bang);
  return lines.Concat(Selected.OrderBy(x=>x)).ToArray();
 }
 void Load(){
  Guard(SessionDir);
  var lines=File.Exists(Selection)?File.ReadAllLines(Selection):new string[0];
  Big=IsEightPlayer(lines.FirstOrDefault());
  Toolbox=lines.Contains(NativeMods.Menu);
  Blade=Toolbox&&lines.Contains(NativeMods.Scale);
  Extras=new HashSet<string>(lines.Where(NativeMods.Extra));
  Bang=lines.Contains(NativeMods.Bang);
  LongView=lines.Contains(NativeMods.View);
  Selected=new HashSet<string>(lines.Skip(1).Where(k=>!NativeMods.IsOption(k)),StringComparer.OrdinalIgnoreCase);
 }
 public void Apply(string[] profile,Crew source){
  source.Check(true);if(source.Busy||Pending)throw new IOException("Finish the current game session first.");
  Scan();bool enable=IsEightPlayer(profile.FirstOrDefault());
  if(!enable&&profile.FirstOrDefault()!="Standard")throw new IOException("Invalid profile.");
  if(enable&&!source.Ready)throw new IOException("8-player mod requires Steam build 27535554.");
  if(profile.Any(NativeMods.IsOption)&&!source.Ready)throw new IOException("Native mods require Steam build 27535554.");
  if(!profile.Contains(NativeMods.Menu)&&profile.Contains(NativeMods.Scale))throw new IOException("Enable Toolbox for Blade Scale.");
  if(profile.Skip(1).Where(k=>!NativeMods.IsOption(k)).Any(k=>mods.Count(x=>x.local&&Key(x)==k)!=1))throw new IOException("A mod is missing or changed version. Review the selection.");
  Directory.CreateDirectory(SessionDir);
  string tmp=Selection+Guid.NewGuid().ToString("N");
  File.WriteAllLines(tmp,new[]{enable?EightPlayer:"Standard"}.Concat(profile.Skip(1)).Distinct(StringComparer.OrdinalIgnoreCase));
  if(File.Exists(Selection))File.Replace(tmp,Selection,null);else File.Move(tmp,Selection);
  Load();
 }
 public void Stage(){
  if(Pending)throw new IOException("Recover the previous session before starting a new game.");
  Scan();Guard(Parked);Guard(Active);Guard(SessionDir);
  var list=mods.Where(m=>m.local&&Selected.Contains(Key(m))).ToArray();
  if(list.Length!=Selected.Count)throw new IOException("A selected mod changed. Clear the selection and choose your mods again.");
  if(list.Length==0)return;
  if(list.Any(m=>mods.Any(x=>x!=m&&x.source!="Remote"&&x.source!="Parked"&&string.Equals(x.id,m.id,StringComparison.OrdinalIgnoreCase))))
   throw new IOException("Duplicate selected mod ID. Review Library > Issues.");
  Directory.CreateDirectory(SessionDir);Directory.CreateDirectory(Active);
  var token=Guid.NewGuid().ToString("N");
  var names=list.Select(m=>GetFileName(m.path)).ToArray();
  string temp=Journal+"."+token;
  File.WriteAllLines(temp,new[]{token}.Concat(names));File.Move(temp,Journal);
  try{
   for(int i=0;i<names.Length;i++){
    Guard(list[i].path);
    Directory.Move(list[i].path,Combine(Active,"pitstop_"+token+"_"+i));
   }
  }catch{Restore();throw;}
 }
 public void Restore(){
  if(!Pending)return;
  Guard(SessionDir);Guard(Active);Guard(Parked);
  var lines=File.ReadAllLines(Journal);
  if(lines.Length<2||!Guid.TryParseExact(lines[0],"N",out _)||lines.Skip(1).Any(s=>s==""||s=="."||s==".."||s!=GetFileName(s)||s.IndexOfAny(GetInvalidFileNameChars())>=0))
   throw new IOException("Invalid session record. Review "+Journal);
  Directory.CreateDirectory(Parked);
  for(int i=1;i<lines.Length;i++){
   string src=Combine(Active,"pitstop_"+lines[0]+"_"+(i-1)),dst=Combine(Parked,lines[i]);
   Guard(src);Guard(dst);
   if(Directory.Exists(src))Directory.Move(src,dst);
   else if(!Directory.Exists(dst))throw new IOException("Session folder missing. Review "+Journal);
  }
  File.Delete(Journal);
 }
}
