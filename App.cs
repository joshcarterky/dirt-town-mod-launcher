using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;
using System.Reflection;
using static System.IO.Path;

partial class Pit : Window {
 const string gold="#FFBA44",fg="#F4F6F6",dim="#AFBABB",bg="#101415",card="#1B2123",soft="#2A3336",mint="#72DBAD";
 static string app=Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Pitstop");
 static string data=Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Dirt Town");
 static string config=>Combine(app,"preferences.txt");
 string game,account,tab="Garage",filter="All",query="";
 bool backup,mini,confirm=true,watch=true;
 Crew c;Library lib;
 StackPanel main,nav;
 ScrollViewer scroll;
 BitmapImage hero;
 TextBlock live,foot,mode;
 Button play;
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
 static Brush B(string s)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
 static StackPanel Stack(bool h=false)=>new StackPanel{Orientation=h?Orientation.Horizontal:Orientation.Vertical};
 static TextBlock T(string s,double size=14,string color=fg,bool bold=false,double top=0)=>new TextBlock{Text=s,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.Bold:FontWeights.Normal,Margin=new Thickness(0,top,0,0),TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
 static Border Box(UIElement content,string color=card,double pad=20,double top=12)=>new Border{Background=B(color),CornerRadius=new CornerRadius(12),Padding=new Thickness(pad),Child=content,Margin=new Thickness(0,top,0,0)};
 static Grid Row(UIElement left,UIElement right){
  var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});Grid.SetColumn(right,1);g.Children.Add(left);g.Children.Add(right);return g;
 }
 static StackPanel Pair(string a,string b){
  var s=Stack();s.VerticalAlignment=VerticalAlignment.Center;s.Children.Add(T(a,16,fg,true));s.Children.Add(T(b,13,dim,false,4));return s;
 }
 void Run(Action action){try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Dirt Town Mod Launcher",MessageBoxButton.OK,MessageBoxImage.Warning);}}
 Button Btn(string s,Action act,bool primary=false,string icon="",bool flat=false){
  var p=Stack(true);p.VerticalAlignment=VerticalAlignment.Center;p.HorizontalAlignment=HorizontalAlignment.Center;
  string color=primary?bg:flat?dim:fg;
  if(icon!=""){var i=T(icon,16,color);i.FontFamily=new FontFamily("Segoe MDL2 Assets");i.Margin=new Thickness(0,0,9,0);p.Children.Add(i);}
  p.Children.Add(T(s,14,color,true));
  var b=new Button{Content=p,Background=B(primary?gold:flat?bg:soft),Height=40,Padding=new Thickness(15,0,15,0),Cursor=System.Windows.Input.Cursors.Hand,Margin=new Thickness(7,0,0,0)};
  var border=new FrameworkElementFactory(typeof(Border));
  border.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
  foreach(var x in new[]{Border.BackgroundProperty,Border.PaddingProperty})border.SetBinding(x,new System.Windows.Data.Binding(x.Name){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
  border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
  b.Template=new ControlTemplate(typeof(Button)){VisualTree=border};
  var normal=b.Background;b.MouseEnter+=(o,e)=>b.Background=B(primary?"#FFD17A":"#384348");b.MouseLeave+=(o,e)=>b.Background=normal;
  b.Click+=(o,e)=>Run(act);return b;
 }
 static StackPanel Buttons(params UIElement[] items){var s=Stack(true);foreach(var item in items)s.Children.Add(item);return s;}
 static BitmapImage Bitmap(Stream stream,int width){
  using(stream){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=width;b.StreamSource=stream;b.EndInit();b.Freeze();return b;}
 }
 static readonly System.Collections.Generic.Dictionary<string,BitmapImage> thumbs=new System.Collections.Generic.Dictionary<string,BitmapImage>();
 static BitmapImage Pic(Mod m){
  try{if(m.picture!=null){if(thumbs.TryGetValue(m.picture,out var pic))return pic;return thumbs[m.picture]=Bitmap(File.OpenRead(m.picture),320);}}catch{}return null;
 }
 static void Open(string path)=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
 static void Folder(string path){if(!Directory.Exists(path))throw new IOException("Folder not found: "+path);Open(path);}
 bool Yes(string msg)=>MessageBox.Show(this,msg,"Dirt Town Mod Launcher",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
 void Info(string msg)=>MessageBox.Show(this,msg,"Dirt Town Mod Launcher");
 void Copy(string text){Clipboard.SetText(text);foot.Text="Copied to clipboard";}
 void Save(){Directory.CreateDirectory(app);File.WriteAllLines(config,new[]{game,account,backup.ToString(),mini.ToString(),"False",confirm.ToString(),watch.ToString(),(updates!=UpdateMode.Manual).ToString(),(updates==UpdateMode.Automatic).ToString(),checkModsOnStart.ToString()});}
 string[] Accounts()=>Directory.Exists(data)?Directory.GetDirectories(data).Where(d=>ulong.TryParse(GetFileName(d),out _)).OrderByDescending(Directory.GetLastWriteTimeUtc).ToArray():new string[0];
 void Scan(){
  thumbs.Clear();c=null;lib=null;
  if(!string.IsNullOrEmpty(game)){LaunchImage.Separate(game,app);if(account!=null)LaunchImage.Separate(game,account);var next=new Crew(game);next.Check();c=next;}
  if(!string.IsNullOrEmpty(account)&&Directory.Exists(account))lib=new Library(account,app);
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int key,ref int value,int size);
 public Pit(){
  Title="Dirt Town Mod Launcher";FontFamily=new FontFamily("Segoe UI");Background=B(bg);Foreground=B(fg);
  Width=Math.Min(1130,SystemParameters.WorkArea.Width);Height=Math.Min(842,SystemParameters.WorkArea.Height);MinWidth=Math.Min(930,Width);MinHeight=550;WindowStartupLocation=WindowStartupLocation.CenterScreen;
  SourceInitialized+=(o,e)=>{int on=1;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(this).Handle,20,ref on,4);};
  hero=Bitmap(Assembly.GetExecutingAssembly().GetManifestResourceStream("hero"),2000);
  var dock=new DockPanel{Margin=new Thickness(30,0,30,0)};Content=dock;
  var mark=T("///",28,gold,true);mark.FontFamily=new FontFamily("Arial Black");mark.FontStyle=FontStyles.Italic;
  var brand=T("DIRT TOWN\nMOD LAUNCHER",14,fg,true);brand.Margin=new Thickness(12,0,0,0);brand.FontFamily=new FontFamily("Arial Black");
  nav=Stack(true);var top=Row(Buttons(mark,brand),nav);top.Height=77;DockPanel.SetDock(top,Dock.Top);dock.Children.Add(top);
  foot=T("",12,dim);var bar=Row(foot,T("VERSION    /    "+DisplayVersion,11,dim,true));bar.Height=42;DockPanel.SetDock(bar,Dock.Bottom);dock.Children.Add(bar);
  main=Stack();scroll=new ScrollViewer{Content=main,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};dock.Children.Add(scroll);
  var prefs=File.Exists(config)?File.ReadAllLines(config):new string[0];
  game=prefs.ElementAtOrDefault(0);if(!File.Exists(Combine(game??"","dirttown.exe")))game=Crew.Discover();
  account=Accounts().FirstOrDefault(x=>x==prefs.ElementAtOrDefault(1))??Accounts().FirstOrDefault();
  backup=prefs.ElementAtOrDefault(2)=="True";mini=prefs.ElementAtOrDefault(3)=="True";confirm=prefs.ElementAtOrDefault(5)!="False";watch=prefs.ElementAtOrDefault(6)!="False";
  checkModsOnStart=ReadModChecks(prefs);
  if(!checkModsOnStart)catalogStatus="Manual checks  /  Refresh to check GitHub";
  string warning=null;
  try{NativeMods.Load(app);}catch(Exception ex){warning="Some downloads are unavailable. Refresh My mods in the Garage.\n"+ex.Message;}
  try{Scan();Recover();}catch(Exception ex){warning=ex.Message;}
  ShowPage("Garage");
  if(warning!=null)ContentRendered+=(o,e)=>Info(warning);
  timer.Tick+=(o,e)=>Tick();
  updates=ReadUpdates(prefs);
  // Pin an automatically chosen account before an update can change folder ordering.
  if(account!=null&&string.IsNullOrEmpty(prefs.ElementAtOrDefault(1)))Run(Save);
  ContentRendered+=(o,e)=>CheckMods(true);
  ContentRendered+=StartupUpdates;
  timer.Start();
  PreviewKeyDown+=(o,e)=>{if(!packing&&e.Key==System.Windows.Input.Key.F5)Run(RefreshAll);};
  AllowDrop=true;
  PreviewDragOver+=(o,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=packing?DragDropEffects.None:DragDropEffects.Copy;e.Handled=true;}};
  PreviewDrop+=(o,e)=>{
   if(packing||!e.Data.GetDataPresent(DataFormats.FileDrop))return;
   e.Handled=true;var paths=(string[])e.Data.GetData(DataFormats.FileDrop);
   if(paths.Length!=1)Info("Drop one ZIP, folder or mod.toml at a time.");else Run(()=>ImportFile(paths[0]));
  };
  Closing+=(o,e)=>{if(packing||Tracking){e.Cancel=true;WindowState=WindowState.Minimized;}};
 }
 void RefreshAll(){Scan();ShowPage(tab);}
 void ShowPage(string page){
  logRequest++;tab=page;main.Children.Clear();nav.Children.Clear();scroll.ScrollToTop();
  foreach(var item in new[]{("Garage","\uE80F"),("Library","\uE8F1"),("Packs","\uE7B8"),("Profiles","\uE77B"),("Backups","\uE896"),("Logs","\uE9D9"),("Settings","\uE713")})
   nav.Children.Add(Btn(item.Item1,()=>ShowPage(item.Item1),false,(ActualWidth>0?ActualWidth:Width)<1110?"":item.Item2,page!=item.Item1));
  foot.Text=(c==null?"Choose dirttown.exe in Settings":"Steam build   "+c.Build)+"      /      "+(lib==null?"Start the game to create a player folder":lib.mods.Count+" content mods indexed")+"      /      F5 to rescan";
  switch(page){case "Garage":Garage();break;case "Library":LibraryPage();break;case "Packs":Packs();break;case "Backups":Backups();break;case "Profiles":Profiles();break;case "Logs":LogsPage();break;default:Settings();break;}
 }
}
