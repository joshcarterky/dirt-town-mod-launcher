using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;
using static System.IO.Path;
partial class Pit {

 void Status(){
  if(c==null)return;
  bool big=lib?.Big==true;
  if(live!=null){
   live.Text=(running?.Live==true?"ACTIVE":running!=null&&big?"Checking session":big?"Enabled":"Disabled");
   live.Foreground=B(running?.Live==true||big?mint:dim);
  }
  int count=lib==null?0:lib.Selected.Count+lib.Extras.Count+new[]{lib.Big,lib.Toolbox,lib.Blade,lib.Bang,lib.LongView}.Count(x=>x);
  mode.Text="Steam    /    "+count+(count==1?" mod selected":" mods selected");
  ((TextBlock)((StackPanel)play.Content).Children[1]).Text=c.Busy?"Game running":"Play Dirt Town";play.IsEnabled=!c.Busy;play.Opacity=c.Busy?.55:1;
  foot.Text=c.Busy?(Tracking?"Modded session    /    Keep the launcher open until the game closes.":"Dirt Town is running    /    Close the game before launch."):"Steam build   "+c.Build+"      /      Steam files read-only      /      F5 to rescan";
 }
 void Garage(){
  var s=Stack();s.VerticalAlignment=VerticalAlignment.Center;
  s.Children.Add(T("M O D    L A U N C H E R",12,gold,true));
  var title=T("DIRT TOWN",52,fg,true,2);title.FontFamily=new FontFamily("Arial Black");title.FontStyle=FontStyles.Italic;s.Children.Add(title);
  s.Children.Add(mode=T("Select your game to begin",15));
  play=Btn(c==null?"Locate game":"Play Dirt Town",()=>{if(c==null)Browse();else Launch();},true,"\uE768");play.Width=201;play.Height=49;play.HorizontalAlignment=HorizontalAlignment.Left;play.Margin=new Thickness(0,26,0,0);s.Children.Add(play);
  var shade=Box(s,bg,34,0);shade.Background=new LinearGradientBrush(Color.FromArgb(185,5,11,13),Color.FromArgb(0,5,11,13),0){EndPoint=new Point(.66,0)};
  var banner=Box(shade,bg,0,0);banner.Background=new ImageBrush(hero){Stretch=Stretch.UniformToFill};banner.Height=244;main.Children.Add(banner);
  GarageCatalog();
  var links=Buttons(Btn("Browse library",()=>ShowPage("Library"),false,"\uE8F1"),Btn("Import mod",Import,false,"\uE710"));
  main.Children.Add(Box(Row(Pair("Content library",Count("Workshop")+" Workshop    /    "+Count("Local")+" selected    /    "+Count("Parked")+" parked    /    "+Count("Remote")+" remote"),links),card,16));
  Status();
 }
 int Count(string src)=>lib?.mods.Count(x=>x.source==src)??0;
 void Steam()=>Open("https://steamcommunity.com/app/5275590/workshop/");
 void Workshop(Mod m){if(ulong.TryParse(GetFileName(m.path),out var id))Open("https://steamcommunity.com/sharedfiles/filedetails/?id="+id);else Folder(m.path);}
 void Browse(){
  var d=new Microsoft.Win32.OpenFileDialog{Filter="Dirt Town|dirttown.exe"};
  if(d.ShowDialog()!=true)return;
  if(!GetFileName(d.FileName).Equals("dirttown.exe",StringComparison.OrdinalIgnoreCase))throw new IOException("Select dirttown.exe.");
  if(Tracking)throw new IOException("Finish the current session first.");game=GetDirectoryName(d.FileName);Save();RefreshAll();Recover();
 }
 void ClosedGame(){
  if(downloading)throw new IOException("Wait for the mod download to finish.");
  if(Tracking)throw new IOException("Wait for the current session to finish.");
  if(c==null)throw new IOException("Choose the game in Settings first.");
  c.Check(true);if(c.Busy)throw new IOException("Close Dirt Town first.");
 }
}
partial class Pit {
 void DeletePlugin(NativeMods.Item item){
  ClosedGame();RequireLibrary();
  if(lib.Extras.Contains(item.Key))throw new IOException("Disable this plugin first.");
  if(MessageBox.Show(this,"Remove "+item.Name+" from Garage for all players? The original files and profiles will remain. Profiles using this plugin will require a reimport.","Delete imported plugin",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  ClosedGame();
  try{NativeMods.DeleteLocal(app,item,path=>Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,
    Microsoft.VisualBasic.FileIO.UIOption.AllDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException));}
  catch(OperationCanceledException){}
  RefreshAll();
 }
 void GarageCatalog(){
  live=null;
  int installedCount=NativeMods.Catalog.Count(item=>item.Installed);
  string inventory=installedCount==0?"":installedCount+" installed  /  ";
  var heading=Row(Buttons(T("My mods",22,fg,true),T("     "+inventory+catalogStatus,13,dim)),Buttons(
   Btn("Refresh",()=>CheckMods(false)),Btn("Check session",Session),Btn("Logs",()=>ShowPage("Logs"))));
  heading.Margin=new Thickness(0,14,0,0);main.Children.Add(heading);
  var cards=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(-6,0,-6,0)};
  var keys=lib?.Snapshot(lib.Big)??new string[0];
  foreach(var item in NativeMods.Catalog){
   bool selected=keys.Contains(item.Key),installed=item.Installed;
   var title=Stack(true);title.Children.Add(T(item.Name,17,fg,true));
   var state=T(!installed?item.VersionLabel:selected?"Enabled":"Disabled",12,selected&&installed?mint:dim,true);
   if(item.Key==Library.EightPlayer&&installed)live=state;
   state.Margin=new Thickness(12,0,0,0);title.Children.Add(state);
   var label=Stack();label.Children.Add(title);
   var detail=selected&&!installed?"Download required for this profile":item.Detail;
   if(item.Key==NativeMods.Menu&&lib?.Blade==true)detail="Disabling also turns off Blade Scale";
   if(item.InstalledBang=="2.0")detail="Solo and host • 3–25 charges";
   if(installed)detail=item.VersionLabel+(item.Update?"":"   •   "+detail);
   label.Children.Add(T(detail,13,item.Update?gold:dim,false,4));
   var actions=Stack(true);
   void ActionButton(string text,Action action,bool primary){
    var button=Btn(text,action,primary);
    button.IsEnabled=!downloading;
    button.Padding=new Thickness(9,0,9,0);
    System.Windows.Automation.AutomationProperties.SetName(button,text+" "+item.Name);
    actions.Children.Add(button);
   }
   if(NativeMods.Imported(item.Key)){
    ActionButton("Delete",()=>DeletePlugin(item),false);
   }else ActionButton("Feedback",()=>Feedback(item),false);
   if(installed)ActionButton(selected?"Disable":"Enable",()=>SelectMod(item.Key,!selected),false);
   if(!installed||item.Update)ActionButton(installed?"Update":"Download",()=>DownloadMod(item),true);
   var tile=Box(Row(label,actions),card,16,0);
   // Keep names and actions readable at narrow widths and when Update is available.
   tile.SizeChanged+=(sender,args)=>{
    bool wrap=args.NewSize.Width<455||item.Update;
    if(wrap&&tile.Child is Grid row){
     row.Children.Clear();var lines=Stack();lines.Children.Add(label);
     actions.Margin=new Thickness(-7,10,0,0);lines.Children.Add(actions);tile.Child=lines;
    }else if(!wrap&&tile.Child is StackPanel lines){
     lines.Children.Clear();actions.Margin=new Thickness(0);tile.Child=Row(label,actions);
    }
   };tile.Margin=new Thickness(6,10,6,0);
   tile.ToolTip=item.Name+"  /  "+item.VersionLabel+"  •  "+item.Detail;cards.Children.Add(tile);
  }
  main.Children.Add(cards);
  if(cards.Children.Count==0)main.Children.Add(Box(T(catalogStatus.StartsWith("Offline")?"No downloads yet. Connect to GitHub and click Refresh.":!checkModsOnStart&&!loadingMods?"Click Refresh to browse mods and check for updates.":catalogStatus,14,dim)));
 }
}
