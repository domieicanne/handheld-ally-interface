// "Back to Normal Windows.exe": uninstalls the Handheld Ally Interface. Windows' own taskbar, Start menu, Explorer and Search come back.
// The light taskbar, the light file explorer and the apps the setup itself added go. Everything that was on the PC before stays,
// and so do the GameHub list and all settings, for the next time.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

static class Revert
{
    [STAThread]
    static int Main(string[] a)
    {
        Application.EnableVisualStyles();
        if (!a.Contains("/yes") && MessageBox.Show("Uninstall " + Pc.Name + "?\n\nThe Windows taskbar, Start menu, Explorer and Search come back. The light taskbar and file explorer are removed" + Going() + ".\n\nYour other apps, your games and all your files stay. Open folder windows will close.",
            "Uninstall " + Pc.Name, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return 0;
        var w = new Steps("Uninstall " + Pc.Name);
        w.Work = () => Go(w);
        Application.Run(w);
        return w.Problems;
    }

    // Did the setup add this app, or was it on the PC before?
    static bool Ours(string app) { using (var k = Pc.Machine.OpenSubKey(Pc.Entry)) return k != null && (k.GetValue("Added " + app) as int? ?? 0) == 1; }
    static string Going() { return string.Concat(new[] { "GameHub", "G-Helper" }.Where(Ours).Select(a => ", with " + a)); }
    // True when it is gone. A program that was just stopped can hold its file a moment longer.
    static bool Remove(string file)
    {
        for (int i = 0; i < 20 && File.Exists(file); i++)
            try { File.Delete(file); } catch (IOException) { System.Threading.Thread.Sleep(250); } catch (UnauthorizedAccessException) { System.Threading.Thread.Sleep(250); }
        string dir = Path.GetDirectoryName(file);
        if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        return !File.Exists(file);
    }

    static void DropEmpty(RegistryKey root, string path)
    {
        for (; path.Contains("\\"); path = path.Substring(0, path.LastIndexOf('\\')))
        {
            using (var k = root.OpenSubKey(path)) if (k != null && (k.SubKeyCount > 0 || k.ValueCount > 0)) return;
            root.DeleteSubKey(path, false);
        }
    }

    static void Go(Steps w)
    {
        w.Step("Turning off the light taskbar");
        foreach (string t in new[] { "topbar", "reshell", "Open startup apps" }) if (Pc.TaskExists(t)) Pc.TaskOn(t, false);
        foreach (string p in new[] { "BarIcons", "reshell", "topbar", "GameHub" }) Pc.Stop(p);
        File.Delete(Environment.GetFolderPath(Environment.SpecialFolder.Startup) + @"\Bar icons.lnk");
        w.Done(!Pc.Running("topbar"), "");

        w.Step("Folders open in Windows' own Explorer again");
        if (Pc.TaskExists(Pc.RustyTask)) Pc.TaskOn(Pc.RustyTask, false);
        if (File.Exists(Pc.Rusty)) Pc.Run(Pc.Rusty, "--unregister", 40);
        Pc.Stop("rustyfiles");
        Pc.SetLine(Pc.Hub + @"\launcher-data.ini", "start_with_windows", "0");
        using (var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            foreach (string v in new[] { "rustyfiles", "GAMEHUBLAUNCHER" }) run.DeleteValue(v, false);
        using (var c = Registry.CurrentUser.CreateSubKey(@"Software\Classes"))
            foreach (string k in Pc.FolderKeys.Concat(new[] { @"Directory\shell\open\command" })) // only what still points to rustyfiles
                using (var x = c.OpenSubKey(k))
                {
                    if (x != null && ((x.GetValue("") as string) ?? "").IndexOf("rustyfiles", StringComparison.OrdinalIgnoreCase) >= 0) c.DeleteSubKeyTree(k, false);
                    DropEmpty(c, k); // an empty entry left behind stops Explorer from opening folders
                }
        using (var d = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Directory\shell", true))
            if (d != null && d.SubKeyCount == 0 && (d.GetValue("") as string) == "open") d.DeleteValue("");
        using (var c = Registry.CurrentUser.CreateSubKey(@"Software\Classes")) DropEmpty(c, @"Directory\shell");
        w.Done(!Pc.FoldersOpenInRusty(), "");

        w.Step("Bringing back Explorer and Windows Search");
        string bat = Path.Combine(Path.GetTempPath(), "Turn Explorer ON.bat"); // its own copy, so it works even if C:\Games is gone
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("on.bat"))
        using (var f = File.Create(bat)) s.CopyTo(f);
        Pc.Run(Pc.Sys + "cmd.exe", "/c \"\"" + bat + "\" nostart\"", 180);
        File.Delete(bat);
        bool files = File.Exists(Pc.Win + @"\explorer.exe");
        if (File.Exists(Pc.Bar)) Pc.Run(Pc.Bar, "--restore", 20); // the bar's own way to show the Windows taskbar again
        if (files && !Pc.Running("explorer")) System.Diagnostics.Process.Start(Pc.Win + @"\explorer.exe");
        bool up = files && Pc.Wait(() => Pc.Running("explorer"), 20);
        if (up && File.Exists(Pc.Bar)) { System.Threading.Thread.Sleep(3000); Pc.Run(Pc.Bar, "--restore", 20); }
        w.Done(up, up ? "" : "run  sfc /scannow  and restart");

        w.Step("Removing " + Pc.Name);
        bool hub = Ours("GameHub"), helper = Ours("G-Helper");
        foreach (string t in new[] { "topbar", "reshell", "Open startup apps" }) if (Pc.TaskExists(t)) Pc.Run(Pc.Sys + "schtasks.exe", "/delete /tn \"" + t + "\" /f", 20);
        string bar = Path.GetDirectoryName(Pc.Bar);
        var gone = new System.Collections.Generic.List<string> { Pc.Bar, bar + @"\reshell.exe", Pc.Rusty, Environment.GetEnvironmentVariable("ProgramFiles") + @"\rtaskmgr\rs-du.exe" };
        if (hub) gone.Add(Pc.Hub + @"\GameHub.exe"); // the list and its pictures stay beside it
        if (helper)
        {
            string task = "GHelper_" + System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
            if (Pc.TaskExists(task)) Pc.Run(Pc.Sys + "schtasks.exe", "/delete /tn \"" + task + "\" /f", 20);
            Pc.Stop("GHelper");
            gone.Add(@"C:\Games\GHelper.exe");
        }
        string left = string.Join(", ", gone.Where(f => !Remove(f)));
        if (left == "" && up) Pc.Machine.DeleteSubKeyTree(Pc.Entry, false); // the entry stays until everything worked, so it can be tried again
        w.Done(left == "", left == "" ? "" : "still there: " + left);

        if (w.Problems == 0) w.Finish("Windows is back to normal", "Your apps, games and files are still here" + (hub ? ", and so is your GameHub list, in case you install it again." : ". GameHub is now an ordinary app you open yourself.") + "\n\nRestart once to finish.", true);
        else w.Finish("Something needs attention", "Look at the lines with ✗. Details: " + Pc.LogFile, true);
    }
}
