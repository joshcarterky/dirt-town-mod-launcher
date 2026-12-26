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
  live.Text="●   "+c.State;live.Foreground=B(c.Live||c.State=="Installed"?mint:gold);live.ToolTip=c.Hint;
  mode.Text=c.Managed?"Big Crew    /    "+c.State:"Dirt Town    /    "+(direct?"Direct launch":"Steam");
  ((TextBlock)((StackPanel)play.Content).Children[1]).Text=c.Busy?"Game running":"Play Dirt Town";play.IsEnabled=!c.Busy;play.Opacity=c.Busy?.55:1;
  foot.Text=c.Busy?"Dirt Town is running    /    "+(c.Managed?c.Hint:"Close the game before changing mods."):"Steam build   "+c.Build+"      /      "+(lib?.mods.Count??0)+" content mods indexed      /      F5 to rescan";
 }
 void Garage(){
  var s=Stack();s.VerticalAlignment=VerticalAlignment.Center;
  s.Children.Add(T("M O D    L A U N C H E R",12,gold,true));
  var title=T("DIRT TOWN",52,fg,true,2);title.FontFamily=new FontFamily("Arial Black");title.FontStyle=FontStyles.Italic;s.Children.Add(title);
  s.Children.Add(mode=T("Select your game to begin",15));
  play=Btn(c==null?"Locate game":"Play Dirt Town",()=>{if(c==null)Browse();else Launch();},true,"\uE768");play.Width=201;play.Height=49;play.HorizontalAlignment=HorizontalAlignment.Left;play.Margin=new Thickness(0,26,0,0);s.Children.Add(play);
  var shade=Box(s,bg,34,0);shade.Background=new LinearGradientBrush(Color.FromArgb(185,5,11,13),Color.FromArgb(0,5,11,13),0){EndPoint=new Point(.66,0)};
  var banner=Box(shade,bg,0,0);banner.Background=new ImageBrush(hero){Stretch=Stretch.UniformToFill};banner.Height=282;main.Children.Add(banner);
  var head=Row(T("Big Crew",21,fg,true),live=T("Choose game",13,gold,true));var left=Stack();left.Children.Add(head);
  left.Children.Add(T("v1.1.0   /   aprismx     •     Experimental 8-player co-op",14,dim,false,7));
  var actions=Buttons(Btn(c!=null&&c.Managed?(c.State=="Update available"?"Upgrade":"Remove"):"Install Big Crew",ChangeCrew,true),Btn("Check session",Session),Btn("Logs",()=>{Directory.CreateDirectory(Crew.Logs);Folder(Crew.Logs);}));
  actions.Margin=new Thickness(-7,19,0,0);left.Children.Add(actions);
  var right=Stack();right.Children.Add(T("Content library",21,fg,true));right.Children.Add(T(Count("Workshop")+" Workshop    /    "+Count("Local")+" local    /    "+Count("Parked")+" parked    /    "+Count("Remote")+" remote",14,dim,false,7));
  var links=Buttons(Btn("Browse library",()=>ShowPage("Library"),false,"\uE8F1"),Btn("Import mod",Import,false,"\uE710"));links.Margin=new Thickness(-7,19,0,0);right.Children.Add(links);
  var cards=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};var a=Box(left);a.Margin=new Thickness(0,16,8,0);cards.Children.Add(a);var b=Box(right);b.Margin=new Thickness(8,16,0,0);cards.Children.Add(b);main.Children.Add(cards);
  var sub=Row(T("From your Workshop",19,fg,true),Btn("View all  →",()=>{filter="Workshop";query="";ShowPage("Library");},false,"",true));sub.Margin=new Thickness(0,10,0,2);main.Children.Add(sub);
  var tiles=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
  if(lib!=null)foreach(var m in lib.mods.Where(x=>x.source=="Workshop"&&x.picture!=null).OrderByDescending(x=>File.GetLastWriteTimeUtc(x.picture)).Take(4)){
   var tile=Stack();var img=Box(null,soft,0,0);img.Height=105;img.Background=new ImageBrush(Pic(m)){Stretch=Stretch.UniformToFill};tile.Children.Add(img);tile.Children.Add(T(m.name,14,fg,true,7));var wrap=Box(tile,bg,0,0);wrap.Margin=new Thickness(5,0,5,0);wrap.ToolTip=m.name+"   /   "+m.author;wrap.Cursor=System.Windows.Input.Cursors.Hand;wrap.MouseLeftButtonUp+=(o,e)=>Run(()=>Workshop(m));tiles.Children.Add(wrap);
  }
  if(tiles.Children.Count>0)main.Children.Add(tiles);else main.Children.Add(Btn("Explore Steam Workshop",Steam));
  Status();
 }
 int Count(string src)=>lib?.mods.Count(x=>x.source==src)??0;
 void Steam()=>Open("https://steamcommunity.com/app/5275590/workshop/");
 void Workshop(Mod m){if(ulong.TryParse(GetFileName(m.path),out var id))Open("https://steamcommunity.com/sharedfiles/filedetails/?id="+id);else Folder(m.path);}
 void Browse(){
  var d=new Microsoft.Win32.OpenFileDialog{Filter="Dirt Town|dirttown.exe"};
  if(d.ShowDialog()!=true)return;
  if(!GetFileName(d.FileName).Equals("dirttown.exe",StringComparison.OrdinalIgnoreCase))throw new IOException("Select dirttown.exe.");
  game=GetDirectoryName(d.FileName);direct=true;Save();RefreshAll();
 }
 void ClosedGame(){
  if(c==null)throw new IOException("Choose the game in Settings first.");
  c.Check();if(c.Busy)throw new IOException("Close Dirt Town first.");
 }
 void Launch(){
  ClosedGame();
  if(c.Managed&&(!c.Ready||c.State!="Installed"))throw new IOException(c.Hint+" Remove Big Crew or resolve this issue before launch.");
  if(!direct&&!string.Equals(Crew.Discover(),game,StringComparison.OrdinalIgnoreCase))throw new IOException("Steam points to a different folder. Choose direct launch in Settings.");
  if(direct&&!c.Ready&&!Yes("Unrecognized build. Run "+c.Game+"?"))return;
  lib?.Scan();
  if(confirm&&lib!=null&&lib.mods.Any(x=>x.issue!=""&&x.source!="Parked")&&!Yes("Some content needs review. See Library → Issues. Launch anyway?"))return;
  if(backup){RequireLibrary();lib.Backup();}
  if(direct)Process.Start(new ProcessStartInfo(c.Game){WorkingDirectory=game,UseShellExecute=false});else Open("steam://rungameid/5275590");
  if(mini)WindowState=WindowState.Minimized;
 }
 void ChangeCrew(){
  ClosedGame();bool remove=c.Managed&&c.State!="Update available";
  if(!remove&&(!c.Ready||c.State=="Existing DLL"||c.State=="Mod conflict"))throw new IOException(c.Hint);
  if(!Yes((remove?"Remove recognized Big Crew files from":"Install experimental Big Crew 1.1.0 in")+" "+game+"?\n\nBack up your saves first. All players need matching versions. Never combine player-limit mods."))return;
  c.Change(remove);RefreshAll();
 }
 void Session(){
  if(c==null){Browse();return;}c.Check();Status();
  var msg=c.State+"\n\n"+c.Hint;
  if(c.Code=="Unavailable")Info(msg);else if(Yes(msg+"\n\nCopy Big Crew comparison code?\n"+c.Code))Copy(c.Code);
 }
}

