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
 void RequireLibrary(){if(lib==null)throw new IOException("Start Dirt Town once to create your player folder, then restart Dirt Town Mod Launcher.");}
 TextBox Input(string text)=>new TextBox{Text=text,Padding=new Thickness(12,8,12,8),Background=B(card),Foreground=B(fg),CaretBrush=B(gold),BorderBrush=B(soft),FontSize=15,VerticalContentAlignment=VerticalAlignment.Center};
 void DeleteImported(Mod item){
  ClosedGame();RequireLibrary();
  if(!lib.CanDeleteImport(item))return;
  var prompt="Delete the imported copy of "+item.name+"?\n\n"+item.path+
   "\n\nWindows will try to move this folder to the Recycle Bin. The original download and saved profiles stay in place."+
   (item.source=="Local"?"\n\nThis also removes the mod from your next launch.":"");
  if(MessageBox.Show(this,prompt,"Delete imported mod",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  ClosedGame();
  try{
   lib.DeleteImport(item,c,path=>Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path,
    Microsoft.VisualBasic.FileIO.UIOption.AllDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,
    Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException));
  }catch(OperationCanceledException){ }
  finally{RefreshAll();}
 }
 void LibraryPage(){
  Head("Mod library","Enable mods for the next launch. Existing game and Workshop content stays in place.",Btn("Nexus Mods ↗",()=>Open("https://www.nexusmods.com/dirttown")),Btn("Steam Workshop",Steam),Btn("Check mod",()=>ChooseImport(true)),Btn("Import mod",Import,true,"\uE710"));
  var guide=Btn("Mod format guide",ModGuide,false,"\uE8A5");
  guide.Margin=new Thickness(0,10,0,0);guide.HorizontalAlignment=HorizontalAlignment.Left;
  main.Children.Add(guide);
  if(lib==null)return;
  var search=Input(query);var bar=Row(search,Btn("Clear",()=>search.Clear()));bar.Margin=new Thickness(0,14,0,10);
  main.Children.Add(T("Search by title, ID or author",13,dim,false,15));main.Children.Add(bar);
  int maps=lib.mods.Count(m=>m.map);
  if(maps>0)main.Children.Add(T("Workshop    /    "+(Count("Workshop")-maps)+" mods  +  "+maps+" maps",13,dim));
  var filters=new WrapPanel();foreach(var f in new[]{"All","Workshop","Maps","Local","Parked","Remote","Issues"}){
   int n=f=="All"?lib.mods.Count:f=="Maps"?lib.mods.Count(m=>m.map):f=="Issues"?lib.mods.Count(m=>m.issue!=""):Count(f);
   filters.Children.Add(Btn((f=="Local"?"Selected":f)+"   "+n,()=>{filter=f;ShowPage(tab);},filter==f));
  }
  main.Children.Add(filters);var results=Stack();main.Children.Add(results);
  void Fill(){
   results.Children.Clear();
   foreach(var m in lib.mods.Where(m=>(filter=="All"||filter==m.source||filter=="Maps"&&m.map||filter=="Issues"&&m.issue!="")&&
    (m.name+" "+m.author+" "+m.id+" "+GetFileName(m.path)).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).OrderBy(m=>m.name)){
    var info=Pair(m.name,m.map?"Workshop map    /    "+(m.author??"Unknown author")+"    /    "+m.id:(m.source=="Local"?"Selected":m.source)+"    /    "+(m.author??"Unknown author")+"    /    v"+(m.version??"?")+"    /    "+m.id);
    info.ToolTip=m.path+"\n"+string.Join("\n",m.needs.Select(x=>"Requires "+x.id+" v"+x.min+"+"));
    if(m.issue!=""){var warning=T(m.issue.Trim(),13,gold,false,4);warning.TextWrapping=TextWrapping.Wrap;info.Children.Add(warning);}
    var ops=Buttons(Btn("Folder",()=>Folder(m.path)));
    if(m.source=="Workshop")ops.Children.Add(Btn("Steam ↗",()=>Workshop(m)));
    if(m.local)ops.Children.Add(Btn(m.source=="Parked"?"Enable":"Disable",()=>{
     ClosedGame();var current=lib.mods.Single(x=>x.path==m.path&&Library.Key(x)==Library.Key(m));
     var lines=lib.Snapshot(lib.Big).ToList();if(m.source=="Local")lines.Remove(Library.Key(current));else lines.Add(Library.Key(current));
     lib.Apply(lines.ToArray(),c);lib.Scan();ShowPage(tab);
    },true));
    if(lib.CanDeleteImport(m)){
     var remove=Btn("Delete",()=>DeleteImported(m));
     remove.ToolTip="Remove this imported copy from the library";
     System.Windows.Automation.AutomationProperties.SetName(remove,"Delete imported "+m.name);
     ops.Children.Add(remove);
    }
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
  Head("Profiles","Save Long View, Toolbox, the 8-player setting and selected mods by folder, ID and version. Workshop subscriptions and in-game switches stay separate.");
  if(lib==null||c==null)return;
  var name=Input("");main.Children.Add(T("New profile name",14,dim,false,20));var line=Row(name,Btn("Save current",()=>{
   ClosedGame();lib.Scan();
   var n=name.Text.Trim();
   if(!System.Text.RegularExpressions.Regex.IsMatch(n,@"^[\w -]{1,48}$"))throw new IOException("Use 1–48 letters, numbers, spaces, underscores or hyphens.");
   Directory.CreateDirectory(lib.Profiles);using(var w=new StreamWriter(new FileStream(Combine(lib.Profiles,n+".txt"),FileMode.CreateNew)))foreach(var l in lib.Snapshot(lib.Big))w.WriteLine(l);
   ShowPage(tab);
  },true));line.Margin=new Thickness(0,8,0,8);main.Children.Add(line);
  main.Children.Add(Box(Row(Pair("Current setup",lib.Mode("Standard")+"   /   "+Count("Local")+" local mods"),Btn("Copy mod list",()=>{
   lib.Scan();c.Check();Copy("Dirt Town "+c.Build+"\n"+string.Join("\n",lib.Snapshot(lib.Big).Where(NativeMods.IsOption))+"\n8-player mod: "+(lib.Big?"selected":"off")+"   "+(running?.Code??"")+"\n"+string.Join("\n",lib.mods.Where(x=>x.source=="Local"||x.source=="Workshop").Select(x=>(x.map?"Workshop map":x.source)+" | "+x.name+" | "+x.id+(x.map?"":" | "+x.version)+(x.local?"":" | https://steamcommunity.com/sharedfiles/filedetails/?id="+GetFileName(x.path)))));
  }))));
  main.Children.Add(Row(Row(T("Saved profiles",18,fg,true,22),Btn("Clear selection",()=>{ClosedGame();lib.Apply(new[]{"Standard"},c);RefreshAll();})),Btn("Paste profile",()=>{
   var lines=Clipboard.GetText().Replace("\r","").Trim().Split('\n');
   if(lines.Length>500||!(lines[0]=="Standard"||Library.IsEightPlayer(lines[0])))throw new IOException("Copy a saved launcher profile first.");
   ClosedGame();if(!Yes("Apply this clipboard profile? Only the next launch selection changes.\n\n"+string.Join("\n",lines.Take(12))))return;
   lib.Apply(lines,c);RefreshAll();
  })));
  if(!Directory.Exists(lib.Profiles))return;
  foreach(var path in Directory.GetFiles(lib.Profiles,"*.txt")){
   var lines=File.ReadAllLines(path);if(Library.IsEightPlayer(lines.FirstOrDefault()))lines[0]=Library.EightPlayer;var title=GetFileNameWithoutExtension(path);
   main.Children.Add(Box(Row(Pair(title,lines.FirstOrDefault()+"   /   "+lines.Skip(1).Count(k=>!NativeMods.IsOption(k))+" local mods"+(lines.Contains(NativeMods.View)?"   /   Long View":"")+(lines.Contains(NativeMods.Menu)?"   /   Toolbox":"")+(lines.Contains(NativeMods.Bang)?"   /   Big Bang":"")),Buttons(Btn("Copy",()=>Copy(string.Join("\n",lines))),Btn("Apply",()=>{
    ClosedGame();if(!Yes("Apply "+title+"?\n\n"+string.Join("\n",lines.Take(12))+"\n\nOnly the next launch selection changes. Back up your saves first."))return;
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
  main.Children.Add(Box(Row(Pair("Steam source · read-only",game??"Not detected"),Buttons(Btn("Browse",Browse),Btn("Open",()=>Folder(game))))));
  var accounts=Accounts();var choose=Buttons(Btn("Open",()=>Folder(account)));
  if(accounts.Length>1)choose.Children.Add(Btn("Next player",()=>{ClosedGame();account=accounts[(Array.IndexOf(accounts,account)+1)%accounts.Length];Save();RefreshAll();Recover();}));
  main.Children.Add(Box(Row(Pair("Player folder",account??"Start Dirt Town first"),choose)));
  main.Children.Add(Box(Row(Pair("Launcher data","8-player mod uses a private cache. Content mods are staged only during play."),Btn("Open folder",()=>{Directory.CreateDirectory(app);Folder(app);}))));
  void Option(string title,string sub,bool value,Action<bool> set,string on="On",string off="Off"){
   main.Children.Add(Box(Row(Pair(title,sub),Btn(value?on:off,()=>{set(!value);Save();ShowPage(tab);},value)),card,15,9));
  }
  main.Children.Add(Box(Row(Pair("Dirt Town Mod Launcher "+DisplayVersion,"Stable releases from GitHub"),Buttons(Btn("Releases",()=>Open(ReleasePage)),Btn("Check for updates",()=>CheckUpdates(false),true)))));
  Option("Check mod updates at startup","Compare downloaded mods with GitHub releases. Updates always ask first.",checkModsOnStart,v=>checkModsOnStart=v);
  main.Children.Add(Box(Row(Pair("My mods","Check now for new mods and updates to existing downloads."),
   Buttons(Btn("Mod releases",()=>Open(NativeMods.Releases)),Btn("Check mods",()=>CheckMods(false),true)))));
  var choices=Stack(true);
  foreach(var item in new[]{(UpdateMode.Manual,"Manual"),(UpdateMode.Ask,"Ask first"),(UpdateMode.Automatic,"Automatic")}){
   choices.Children.Add(Btn(item.Item2,()=>{
    if(updates==item.Item1)return;
    if(item.Item1==UpdateMode.Automatic&&!Yes("Automatically download and install stable launcher updates at startup?\n\nSetup is unsigned. The launcher verifies each download against GitHub, closes and reopens after setup. It skips updates while Dirt Town is running. Portable copies always ask first."))return;
    var previous=updates;updates=item.Item1;
    try{Save();}catch{updates=previous;throw;}
    ShowPage(tab);
   },updates==item.Item1));
  }
  var detail=updates==UpdateMode.Manual?"Only check when you click Check for updates.":updates==UpdateMode.Ask?"Check at startup and ask before downloading.":InstalledCopy?"Install stable updates at startup and reopen the launcher.":"Automatic for installed copies. This portable copy will ask first.";
  main.Children.Add(Box(Row(Pair("Auto-update",detail),choices),card,15,9));
  Option("Back up before launch","Stop launch if a save archive cannot be created.",backup,x=>backup=x);
  Option("Review content issues","Ask before launching with missing requirements or duplicate IDs.",confirm,x=>confirm=x);
  Option("Live session check","Check the 8-player mod every five seconds in the Garage.",watch,x=>watch=x);
  Option("Minimize after launch","Keep the launcher in the taskbar while you play.",mini,x=>mini=x);
  main.Children.Add(Box(Row(Pair("Dirt Town Mod Launcher "+DisplayVersion+"   /   Unofficial Windows launcher","8-player mod by aprismx   •   Build 27535554"),Btn("License",()=>{using(var r=new StreamReader(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("license")))Info(r.ReadToEnd());}))));
 }
}
