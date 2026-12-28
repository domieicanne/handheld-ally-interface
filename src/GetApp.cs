// "Get app.exe" stands behind a GameHub icon while its program is not on this PC.
//   Get app.exe "<name>" "<old path>"   opens the program if it is there by now, else offers its official page
//   Get app.exe --refresh               before GameHub starts: icons of installed programs open them directly again
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class App
{
    public string Match, Url, Note; public string[] Files; public string Shortcut;
    public App(string match, string url, string note, string shortcut, params string[] files) { Match = match; Url = url; Note = note; Shortcut = shortcut; Files = files; }
}

static class GetApp
{
    const string FREE = "It is free.", PLAN = "It needs a subscription or a license.", BUY = "It has to be bought.", MIX = "It has a free version; extra features need a subscription.";

    // name in GameHub, official page, price note, Start menu shortcut name, usual program files (* = any version, newest first)
    static readonly App[] Apps = {
        new App("^capcut", "https://www.capcut.com/tools/desktop-video-editor", MIX, "^CapCut$", @"%LOCALAPPDATA%\CapCut\Apps\*\CapCut.exe"),
        new App("^claude", "https://claude.com/download", MIX, "^Claude$", @"%LOCALAPPDATA%\Microsoft\WindowsApps\claude-desktop.exe"),
        new App("^firefox", "https://www.mozilla.org/firefox/new/", FREE, "^Firefox$", @"%ProgramFiles%\Mozilla Firefox\firefox.exe"),
        new App("^brave", "https://brave.com/download/", FREE, "^Brave$", @"%ProgramFiles%\BraveSoftware\Brave-Browser\Application\brave.exe"),
        new App("^7-?zip", "https://www.7-zip.org/download.html", FREE, "^7-?Zip( File Manager)?$", @"%ProgramFiles%\7-Zip\7zFM.exe"),
        new App("^teamviewer", "https://www.teamviewer.com/en/download/windows/", "It is free for personal use.", "^TeamViewer$", @"%ProgramFiles%\TeamViewer\TeamViewer.exe"),
        new App("cpu-?z", "https://www.cpuid.com/softwares/cpu-z.html", FREE, "CPU-Z$", @"%ProgramFiles%\CPUID\CPU-Z\cpuz.exe"),
        new App("^bandicam", "https://www.bandicam.com/downloads/", "It has a free trial; the full version has to be bought.", "^Bandicam$", @"%ProgramFiles(x86)%\Bandicam\loader.exe"),
        new App("^revo", "https://www.revouninstaller.com/products/revo-uninstaller-pro/", "It has a free trial; the full version has to be bought.", "^Revo Uninstaller Pro$", @"%ProgramFiles%\VS Revo Group\Revo Uninstaller Pro\RevoUninPro.exe"),
        new App("^word$", "https://www.microsoft.com/microsoft-365/download-office", PLAN, "^Word( \\d{4})?$", @"%ProgramFiles%\Microsoft Office\root\Office16\WINWORD.EXE"),
        new App("^powerpoint$", "https://www.microsoft.com/microsoft-365/download-office", PLAN, "^PowerPoint( \\d{4})?$", @"%ProgramFiles%\Microsoft Office\root\Office16\POWERPNT.EXE"),
        new App("photoshop", "https://www.adobe.com/products/photoshop.html", PLAN, "^Adobe Photoshop( \\d{4})?$", @"%ProgramFiles%\Adobe\Adobe Photoshop *\Photoshop.exe"),
        new App("^coreldraw", "https://www.coreldraw.com/en/product/coreldraw/", PLAN, "^CorelDRAW( \\d{4})?$"),
        new App("^sketchup", "https://sketchup.trimble.com/en/download/all", PLAN, "^SketchUp( \\d{4})?$", @"%ProgramFiles%\SketchUp\SketchUp *\SketchUp\SketchUp.exe", @"%ProgramFiles%\SketchUp\SketchUp *\SketchUp.exe"),
        new App("^avast", "https://www.avast.com/premium-security", PLAN, "^Avast", @"%ProgramFiles%\Avast Software\Avast\AvLaunch.exe"),
    };

    static App Known(string name) { return Apps.FirstOrDefault(a => Regex.IsMatch(name, a.Match, RegexOptions.IgnoreCase)); }

    static IEnumerable<string> Expand(string pattern)
    {
        pattern = Environment.ExpandEnvironmentVariables(pattern);
        int star = pattern.IndexOf('*');
        if (star < 0) { if (File.Exists(pattern)) yield return pattern; yield break; }
        int from = pattern.LastIndexOf('\\', star), to = pattern.IndexOf('\\', star);
        string root = pattern.Substring(0, from), rest = pattern.Substring(to + 1);
        if (!Directory.Exists(root)) yield break;
        foreach (string d in Directory.GetDirectories(root, pattern.Substring(from + 1, to - from - 1)).OrderByDescending(d => Number(Path.GetFileName(d))))
            if (File.Exists(Path.Combine(d, rest))) yield return Path.Combine(d, rest);
    }
    static string Number(string s) { return Regex.Replace(s, @"\d+", m => m.Value.PadLeft(10, '0')); } // so 10.0 counts as newer than 9.9

