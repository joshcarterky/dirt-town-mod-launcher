using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;
using static System.IO.Path;
partial class Pit {

 void Head(string title,string sub,params Button[] actions){
  main.Children.Add(Row(T(title,30,fg,true),Buttons(actions)));var line=T(sub,14,dim,false,7);line.TextWrapping=TextWrapping.Wrap;main.Children.Add(line);
 }
 void RequireLibrary(){if(lib==null)throw new IOException("Start Dirt Town once to create your player folder, then restart Pitstop.");}
 void Import(){
  RequireLibrary();ClosedGame();
  var dialog=new Microsoft.Win32.OpenFileDialog{Filter="Mod manifest|mod.toml",Title="Select mod.toml in an extracted, trusted content folder"};
  if(dialog.ShowDialog()!=true)return;
  string dir=GetDirectoryName(dialog.FileName);
  if(!Yes("Copy this entire folder into Parked?\n\n"+dir+"\n\nOnly import trusted mods. Scripts can run in the game."))return;
  lib.Import(dir);lib.Scan();filter="Parked";query="";ShowPage("Library");
 }
 TextBox Input(string text)=>new TextBox{Text=text,Padding=new Thickness(12,8,12,8),Background=B(card),Foreground=B(fg),CaretBrush=B(gold),BorderBrush=B(soft),FontSize=15,VerticalContentAlignment=VerticalAlignment.Center};
 void LibraryPage(){
  Head("Mod library","Workshop and remote folders are read-only here. Use Dirt Town’s Mods page for activation.",Btn("Steam Workshop",Steam),Btn("Import mod",Import,true,"\uE710"));
  if(lib==null)return;
  var search=Input(query);var bar=Row(search,Btn("Clear",()=>search.Clear()));bar.Margin=new Thickness(0,14,0,10);
  main.Children.Add(T("Search by title, ID or author",13,dim,false,15));main.Children.Add(bar);
  var filters=Stack(true);foreach(var f in new[]{"All","Workshop","Local","Parked","Remote","Issues"}){
   int n=f=="All"?lib.mods.Count:f=="Issues"?lib.mods.Count(m=>m.issue!=""):Count(f);
   filters.Children.Add(Btn(f+"   "+n,()=>{filter=f;ShowPage(tab);},filter==f));
  }
  main.Children.Add(filters);var results=Stack();main.Children.Add(results);
  void Fill(){
   results.Children.Clear();
   foreach(var m in lib.mods.Where(m=>(filter=="All"||filter==m.source||filter=="Issues"&&m.issue!="")&&
    (m.name+" "+m.author+" "+m.id+" "+GetFileName(m.path)).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).OrderBy(m=>m.name)){
    var info=Pair(m.name,m.source+"    /    "+(m.author??"Unknown author")+"    /    v"+(m.version??"?")+"    /    "+m.id);
    info.ToolTip=m.path+"\n"+string.Join("\n",m.needs.Select(x=>"Requires "+x.id+" v"+x.min+"+"));
    if(m.issue!=""){var warning=T(m.issue.Trim(),13,gold,false,4);warning.TextWrapping=TextWrapping.Wrap;info.Children.Add(warning);}
    var ops=Buttons(Btn("Folder",()=>Folder(m.path)));
    if(m.source=="Workshop")ops.Children.Add(Btn("Steam ↗",()=>Workshop(m)));
    if(m.local)ops.Children.Add(Btn(m.source=="Parked"?"Deploy":"Park",()=>{
     ClosedGame();if(!Yes("Move "+m.name+" to "+(m.source=="Parked"?"the local mods folder":"Pitstop-disabled")+"?"))return;
     lib.Scan();var current=lib.mods.Single(x=>x.path==m.path&&Library.Key(x)==Library.Key(m));
     var lines=lib.Snapshot(c.Managed).ToList();if(m.source=="Local")lines.Remove(Library.Key(current));else lines.Add(Library.Key(current));
     if(c.Managed&&c.State!="Installed")throw new IOException("Resolve Big Crew first. "+c.Hint);
     lib.Apply(lines.ToArray(),c);RefreshAll();
    },true));
    var wrap=new DockPanel();
    if(m.picture!=null){
     var preview=Box(null,soft,0,0);preview.Width=96;preview.Height=60;preview.Margin=new Thickness(0,0,16,0);
     preview.Background=new ImageBrush(Pic(m)){Stretch=Stretch.UniformToFill};wrap.Children.Add(preview);
    }
    wrap.Children.Add(Row(info,ops));results.Children.Add(Box(wrap,card,12,8));
   }
   if(results.Children.Count==0)results.Children.Add(T("No matching mods.",16,dim,false,22));
  }
  search.TextChanged+=(o,e)=>{query=search.Text;Fill();};Fill();
 }
 void Profiles(){
  Head("Profiles","Save Big Crew and deployed local mods by folder, ID and version. Workshop subscriptions and in-game switches stay separate.");
  if(lib==null||c==null)return;
  var name=Input("");main.Children.Add(T("New profile name",14,dim,false,20));var line=Row(name,Btn("Save current",()=>{
   ClosedGame();lib.Scan();
   if(c.Managed&&c.State!="Installed")throw new IOException("Resolve Big Crew first. "+c.Hint);
   var n=name.Text.Trim();
   if(!System.Text.RegularExpressions.Regex.IsMatch(n,@"^[\w -]{1,48}$"))throw new IOException("Use 1–48 letters, numbers, spaces, underscores or hyphens.");
   Directory.CreateDirectory(lib.Profiles);using(var w=new StreamWriter(new FileStream(Combine(lib.Profiles,n+".txt"),FileMode.CreateNew)))foreach(var l in lib.Snapshot(c.Managed))w.WriteLine(l);
   ShowPage(tab);
  },true));line.Margin=new Thickness(0,8,0,8);main.Children.Add(line);
  main.Children.Add(Box(Row(Pair("Current setup",(c.Managed?"Big Crew • "+c.State:"Standard")+"   /   "+Count("Local")+" local mods"),Btn("Copy mod list",()=>{
   lib.Scan();c.Check();Copy("Dirt Town "+c.Build+"\nBig Crew: "+c.State+"   "+c.Code+"\n"+string.Join("\n",lib.mods.Where(x=>x.source=="Local"||x.source=="Workshop").Select(x=>x.source+" | "+x.name+" | "+x.id+" | "+x.version+(x.local?"":" | https://steamcommunity.com/sharedfiles/filedetails/?id="+GetFileName(x.path)))));
  }))));
  main.Children.Add(Row(T("Saved profiles",18,fg,true,22),Btn("Paste profile",()=>{
   var lines=Clipboard.GetText().Replace("\r","").Trim().Split('\n');
   if(lines.Length>500||!(lines[0]=="Standard"||lines[0]=="Big Crew 1.1.0"))throw new IOException("Copy a saved Pitstop profile first.");
   ClosedGame();if(!Yes("Apply this clipboard profile? This changes Big Crew and parks unlisted local mods.\n\n"+string.Join("\n",lines.Take(12))))return;
   lib.Apply(lines,c);RefreshAll();
  })));
  if(!Directory.Exists(lib.Profiles))return;
  foreach(var path in Directory.GetFiles(lib.Profiles,"*.txt")){
   var lines=File.ReadAllLines(path);var title=GetFileNameWithoutExtension(path);
   main.Children.Add(Box(Row(Pair(title,lines.FirstOrDefault()+"   /   "+(lines.Length-1)+" local mods"),Buttons(Btn("Copy",()=>Copy(string.Join("\n",lines))),Btn("Apply",()=>{
    ClosedGame();if(!Yes("Apply "+title+"?\n\n"+string.Join("\n",lines.Take(12))+"\n\nThis changes Big Crew and parks unlisted local mods. Back up your saves first."))return;
    lib.Apply(lines,c);RefreshAll();
   },true),Btn("Delete",()=>{if(Yes("Delete saved profile "+title+"?")){File.Delete(path);ShowPage(tab);}})))));
  }
 }
 void Backups(){
  Head("Save backups","Back up the selected player’s saves folder to a dated ZIP. Close the game first. Archives are kept until you remove them.",Btn("Back up now",()=>{RequireLibrary();ClosedGame();lib.Backup();ShowPage(tab);},true,"\uE896"));
  if(lib==null)return;
  main.Children.Add(Box(Row(Pair("Save location",lib.Saves),Buttons(Btn("Open saves",()=>Folder(lib.Saves)),Btn("Open backups",()=>{Directory.CreateDirectory(lib.Backups);Folder(lib.Backups);})))));
  main.Children.Add(T("To restore, close Dirt Town, keep a copy of your current saves and extract the chosen ZIP into the saves folder.",14,dim,false,16));
  var files=Directory.Exists(lib.Backups)?Directory.GetFiles(lib.Backups,"*.zip"):new string[0];
  if(files.Length==0)main.Children.Add(T("No backups yet.",16,dim,false,20));
  foreach(var f in files.OrderByDescending(x=>x))main.Children.Add(Box(Row(Pair(GetFileName(f),(new FileInfo(f).Length/1048576d).ToString("F2")+" MB"),Btn("Open ZIP",()=>Open(f)))));
 }
 void Settings(){
  Head("Settings","Preferences are saved on this PC.",Btn("Rescan",RefreshAll,false,"\uE72C"));
  main.Children.Add(Box(Row(Pair("Game folder",game??"Not detected"),Buttons(Btn("Browse",Browse),Btn("Open",()=>Folder(game))))));
  var accounts=Accounts();var choose=Buttons(Btn("Open",()=>Folder(account)));
  if(accounts.Length>1)choose.Children.Add(Btn("Next player",()=>{account=accounts[(Array.IndexOf(accounts,account)+1)%accounts.Length];Save();RefreshAll();}));
  main.Children.Add(Box(Row(Pair("Player folder",account??"Start Dirt Town first"),choose)));
  void Option(string title,string sub,bool value,Action<bool> set,string on="On",string off="Off"){
   main.Children.Add(Box(Row(Pair(title,sub),Btn(value?on:off,()=>{set(!value);Save();ShowPage(tab);},value)),card,15,9));
  }
  main.Children.Add(Box(Row(Pair("Pitstop "+DisplayVersion,"Stable releases from GitHub"),Buttons(Btn("Releases",()=>Open(ReleasePage)),Btn("Check for updates",()=>CheckUpdates(false),true)))));
  Option("Check on startup","Contact GitHub at launch and ask before downloading an update.",autoUpdate,x=>autoUpdate=x);
  Option("Launch method","Steam uses app 5275590. Direct starts the selected executable.",direct,x=>direct=x,"Direct","Steam");
  Option("Back up before launch","Stop launch if a save archive cannot be created.",backup,x=>backup=x);
  Option("Review content issues","Ask before launching with missing requirements or duplicate IDs.",confirm,x=>confirm=x);
  Option("Live session check","Check Big Crew every five seconds in the Garage.",watch,x=>watch=x);
  Option("Minimize after launch","Keep Pitstop in the taskbar while you play.",mini,x=>mini=x);
  main.Children.Add(Box(Row(Pair("Pitstop "+DisplayVersion+"   /   Unofficial Windows launcher","Big Crew 1.1.0 by aprismx   •   Build 27535554"),Btn("License",()=>{using(var r=new StreamReader(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("license")))Info(r.ReadToEnd());}))));
 }
}

