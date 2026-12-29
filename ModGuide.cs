using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class Pit {
 public const string NativeManifest=@"name = ""WorldLedger""
version = ""1.0""
loader = ""4.1.7""
game = [""8bc760ee0dcf""]
enabled = true
needs = [""WorldLedger.dll""]";
 public const string NativeGuide=@"WorldLedger.zip
└─ mods/
   └─ WorldLedger/
      ├─ mod.toml
      └─ WorldLedger.dll

Example mod.toml

"+NativeManifest+@"

Use the author's real metadata and event declarations. The plugin must actually support Dirt Town Mod Loader 4.1.7, Windows x64 and Steam build 27535554. Changing a version string cannot make an incompatible plugin work.

Package one self-contained DLL (up to 8 MiB) beside mod.toml (up to 64 KiB). Use simple folder and DLL names with letters, digits, underscores or hyphens. Use a quoted numeric version such as ""1.0"". List the exact DLL filename in needs. Extra files, installers and version.dll are not installed.

Close the game. Choose Library → Check mod, then Import mod. Select the ZIP or the extracted plugin's mod.toml. Confirm only if you trust the author. Choose whether to enable it in Garage. Check Logs → Mod loader after playing.";
 const string ContentGuide=@"MyTruck.zip
└─ MyTruck/
   ├─ mod.toml
   └─ truck.toml

Example mod.toml

format = 2
id = ""my_truck""
name = ""My Truck""
author = ""Your name""
version = 1

[[item]]
id = ""my_truck_vehicle""
file = ""truck.toml""

Include the actual game data in truck.toml and any assets it references. The manifest alone is not a vehicle. Keep the mod ID unique. List dependencies in [[requires]] sections with id and min_version.

Keep multiple mods in sibling folders. No nested ZIPs, DLLs or installers. The limits are 100 mods, 12,000 entries and 1 GiB expanded. Choose Library → Check mod, then Import mod. Enable from Parked.";
 void ModGuide(){
  var dialog=new Window{Owner=this,Title="Mod format guide",Background=B(bg),FontFamily=FontFamily,
   Width=Math.Min(740,SystemParameters.WorkArea.Width),Height=Math.Min(765,SystemParameters.WorkArea.Height),
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
  dialog.Content=GuidePanel(()=>dialog.Close());
  dialog.ShowDialog();
 }
 FrameworkElement GuidePanel(Action close){
  var layout=new DockPanel{Margin=new Thickness(22)};
  var top=Stack();top.Children.Add(T("Mod format guide",25,fg,true));
  top.Children.Add(T("Example layouts  /  Keep the original mod files and check your ZIP before importing.",13,dim,false,5));
  var tabs=Stack(true);tabs.Margin=new Thickness(-7,15,0,12);top.Children.Add(tabs);
  DockPanel.SetDock(top,Dock.Top);layout.Children.Add(top);
  var text=Input("");text.IsReadOnly=true;text.FontFamily=new FontFamily("Consolas");text.FontSize=14;
  text.TextWrapping=TextWrapping.Wrap;text.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;text.VerticalContentAlignment=VerticalAlignment.Top;
  var copied=T("",13,mint,true);
  var bottom=Buttons(copied,Btn("Copy guide",()=>{Copy(text.Text);copied.Text="Copied";},true),Btn("Close",close));
  bottom.HorizontalAlignment=HorizontalAlignment.Right;bottom.Margin=new Thickness(0,12,0,0);
  DockPanel.SetDock(bottom,Dock.Bottom);layout.Children.Add(bottom);layout.Children.Add(text);
  void Choose(bool native){
   tabs.Children.Clear();
   tabs.Children.Add(Btn("Native DLL",()=>Choose(true),native));
   tabs.Children.Add(Btn("Content mod",()=>Choose(false),!native));
   text.Text=native?NativeGuide:ContentGuide;text.ScrollToHome();copied.Text="";
  }
  Choose(true);return layout;
 }
}
