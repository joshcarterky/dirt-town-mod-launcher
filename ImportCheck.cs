using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using static System.IO.Path;

sealed class ImportCheck {
 public readonly string Name;
 public readonly List<string> Errors=new List<string>(),Warnings=new List<string>();
 public string Summary="",NativePath;
 public bool Blocked=>Errors.Count!=0;
 public ImportCheck(string name){Name=name;}
 static void Add(List<string> list,string text){
  if(list.Count<40)list.Add(text.Length>1200?text.Substring(0,1200)+"…":text);
  else if(list.Count==40)list.Add("Additional findings omitted. Fix these and check again.");
 }
 public void Error(string file,string text)=>Add(Errors,file+"\n"+text);
 void Warn(string file,string text)=>Add(Warnings,file+"\n"+text);
 public const string NativeHelp="Check Garage for a compatible release. If the mod is absent, ask its author about support for Dirt Town Mod Loader 4.1.7 and Steam build 27535554.";
 public const string LayoutHelp="MyTruck.zip  →  MyTruck/  →  mod.toml and the files it references. Keep each mod in its own folder. ZIP packs may contain several sibling folders.";
 public string Text=>"Dirt Town import check  /  "+Name+"\n"+Summary+
  string.Concat(Errors.Select(x=>"\n\nBLOCKED    "+x))+string.Concat(Warnings.Select(x=>"\n\nWARNING    "+x))+"\n\n"+(NativePath!=null?NativeHelp:LayoutHelp);
 public static bool IsDll(string path)=>path.EndsWith(".dll",StringComparison.OrdinalIgnoreCase);
 public void Native(string path,Func<Stream> manifest){
  NativePath=path;
  Error(path,"Native DLL detected. Import mod only accepts content mods. Renaming or moving a DLL cannot convert it.");
  string meta=path.Substring(0,Math.Max(path.LastIndexOf('/'),path.LastIndexOf('\\'))+1)+"mod.toml";
  if(manifest==null){
   Error(meta,"No mod.toml beside this DLL. Ask the author for the complete plugin package and its loader requirements.");
   return;
  }
  using(var stream=manifest())using(var reader=new StreamReader(stream)){
   var buf=new char[65536];int n=reader.ReadBlock(buf,0,buf.Length);
   var header=new string(buf,0,n);
   var loader=Regex.Match(header,@"(?m)^\s*loader\s*=\s*[""']([^""'\r\n]+)[""']");
   Summary="Found "+meta+(loader.Success?"   /   Declared loader "+loader.Groups[1].Value:"   /   No loader version detected");
   if(!loader.Success||loader.Groups[1].Value!="4.1.7")
    Warn(meta,"This launcher uses Dirt Town Mod Loader 4.1.7. Ask the author to confirm compatibility.");
   var needs=Regex.Match(header,@"(?m)^\s*needs\s*=\s*\[([^\]]*)\]");
   if(!needs.Success||needs.Groups[1].Value.IndexOf("\""+GetFileName(path)+"\"",StringComparison.OrdinalIgnoreCase)<0)
    Warn(meta,"The needs list does not appear to name "+GetFileName(path)+". Check the plugin manifest with the author.");
  }
 }
 public bool NativeZip(ZipArchive archive){
  var dll=archive.Entries.Where(e=>IsDll(e.FullName)).OrderBy(e=>GetFileName(e.FullName).Equals("version.dll",StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
  if(dll==null)return false;
  string path=dll.FullName.Replace('\\','/');
  string meta=path.Substring(0,path.LastIndexOf('/')+1)+"mod.toml";
  var file=archive.Entries.FirstOrDefault(e=>string.Equals(e.FullName.Replace('\\','/'),meta,StringComparison.OrdinalIgnoreCase));
  Native(path,file==null?null:(Func<Stream>)file.Open);
  return true;
 }
 public void Inspect(Mod mod,string manifest){
  string path=Combine(mod.path,"mod.toml");
  if(!File.Exists(path)||new FileInfo(path).Length>2097152){Error(manifest,"Missing or oversized manifest. Keep mod.toml at or below 2 MiB.");return;}
  var files=new HashSet<string>(Library.Files(mod.path).Select(f=>f.Substring(mod.path.Length+1).Replace('\\','/')),StringComparer.OrdinalIgnoreCase);
  int line=0,start=0;string section="";bool hasFile=false,hasId=false;
  void Finish(){
   if(section=="[[item]]"&&!hasFile)Error(manifest+" • line "+start,"Item has no readable file entry. Add file = \"vehicle.toml\" using the actual relative filename.");
   if((section=="[[item]]"||section=="[[requires]]")&&!hasId)Warn(manifest+" • line "+start,"Check the missing id in "+section+".");
  }
  foreach(var raw in File.ReadLines(path)){
   line++;
   var s=raw.Trim();
   if(s.StartsWith("[")){
    Finish();start=line;section=s.Split('#')[0].Trim();hasFile=hasId=false;continue;
   }
   if(Regex.IsMatch(s,@"^id\s*="))hasId=true;
   if(section==""&&Regex.IsMatch(s,@"^loader\s*="))Error(manifest+" • line "+line,"This manifest declares a native loader. Ask for the complete plugin and loader instructions.");
   if(section!="[[item]]")continue;
   var file=Regex.Match(s,@"^file\s*=\s*[""']([^""']+)[""']");
   if(!file.Success)continue;
   hasFile=true;
   string target=file.Groups[1].Value.Replace(@"\\","/").Replace('\\','/');
   while(target.StartsWith("./"))target=target.Substring(2);
   if(!files.Contains(target))Error(manifest+" • line "+line,"Missing item file "+target+". Include it relative to mod.toml or correct the file entry.");
  }
  Finish();
  if(string.IsNullOrEmpty(mod.version))Warn(manifest,"No version detected. Set a numeric version so dependencies can check it.");
 }
 void Compare(List<Mod> items,Mod[] inventory){
  if(inventory==null)Warn("Library unavailable","Select a player in Settings to check installed IDs and dependencies.");
  var local=inventory??new Mod[0];
  var available=items.Concat(local.Where(m=>!m.map&&m.source!="Remote")).ToLookup(m=>m.id,StringComparer.OrdinalIgnoreCase);
  foreach(var m in items){
   var existing=local.FirstOrDefault(x=>x.source!="Remote"&&string.Equals(x.id,m.id,StringComparison.OrdinalIgnoreCase));
   if(existing!=null)Error(m.id,"This ID is already in Library ("+existing.source+"). Check the existing copy before importing. No files will be replaced.");
   foreach(var dep in m.needs){
    string label=dep.id+(dep.min>0?" v"+dep.min+"+":"");
    var candidates=available[dep.id].ToList();
    var ok=candidates.Where(x=>dep.min==0||int.TryParse(x.version,out var v)&&v>=dep.min).ToList();
    if(candidates.Count==0)Warn(m.id,"Missing dependency "+label+". Install and enable it before playing.");
    else if(ok.Count==0)Warn(m.id,"Requires "+label+". Update the dependency before playing.");
    else if(ok.All(x=>x.source=="Parked"))Warn(m.id,"Enable "+label+" from Parked before playing.");
   }
  }
 }
 public void Check(Pack pack,string path,Mod[] inventory,bool compareLibrary=true){
  try{
   if(Directory.Exists(path)){
    Library.Guard(path);
    if(!File.Exists(Combine(path,"mod.toml"))){
     Error(Name,File.Exists(Combine(path,"mod.toml.txt"))?"Rename mod.toml.txt to mod.toml.":"No mod.toml here. Drop the folder directly containing mod.toml or select the original ZIP.");return;
    }
    pack.AddFolder(path);
   }else if(IsDll(path)){NativePath=Name;Error(Name,"A standalone DLL requires a native loader. Ask the author for its complete package.");return;}
   else if(!GetExtension(path).Equals(".zip",StringComparison.OrdinalIgnoreCase)){
    Error(Name,Name.Equals("mod.toml.txt",StringComparison.OrdinalIgnoreCase)?"Rename mod.toml.txt to mod.toml.":"Select a ZIP or mod.toml. Extract RAR and 7z archives first.");return;
   }else pack.ReadZip(path);
   if(NativePath!=null)return;
   Summary=pack.Summary.Trim();
   if(compareLibrary)Compare(pack.Items,inventory);
   if(pack.Items.Count==0&&!Blocked)Error(Name,"No importable content mods found.");
  }catch(InvalidDataException){Error(Name,"Unreadable ZIP. Download it again or recreate a standard unencrypted ZIP.");}
  catch(UnauthorizedAccessException){Error(Name,"Access denied. Choose a readable local copy and check folder permissions.");}
  catch(Exception ex){Error(Name,ex.Message);}
 }
}

partial class Pit {
 bool ShowImportCheck(ImportCheck report,bool checkOnly){
  var dialog=new Window{Owner=this,Title="Import check",Background=B(bg),FontFamily=FontFamily,
   Width=Math.Min(730,SystemParameters.WorkArea.Width),Height=Math.Min(650,SystemParameters.WorkArea.Height),
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
  dialog.Content=ImportPanel(report,checkOnly,accepted=>dialog.DialogResult=accepted);
  return dialog.ShowDialog()==true&&!report.Blocked&&!checkOnly;
 }
 FrameworkElement ImportPanel(ImportCheck report,bool checkOnly,Action<bool> finish){
  var layout=new DockPanel{Margin=new Thickness(24)};
  var top=Stack();
  top.Children.Add(T("IMPORT CHECK     /     "+report.Name,13,dim,true));
  var status=report.NativePath!=null?"Native plugin detected":report.Blocked?"Fix before importing":report.Warnings.Count>0?"Review before playing":"Package checks passed";
  top.Children.Add(T(status,26,report.Blocked||report.Warnings.Count>0?gold:mint,true,5));
  DockPanel.SetDock(top,Dock.Top);layout.Children.Add(top);
  var bottom=Stack();var copied=T("",13,mint,true);
  var copy=Btn("Copy report",()=>{Copy(report.Text);copied.Text="Copied";});
  var actions=Buttons(copied,copy,Btn("Close",()=>finish(false)));
  if(!checkOnly&&!report.Blocked)actions.Children.Add(Btn("Import into Parked",()=>finish(true),true));
  actions.HorizontalAlignment=HorizontalAlignment.Right;actions.Margin=new Thickness(0,14,0,0);
  bottom.Children.Add(actions);DockPanel.SetDock(bottom,Dock.Bottom);layout.Children.Add(bottom);
  var body=Stack();
  TextBlock Paragraph(string text,string color=dim){
   var p=T(text,14,color,false,6);p.TextWrapping=TextWrapping.Wrap;return p;
  }
  if(report.Summary!="")body.Children.Add(Paragraph(report.Summary));
  void Finding(string text,bool error){
   var parts=text.Split(new[]{'\n'},2);var box=Stack();
   box.Children.Add(Paragraph((error?"BLOCKED    /    ":"WARNING    /    ")+parts[0],error?"#FFAC92":gold));
   if(parts.Length>1)box.Children.Add(Paragraph(parts[1],fg));
   body.Children.Add(Box(box,card,14));
  }
  foreach(var error in report.Errors)Finding(error,true);
  foreach(var warning in report.Warnings)Finding(warning,false);
  var help=Stack();
  help.Children.Add(T(report.NativePath!=null?"How to install a native mod":"Content mod layout",16,fg,true));
  if(report.NativePath!=null){
   help.Children.Add(Paragraph(ImportCheck.NativeHelp));
   help.Children.Add(Paragraph("A standalone Garage package uses mods/<ModName>/mod.toml and mods/<ModName>/<ModName>.dll. Local DLL imports are blocked even with this layout."));
  }else{
   help.Children.Add(Paragraph(ImportCheck.LayoutHelp));
   help.Children.Add(Paragraph("Use a unique top-level id before any [[item]] sections. Only import trusted content. These checks cannot guarantee in-game compatibility."));
  }
  body.Children.Add(Box(help,card,15));
  body.Children.Add(Paragraph("No mods installed during this check. Review the report for personal information before sharing."));
  layout.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  return layout;
 }
}