    static string Find(string name)
    {
        App a = Known(name);
        if (a == null) return null;
        foreach (string f in a.Files) foreach (string hit in Expand(f)) return hit;
        foreach (var root in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs })
        {
            string dir = Environment.GetFolderPath(root);
            if (!Directory.Exists(dir)) continue;
            string[] all;
            try { all = Directory.GetFiles(dir, "*.lnk", SearchOption.AllDirectories); } catch (UnauthorizedAccessException) { continue; }
            foreach (string l in all.OrderByDescending(l => Number(Path.GetFileName(l))))
                if (Regex.IsMatch(Path.GetFileNameWithoutExtension(l), a.Shortcut, RegexOptions.IgnoreCase)) return l;
        }
        return null;
    }

    static string Value(List<string> t, int from, int to, string key, out int line)
    {
        for (line = from; line < to; line++) if (t[line].StartsWith(key + "=")) return t[line].Substring(key.Length + 1);
        line = -1;
        return "";
    }

    // The list is only changed while GameHub is closed; it keeps its own copy while it runs.
    public static int Refresh(string ini, string self, List<string> report)
    {
        if (!File.Exists(ini)) return 0;
        string text = File.ReadAllText(ini, new UTF8Encoding(false));
        string nl = text.Contains("\r\n") ? "\r\n" : "\n";
        var t = text.Split(new[] { nl }, StringSplitOptions.None).ToList();
        int changed = 0;
        for (int i = 0; i < t.Count; i++)
        {
            if (t[i].Trim() != "[item]") continue;
            int end = i + 1;
            while (end < t.Count && !t[end].StartsWith("[")) end++;
            int pl, al, nameLine;
            string name = Value(t, i, end, "name", out nameLine), path = Value(t, i, end, "path", out pl), args = Value(t, i, end, "args", out al);
            if (pl < 0 || al < 0 || !Regex.IsMatch(path, @"^[A-Za-z]:\\.*\.(exe|lnk)$", RegexOptions.IgnoreCase)) continue;
            bool ours = Path.GetFileName(path).Equals("Get app.exe", StringComparison.OrdinalIgnoreCase);
            string old = path;
            if (ours) { var m = Regex.Match(args, "^\"[^\"]*\" \"([^\"]*)\"$"); old = m.Success ? m.Groups[1].Value : ""; }
            string now = null, nowArgs = args;
            if (old != "" && File.Exists(old)) { if (ours) { now = old; nowArgs = ""; } }
            else
            {
                string hit = Find(name);
                if (hit != null) { now = hit; if (ours) nowArgs = ""; }
                else if (!ours && args == "" && Directory.Exists(Path.GetPathRoot(path))) { now = self; nowArgs = "\"" + name.Replace("\"", "") + "\" \"" + path + "\""; }
                else if (ours && !path.Equals(self, StringComparison.OrdinalIgnoreCase)) now = self;
            }
            if (now == null || (now == path && nowArgs == args)) continue;
            t[pl] = "path=" + now; t[al] = "args=" + nowArgs; changed++;
            if (report != null) report.Add(name + " -> " + now);
        }
        if (changed > 0)
        {
            File.WriteAllText(ini + ".new", string.Join(nl, t), new UTF8Encoding(false));
            File.Replace(ini + ".new", ini, null);
        }
        return changed;
    }

    static bool Open(string what)
    {
        try { Process.Start(new ProcessStartInfo(what) { WorkingDirectory = what.Contains("://") ? "" : Path.GetDirectoryName(what) }); return true; }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }

    [STAThread]
    static int Main(string[] a)
    {
        string self = Application.ExecutablePath;
        if (a.Length > 0 && a[0] == "--refresh")
        {
            string ini = a.Length > 1 ? a[1] : @"C:\Games\gamehub laucher\launcher-data.ini";
            if (a.Length < 2 && Process.GetProcessesByName("GameHub").Length > 0) return 0;
            var report = new List<string>();
            Refresh(ini, self, report);
            if (a.Length > 2) File.WriteAllLines(a[2], report.ToArray());
            return 0;
        }
        if (a.Length == 0) return 1;
        Application.EnableVisualStyles();
        string name = a[0], old = a.Length > 1 ? a[1] : "";
        string found = old != "" && File.Exists(old) ? old : Find(name);
        if (a.Contains("--say")) { File.WriteAllText(a[a.Length - 1], found ?? (Known(name) == null ? "no page" : Known(name).Url)); return 0; }
        if (found != null && Open(found)) return 0;
        App app = Known(name);
        if (app == null)
            MessageBox.Show(name + " is not on this PC, and it has no official download page here.\n\nCopy it back from your own backup to:\n" + old, name, MessageBoxButtons.OK, MessageBoxIcon.Information);
        else if (MessageBox.Show(name + " is not installed on this PC.\n" + app.Note + "\n\nOpen its official page?\n" + app.Url, "Get " + name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            Open(app.Url);
        return 0;
    }
}
