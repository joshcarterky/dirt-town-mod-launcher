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
  live.Text="●   "+(running?.Live==true?"ACTIVE":running!=null&&big?"Checking session":big?"Selected":"Off");
  live.Foreground=B(running?.Live==true?mint:gold);
  mode.Text=(lib?.Mode("Steam")??"Steam")+"    /    "+(lib?.Selected.Count??0)+" selected";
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
  var banner=Box(shade,bg,0,0);banner.Background=new ImageBrush(hero){Stretch=Stretch.UniformToFill};banner.Height=282;main.Children.Add(banner);
  var head=Row(T("8-player mod",21,fg,true),live=T("Choose game",13,gold,true));var left=Stack();left.Children.Add(head);
  left.Children.Add(T("v1.1.0   /   aprismx     •     Experimental co-op",14,dim,false,7));
  var actions=Buttons(Btn(lib?.Big==true?"Disable":"Enable",ChangeCrew,true),Btn("Check session",Session),Btn("Logs",()=>{Directory.CreateDirectory(Crew.Logs);Folder(Crew.Logs);}));
  actions.Margin=new Thickness(-7,19,0,0);left.Children.Add(actions);
  var right=Stack();right.Children.Add(T("Content library",21,fg,true));right.Children.Add(T(Count("Workshop")+" Workshop    /    "+Count("Local")+" selected    /    "+Count("Parked")+" parked    /    "+Count("Remote")+" remote",14,dim,false,7));
  var links=Buttons(Btn("Browse library",()=>ShowPage("Library"),false,"\uE8F1"),Btn("Import mod",Import,false,"\uE710"));links.Margin=new Thickness(-7,19,0,0);right.Children.Add(links);
  var cards=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};var a=Box(left);a.Margin=new Thickness(0,16,8,0);cards.Children.Add(a);var b=Box(right);b.Margin=new Thickness(8,16,0,0);cards.Children.Add(b);main.Children.Add(cards);
  ToolboxCard();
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
  if(Tracking)throw new IOException("Finish the current session first.");game=GetDirectoryName(d.FileName);Save();RefreshAll();Recover();
 }
 void ClosedGame(){
  if(Tracking)throw new IOException("Wait for the current session to finish.");
  if(c==null)throw new IOException("Choose the game in Settings first.");
  c.Check(true);if(c.Busy)throw new IOException("Close Dirt Town first.");
 }
}
