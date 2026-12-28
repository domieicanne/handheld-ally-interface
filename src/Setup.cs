// The setup of the Handheld Ally Interface: a light taskbar, a light file explorer and GameHub in place of Windows' own.
// It asks nothing. One page says what changes, then everything is installed as one app with one entry in the list of apps.
// Everything needed is inside payload.zip, except G-Helper and what it needs: those come fresh from their official pages.
//   /yes                                        starts without the page
//   /test <folder> [/profile <C:\Users\name>]   writes into that folder only and installs nothing
// "My own settings.zip" next to the setup (made by save-own-settings.ps1) brings one person's GameHub list, pins and settings back.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Setup
{
    static string test, profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), work;
    static string games = @"C:\Games", roaming = Pc.Roaming, shared = Pc.Shared;
    static Steps w;
    static bool own; // "My own settings.zip" is here

    [STAThread]
    static int Main(string[] a)
    {
        Application.EnableVisualStyles();
        for (int i = 0; i + 1 < a.Length; i++) { if (a[i] == "/test") test = a[i + 1]; if (a[i] == "/profile") profile = a[i + 1]; }
        if (test != null) { games = test + @"\Games"; roaming = test + @"\Roaming"; shared = test + @"\Shared"; Directory.CreateDirectory(test); Pc.LogFile = test + @"\log.txt"; }
        File.Delete(Pc.LogFile);
        if (a.Contains("/offline")) WebRequest.DefaultWebProxy = new WebProxy("127.0.0.1", 9); // for testing
        bool first;
        using (new Mutex(true, "Local\\MyTaskbarSetup" + (test ?? "").GetHashCode(), out first))
        {
            if (!first) return 0;
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)(3072 | 12288); // TLS 1.2 and 1.3
            own = File.Exists(OwnFile);
            if (test == null && !a.Contains("/yes")) using (var n = new Notice(IsAsus(), own)) if (n.ShowDialog() != DialogResult.OK) return 0;
            w = new Steps(Pc.Name);
            w.Work = Go;
            if (test != null) w.Shown += (s, e) => { var t = new System.Windows.Forms.Timer { Interval = 500 }; t.Tick += (x, y) => { if (File.Exists(test + @"\done.txt")) w.Close(); }; t.Start(); };
            Application.Run(w);
            return w.Problems;
        }
    }

    static void Go()
    {
        w.Step("Checking this PC");
        if (!Environment.Is64BitOperatingSystem || Environment.OSVersion.Version.Build < 22000) { w.Done(false, "this setup is made for 64-bit Windows 11"); w.Finish("Nothing was changed", "", false); return; }
        work = Path.Combine(Path.GetTempPath(), "MyTaskbar-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        try
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
            using (var z = new ZipArchive(s)) z.ExtractToDirectory(work);
            w.Done(true, "");
            if (own) OwnSettings();
            Files();
            Hub();
            Rusty();
            Taskbar();
            SignIn();
            if (IsAsus()) GHelper();
            Entry();
            ExplorerOff();
            if (test == null) // the sign-in tasks must all be on, whatever happened in between
                foreach (string t in new[] { "topbar", "reshell", "Open startup apps" }) if (Pc.TaskExists(t)) Pc.TaskOn(t, true);
        }
        finally { try { Directory.Delete(work, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        if (w.Problems == 0) w.Finish("All done", "Restart once to finish. GameHub opens about 1 minute after you sign in.\n\nUninstalling is the only way to turn it back: start \"Back to Normal Windows\" in " + Pc.Switch + ", or remove \"" + Pc.Name + "\" with any uninstaller app.", true);
        else w.Finish("Almost done", "Look at the lines with ✗. You can run this setup again at any time.\nDetails: " + Pc.LogFile, true);
        if (test != null) { File.Copy(Pc.LogFile, test + @"\done.txt", true); }
    }

    // ---------- files ----------
    static string OwnFile { get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "My own settings.zip"); } }
    // Lists, pictures and settings only: a program in there is never taken.
    static void OwnSettings()
    {
        w.Step("Your own list and settings");
        var kinds = new[] { ".ini", ".txt", ".toml", ".json", ".png", ".lnk" };
        string root = Path.GetFullPath(work) + "\\";
        using (var z = ZipFile.OpenRead(OwnFile))
            foreach (var e in z.Entries)
            {
                string to = Path.GetFullPath(root + e.FullName);
                if (e.Name == "" || !to.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !kinds.Contains(Path.GetExtension(to).ToLowerInvariant())) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                e.ExtractToFile(to, true);
            }
        w.Done(true, "");
    }
    static void Tree(string from, string to, bool replace)
    {
        if (!Directory.Exists(from)) return;
        foreach (string f in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            string t = to + f.Substring(from.Length);
            Directory.CreateDirectory(Path.GetDirectoryName(t));
            if (replace || !File.Exists(t)) File.Copy(f, t, true);
        }
    }
    static string Hash(string f) { using (var h = SHA256.Create()) using (var s = File.OpenRead(f)) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", ""); }
    static bool Same(string a, string b) { return File.Exists(a) && File.Exists(b) && Hash(a) == Hash(b); }

    // Saved settings name the folders of the user they were saved from; point them at the user of this PC.
    static string SavedFrom { get { return File.ReadAllText(work + @"\saved-from.txt").Trim(); } }
    static void OwnPaths(string file)
    {
        if (SavedFrom.Equals(profile, StringComparison.OrdinalIgnoreCase)) return;
        string t = File.ReadAllText(file, Pc.Utf8);
        File.WriteAllText(file, Regex.Replace(t, Regex.Escape(SavedFrom) + "(?=[\\\\/\"'\\r\\n]|$)", profile.Replace("$", "$$"), RegexOptions.IgnoreCase), Pc.Utf8);
    }
    static void Shortcut(string lnk, string target, string about)
    {
        dynamic s = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"))).CreateShortcut(lnk);
        if (target == null) { string t = s.TargetPath; if (!t.StartsWith(SavedFrom + "\\", StringComparison.OrdinalIgnoreCase)) return; target = profile + t.Substring(SavedFrom.Length); }
        s.TargetPath = target; s.WorkingDirectory = Path.GetDirectoryName(target);
        if (about != null) s.Description = about;
        s.Save();
    }
    // Starts a program with the normal rights of the user, not with this setup's administrator rights.
    static void StartAsUser(string exe, string args)
    {
        string name = "Handheld Ally start "+ Guid.NewGuid().ToString("N").Substring(0, 8);
        if (Pc.MakeTask(name, exe, args, false, null, "Used once by the setup", false)) { Pc.StartTask(name); Thread.Sleep(700); Pc.Run(Pc.Sys + "schtasks.exe", "/delete /tn \"" + name + "\" /f", 20); }
    }

    // ---------- the parts ----------
    static void Files()
    {
        w.Step("The way back to normal Windows");
        if (test == null) { Pc.Stop("BarIcons"); Thread.Sleep(500); }
        string sw = games + @"\Explorer switch", start = sw + @"\Startup apps";
        bool had = Directory.Exists(start);
        // uninstalling is the one way back now: the switches of older versions go
        foreach (string f in new[] { "Turn Explorer ON.bat", "Turn Explorer off.bat" }) if (File.Exists(sw + "\\" + f)) File.Delete(sw + "\\" + f);
        Tree(work + @"\switch", sw, true);
        Directory.CreateDirectory(start);
        if (!had && own) { Tree(work + @"\startup", start, true); foreach (string l in Directory.GetFiles(start, "*.lnk")) Shortcut(l, null, null); }
        // the taskbar shows the logo and opens GameHub itself now: the small helper of older versions goes
        foreach (string l in new[] { start + @"\Bar icons.lnk", test == null ? Environment.GetFolderPath(Environment.SpecialFolder.Startup) + @"\Bar icons.lnk" : start + @"\Bar icons.lnk" }) File.Delete(l);
        foreach (string f in new[] { "BarIcons.exe", "Open GameHub.exe" }) if (File.Exists(sw + @"\Bar icons\" + f)) File.Delete(sw + @"\Bar icons\" + f);

        if (Directory.Exists(sw + @"\Bar icons") && !Directory.EnumerateFileSystemEntries(sw + @"\Bar icons").Any()) Directory.Delete(sw + @"\Bar icons");
        if (!File.Exists(start + @"\GameHub.lnk")) Shortcut(start + @"\GameHub.lnk", Pc.Hub + @"\GameHub.exe", null);
        if (test == null) File.Delete(Environment.GetFolderPath(Environment.SpecialFolder.Programs) + @"\Back to Normal Windows.lnk"); // older versions: one entry is enough
        w.Done(true, "");
    }

    static void Hub()
    {
        w.Step("GameHub");
        if (test == null) { Pc.Stop("GameHub"); Thread.Sleep(500); }
        string hub = games + @"\gamehub laucher", ini = hub + @"\launcher-data.ini";
        if (test == null) Added("GameHub", !File.Exists(hub + @"\GameHub.exe"));
        bool fresh = !File.Exists(ini);
        Directory.CreateDirectory(hub);
        File.Copy(work + @"\hub\GameHub.exe", hub + @"\GameHub.exe", true);
        Tree(work + @"\hub", hub, false); // an existing list is newer than the one in here: it stays
        if (fresh && !own) File.WriteAllText(ini, File.ReadAllText(ini, Pc.Utf8).Replace("%DOWNLOADS%", profile + @"\Downloads")
            .Replace("%DOCUMENTS%", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)).Replace("%PICTURES%", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)), Pc.Utf8);
        else if (fresh) OwnPaths(ini);
        Pc.SetLine(ini, "start_with_windows", "1");
        // programs that are not here yet get "Get app.exe" behind their icon: it opens their official page (a new list starts with folders only)
        int icons = !own ? 0 : Pc.Run(games + @"\Explorer switch\Get app.exe", "--refresh" + (test == null ? "" : " \"" + ini + "\" \"" + test + "\\icons.txt\""), 60);
        w.Done(true, icons == 0 ? "" : "but icons of missing apps were not checked, run this setup again later for that");
    }

    static void SignIn()
    {
        if (test != null) return;
        w.Step("Starting GameHub, now and at every sign-in");
        // Without Explorer nothing reads Windows' own startup list, so this task opens the shortcuts in "Startup apps".
        Pc.MakeTask("Open startup apps", Pc.Sys + "cmd.exe", "/c \"\"" + Pc.Switch + "\\Open startup apps.bat\"\"", false, "PT1M", "Opens the shortcuts in C:\\Games\\Explorer switch\\Startup apps 60 seconds after sign-in.", false);
        StartAsUser(Pc.Hub + @"\GameHub.exe", "");
        bool ok = Pc.Wait(() => Pc.Running("GameHub"), 20);
        w.Done(ok, ok ? "" : "it did not start");
    }

    // The light file explorer: one file beside the taskbar. It runs only while one of its windows is open.
    static void Rusty()
    {
        w.Step("The file explorer");
        string dir = test == null ? Path.GetDirectoryName(Pc.Rusty) : test + @"\topbar", set = roaming + @"\rustyfiles\settings.toml";
        bool had = File.Exists(set);
        if (test == null)
        {
            if (Pc.TaskExists(Pc.RustyTask)) Pc.Run(Pc.Sys + "schtasks.exe", "/delete /tn \"" + Pc.RustyTask + "\" /f", 20); // the full rustyfiles stayed in memory from sign-in
            Pc.Stop("rustyfiles"); Thread.Sleep(500);
        }
        Tree(work + @"\explorer", dir, true);
        if (own && !had) { Tree(work + @"\rusty", roaming + @"\rustyfiles", true); OwnPaths(set); }
        foreach (string k in new[] { "catch_explorer_windows", "run_in_background", "directlook_enabled" }) Pc.SetLine(set, k, "false");
        if (test != null) { w.Done(true, "test"); return; }
        // A virus scanner checks a new program at its first start, for up to half a minute. That happens here, not at the first folder.
        w.Say("(its first start takes a while)");
        Pc.Run(Pc.Rusty, "--register", 90);
        if (!Pc.FoldersOpenInRusty())
        {
            string q = "\"" + Pc.Rusty + "\"";
            string[] cmd = { q + " \"%1\"", q + " \"%1\"", q + " \"shell:MyComputerFolder\"", q, q + " \"shell:RecycleBinFolder\"" };
            for (int i = 0; i < cmd.Length; i++)
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + Pc.FolderKeys[i])) { k.SetValue("", cmd[i]); k.SetValue("DelegateExecute", ""); }
        }
        bool ok = File.Exists(Pc.Rusty) && Pc.FoldersOpenInRusty();
        w.Done(ok, ok ? "" : "folders do not open in it yet, run this setup again");
    }

    static void Taskbar()
    {
        w.Step("The taskbar");
        string dir = test == null ? Path.GetDirectoryName(Pc.Bar) : test + @"\topbar";
        if (test == null) { Pc.Stop("reshell"); Pc.Stop("topbar"); Thread.Sleep(500); }
        Tree(work + @"\bar", dir, true);
        if (test == null) Tree(work + @"\cleaner", Environment.GetEnvironmentVariable("ProgramFiles") + @"\rtaskmgr", true); // the menu's disk cleaner
        Tree(work + @"\look", roaming, true);
        Tree(work + @"\look-shared", shared + @"\WinRust", true);
        Tree(work + @"\used", roaming, false); // one person's pins and most-used list: only where there are none yet
        File.Delete(roaming + @"\topbar-start-program.txt"); // older versions opened GameHub through a helper named in it
        if (test != null) { w.Done(true, "test"); return; }
        if (Pc.TaskExists("WinRust-update")) Pc.TaskOn("WinRust-update", false); // its updates would bring the full taskbar back
        Pc.MakeTask("topbar", Pc.Bar, "", true, null, "The taskbar", false);
        Pc.MakeTask("reshell", dir + @"\reshell.exe", "", false, null, "Starts the taskbar again if it ever stops", false);
        Pc.StartTask("topbar"); Pc.StartTask("reshell");
        bool ok = Pc.Wait(() => Pc.Running("topbar"), 20);
        w.Done(ok, ok ? "" : "it did not start");
    }

    // One entry in the list of installed apps stands for all of it. It remembers which apps the setup itself added:
    // uninstalling removes those, and leaves the ones that were on the PC before.
    static void Added(string app, bool isNew)
    {
        using (var k = Pc.Machine.CreateSubKey(Pc.Entry)) if (k.GetValue("Added " + app) == null) k.SetValue("Added " + app, isNew ? 1 : 0);
    }
    static void Entry()
    {
        if (test != null) return;
        w.Step("One entry in the list of apps");
        string exe = Pc.Switch + @"\Back to Normal Windows.exe";
        long size = new[] { Pc.Bar, Pc.Rusty, Path.GetDirectoryName(Pc.Bar) + @"\reshell.exe", Pc.Hub + @"\GameHub.exe", exe }.Where(File.Exists).Sum(f => new FileInfo(f).Length);
        using (var k = Pc.Machine.CreateSubKey(Pc.Entry))
        {
            k.SetValue("DisplayName", Pc.Name); k.SetValue("DisplayVersion", "2.0"); k.SetValue("Publisher", Pc.Name);
            k.SetValue("DisplayIcon", exe); k.SetValue("UninstallString", "\"" + exe + "\""); k.SetValue("InstallLocation", Path.GetDirectoryName(Pc.Bar));
            k.SetValue("EstimatedSize", (int)(size / 1024)); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
        }
        w.Done(File.Exists(exe), "");
    }

    // ---------- G-Helper ----------
    const string REPO = "https://github.com/seerge/g-helper/releases/latest/download/GHelper.exe", API = "https://api.github.com/repos/seerge/g-helper/releases/latest",
        NEEDS = "https://raw.githubusercontent.com/wiki/seerge/g-helper/Requirements.md";

    static HttpWebRequest Ask(string url)
    {
        var r = (HttpWebRequest)WebRequest.Create(url);
        r.UserAgent = "MyTaskbarSetup"; r.Timeout = 20000; r.ReadWriteTimeout = 30000;
        return r;
    }
    static string Text(string url) { using (var a = Ask(url).GetResponse()) using (var s = new StreamReader(a.GetResponseStream())) return s.ReadToEnd(); }
    static string Download(string url, string name)
    {
        string to = Path.Combine(work, name);
        Pc.Log("download " + url);
        using (var a = Ask(url).GetResponse())
        using (var s = a.GetResponseStream())
        using (var f = File.Create(to))
        {
            var buf = new byte[131072]; long done = 0; int n, last = -1;
            while ((n = s.Read(buf, 0, buf.Length)) > 0)
            {
                f.Write(buf, 0, n); done += n;
                int p = a.ContentLength > 0 ? (int)(done * 100 / a.ContentLength) : 0;
                if (p / 5 != last) { last = p / 5; w.Say("(" + p + "%)"); }
            }
            if (a.ContentLength > 0 && done != a.ContentLength) throw new WebException("the download of " + name + " was cut off");
        }
        return to;
    }
    // Signed, unchanged since it was signed, and by the expected company.
    static bool SignedBy(string file, string who)
    {
        bool ok = false; string by = "nobody";
        try { by = X509Certificate.CreateFromSignedFile(file).Subject; ok = Trust.Valid(file) && Regex.IsMatch(by, "(^|, )O=\"?" + Regex.Escape(who)); }
        catch (CryptographicException) { }
        Pc.Log(Path.GetFileName(file) + " signed by " + by + ", accepted: " + ok);
        return ok;
    }
    static string Link(string page, string pattern, string otherwise) { var m = Regex.Match(page, pattern); return m.Success ? m.Value : otherwise; }

    static bool IsAsus()
    {
        using (var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS")) return k != null && ((k.GetValue("SystemManufacturer") as string) ?? "").IndexOf("ASUS", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static void GHelper()
    {
        w.Step("Newest G-Helper from its official page");
        string target = games + @"\GHelper.exe", net, asus;
        if (test == null) Added("G-Helper", !File.Exists(target));
        try
        {
            string page = "";
            try { page = Text(NEEDS); } catch (WebException e) { Pc.Log("requirements page: " + e.Message); }
            net = Link(page, @"https://aka\.ms/dotnet/\d+\.\d+/windowsdesktop-runtime-win-x64\.exe", "https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe");
            asus = Link(page, @"https://dlcdnets\.asus\.com/pub/ASUS/[\w/.-]+/ASUSSystemControlInterfaceV3\.exe", "https://dlcdnets.asus.com/pub/ASUS/nb/Image/CustomComponent/ASUSSystemControlInterfaceV3/ASUSSystemControlInterfaceV3.exe");
            string version = "", want = "";
            try
            {
                string rel = Text(API);
                version = Regex.Match(rel, "\"tag_name\":\\s*\"([^\"]+)\"").Groups[1].Value;
                want = Regex.Match(rel, "\"name\":\\s*\"GHelper\\.exe\".*?\"digest\":\\s*\"sha256:([0-9a-f]{64})\"", RegexOptions.Singleline).Groups[1].Value;
            }
            catch (WebException e) { Pc.Log("release page: " + e.Message); }
            if (want != "" && File.Exists(target) && Hash(target).Equals(want, StringComparison.OrdinalIgnoreCase)) w.Done(true, version + ", already the newest");
            else
            {
                string f = Download(REPO, "GHelper.exe");
                if ((want != "" && !Hash(f).Equals(want, StringComparison.OrdinalIgnoreCase)) || !SignedBy(f, "SignPath")) { w.Done(false, "the download was not the official file, so it was not used"); return; }
                if (test == null) { Pc.Stop("GHelper"); Thread.Sleep(500); }
                File.Copy(f, target, true);
                w.Done(true, version);
            }
        }
        catch (Exception e) { if (!(e is WebException || e is IOException)) throw; Pc.Log(e.ToString()); w.Done(false, "no internet? Run this setup again later for G-Helper"); return; }

        w.Step("What G-Helper needs: .NET from Microsoft");
        try { Net(net); } catch (Exception e) { if (!(e is WebException || e is IOException)) throw; Pc.Log(e.ToString()); w.Done(false, "the download did not work, run this setup again later"); }
        w.Step("What G-Helper needs: ASUS System Control Interface");
        try
        {
            bool there = AsusDriver();
            if (there && test == null) w.Done(true, "already here");
            else
            {
                string f = Download(asus, "ASUSSystemControlInterfaceV3.exe");
                if (!SignedBy(f, "ASUSTeK")) w.Done(false, "the download was not signed by ASUS, so it was not used");
                else if (test != null) w.Done(true, "test, driver here: " + there);
                else { w.Say("(installing)"); Pc.Run(f, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART", 300); bool ok = Pc.Wait(AsusDriver, 30); w.Done(true, ok ? "" : "ready after the restart"); }
            }
        }
        catch (Exception e) { if (!(e is WebException || e is IOException)) throw; Pc.Log(e.ToString()); w.Done(false, "the download did not work, run this setup again later"); }

        Tree(work + @"\ghelper", roaming + @"\GHelper", false); // saved fan and power settings, where there are none yet
        if (test != null) return;
        string task = "GHelper_" + WindowsIdentity.GetCurrent().User.Value; // the name G-Helper itself uses for "Run on startup"
        if (!Pc.TaskExists(task)) Pc.MakeTask(task, target, "", true, "PT1S", "G-Helper Auto Start", true);
        if (!Pc.Running("GHelper")) Pc.StartTask(task);
    }

    static void Net(string link)
    {
        string major = Regex.Match(link, @"/dotnet/(\d+)\.").Groups[1].Value;
        var r = Ask(link); r.AllowAutoRedirect = false;
        string real; using (var a = r.GetResponse()) real = a.Headers["Location"] ?? link;
        Version newest; if (!Version.TryParse(Regex.Match(real, @"/(\d+\.\d+\.\d+)/").Groups[1].Value, out newest)) newest = new Version(int.Parse(major), 0, 0);
        string dir = Environment.GetEnvironmentVariable("ProgramFiles") + @"\dotnet\shared\Microsoft.WindowsDesktop.App";
        Func<Version> have = () => { Version best = null, v; if (Directory.Exists(dir)) foreach (string d in Directory.GetDirectories(dir, major + ".*")) if (Version.TryParse(Path.GetFileName(d), out v) && (best == null || v > best)) best = v; return best; };
        Version here = have();
        if (here != null && here >= newest && test == null) { w.Done(true, here + ", already the newest"); return; }
        string f = Download(link, "windowsdesktop-runtime.exe");
        if (!SignedBy(f, "Microsoft Corporation")) { w.Done(false, "the download was not signed by Microsoft, so it was not used"); return; }
        if (test != null) { w.Done(true, "test, here " + here + ", newest " + newest); return; }
        w.Say("(installing)");
        int code = Pc.Run(f, "/install /quiet /norestart", 300);
        Version after = have();
        bool ok = after != null && (code == 0 || code == 3010 || code == 1641);
        w.Done(ok, ok ? after.ToString() : "the installer ended with code " + code);
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string n, uint access, uint share, IntPtr sec, uint mode, uint flags, IntPtr t);
    static bool AsusDriver() { using (var h = CreateFile(@"\\.\ATKACPI", 0xC0000000, 3, IntPtr.Zero, 3, 0x80, IntPtr.Zero)) return !h.IsInvalid; } // the same door G-Helper knocks on

    static void ExplorerOff()
    {
        if (test != null) return;
        w.Step("Turning off Windows Explorer and Search");
        // without the taskbar and the file explorer there would be nothing left on the screen
        bool safe = Pc.Running("topbar") && File.Exists(Pc.Rusty);
        Pc.Run(Pc.Sys + "cmd.exe", "/c \"\"" + work + "\\off.bat\"" + (safe ? "" : " search") + "\"", 90);
        bool ok = !File.Exists(Pc.Win + @"\explorer.exe") && Pc.Wait(() => !Pc.Running("SearchIndexer"), 20);
        w.Done(ok && safe, !safe ? "Explorer was left on, because the taskbar is not running or the file explorer is missing" : ok ? "" : "not completely, run this setup again after a restart");
    }
}

static class Trust // Windows' own check of a program's signature
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct FileInfo_ { public int Size; public string Path; public IntPtr File, Subject; }
    [StructLayout(LayoutKind.Sequential)] struct Data { public int Size; public IntPtr Policy, Sip; public int Ui, Revocation, Union; public IntPtr File; public int State; public IntPtr StateData, Url; public int Flags, UiContext; public IntPtr Signature; }
    [DllImport("wintrust.dll")] static extern int WinVerifyTrust(IntPtr h, ref Guid action, ref Data d);
    public static bool Valid(string path)
    {
        var f = new FileInfo_ { Size = Marshal.SizeOf(typeof(FileInfo_)), Path = path };
        IntPtr p = Marshal.AllocHGlobal(f.Size);
        try
        {
            Marshal.StructureToPtr(f, p, false);
            var d = new Data { Size = Marshal.SizeOf(typeof(Data)), Ui = 2, Revocation = 0, Union = 1, File = p, State = 0, Flags = 0x10 };
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            return WinVerifyTrust(new IntPtr(-1), ref action, ref d) == 0;
        }
        finally { Marshal.DestroyStructure(p, typeof(FileInfo_)); Marshal.FreeHGlobal(p); }
    }
}
