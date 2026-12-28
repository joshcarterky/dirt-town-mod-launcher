using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml;
using static System.IO.Path;

partial class Pit {
 int logRequest;
 sealed class Report {
  public string Title,FilePath,Module,Code,ProcessName,Text;
  public DateTime Time;
  public int Pid;
  public bool Crash=>!string.IsNullOrEmpty(Code);
  public string Reason{
   get{
    switch(Code){
     case "C00000FD":return "Stack overflow";
     case "C0000005":return "Memory access violation";
     case "C0000374":return "Heap corruption";
     case "E0434352":return ".NET exception";
     default:return "Application crash";
    }
   }
  }
  public string Summary(){
   string where=string.IsNullOrEmpty(Module)?"":" in "+Module;
   string detail=Code=="C00000FD"?"The thread ran out of stack space. ":Code=="C0000005"?"The process tried to access invalid memory. ":"";
   string next=string.Equals(Module,"Toolbox.dll",StringComparison.OrdinalIgnoreCase)?
    "Try disabling Toolbox in Garage and relaunching. This also disables Blade Scale. If stable, test Toolbox alone.":
    "Compare with a launch without mods. Re-enable one mod at a time to isolate the trigger.";
   if(ProcessName!="dirttown.exe")next="Review the launcher log and check for a launcher update.";
   return Reason+where+"\n"+ProcessName+"  /  "+Time.ToString("yyyy-MM-dd HH:mm:ss")+"  /  Windows event 1000  /  0x"+Code+
    "\n"+detail+"The fault location alone cannot establish the root cause.\n"+next;
  }
 }
 static Report ParseEvent(string xml,DateTime when){
  var doc=new XmlDocument{XmlResolver=null};doc.LoadXml(xml);
  string Field(string key)=>doc.SelectSingleNode("//*[local-name()='Data' and @Name='"+key+"']")?.InnerText??"";
  string exe=Field("AppName").ToLowerInvariant();
  if(exe!="dirttown.exe"&&exe!="pitstop.exe"&&exe!="dirt town mod launcher.exe")return null;
  var code=Regex.Replace(Field("ExceptionCode"),@"^0[xX]","").ToUpperInvariant();
  if(!Regex.IsMatch(code,@"^[0-9A-F]{8}$"))return null;
  var pid=Field("ProcessId");
  int.TryParse(pid.StartsWith("0x")?pid.Substring(2):pid,pid.StartsWith("0x")?NumberStyles.HexNumber:NumberStyles.Integer,CultureInfo.InvariantCulture,out var id);
  var module=Field("ModuleName");
  return new Report{Title=exe=="dirttown.exe"?"Dirt Town crash":"Launcher crash",ProcessName=exe,Pid=id,Time=when,Code=code,Module=module,
   Text="Windows Application Error 1000\nApplication: "+exe+"\nModule: "+module+"\nException: 0x"+code+"\nOffset: "+Field("FaultingOffset")+"\nProcess ID: "+id};
 }
 static List<Report> WindowsReports(){
  var results=new List<Report>();
  var query=new EventLogQuery("Application",PathType.LogName,"*[System[EventID=1000 and TimeCreated[timediff(@SystemTime) <= 2592000000]]] and *[EventData[Data[@Name='AppName']='dirttown.exe' or Data[@Name='AppName']='Pitstop.exe' or Data[@Name='AppName']='Dirt Town Mod Launcher.exe']]"){ReverseDirection=true};
  using(var reader=new EventLogReader(query)){
   for(int n=0;n<25;n++){
    using(var record=reader.ReadEvent()){
     if(record==null)break;
     var report=ParseEvent(record.ToXml(),record.TimeCreated??DateTime.MinValue);
     if(report!=null)results.Add(report);
    }
   }
  }
  return results;
 }
 static string Tail(string path){
  try{
   Library.Guard(GetDirectoryName(path));if(Library.Linked(path))return "Linked log skipped.";
   using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    const int limit=65536;
    long start=Math.Max(0,file.Length-limit);file.Position=start;
    byte[] bytes=new byte[limit];int count=file.Read(bytes,0,limit);
    if(count==0)return "The file is empty.";
    var text=Encoding.UTF8.GetString(bytes,0,count);
    return start==0?text:"[Showing the last 64 KiB]\n"+text;
   }
  }catch(Exception){return "This log is unavailable. Refresh to try again.";}
 }
 static void AddRun(List<Report> logs,string file,DateTime modified){
  var match=Regex.Match(GetFileName(file),@"^run\.(\d{8}-\d{6})\.(\d+)\.log$");
  if(!match.Success||!int.TryParse(match.Groups[2].Value,out var pid)||pid<=0||
    !DateTime.TryParseExact(match.Groups[1].Value,"yyyyMMdd-HHmmss",CultureInfo.InvariantCulture,DateTimeStyles.None,out var started))return;
  var crash=logs.FirstOrDefault(x=>x.ProcessName=="dirttown.exe"&&x.Pid==pid&&x.FilePath==null&&x.Time>=started&&Math.Abs((x.Time-modified).TotalSeconds)<=120);
  if(crash!=null)crash.FilePath=file;
  else logs.Add(new Report{Title="Game session",Time=modified,FilePath=file});
 }
 static List<Report> ReadLogs(string player,string gameRoot,out string notice){
  var logs=new List<Report>();notice="";bool noticeUnavailable=false;
  try{logs.AddRange(WindowsReports());}catch(Exception){notice="Windows crash history unavailable. ";}
  void Add(string name,string path){
   try{
    if(!File.Exists(path))return;
    Library.Guard(GetDirectoryName(path));
    if(!Library.Linked(path))logs.Add(new Report{Title=name,FilePath=path,Time=File.GetLastWriteTime(path)});
   }catch(Exception){noticeUnavailable=true;}
  }
  if(player!=null){
   try{
    var dir=Combine(player,"log");
    if(Directory.Exists(dir)){
     Library.Guard(dir);
     foreach(var f in new DirectoryInfo(dir).EnumerateFiles("run.*.log").Where(x=>!Library.Linked(x.FullName)).OrderByDescending(x=>x.LastWriteTime).Take(20))
      AddRun(logs,f.FullName,f.LastWriteTime);
    }
   }catch(Exception){noticeUnavailable=true;}
  }
  Add("Game log",Combine(data,"dirttown.log"));
  Add("Previous game log",Combine(data,"dirttown.prev.log"));
  Add("Mod loader",Combine(new LaunchImage(app,true).Root,"mods","modloader.log"));
  if(gameRoot!=null)Add("Steam mod loader",Combine(gameRoot,"mods","modloader.log"));
  Add("Launcher",Combine(Crew.Logs,"Installer.log"));Add("8-player mod",Combine(Crew.Logs,"Game.log"));
  if(noticeUnavailable)notice+="Some logs could not be read.";
  return logs.OrderByDescending(x=>x.Time).ToList();
 }
 static string LogStatus(string text){
  if(Regex.IsMatch(text,@"(?im)^exit: code 0\s*$"))return "Normal exit recorded";
  if(Regex.IsMatch(text,@"(?im)^exit: code -?[1-9]\d*"))return "Nonzero exit recorded";
  return "No confirmed crash in this entry";
 }
 async void LogsPage(){
  int request=logRequest;
  Head("Logs","Windows crash reports from the last 30 days and recent local logs. Files stay on this PC.",Btn("Refresh",()=>ShowPage("Logs"),false,"\uE72C"));
  var loading=T("Reading local logs…",14,dim,false,20);main.Children.Add(loading);
  var player=account;var gameRoot=game;
  string notice="";
#if TESTS
  var logs=SampleLogs();
#else
  List<Report> logs;
  try{logs=await Task.Run(()=>ReadLogs(player,gameRoot,out notice));}
  catch(Exception){if(request==logRequest)loading.Text="Unable to read logs. Try Refresh.";return;}
#endif
  if(request!=logRequest||tab!="Logs")return;
  main.Children.Remove(loading);
  if(notice!="")main.Children.Add(T(notice,13,gold,false,10));
  if(logs.Count==0){main.Children.Add(Box(Pair("No reports found","Play Dirt Town, then refresh to check for game and launcher logs.")));return;}
  var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(252)});grid.ColumnDefinitions.Add(new ColumnDefinition());
  var list=Stack();var pane=Stack();Grid.SetColumn(pane,1);pane.Margin=new Thickness(14,0,0,0);
  grid.Children.Add(new ScrollViewer{Content=list,Height=545,VerticalAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  grid.Children.Add(pane);main.Children.Add(grid);
  int reading=0;
  async void SelectReport(Report entry){
   int selection=++reading;
   pane.Children.Clear();list.Children.Clear();
   Button selected=null;
   foreach(var x in logs){
    var button=Btn(x.Title,()=>SelectReport(x),x==entry);
    var label=Pair(x.Title,x.Time.ToString("MMM d, yyyy   HH:mm:ss"));
    ((TextBlock)label.Children[0]).Foreground=B(x.Crash?gold:fg);
    button.Content=label;button.Background=B(x==entry?"#354448":card);
    button.Height=64;button.Margin=new Thickness(0,9,6,0);
    button.MouseLeave+=(o,e)=>button.Background=B(x==entry?"#354448":card);
    button.MouseEnter+=(o,e)=>button.Background=B("#414E54");
    if(x==entry)selected=button;
    list.Children.Add(button);
   }
   if(selected!=null)selected.Loaded+=(o,e)=>selected.BringIntoView();
   var text=entry.Text??"";
   if(entry.FilePath!=null){
    var path=entry.FilePath;
#if TESTS
    string raw=Tail(path);
#else
    string raw=await Task.Run(()=>Tail(path));
#endif
    if(selection!=reading||request!=logRequest)return;
    text+=(text==""?"":"\n\n")+raw;
   }
   var summary=entry.Crash?entry.Summary():LogStatus(text)+"\n"+entry.Time.ToString("yyyy-MM-dd HH:mm:ss")+"  /  "+GetFileName(entry.FilePath);
   var info=Stack();
   var lines=summary.Split('\n');
   info.Children.Add(T(lines[0],20,entry.Crash?gold:fg,true));
   foreach(var line in lines.Skip(1)){
    var detail=T(line,13,dim,false,6);detail.TextWrapping=TextWrapping.Wrap;info.Children.Add(detail);
   }
   pane.Children.Add(Box(info,card,17,9));
   var tools=Buttons(Btn("Copy summary",()=>Copy(summary)));
   if(entry.FilePath!=null)tools.Children.Add(Btn("Open folder",()=>Folder(GetDirectoryName(entry.FilePath))));
   var bar=Row(T("Log details",16,fg,true),tools);bar.Margin=new Thickness(0,12,0,10);pane.Children.Add(bar);
   var viewer=Input(text);viewer.VerticalContentAlignment=VerticalAlignment.Top;viewer.IsReadOnly=true;viewer.AcceptsReturn=true;viewer.Height=302;
   viewer.FontFamily=new FontFamily("Consolas");viewer.FontSize=13;viewer.TextWrapping=TextWrapping.Wrap;
   viewer.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
   pane.Children.Add(viewer);
   viewer.Loaded+=(o,e)=>viewer.ScrollToEnd();
  }
  SelectReport(logs.FirstOrDefault(x=>x.Crash)??logs.First());
 }
#if TESTS
 static List<Report> SampleLogs(){
  var time=new DateTime(2026,12,27,19,42,12);
  var sample=ParseEvent("<Event><EventData><Data Name='AppName'>dirttown.exe</Data><Data Name='ModuleName'>Toolbox.dll</Data><Data Name='ExceptionCode'>c00000fd</Data><Data Name='ProcessId'>0x3134</Data><Data Name='FaultingOffset'>0x1234</Data></EventData></Event>",time);
  return new List<Report>{sample,new Report{Title="Mod loader",Time=time.AddSeconds(-20),Text="Loader ready"},new Report{Title="Launcher",Time=time.AddMinutes(-1),Text="Ready"}};
 }
 static void CheckLogs(Action<bool,string> check){
  var logs=SampleLogs();var crash=logs[0];
  check(crash.Pid==12596&&crash.Summary().Contains("Stack overflow in Toolbox.dll")&&crash.Summary().Contains("0xC00000FD"),"explain Toolbox stack overflow");
  check(ParseEvent("<Event><Data Name='AppName'>other.exe</Data></Event>",DateTime.Now)==null,"ignore unrelated Windows events");
  AddRun(logs,"run.20261227-194152.12597.log",crash.Time);
  AddRun(logs,"run.20261226-194152.12596.log",crash.Time.AddDays(-1));
  check(crash.FilePath==null,"reject mismatched and reused process IDs");
  AddRun(logs,"run.20261227-194152.12596.log",crash.Time.AddSeconds(-9));
  check(crash.FilePath!=null&&logs.Count==5,"match game session by time and process ID");
  check(LogStatus("crash report: previous launch\nexit: code 0\n")=="Normal exit recorded"&&LogStatus("ui: scale").StartsWith("No confirmed"),"do not infer crashes from old reports or incomplete logs");
  var file=Combine(app,"sample.log");File.WriteAllText(file,new string('a',100000)+"last line");
  check(Tail(file).Length<66000&&Tail(file).EndsWith("last line"),"bounded log reader keeps latest data");
 }
#endif
}
