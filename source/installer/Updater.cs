using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// Looks for a newer installer in this project's own GitHub releases, checks its SHA-256 and opens it in place of this one.
// Nothing about the PC is sent, and without internet the installer simply opens as usual.
static class Updater
{
#if TEST
    const string Api = "http://127.0.0.1:8765/{0}.json", Host = "http://127.0.0.1:8765/";
#else
    const string Api = "https://api.github.com/repos/party-mods/{0}/releases/latest", Host = "https://github.com/party-mods/";
#endif
    static WebClient Web() { var w = new WebClient { Encoding = Encoding.UTF8 }; w.Headers[HttpRequestHeader.UserAgent] = "party-mods-installer"; return w; }

    // busy(text) locks the window and shows the text; busy(null) gives it back. free() tells if nothing is being installed.
    public static void Start(Form f, string repo, string asset, bool pt, Func<bool> free, Action<string> busy)
    {
        var t = new Thread(delegate ()
        {
            bool locked = false; string me = Application.ExecutablePath, next = null;
            try
            {
                for (int i = 0; i < 10 && File.Exists(me + ".old"); i++) try { File.Delete(me + ".old"); } catch (Exception) { Thread.Sleep(500); }
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                string j; using (var w = Web()) j = w.DownloadString(string.Format(Api, repo));
                var v = new Version(Regex.Match(j, "\"tag_name\":\\s*\"v?([0-9.]+)\"").Groups[1].Value);
                if (v <= Assembly.GetExecutingAssembly().GetName().Version) return;
                var m = Regex.Match(j, "\"name\":\\s*\"" + Regex.Escape(asset) + "\".*?\"digest\":\\s*\"sha256:([0-9a-f]{64})\".*?\"browser_download_url\":\\s*\"(" + Regex.Escape(Host) + "[^\"]+)\"", RegexOptions.Singleline);
                if (!m.Success) return;
                for (int i = 0; i < 120 && !locked; i++) { f.Invoke((Action)(() => { if (free()) { locked = true; busy(pt ? "Baixando a versão " + v + "..." : "Downloading version " + v + "..."); } })); if (!locked) Thread.Sleep(500); }
                if (!locked) return;
                byte[] b; using (var w = Web()) b = w.DownloadData(m.Groups[2].Value);
                using (var s = SHA256.Create()) if (BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLowerInvariant() != m.Groups[1].Value) throw new Exception("hash");
                next = me + ".new"; try { File.WriteAllBytes(next, b); } catch (Exception) { next = Path.Combine(Path.GetTempPath(), Path.GetFileNameWithoutExtension(asset) + "-" + v + ".exe"); File.WriteAllBytes(next, b); }
                if (AssemblyName.GetAssemblyName(next).Version < v) throw new Exception("version");
                if (next == me + ".new") { File.Move(me, me + ".old"); try { File.Move(next, me); } catch (Exception) { File.Move(me + ".old", me); throw; } next = me; }
                Process.Start(next); f.BeginInvoke((Action)f.Close);
            }
            catch (Exception)
            {
                if (next != null && next != me) try { File.Delete(next); } catch (Exception) { }
                if (locked) try { f.BeginInvoke((Action)(() => busy(null))); } catch (Exception) { }
            }
        });
        t.IsBackground = true; t.Start();
    }
}
