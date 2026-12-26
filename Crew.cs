// Big Crew 1.1.0 by aprismx, MIT
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyProduct("Pitstop")]
[assembly: AssemblyCompany("aprismx")]

class Crew {
    public const string GameHash="9F02CD8C62056B51927AFB3ED1F094F2FFA8D0E5589C74083D604A2231CC906C";
    public const string Legacy="8993834D2E8FD76F67BB603CAC322BCFF6BE6C79F72BA6D6A9E5ABD602674658";
    public static string Logs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Big Crew");
    public static readonly byte[] Payload=Resource();
    public static readonly string Current=Hash(new MemoryStream(Payload));
    public string Root,Game,Proxy,Plugin,Build="Unknown",State="Choose folder",Hint="",Code="Unavailable";
    public bool Ready,Live,Busy,Managed;
    string lastReport;
    public Crew(string dir) {
        Root=Path.GetFullPath(dir);
        Game=Path.Combine(Root,"dirttown.exe");
        Proxy=Path.Combine(Root,"version.dll");
        Plugin=Path.Combine(Root,@"mods\big-crew\BigCrew.dll");
    }
    static byte[] Resource() {
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("BigCrew.dll"))
        using(var output=new MemoryStream()){stream.CopyTo(output);return output.ToArray();}
    }
    static string Hash(Stream stream) {
        using(stream) using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }
    public static string Digest(string path) {return Hash(File.OpenRead(path));}
    public static void Log(string message) {
        try {
            Directory.CreateDirectory(Logs);
            string path=Path.Combine(Logs,"Installer.log");
            if(new FileInfo(path).Exists && new FileInfo(path).Length>1048576) File.WriteAllText(path,"");
            File.AppendAllText(path,DateTime.Now.ToString("s")+"  1.1.0  "+message+Environment.NewLine);
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
    public static string Discover() {
        foreach(string root in new[]{
            Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string,
            Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath",null) as string,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam")}) {
            if(String.IsNullOrEmpty(root))continue;
            string config=Path.Combine(root,@"steamapps\libraryfolders.vdf");
            string paths=File.Exists(config)?File.ReadAllText(config):"";
            foreach(string library in new[]{root}.Concat(Regex.Matches(paths,"\"path\"\\s+\"([^\"]+)\"").Cast<Match>().Select(m=>m.Groups[1].Value.Replace(@"\\",@"\")))) {
                string dir=Path.Combine(library,@"steamapps\common\Dirt Town");
                if(File.Exists(Path.Combine(dir,"dirttown.exe")))return dir;
            }
        }
        return null;
    }
    public static string Signal(Process p) {
        return @"Local\BigCrew.1.1.0."+p.Id+"."+p.StartTime.ToUniversalTime().ToFileTimeUtc().ToString("x16");
    }
    public static bool Signaled(Process p) {
        EventWaitHandle ev;
        if(!EventWaitHandle.TryOpenExisting(Signal(p),out ev)) return false;
        using(ev) return ev.WaitOne(0) && !p.HasExited;
    }
    static bool Owned(string hash) {return hash==Current || hash==Legacy;}
    static bool Exists(string path) {
        try {
            var attr=File.GetAttributes(path);
            if((attr & FileAttributes.ReparsePoint)!=0) throw new IOException("Linked path left untouched: "+path);
            return true;
        } catch(FileNotFoundException){return false;}catch(DirectoryNotFoundException){return false;}
    }
    string Inspect(string path) {
        if(!Exists(path))return "";
        if(new FileInfo(path).Length>16777216)return "foreign";
        return Digest(path);
    }
    #if TESTS
    public static Process[] TestProcesses=new Process[0];
    #endif
    public void Check() {
        Live=Ready=Busy=false; Code="Unavailable";Build="Unknown";State="Unchecked";Hint="";
        if(!Exists(Root)||!Exists(Game))throw new IOException("Choose the folder containing dirttown.exe.");
        string hash=Digest(Game);
        Ready=hash==GameHash;
        Build=Ready?"27535554":"Unrecognized";
        string manifest=Path.Combine(Root,@"..\..\appmanifest_5275590.acf");
        if(File.Exists(manifest)) {
            var m=Regex.Match(File.ReadAllText(manifest),"\"buildid\"\\s+\"(\\d+)\"");
            if(m.Success) {Build=m.Groups[1].Value; Ready &= Build=="27535554";}
        }
        Exists(Path.Combine(Root,"mods")); Exists(Path.GetDirectoryName(Plugin));
        string a=Inspect(Proxy),b=Inspect(Plugin);
        bool conflict=Directory.Exists(Path.Combine(Root,@"mods\eight-players"));
        Managed=Owned(a)||Owned(b);
        bool current=a==Current||b==Current;
        bool external=false;
        bool duplicate=Owned(a)&&Owned(b);
        bool session=false,here=false;
        #if TESTS
        var processes=TestProcesses;
        #else
        var processes=Process.GetProcessesByName("dirttown");
        #endif
        foreach(var p in processes) using(p) {
            Busy=true;
            try {
                if(!String.Equals(p.MainModule.FileName,Game,StringComparison.OrdinalIgnoreCase))continue;
                here=true;
                if(Ready && Signaled(p)) {
                    foreach(ProcessModule mod in p.Modules)
                        if(String.Equals(mod.ModuleName,"BigCrew.dll",StringComparison.OrdinalIgnoreCase)
                            || String.Equals(mod.FileName,Proxy,StringComparison.OrdinalIgnoreCase)) {
                            if(Inspect(mod.FileName)!=Current || p.HasExited)continue;
                            session=true;
                            external=!String.Equals(mod.FileName,Proxy,StringComparison.OrdinalIgnoreCase)
                                && !String.Equals(mod.FileName,Plugin,StringComparison.OrdinalIgnoreCase);
                            break;
                        }
                }
            } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception ex) {Log(ex.Message);}
        }
        if(!Ready){State="Build mismatch";Hint="This release supports build 27535554 only. Check Steam updates and verify game files.";}
        else if(duplicate || conflict){State="Mod conflict"; Hint=duplicate?"Two copies of Big Crew found. Remove both before reinstalling.":"Remove mods\\eight-players before using Big Crew.";}
        else if(current || session) {
            Code=Build+" / "+Current.Substring(0,12);
            Live=session;
            State=Live?"ACTIVE":here?"Not confirmed":"Installed";
            Hint=external?"Verified a loader-managed copy. Use your loader to update or remove it.":Live?"All three player limits applied in this session. Compare group codes with your crew.":
                here?"No live confirmation. Reach the main menu, then check again or open the logs.":"Start Dirt Town and reach the main menu to verify this session.";
        } else if(Owned(a)||Owned(b)){State="Update available";Hint="Found Big Crew 1.0.0. Close the game to upgrade in place.";}
        else if(b!=""){State="Mod conflict";Hint="Unrecognized BigCrew.dll in mods\\big-crew. Review it before installing.";}
        else if(a!=""){State="Existing DLL";Hint="Another version.dll is present. Export BigCrew.dll if your loader supports native plugins.";}
        else {State="Ready to install";Hint="Back up your saves and close Dirt Town. Every player needs the same build.";}
        string report=String.Format("Folder={0} build={1} game={2} version.dll={3} plugin={4} running={5} state={6}",Root,Build,hash,a,b,Busy,State);
        if(report!=lastReport){Log(report);lastReport=report;}
    }

    public static void WriteVerified(string path,string previous) {
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        string backup=temp+".bak";
        try {
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                f.Write(Payload,0,Payload.Length);f.Flush(true);
            }
            if(Digest(temp)!=Current)throw new IOException("Staged file failed verification.");
            if(previous=="") File.Move(temp,path);
            else {
                if(!Owned(previous)||!Exists(path)||Digest(path)!=previous)throw new IOException("Target changed or belongs to another mod.");
                File.Replace(temp,path,backup);
            }
            if(Digest(path)!=Current) {
                if(File.Exists(backup))File.Replace(backup,path,null);
                throw new IOException("Installed file failed verification.");
            }
            if(File.Exists(backup))File.Delete(backup);
            Log("Verified "+path+" SHA256="+Current);
        } finally {if(File.Exists(temp))File.Delete(temp);}
    }
    public void Change(bool remove) {
        Check();
        if(Busy)throw new IOException("Close all Dirt Town windows first.");
        string a=Inspect(Proxy),b=Inspect(Plugin);
        if(remove) {
            if(!Owned(a)&&!Owned(b))throw new IOException("No recognized Big Crew file to remove.");
            foreach(string path in new[]{Proxy,Plugin}) if(Owned(Inspect(path))){
                File.Delete(path); Log("Removed "+path);
            }
            return;
        }
        if(!Ready || State=="Mod conflict")throw new IOException(Hint);
        if(!Owned(b) && a=="" && b!="")throw new IOException("An unrecognized BigCrew.dll already exists. Check your loader first.");
        if(Owned(b))WriteVerified(Plugin,b);
        else if(a=="" || Owned(a))WriteVerified(Proxy,a);
        else throw new IOException("Existing version.dll preserved. Use Export DLL for a compatible loader.");
    }
}




