using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

partial class Pit {
 const string ModIssues="https://github.com/"+NativeMods.Repo+"/issues";
 static string FeedbackVersion(NativeMods.Item item){
  if(item.InstalledBang!=null)return "Installed v"+item.InstalledBang+" (pack "+item.InstalledVersion+")";
  return (item.Installed?"Installed":"Not installed • Available")+
   (NativeMods.Extra(item.Key)?" v":" pack ")+(item.InstalledVersion??item.Version);
 }
 // Keep log text separate from the public message supplied by the player.
 static string IssueDraft(NativeMods.Item item,string kind,string build,string message=""){
  string title="["+item.Name+"] "+kind+" - ";
  string questions=kind=="Suggestion"?"### What would you change?\n\n\n### How would it help?\n":
   kind=="Feedback"?"### Your feedback\n":
   "### What happened?\n\n\n### Steps to reproduce\n\n1. \n\n### What did you expect?\n\n\n### Other mods enabled\n\n\n### Optional log\n\nAttach a reviewed .txt file here.";
  string body="**Mod** "+item.Name+"  \n**Release** "+FeedbackVersion(item)+"  \n**Launcher** "+DisplayVersion+
   "  \n**Game build** "+(Regex.IsMatch(build??"",@"^\d{1,12}$")?build:"Unknown")+"\n\n"+questions;
  if(!string.IsNullOrWhiteSpace(message)){
   string note=message.Trim();
   title+=note.Length<=70?note:"Report";
   body="### Message\n\n"+note+"\n\n"+body;
  }
  string url=ModIssues+"/new?title="+Uri.EscapeDataString(title)+"&body="+Uri.EscapeDataString(body);
  if(url.Length>1900)throw new InvalidOperationException("Shorten the message and add the remaining details on GitHub.");
  return url;
 }
 static string CleanExcerpt(string raw){
  // Best effort only. Always leave the player a chance to inspect the exact text.
  var lines=raw.Replace("\r","").Split('\n');
  var result=new StringBuilder();
  foreach(var line in lines.Skip(Math.Max(0,lines.Length-160))){
   if(Regex.IsMatch(line,@"(?i)password|token|secret|authorization|api[_-]?key|cookie|bearer\s|invite code")){
    result.AppendLine("[sensitive line omitted]");continue;
   }
   string s=Regex.Replace(line,@"(?i)(?:[a-z]:[\\/]|\\\\)[^\r\n]*","[path omitted]");
   s=Regex.Replace(s,@"(?i)\b[\w.+-]+@[\w.-]+\.\w+\b","[email]");
   s=Regex.Replace(s,@"\b(?:\d{1,3}\.){3}\d{1,3}(?::\d+)?\b","[address]");
   s=Regex.Replace(s,@"\b\d{8,20}\b","[ID]");
   result.AppendLine(s);
  }
  return result.ToString().Trim();
 }
 void Feedback(NativeMods.Item item){
  var dialog=new Window{
   Owner=this,Title="Feedback  /  "+item.Name,Background=B(bg),FontFamily=FontFamily,
   Width=Math.Min(720,SystemParameters.WorkArea.Width),Height=Math.Min(742,SystemParameters.WorkArea.Height),
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false
  };
  dialog.Content=FeedbackPanel(item,dialog);
  dialog.ShowDialog();
 }
 FrameworkElement FeedbackPanel(NativeMods.Item item,Window dialog){
  var page=Stack();page.Margin=new Thickness(24,18,24,22);
  TextBlock Note(string s,string color=dim){
   var line=T(s,13,color,false,7);line.TextWrapping=TextWrapping.Wrap;return line;
  }
  page.Children.Add(T("MOD FEEDBACK",12,gold,true));
  page.Children.Add(T(item.Name,26,fg,true,3));
  page.Children.Add(Note(FeedbackVersion(item)+"    /    Launcher "+DisplayVersion));
  var categories=Stack(true);categories.Margin=new Thickness(-7,16,0,0);page.Children.Add(categories);
  string kind="Feedback";
  void Choose(string choice){
   kind=choice;categories.Children.Clear();
   foreach(string option in new[]{"Feedback","Bug","Crash","Suggestion"})
    categories.Children.Add(Btn(option,()=>Choose(option),option==kind));
  }
  Choose(kind);
  page.Children.Add(T("Public message  /  optional",14,fg,true,12));
  var note=Input("");note.Margin=new Thickness(0,5,0,0);note.MaxLength=240;
  note.ToolTip="Enter a short summary. Add more details on GitHub.";
  page.Children.Add(note);
  var preview=Input("");preview.Height=126;preview.AcceptsReturn=true;
  preview.VerticalContentAlignment=VerticalAlignment.Top;preview.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  preview.TextWrapping=TextWrapping.Wrap;preview.FontFamily=new FontFamily("Consolas");preview.FontSize=13;
  preview.Margin=new Thickness(0,9,0,0);
  var sources=new ComboBox{Height=32,FontSize=14,Margin=new Thickness(0,11,0,0),VerticalContentAlignment=VerticalAlignment.Center};
  sources.Items.Add("No log selected");sources.SelectedIndex=0;
  var reportList=new List<Report>();
  var message=Note("Choose a log to review its last 160 lines. Remove any private information.");
  var save=Btn("Save .txt",()=>{
   var picker=new Microsoft.Win32.SaveFileDialog{FileName="Dirt-Town-report.txt",Filter="Text files|*.txt",DefaultExt=".txt",AddExtension=true};
   if(picker.ShowDialog(dialog)!=true)return;
   File.WriteAllText(picker.FileName,preview.Text,Encoding.UTF8);
   message.Text="Saved "+Path.GetFileName(picker.FileName)+". Drag the file into your GitHub draft to attach it.";
  });
  save.IsEnabled=false;save.Opacity=.5;
  preview.TextChanged+=(sender,args)=>{save.IsEnabled=!string.IsNullOrWhiteSpace(preview.Text);save.Opacity=save.IsEnabled?1:.5;};
  var panel=Stack();
  panel.Children.Add(Row(T("Optional log",17,fg,true),save));panel.Children.Add(sources);
  panel.Children.Add(preview);panel.Children.Add(message);
  page.Children.Add(Box(panel,card,15,15));
  page.Children.Add(Note("Public issue  /  "+NativeMods.Repo,gold));
  page.Children.Add(Note("Opening the draft puts your message in the GitHub URL. Sign in to review and submit. Logs stay local unless you attach the saved file. Attachments are public."));
  var actions=Buttons(Btn("Cancel",()=>dialog.Close()),Btn("View issues ↗",()=>Open(ModIssues)),Btn("Open GitHub draft ↗",()=>Open(IssueDraft(item,kind,c?.Build,note.Text)),true));
  actions.HorizontalAlignment=HorizontalAlignment.Right;actions.Margin=new Thickness(0,14,0,0);page.Children.Add(actions);
  int revision=0;
  sources.SelectionChanged+=async(sender,args)=>{
   int current=++revision,index=sources.SelectedIndex-1;
   preview.Text="";preview.IsReadOnly=index>=0;
   if(index<0){message.Text="No log selected. You can open a draft without an attachment.";return;}
   var report=reportList[index];
   try{
    message.Text="Reading the selected log…";
    var excerpt=await Task.Run(()=>CleanExcerpt(report.FilePath==null?"":Tail(report.FilePath)));
    if(revision!=current||dialog==null||!dialog.IsVisible)return;
    preview.Text=(CleanExcerpt(report.Text??"")+(report.Crash?"\n\n":"")+excerpt).Trim();
    message.Text="Review and edit before saving. Names and other private details may remain.";
   }catch(Exception){if(revision==current)message.Text="Unable to read this log. Select a different entry.";}
   finally{if(revision==current)preview.IsReadOnly=false;}
  };
  void Populate(List<Report> entries,string notice){
   reportList.AddRange(entries);
   foreach(var entry in entries)sources.Items.Add(entry.Time.ToString("MMM d, yyyy  HH:mm:ss")+"    "+entry.Title+(entry.Crash?"  /  "+entry.Module:""));
   if(entries.Count==0)message.Text="No local logs found. You can still send feedback on GitHub.";
   else if(notice!="")message.Text=notice;
  }
#if TESTS
  Populate(SampleLogs(),"");
#else
  var player=account;var source=game;
  dialog.ContentRendered+=async(sender,args)=>{
   if(reportList.Count>0)return;
   string notice="";
   try{
    var logs=await Task.Run(()=>ReadLogs(player,source,out notice));
    if(dialog.IsVisible)Populate(logs,notice);
   }catch(Exception){message.Text="Log history unavailable. You can still send feedback.";}
  };
#endif
  return new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 }
#if TESTS
 static void CheckFeedback(Action<bool,string> check){
  var item=NativeMods.Catalog.First();
  var url=IssueDraft(item,"Crash","27535554");
  check(url.StartsWith(ModIssues+"/new?title=")&&Uri.UnescapeDataString(url).Contains("["+item.Name+"] Crash")&&url.Contains("27535554"),"mod-specific public draft");
  var draft=IssueDraft(item,"Suggestion","27535554","Loader & grader #1? + 10%");
  check(draft.Contains("%26")&&draft.Contains("%23")&&draft.Contains("%2B")&&Uri.UnescapeDataString(draft).Contains("Loader & grader #1? + 10%"),"optional player message URL encoding");
  check(!url.Contains("Users")&&!url.Contains("Toolbox.dll")&&!IssueDraft(item,"Bug","private path").Contains("private"),"draft excludes private paths and log contents");
  var raw="Toolbox.dll exception\nC:\\Users\\Sample\\Game\\log\nuser@example.com 123456789 10.2.3.4:9000\nAuthorization: sensitive-credential";
  string clean=CleanExcerpt(raw);
  check(clean.Contains("Toolbox.dll")&&!new[]{"Sample","example.com","123456789","10.2.3.4","sensitive-credential"}.Any(clean.Contains),"log preview filters common private data");
  check(!CleanExcerpt("old line\n"+string.Join("\n",Enumerable.Repeat("recent line",160))).Contains("old line"),"log preview limited to recent lines");
 }
#endif
}
