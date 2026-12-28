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
  live.Text=(running?.Live==true?"ACTIVE":running!=null&&big?"Checking session":big?"Selected":"Off");
  live.Foreground=B(running?.Live==true||big?mint:dim);
  int count=lib==null?0:lib.Selected.Count+new[]{lib.Big,lib.Toolbox,lib.Blade,lib.Bang,lib.LongView,lib.Stats}.Count(x=>x);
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
  var heading=Row(Buttons(T("My mods",22,fg,true),T("     aprismx   /   Mod pack "+NativeMods.Active,13,dim)),Buttons(
   Btn("Check session",Session),Btn("Logs",()=>{Directory.CreateDirectory(Crew.Logs);Folder(Crew.Logs);})));
  heading.Margin=new Thickness(0,14,0,0);main.Children.Add(heading);
  var cards=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(-6,0,-6,0)};
  void Add(string name,string detail,bool selected,Action toggle,bool crew=false){
   var title=Stack(true);title.Children.Add(T(name,17,fg,true));
   var state=T(selected?"Selected":"Off",12,selected?mint:dim,true);
   if(crew)live=state;
   state.Margin=new Thickness(12,0,0,0);title.Children.Add(state);
   var label=Stack();label.Children.Add(title);label.Children.Add(T(detail,13,dim,false,4));
   var button=Btn(selected?"Disable":"Enable",toggle,!selected);
   button.Width=90;
   System.Windows.Automation.AutomationProperties.SetName(button,(selected?"Disable ":"Enable ")+name);
   var tile=Box(Row(label,button),card,16,0);tile.Margin=new Thickness(6,10,6,0);
   tile.ToolTip=detail;cards.Children.Add(tile);
  }
  bool menu=lib?.Toolbox==true,scale=lib?.Blade==true,view=lib?.LongView==true,bang=lib?.Bang==true,stats=lib?.Stats==true;
  void Pick(bool toolbox,bool blade,bool camera,bool explosives,bool roster){
   ClosedGame();RequireLibrary();
   lib.Apply(lib.Snapshot(lib.Big,toolbox,blade,camera,explosives,roster),c);
   RefreshAll();
  }
  Add("8-player mod","Experimental co-op for up to eight players",lib?.Big==true,ChangeCrew,true);
  if(NativeMods.HasStats)Add("Crew Stats","Ctrl+F6 shows players and ping on site",stats,()=>Pick(menu,scale,view,bang,!stats));
  Add("Big Bang","Experimental • Load up to 10 charges",bang,()=>Pick(menu,scale,view,!bang,stats));
  Add("Long View","Zoom out to 300% in chase view",view,()=>Pick(menu,scale,!view,bang,stats));
  Add("Toolbox",scale?"Disabling also turns off Blade Scale":"Edit mod settings in the game menu",menu,()=>Pick(!menu,false,view,bang,stats));
  Add("Blade Scale",menu?"Dozer pass estimates and HUD controls":"Dozer HUD • Also enables Toolbox",scale,()=>Pick(true,!scale,view,bang,stats));
  main.Children.Add(cards);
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
  if(Tracking)throw new IOException("Wait for the current session to finish.");
  if(c==null)throw new IOException("Choose the game in Settings first.");
  c.Check(true);if(c.Busy)throw new IOException("Close Dirt Town first.");
 }
}
