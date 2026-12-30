// Shared by the setup and "Back to Normal Windows.exe".
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Pc
{
    public const string Switch = @"C:\Games\Explorer switch", Hub = @"C:\Games\gamehub laucher",
        Name = "Handheld Ally Interface", Entry = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\HandheldAllyInterface"; // one entry in the list of installed apps, for everything
    public static readonly string Win = Environment.GetEnvironmentVariable("SystemRoot"), Sys = Win + @"\System32\";
    public static readonly string Bar = Environment.GetEnvironmentVariable("ProgramFiles") + @"\topbar\topbar.exe";
    public static readonly string Roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    public static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static readonly string Shared = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
    public static readonly string Rusty = Path.GetDirectoryName(Bar) + @"\rustyfiles.exe"; // the light file explorer, beside the taskbar
    public static readonly string Me = Environment.UserDomainName + "\\" + Environment.UserName;
    public static string LogFile = Path.Combine(Path.GetTempPath(), "Handheld Ally Interface log.txt");
    public static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

    public static void Log(string s) { try { File.AppendAllText(LogFile, DateTime.Now.ToString("HH:mm:ss  ") + s + "\r\n"); } catch (IOException) { } }

    // Output goes to the log; -1 = still running after the time given, or a virus scanner still holds its start.
    public static int Run(string exe, string args, int seconds)
    {
        Log("> " + exe + " " + args);
        int code = -1;
        var t = new Thread(() => { try { code = RunNow(exe, args, seconds); } catch (Exception e) { Log("    " + e.Message); code = -2; } }) { IsBackground = true };
        t.Start();
        if (t.Join((seconds + 3) * 1000)) return code;
        Log("    its start is still being held, going on without it");
        return -1;
    }
    static int RunNow(string exe, string args, int seconds)
    {
        try
        {
            using (var p = new Process())
            {
                p.StartInfo = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Sys };
                p.OutputDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) Log("    " + e.Data.Trim()); };
                p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) Log("    " + e.Data.Trim()); };
                p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                if (!p.WaitForExit(seconds * 1000)) { Log("    still running"); return -1; }
                Log("    exit " + p.ExitCode);
                return p.ExitCode;
            }
        }
        catch (System.ComponentModel.Win32Exception e) { Log("    " + e.Message); return -2; }
    }
    public static bool Running(string name) { return Process.GetProcessesByName(name).Length > 0; }
    public static void Stop(string name)
    {
        foreach (var p in Process.GetProcessesByName(name))
            try { p.Kill(); p.WaitForExit(5000); } catch (System.ComponentModel.Win32Exception) { } catch (InvalidOperationException) { }
    }
    public static bool Wait(Func<bool> ok, int seconds)
    {
        for (int i = 0; i < seconds * 4; i++) { if (ok()) return true; Thread.Sleep(250); }
        return ok();
    }

    // ---- sign-in tasks ----
    public static bool TaskExists(string name) { return Run(Sys + "schtasks.exe", "/query /tn \"" + name + "\"", 20) == 0; }
    public static void TaskOn(string name, bool on) { Run(Sys + "schtasks.exe", "/change /tn \"" + name + "\" " + (on ? "/enable" : "/disable"), 20); }
    public static bool StartTask(string name) { return Run(Sys + "schtasks.exe", "/run /tn \"" + name + "\"", 20) == 0; }
    static string X(string s) { return System.Security.SecurityElement.Escape(s); }
    public static bool MakeTask(string name, string exe, string args, bool highest, string delay, string about, bool onWake)
    {
        string xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"
            + "<RegistrationInfo><Description>" + X(about) + "</Description></RegistrationInfo>"
            + "<Triggers><LogonTrigger><UserId>" + X(Me) + "</UserId>" + (delay == null ? "" : "<Delay>" + delay + "</Delay>") + "</LogonTrigger>"
            + (onWake ? "<SessionStateChangeTrigger><UserId>" + X(Me) + "</UserId><Delay>PT1S</Delay><StateChange>ConsoleConnect</StateChange></SessionStateChangeTrigger>" : "") + "</Triggers>"
            + "<Principals><Principal id=\"Author\"><UserId>" + X(WindowsIdentity.GetCurrent().User.Value) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>" + (highest ? "HighestAvailable" : "LeastPrivilege") + "</RunLevel></Principal></Principals>"
            + "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>4</Priority></Settings>"
            + "<Actions Context=\"Author\"><Exec><Command>" + X(exe) + "</Command>" + (args == "" ? "" : "<Arguments>" + X(args) + "</Arguments>") + "</Exec></Actions></Task>";
        string file = Path.Combine(Path.GetTempPath(), "task-" + Guid.NewGuid().ToString("N") + ".xml");
        File.WriteAllText(file, xml, Encoding.Unicode);
        try { if (Run(Sys + "schtasks.exe", "/create /tn \"" + name + "\" /xml \"" + file + "\" /f", 30) != 0) return false; TaskOn(name, true); return true; } // never leave it switched off
        finally { File.Delete(file); }
    }
    public static string RustyTask { get { return "rustyfiles start (" + Environment.UserName + ")"; } }

    // ---- settings files ----
    public static void SetLine(string file, string key, string value)
    {
        if (!File.Exists(file)) return;
        string t = File.ReadAllText(file, Utf8), sep = file.EndsWith(".toml") ? " = " : "=";
        string n = Regex.Replace(t, "(?m)^" + Regex.Escape(key) + @"\s*=[^\r\n]*", key + sep + value);
        if (n != t) File.WriteAllText(file, n, Utf8);
    }
    public static readonly string[] FolderKeys = { @"Folder\shell\open\command", @"Folder\shell\explore\command", @"CLSID\{20D04FE0-3AEA-1069-A2D8-08002B30309D}\shell\open\command",
        @"CLSID\{52205fd8-5dfb-447d-801a-d0b52f2e83e1}\shell\opennewwindow\command", @"CLSID\{645FF040-5081-101B-9F08-00AA002F954E}\shell\open\command" };
    // Windows asks a real folder's own class first, then "Folder". Another file manager may have put itself there: its choice stays.
    public const string RealFolder = @"Directory\shell\open\command", Archive = "rustyfiles.Archive"; // the second: the explorer's own name for zip files and the like
    static string Command(RegistryKey root, string key)
    {
        using (var k = root.OpenSubKey(@"Software\Classes\" + key)) return k == null ? null : (k.GetValue("") as string) ?? "";
    }
    static bool Has(string command, string part) { return command != null && command.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0; }
    public static bool FoldersOpenInRusty()
    {
        string real = Command(Registry.CurrentUser, RealFolder);
        return Has(Command(Registry.CurrentUser, FolderKeys[0]), Rusty) && (!Has(real, "rustyfiles") || Has(real, Rusty));
    }
    public static void OpenFoldersInRusty()
    {
        string q = "\"" + Rusty + "\"";
        string[] cmd = { q + " \"%1\"", q + " \"%1\"", q + " \"shell:MyComputerFolder\"", q, q + " \"shell:RecycleBinFolder\"" };
        for (int i = 0; i < cmd.Length; i++)
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + FolderKeys[i])) { k.SetValue("", cmd[i]); k.SetValue("DelegateExecute", ""); }
        string real = Command(Registry.CurrentUser, RealFolder);
        if (real != null ? !Has(real, "rustyfiles") : Command(Machine, RealFolder) != null) return;
        using (var s = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Directory\shell"))
        {
            string verb = (s.GetValue("") as string) ?? "";
            if (verb != "" && !verb.Equals("open", StringComparison.OrdinalIgnoreCase)) return;
            using (var c = s.CreateSubKey(@"open\command")) { c.SetValue("", q + " \"%1\""); c.DeleteValue("DelegateExecute", false); }
            s.SetValue("", "open");
        }
    }
    // Folders, This PC, the bin and zip files belong to Windows again.
    public static void GiveFoldersBack()
    {
        using (var c = Registry.CurrentUser.CreateSubKey(@"Software\Classes"))
            foreach (string k in FolderKeys.Concat(new[] { RealFolder })) // only what still points to rustyfiles
                using (var x = c.OpenSubKey(k))
                {
                    if (x != null && ((x.GetValue("") as string) ?? "").IndexOf("rustyfiles", StringComparison.OrdinalIgnoreCase) >= 0) c.DeleteSubKeyTree(k, false);
                    DropEmpty(c, k); // an empty entry left behind stops Explorer from opening folders
                }
        using (var d = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Directory\shell", true))
            if (d != null && d.SubKeyCount == 0 && (d.GetValue("") as string) == "open") d.DeleteValue("");
        using (var c = Registry.CurrentUser.CreateSubKey(@"Software\Classes"))
        {
            DropEmpty(c, @"Directory\shell");
            // the light explorer also offered itself for zip files and the like
            c.DeleteSubKeyTree(Archive, false);
            foreach (string e in new[] { ".zip", ".7z", ".rar", ".tar", ".tgz", ".txz", ".tzst", ".tbz2", ".tbz", ".gz", ".bz2", ".xz", ".zst" })
                using (var x = c.OpenSubKey(e + @"\OpenWithProgids", true)) if (x != null) x.DeleteValue(Archive, false);
        }
        using (var s = Registry.CurrentUser.CreateSubKey("Software"))
        {
            s.DeleteSubKeyTree("rustyfiles", false);
            using (var r = s.OpenSubKey("RegisteredApplications", true)) if (r != null) r.DeleteValue("rustyfiles", false);
        }
    }
    static void DropEmpty(RegistryKey root, string path)
    {
        for (; path != ""; path = path.Substring(0, Math.Max(0, path.LastIndexOf('\\'))))
        {
            using (var k = root.OpenSubKey(path)) if (k != null && (k.SubKeyCount > 0 || k.ValueCount > 0)) return;
            root.DeleteSubKey(path, false);
        }
    }
    public static RegistryKey Machine { get { return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64); } }
    public static bool Admin() { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
}

// The window: a list of steps that fills in by itself.
class Steps : Form
{
    readonly FlowLayoutPanel list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(28, 12, 20, 8) };
    readonly Label head = new Label { Dock = DockStyle.Top, Height = 78, Padding = new Padding(26, 22, 20, 0), Font = new Font("Segoe UI Semibold", 17), ForeColor = Color.White };
    readonly FlowLayoutPanel foot = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 66, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(16, 12, 20, 12) };
    Label now;
    string nowText;
    bool busy = true;
    public int Problems;
    public Action Work;

    public Steps(string title)
    {
        Text = title; head.Text = title;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10.5f); BackColor = Color.FromArgb(24, 26, 38); ForeColor = Color.FromArgb(225, 228, 240);
        ClientSize = new Size(640, 560); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Controls.Add(list); Controls.Add(foot); Controls.Add(head);
        Shown += (s, e) => new Thread(() =>
        {
            try { Work(); } catch (Exception x) { Pc.Log(x.ToString()); Done(false, x.Message); }
            Ui(() => busy = false);
        }) { IsBackground = true }.Start();
        FormClosing += (s, e) => { if (busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; }; // half-way is no good place to stop
    }
    protected void Ui(Action a) { if (InvokeRequired) Invoke(a); else a(); }
    Label Row(string text, Color c)
    {
        var l = new Label { Text = text, AutoSize = true, MaximumSize = new Size(570, 0), Margin = new Padding(0, 4, 0, 4), ForeColor = c };
        list.Controls.Add(l); list.ScrollControlIntoView(l);
        return l;
    }
    public void Step(string text) { Pc.Log("== " + text); Ui(() => { nowText = text; now = Row("…  " + text, Color.FromArgb(150, 160, 190)); }); }
    public void Say(string text) { Ui(() => { if (now != null) now.Text = "…  " + nowText + " " + text; }); }
    public void Done(bool ok, string note)
    {
        Pc.Log((ok ? "OK " : "PROBLEM ") + note);
        if (!ok) Problems++;
        Ui(() =>
        {
            if (now == null) now = Row("", Color.White);
            now.Text = (ok ? "✓  " : "✗  ") + nowText + (string.IsNullOrEmpty(note) ? "" : " - " + note);
            now.ForeColor = ok ? Color.FromArgb(120, 220, 150) : Color.FromArgb(255, 150, 120);
            now = null; nowText = "";
        });
    }
    public void Finish(string title, string text, bool restart)
    {
        Pc.Log("FINISHED: " + title);
        Ui(() =>
        {
            busy = false; head.Text = title; Row(text, Color.White);
            Button("Close", false, Close);
            if (restart) Button("Restart now", true, () => { Pc.Run(Pc.Sys + "shutdown.exe", "/r /t 3", 10); Close(); });
        });
    }
    void Button(string text, bool main, Action click)
    {
        var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(120, 38), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = main ? Color.FromArgb(108, 84, 240) : Color.FromArgb(48, 52, 72) };
        b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => click(); foot.Controls.Add(b);
    }
}
