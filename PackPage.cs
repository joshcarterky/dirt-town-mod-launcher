using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text.RegularExpressions;
using static System.IO.Path;

partial class Pit {
 const string Issues="https://github.com/"+Repository+"/issues";
 string Shelf=>Combine(app,"Packs");
 bool packing;
 async void Work(string label,Func<Task> action){
  if(packing)return;
  var panel=(UIElement)Content;
  packing=true;panel.IsEnabled=false;var old=Title;Title=label+" …";foot.Text=Title;
  try{await action();}
  catch(Exception ex){Info(ex.Message);}
  finally{Title=old;panel.IsEnabled=true;packing=false;if(foot.Text==label+" …")foot.Text="Ready";}
 }
 void Import()=>ChooseImport(false);
 void ChooseImport(bool checkOnly){
  var dlg=new Microsoft.Win32.OpenFileDialog{Filter="Dirt Town mods and packs|*.zip;mod.toml;*.dll|All files|*.*",Title=checkOnly?"Check a mod without installing":"Select a downloaded ZIP or an extracted mod.toml"};
  if(dlg.ShowDialog(this)==true)ImportFile(dlg.FileName,checkOnly);
 }
 void ImportFile(string path,bool checkOnly=false){
  bool folder=Directory.Exists(path);
  if(!folder&&ImportCheck.IsDll(path)&&GetFileName(path).Equals("version.dll",StringComparison.OrdinalIgnoreCase))throw new IOException("The launcher supplies version.dll. Select the plugin ZIP or the mod.toml beside the plugin DLL.");
  if(!folder&&(GetFileName(path).Equals("mod.toml",StringComparison.OrdinalIgnoreCase)||ImportCheck.IsDll(path)&&File.Exists(Combine(GetDirectoryName(path),"mod.toml")))){
   path=GetDirectoryName(path);folder=true;
  }
  if(folder&&File.Exists(Combine(path,"mod.toml"))&&!Yes("Check this mod folder? Content files may be copied to temporary storage.\n\n"+path))return;
  var library=lib;
  var report=new ImportCheck(GetFileName(path));
  Work("Checking mod files",async ()=>{
   using(var pack=new Pack(checkOnly||library==null?app:library.root,report)){
    var inventory=library?.mods.ToArray();
    await Task.Run(()=>report.Check(pack,path,inventory));
    if(!checkOnly&&library==null)report.Error("Player folder","Start Dirt Town once to create a player folder and reopen the launcher.");
    if(!checkOnly&&(Tracking||downloading||c==null||c.Busy))report.Error("Launcher","Choose the game in Settings, close Dirt Town and finish any downloads before importing.");
    if(!checkOnly&&report.Plugin!=null&&c?.Ready!=true)report.Error("Game build","Native plugins require Steam build 27535554.");
    if(!ShowImportCheck(report,checkOnly))return;
    if(report.Plugin!=null){
     var plugin=report.Plugin;
     if(MessageBox.Show(this,"Trust and import "+plugin.Name+"?\n\nThis DLL can run code as your Windows user when enabled. File checks do not establish that it is safe. Only continue if you trust the source.","Native plugin",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
     ClosedGame();
     if(library.Pending||!c.Ready)throw new IOException("Finish the previous session and verify the game build first.");
     NativeMods.SaveLocal(app,plugin);
     ShowPage("Garage");
     if(!library.Extras.Contains(plugin.Key)&&Yes("Imported "+plugin.Name+". Enable it for your next launch?\n\nChoose No to leave it disabled in Garage."))SelectMod(plugin.Key,true);
     return;
    }
    try{ClosedGame();pack.Install(library);}
    catch(Exception ex){report.Error("Installation",ex.Message);ShowImportCheck(report,true);return;}
   }
   library.Scan();filter="Parked";query="";ShowPage("Library");foot.Text="Imported into Parked. Choose Enable for your next launch.";
  });
 }
 void Packs(){
  Head("Mod packs","Build a shareable ZIP from your local mods or add a pack you already made.",Btn("Browse packs ↗",()=>Open(Issues+"?q="+Uri.EscapeDataString("is:issue in:title \"[Mod Pack]\""))),Btn("Add ZIP",AddZip),Btn("Build pack",BuildPack,true,"\uE710"));
  var top=Stack();top.Children.Add(T("Your packs",20,fg,true));top.Children.Add(T("Import to Parked, share on GitHub or copy the ZIP to another site.",14,dim,false,6));
  main.Children.Add(Box(Row(top,Btn("Open folder",()=>{Directory.CreateDirectory(Shelf);Folder(Shelf);},false,"\uE8B7")),card,20,20));
  var files=Directory.Exists(Shelf)?Directory.GetFiles(Shelf,"*.zip").OrderByDescending(File.GetLastWriteTimeUtc).ToArray():new string[0];
  if(files.Length==0){
   var empty=Stack();empty.Children.Add(T("Start with a downloaded mod",19,fg,true));empty.Children.Add(T("Select a ZIP from Nexus Mods or drop it here. Extract 7z and RAR files first.",14,dim,false,7));
   main.Children.Add(Box(Row(empty,Btn("Import mod",Import,true,"\uE896"))));
  }
  foreach(var path in files){
   var file=new FileInfo(path);
   main.Children.Add(Box(Row(Pair(GetFileNameWithoutExtension(path),file.LastWriteTime.ToString("d")+"    /    "+(file.Length/1048576d).ToString("0.##")+" MB"),
    Buttons(Btn("Review",()=>Review(path)),Btn("Import",()=>ImportFile(path)),Btn("Upload",()=>Share(path),true,"\uE898")))));
  }
  main.Children.Add(T("Community uploads",18,fg,true,24));
  var note=T("Share a ZIP in a public GitHub post or upload it to your own GitHub Releases. Only share files you have permission to distribute. Review each archive for personal files first.",14,dim,false,8);note.TextWrapping=TextWrapping.Wrap;main.Children.Add(note);
 }
 void Review(string path)=>ImportFile(path,true);
 void AddZip(){
  var dlg=new Microsoft.Win32.OpenFileDialog{Filter="Content mod packs|*.zip"};
  if(dlg.ShowDialog(this)!=true)return;
  var path=dlg.FileName;
  Work("Checking archive",async ()=>{
   var report=new ImportCheck(GetFileName(path));
   using(var pack=new Pack(app,report)){
    await Task.Run(()=>report.Check(pack,path,null,false));
    if(report.Blocked){ShowImportCheck(report,true);return;}
    var title=Regex.Replace(GetFileNameWithoutExtension(path),@"[^A-Za-z0-9 _.-]","_").Trim(' ','.','-','_');
    if(title.Length>56)title=title.Substring(0,56).TrimEnd(' ','.');
    if(title.Length==0)title="Pack";
    if(File.Exists(Combine(Shelf,title+".zip")))title+=" "+DateTime.Now.ToString("HHmmss");
    title=Pack.SafeName(title);
    if(!Yes("Add "+title+" to Your packs?\n\n"+pack.Summary+"\n\nThis creates a new ZIP of the mod folders only. Files outside those folders are excluded. Your original stays unchanged."))return;
    await Task.Run(()=>pack.Save(Shelf,title));
   }
   ShowPage("Packs");
  });
 }
 void BuildPack(){
  RequireLibrary();lib.Scan();main.Children.Clear();scroll.ScrollToTop();
  Head("Build a pack","Choose selected or parked content. Workshop, remote downloads and 8-player mod are excluded.",Btn("Cancel",()=>ShowPage("Packs")));
  var title=Input("");main.Children.Add(T("Pack name",14,dim,false,20));
  var choices=new Dictionary<CheckBox,Mod>();
  var create=Btn("Create ZIP",()=>{
   var selected=choices.Where(x=>x.Key.IsChecked==true).Select(x=>x.Value).ToArray();
   if(selected.Length==0)throw new IOException("Choose at least one mod.");
   var name=Pack.SafeName(title.Text.Trim());
   if(!Yes("Include all files from "+selected.Length+" selected mod folder(s)?\n\nCheck the folders for private files. Keep all required credits and licenses. This creates a local ZIP only."))return;
   Work("Building pack",async ()=>{
    await Task.Run(()=>{using(var pack=new Pack(app)){foreach(var item in selected)pack.AddFolder(item.path);pack.Save(Shelf,name);}});
    ShowPage("Packs");foot.Text="Created "+name+".zip";
   });
  },true);
  main.Children.Add(Row(title,create));
  foreach(var m in lib.mods.Where(x=>x.local).OrderBy(x=>x.name)){
   var check=new CheckBox{Content=Pair(m.name,m.source+"   /   "+m.id+"   /   v"+m.version),VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   choices.Add(check,m);main.Children.Add(Box(Row(check,Btn("Folder",()=>Folder(m.path))),card,14,10));
  }
  if(choices.Count==0)main.Children.Add(Box(Row(Pair("No local mods yet","Import your content from a ZIP or mod.toml first."),Btn("Import mod",Import))));
 }
 void Share(string path){
  Pack.SafeName(GetFileNameWithoutExtension(path));
  main.Children.Clear();scroll.ScrollToTop();
  Head("Upload pack",GetFileName(path)+"   /   "+(new FileInfo(path).Length/1048576d).ToString("0.##")+" MB",Btn("Back",()=>ShowPage("Packs")));
  main.Children.Add(Box(Row(Pair("Review your files","Open the ZIP and check every file before publishing."),Btn("Open ZIP",()=>Open(path)))));
  main.Children.Add(Box(Row(Pair("Community post","Sign in on GitHub. Attach a ZIP up to 25 MB or paste a download link, then submit."),Btn("Start post ↗",()=>Post(path,""),true))));
  main.Children.Add(Box(Row(Pair("Upload to GitHub Releases","Requires GitHub CLI. Publish to your own public pitstop-packs repository and copy the link."),Btn("Upload ZIP",()=>Publish(path),true))));
  var text=T("Both options are public. Confirm that you may redistribute every included file. Only the ZIP you selected will be shared. The launcher’s own release feed stays separate.",14,dim,false,16);text.TextWrapping=TextWrapping.Wrap;main.Children.Add(text);
 }
 void Post(string path,string link){
  if(link==""&&!Yes("Open a public GitHub post draft for "+GetFileName(path)+"?\n\nDrag the ZIP from Explorer into the draft, or paste a download link for larger packs. Review it before submitting."))return;
  var title="[Mod Pack] "+GetFileNameWithoutExtension(path);
  var body="## Description\nDescribe the pack and list any dependencies here.\n\n## Download\n"+(link==""?"Attach your ZIP or paste a download link here.":link)+"\n\n## Credits and permissions\nList the authors and redistribution permissions here.";
  if(link=="")Process.Start("explorer.exe","/select,\""+path+"\"");
  Open(Issues+"/new?title="+Uri.EscapeDataString(title)+"&body="+Uri.EscapeDataString(body));
 }
 static async Task<string> Gh(string args){
  var exe=Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"GitHub CLI","gh.exe");
  if(!File.Exists(exe))throw new IOException("Install GitHub CLI and sign in with gh auth login, or use Start post.");
  var start=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=GetTempPath()};
  start.EnvironmentVariables["GH_PROMPT_DISABLED"]="1";start.EnvironmentVariables["GH_HOST"]="github.com";
  using(var process=Process.Start(start)){
   var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();
   await Task.WhenAll(stdout,stderr);await Task.Run(()=>process.WaitForExit());
   if(process.ExitCode!=0)throw new IOException("GitHub CLI failed. Check gh auth status and repository permissions.\n"+stderr.Result);
   return stdout.Result.Trim();
  }
 }
 static string Destination(string login){
  if(!Regex.IsMatch(login,@"\A[A-Za-z0-9][A-Za-z0-9-]{0,38}\z"))throw new IOException("Unexpected GitHub username.");
  return login+"/pitstop-packs";
 }
 void Publish(string path){
  Work("Preparing GitHub upload",async ()=>{
   var repo=Destination(await Gh("api user --jq .login"));
   var state=await Gh("api --paginate \"user/repos?affiliation=owner&per_page=100\" --jq \".[] | select((.name | ascii_downcase) == \\\"pitstop-packs\\\") | .visibility\"");
   if(state!=""&&state!="public")throw new IOException("Your existing pitstop-packs repository is not public. No changes made.");
   bool create=state!="public";
   using(var held=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read))
   using(var pack=new Pack(app)){
    await Task.Run(()=>pack.ReadZip(path));
    if(!Yes((create?"Create a public GitHub repository and upload to ":"Upload publicly to ")+repo+"?\n\n"+GetFileName(path)+"\n"+pack.Summary+"\n\nThis publishes the entire ZIP. Confirm you reviewed all files and have permission to share them."))return;
    if(create)await Gh("repo create "+repo+" --public --add-readme --description \"Dirt Town mod packs\"");
    var tag="pack-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6);
    var name=Pack.SafeName(GetFileNameWithoutExtension(path));
    await Gh("release create "+tag+" \""+path+"\" --repo "+repo+" --title \""+name+"\" --notes \"Dirt Town content pack for Dirt Town Mod Launcher.\"");
    var url="https://github.com/"+repo+"/releases/tag/"+tag;
    Copy(url);if(Yes("Published. Release link copied.\n\n"+url+"\n\nOpen a community post draft with the link?"))Post(path,url);
   }
  });
 }
}
