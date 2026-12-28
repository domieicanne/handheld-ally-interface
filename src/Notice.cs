// The only page before the setup starts. It asks nothing: it says what will change and what the one way back is.
using System;
using System.Drawing;
using System.Windows.Forms;

class Notice : Form
{
    public Notice(bool asus, bool own)
    {
        Text = Pc.Name;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10.5f); BackColor = Color.FromArgb(24, 26, 38); ForeColor = Color.FromArgb(225, 228, 240);
        ClientSize = new Size(660, 560); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { }

        var page = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(28, 24, 16, 4) };
        Action<string, Font, Color, int> say = (text, font, colour, above) => page.Controls.Add(new Label { Text = text, Font = font, ForeColor = colour, AutoSize = true, MaximumSize = new Size(600, 0), Margin = new Padding(0, above, 0, 0) });
        Color grey = Color.FromArgb(170, 178, 205), amber = Color.FromArgb(255, 196, 110);
        say("This setup replaces your Windows Explorer and taskbar", new Font("Segoe UI Semibold", 16), Color.White, 0);
        say("You get a light taskbar, a light file explorer and GameHub, your launcher. They use much less memory.", Font, ForeColor, 14);
        say("While it is installed, these are off:", new Font("Segoe UI Semibold", 10.5f), Color.White, 16);
        say("•  the Windows taskbar, Start menu and desktop icons\n•  Windows File Explorer\n•  Windows Search\n•  the Windows Settings app, because it only opens with Windows Explorer", Font, grey, 4);
        if (own) say("\"My own settings.zip\" is next to this setup: its GameHub list, pins and settings are put back too.", Font, grey, 12);
        if (asus) say("This is an ASUS PC, so the newest G-Helper is also downloaded from its official page, with what it needs from Microsoft and ASUS.", Font, grey, 12);
        say("Your apps, games and files stay as they are. Open folder windows will close.", Font, grey, 12);
        say("Uninstalling is the only way to turn it back.", new Font("Segoe UI Semibold", 12.5f), amber, 20);
        say("To uninstall, remove \"" + Pc.Name + "\" with any uninstaller app, or start \"Back to Normal Windows\" in " + Pc.Switch + ". It is one app with one entry, so everything goes together and Windows Explorer, the taskbar and Search come back.", Font, grey, 4);

        var foot = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 66, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(16, 12, 20, 12) };
        var install = Make("Install", true); install.DialogResult = DialogResult.OK;
        var cancel = Make("Cancel", false); cancel.DialogResult = DialogResult.Cancel;
        foot.Controls.Add(install); foot.Controls.Add(cancel);
        Controls.Add(page); Controls.Add(foot);
        AcceptButton = install; CancelButton = cancel;
    }
    static Button Make(string text, bool main)
    {
        var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(120, 38), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = main ? Color.FromArgb(108, 84, 240) : Color.FromArgb(48, 52, 72) };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }
}
