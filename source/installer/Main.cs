using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Super Battle Golf: Local Split Screen 8 installer")]
[assembly: AssemblyDescription("Unofficial fan mod for Super Battle Golf")]
[assembly: AssemblyVersion("2.0.0.0")]

// Adds BepInEx and the mod next to the game. No game file is changed: the mod patches the code in memory when the game starts.
static class Core
{
    const string Exe = "Super Battle Golf.exe", Folder = "Super Battle Golf";
    static readonly string[] Ours = { "BepInEx/patchers/SbgSeats.Patcher.dll", "BepInEx/plugins/Local8/SbgSeats.dll" };
    static readonly string[] Loader = { "winhttp.dll", "doorstop_config.ini", ".doorstop_version" };
    public static bool Pt = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt";
    public static string L(string pt, string en) { return Pt ? pt : en; }
    static string At(string g, string p) { return Path.Combine(g, p.Replace('/', Path.DirectorySeparatorChar)); }
    static bool Is(string p) { return !string.IsNullOrEmpty(p) && File.Exists(Path.Combine(p, Exe)); }
    public static string Find()
    {
        var l = new List<string>();
        foreach (var k in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam|SteamPath", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam|InstallPath" })
            try { var q = k.Split('|'); var v = Microsoft.Win32.Registry.GetValue(q[0], q[1], null) as string; if (v != null) l.Add(v.Replace('/', '\\')); } catch (Exception) { }
        l.Add(@"C:\Program Files (x86)\Steam");
        foreach (var s in l.ToArray())
            try
            {
                string vdf = Path.Combine(s, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf)) foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")) l.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
            }
            catch (Exception) { }
        foreach (var s in l) { string p = Path.Combine(s, "steamapps", "common", Folder); if (Is(p)) return p; }
        return "";
    }
    static void Check(string g)
    {
        if (!Is(g)) throw new Exception(L("Essa pasta não tem o Super Battle Golf.", "Super Battle Golf was not found in that folder."));
        if (Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe)).Length > 0) throw new Exception(L("O jogo está aberto. Feche e tente de novo.", "The game is running. Close it and try again."));
    }
    public static void Install(string g, Action<string> say)
    {
        Check(g); say(L("Copiando...", "Copying..."));
        // a BepInEx that is already there is kept: only the mod is added
        bool had = File.Exists(At(g, "BepInEx/core/BepInEx.dll")) && File.Exists(At(g, "winhttp.dll"));
        using (var z = new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("mod.zip"), ZipArchiveMode.Read))
            foreach (var e in z.Entries)
            {
                if (e.Name == "" || (had && !Ours.Contains(e.FullName))) continue;
                string f = At(g, e.FullName); Directory.CreateDirectory(Path.GetDirectoryName(f));
                using (var a = e.Open()) using (var b = File.Create(f)) a.CopyTo(b);
            }
        say(L("Pronto! Abra o jogo e clique em Jogo local.", "Done! Start the game and click Local game."));
    }
    static bool Any(string g, string d) { d = At(g, d); return Directory.Exists(d) && Directory.GetFiles(d, "*.dll", SearchOption.AllDirectories).Length > 0; }
    public static void Remove(string g, Action<string> say)
    {
        Check(g);
        foreach (var o in Ours) if (File.Exists(At(g, o))) File.Delete(At(g, o));
        string own = At(g, "BepInEx/plugins/Local8"), old = At(g, "Remover mod local.cmd"); if (Directory.Exists(own)) Directory.Delete(own, true); if (File.Exists(old)) File.Delete(old);
        if (Any(g, "BepInEx/plugins") || Any(g, "BepInEx/patchers")) { say(L("Mod removido. O BepInEx ficou, porque há outros mods.", "Mod removed. BepInEx was kept because other mods use it.")); return; }
        foreach (var o in Loader) if (File.Exists(At(g, o))) File.Delete(At(g, o));
        if (Directory.Exists(At(g, "BepInEx"))) Directory.Delete(At(g, "BepInEx"), true);
        say(L("Mod removido. O jogo está como o original.", "Mod removed. The game is back to the original."));
    }
}
class Window : Form
{
    readonly TextBox dir = new TextBox(); readonly Label state = new Label(); readonly Button put = new Button(), take = new Button(), browse = new Button();
    public Window()
    {
        Text = "Super Battle Golf: Local Split Screen 8"; ClientSize = new Size(560, 270); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 10); BackColor = Color.FromArgb(244, 250, 246);
        var t = new Label { Text = "Super Battle Golf: Local Split Screen 8", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = Color.FromArgb(28, 110, 74), Location = new Point(18, 12), AutoSize = true };
        var d = new Label { Text = Core.L("Mod de fã, não oficial. Até 8 jogadores em tela dividida, com bots.", "Unofficial fan mod. Up to 8 players in split screen, with bots."), Location = new Point(22, 58), Size = new Size(520, 24) };
        var p = new Label { Text = Core.L("Pasta do jogo:", "Game folder:"), Location = new Point(22, 92), AutoSize = true };
        dir.SetBounds(24, 116, 410, 26); dir.Text = Core.Find();
        browse.SetBounds(442, 115, 96, 28); browse.Text = Core.L("Procurar", "Browse"); browse.Click += delegate { using (var f = new FolderBrowserDialog()) if (f.ShowDialog(this) == DialogResult.OK) dir.Text = f.SelectedPath; };
        put.SetBounds(24, 160, 250, 44); put.Text = Core.L("Instalar", "Install"); put.BackColor = Color.FromArgb(38, 145, 96); put.ForeColor = Color.White; put.FlatStyle = FlatStyle.Flat; put.Font = new Font("Segoe UI", 12, FontStyle.Bold); put.Click += delegate { Run(Core.Install); };
        take.SetBounds(288, 160, 250, 44); take.Text = Core.L("Remover o mod", "Uninstall"); take.FlatStyle = FlatStyle.Flat; take.Click += delegate { Run(Core.Remove); };
        state.SetBounds(24, 218, 514, 40); state.Text = dir.Text == "" ? Core.L("Não achei o jogo sozinho: clique em Procurar.", "Could not find the game: click Browse.") : "";
        Controls.AddRange(new Control[] { t, d, p, dir, browse, put, take, state });
        Shown += delegate { Updater.Start(this, "super-battle-golf-local-8", "SuperBattleGolf-Local8-Installer.exe", Core.Pt, () => put.Enabled, m => { put.Enabled = take.Enabled = browse.Enabled = m == null; state.Text = m ?? ""; }); };
    }
    void Run(Action<string, Action<string>> o)
    {
        string g = dir.Text.Trim(); put.Enabled = take.Enabled = browse.Enabled = false;
        var th = new Thread(delegate ()
        {
            string err = null;
            try { o(g, m => BeginInvoke((Action)(() => state.Text = m))); }
            catch (UnauthorizedAccessException) { err = Core.L("O Windows não deixou gravar na pasta do jogo. Clique com o botão direito no instalador e escolha \"Executar como administrador\".", "Windows did not allow writing to the game folder. Right-click the installer and choose \"Run as administrator\"."); }
            catch (Exception e) { err = e.Message; }
            BeginInvoke((Action)(() => { put.Enabled = take.Enabled = browse.Enabled = true; if (err != null) { state.Text = Core.L("Não deu certo.", "It did not work."); MessageBox.Show(this, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); } }));
        });
        th.IsBackground = true; th.Start();
    }
}
static class Start
{
    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length == 2 && (a[0] == "/install" || a[0] == "/uninstall"))
        {
            try { if (a[0] == "/install") Core.Install(a[1], Console.WriteLine); else Core.Remove(a[1], Console.WriteLine); return 0; }
            catch (Exception e) { Console.WriteLine(e.Message); return 1; }
        }
        Application.EnableVisualStyles(); Application.Run(new Window()); return 0;
    }
}
