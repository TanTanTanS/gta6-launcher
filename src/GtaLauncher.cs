using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyVersion("1.4.16.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.4.16.0")]

static class LarpLauncher
{
    static readonly string B64_BG = "__B64_BG__";
    public static List<Image> Bgs = new List<Image>();
    static readonly string B64_BGS = "__B64_BGS__";
    static readonly string B64_SETTINGS = "__B64_SETTINGS__";
    static readonly string B64_CONTROLS = "__B64_CONTROLS__";
    static readonly string B64_LOGO = "__B64_LOGO__";
    static readonly string[] ConfigEntries = new string[] { "data/7952987A/settings.ini", "controls.ini", "options.ini" };

    public static string ExeDir, Root, GameDir;
    public static Image Bg, Logo;
    public static GtaForm Form;
    public static volatile bool Busy;
    public static double K = 1.0;
    public const string LauncherVersion = "1.4.16";

    public static int S(int v) { return (int)Math.Round(v * K); }

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        ExeDir = Path.GetDirectoryName(Application.ExecutablePath);
        LauncherConfig cfg = LauncherConfig.Load();
    Updater.IncludeRc = cfg.IncludeRc;
        L.FromTag(cfg.Lang);
        Root = SilentFindLarp(cfg);
        GameDir = SilentFindGame(cfg);

        string cliMode = null, cliPath = null;
        for (int i = 0; i + 1 < args.Length; i++)
            if (args[i] == "--export" || args[i] == "--import") { cliMode = args[i]; cliPath = args[i + 1]; }
        if (cliMode != null)
        {
            if (!Updater.IsLarpDir(Root)) Environment.Exit(1);
            int n = cliMode == "--export" ? ExportTo(cliPath) : ImportFrom(cliPath);
            Environment.Exit(n >= 0 ? 0 : 1);
            return;
        }

        string resultFile = Path.Combine(Path.GetTempPath(), "larp-updater-result.txt");
        for (int i = 0; i + 1 < args.Length; i++)
        {
            if (args[i] == "--apply-zip")
            {
                if (!Updater.IsLarpDir(Root))
                {
                    File.WriteAllText(resultFile, "FAIL 未设置 Larp 目录", new UTF8Encoding(false));
                    Environment.Exit(1);
                }
                try
                {
                    string detail;
                    Updater.ApplyZip(args[i + 1], Root, out detail);
                    File.WriteAllText(resultFile, "OK " + detail, new UTF8Encoding(false));
                    Environment.Exit(0);
                }
                catch (Exception ex)
                {
                    File.WriteAllText(resultFile, "FAIL " + ex.Message, new UTF8Encoding(false));
                    Environment.Exit(1);
                }
            }
        }
        if (args.Length > 0 && args[0] == "--check-update")
        {
            try
            {
                File.WriteAllText(resultFile, "OK " + Updater.CheckLatest(Root), new UTF8Encoding(false));
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                File.WriteAllText(resultFile, "FAIL " + ex.Message, new UTF8Encoding(false));
                Environment.Exit(1);
            }
        }
        Updater.Init();

        try { Bg = Image.FromStream(new MemoryStream(Convert.FromBase64String(B64_BG))); } catch { }
        try
        {
            byte[] zb = Convert.FromBase64String(B64_BGS);
            using (MemoryStream zms = new MemoryStream(zb))
            using (ZipArchive za = new ZipArchive(zms, ZipArchiveMode.Read))
            {
                List<ZipArchiveEntry> ent = new List<ZipArchiveEntry>();
                foreach (ZipArchiveEntry e in za.Entries) ent.Add(e);
                ent.Sort(delegate (ZipArchiveEntry a, ZipArchiveEntry b) { return string.Compare(a.FullName, b.FullName, StringComparison.OrdinalIgnoreCase); });
                foreach (ZipArchiveEntry e in ent)
                {
                    string nm = e.FullName.ToLowerInvariant();
                    if (!(nm.EndsWith(".jpg") || nm.EndsWith(".jpeg") || nm.EndsWith(".png"))) continue;
                    using (Stream s = e.Open())
                    using (MemoryStream im = new MemoryStream())
                    {
                        s.CopyTo(im);
                        Bgs.Add(Image.FromStream(im));
                    }
                }
            }
        }
        catch { }
        try { Logo = Image.FromStream(new MemoryStream(Convert.FromBase64String(B64_LOGO))); } catch { }
        HardwareInfo.Load();
        try
        {
            string uf = Path.Combine(ExeDir, "larp-update-error.txt");
            if (File.Exists(uf))
            {
                string ut = File.ReadAllText(uf);
                try { File.Delete(uf); } catch { }
                Dlg.Info(null, L.T("启动器更新失败：") + "\n\n" + ut, "Larp Launcher");
            }
        }
        catch { }
        if (cfg.Notice && Dlg.InfoWithCheck(null, L.T("本软件完全免费开源。若你已向第三方付费，请向收款方或平台追讨，必要时报警。谨防上当受骗。"), "Larp Launcher"))
        {
            cfg.Notice = false;
            cfg.Save();
        }
        Form = new GtaForm(cfg);
        foreach (string a0 in args) if (a0 == "--play") { Form.StartGame(); break; }
        Application.Run(Form);
    }

    public static string FindRoot(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (Directory.Exists(args[i]))
            {
                string a = Path.GetFullPath(args[i]);
                if (File.Exists(Path.Combine(a, "bin", "larp.exe"))) return a;
            }
        }
        if (File.Exists(Path.Combine(ExeDir, "bin", "larp.exe"))) return ExeDir;
        string memo = Path.Combine(ExeDir, "larp-dir.txt");
        try
        {
            if (File.Exists(memo))
            {
                string p = File.ReadAllText(memo, Encoding.UTF8).Trim();
                if (p.Length > 0 && File.Exists(Path.Combine(p, "bin", "larp.exe"))) return p;
            }
        }
        catch { }
        try
        {
            foreach (string dd in Directory.GetDirectories(ExeDir))
                if (File.Exists(Path.Combine(dd, "bin", "larp.exe"))) return dd;
        }
        catch { }
        using (FolderBrowserDialog fbd = new FolderBrowserDialog())
        {
            fbd.Description = L.T("选择 Larp 文件夹（里面有 bin\\larp.exe 的那个）");
            fbd.ShowNewFolderButton = false;
            if (fbd.ShowDialog() != DialogResult.OK) return null;
            string p = Path.GetFullPath(fbd.SelectedPath);
            if (!File.Exists(Path.Combine(p, "bin", "larp.exe"))) return null;
            try { if (!string.Equals(p, ExeDir, StringComparison.OrdinalIgnoreCase)) File.WriteAllText(memo, p, new UTF8Encoding(false)); } catch { }
            return p;
        }
    }

    public static string ResolveGame(string r)
    {
        try
        {
            string f = Path.Combine(r, "game-dir.txt");
            if (File.Exists(f))
            {
                string p = File.ReadAllText(f, Encoding.UTF8).Trim();
                if (p.Length > 0 && File.Exists(Path.Combine(p, "game_scarlett_master.exe"))) return p;
            }
        }
        catch { }
        if (File.Exists(Path.Combine(r, "game_scarlett_master.exe"))) return r;
        return null;
    }

    public static string SilentFindLarp(LauncherConfig cfg)
    {
        string[] c = new string[] { cfg.LarpDir, ExeDir, SafeReadText(Path.Combine(ExeDir, "larp-dir.txt")) };
        foreach (string p in c) if (Updater.IsLarpDir(p)) return Path.GetFullPath(p);
        foreach (string dd in SafeDirs(ExeDir)) if (Updater.IsLarpDir(dd)) return Path.GetFullPath(dd);
        string g = Updater.IsGameDir(cfg.GameDir) ? cfg.GameDir : null;
        if (g != null) foreach (string dd in SafeDirs(g)) if (Updater.IsLarpDir(dd)) return Path.GetFullPath(dd);
        return null;
    }

    public static string SilentFindGame(LauncherConfig cfg)
    {
        if (Updater.IsGameDir(cfg.GameDir)) return Path.GetFullPath(cfg.GameDir);
        if (Updater.IsLarpDir(Root))
        {
            string gd = SafeReadText(Path.Combine(Root, "game-dir.txt"));
            if (Updater.IsGameDir(gd)) return Path.GetFullPath(gd);
            if (Updater.IsGameDir(Root)) return Root;
        }
        return null;
    }

    static string SafeReadText(string p)
    {
        try { return File.Exists(p) ? File.ReadAllText(p, Encoding.UTF8).Trim() : null; } catch { return null; }
    }

    static string[] SafeDirs(string p)
    {
        try { return Directory.Exists(p) ? Directory.GetDirectories(p) : new string[0]; } catch { return new string[0]; }
    }
    static void WriteIfMissing(string path, string b64)
    {
        try
        {
            if (File.Exists(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(path, Convert.FromBase64String(b64));
        }
        catch { }
    }

    static void ApplyProfile()
    {
        WriteIfMissing(Path.Combine(Root, "data", "7952987A", "settings.ini"), B64_SETTINGS);
        WriteIfMissing(Path.Combine(Root, "controls.ini"), B64_CONTROLS);
        WriteIfMissing(Path.Combine(Root, "data", "7952987A", "controls.ini"), B64_CONTROLS);
    }

    static void TryFixShaderHeap()
    {
        try
        {
            string exe = Path.Combine(Root, "bin", "larp.exe");
            var probe = new ProcessStartInfo(exe, "nv-profile");
            probe.UseShellExecute = false; probe.CreateNoWindow = true;
            probe.RedirectStandardOutput = true; probe.RedirectStandardError = true;
            using (Process p = Process.Start(probe))
            {
                string outp = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit(15000);
                if (outp.Contains("2048")) return;
            }
            var widen = new ProcessStartInfo(exe, "nv-profile --mb 2048");
            widen.UseShellExecute = false; widen.CreateNoWindow = true;
            widen.RedirectStandardOutput = true; widen.RedirectStandardError = true;
            using (Process p = Process.Start(widen)) { p.StandardOutput.ReadToEnd(); p.WaitForExit(30000); }
        }
        catch { }
    }

    static string SafeName(string entry)
    {
        if (string.IsNullOrEmpty(entry)) return null;
        string n = entry.Replace('\\', '/').TrimStart('/');
        foreach (string c in ConfigEntries) if (string.Equals(n, c, StringComparison.OrdinalIgnoreCase)) return c;
        return null;
    }

    public static int ExportTo(string path)
    {
        try
        {
            int n = 0;
            using (FileStream fs = File.Create(path))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                foreach (string entry in ConfigEntries)
                {
                    string src = Path.Combine(Root, entry.Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(src)) continue;
                    ZipArchiveEntry ze = zip.CreateEntry(entry, CompressionLevel.Optimal);
                    using (Stream outs = ze.Open())
                    using (FileStream ins = File.OpenRead(src)) ins.CopyTo(outs);
                    n++;
                }
            }
            return n;
        }
        catch { return -1; }
    }

    public static int ImportFrom(string path)
    {
        try
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            int n = 0;
            using (ZipArchive zip = ZipFile.OpenRead(path))
            {
                foreach (ZipArchiveEntry ze in zip.Entries)
                {
                    string name = SafeName(ze.FullName);
                    if (name == null) continue;
                    string dst = Path.Combine(Root, name.Replace('/', Path.DirectorySeparatorChar));
                    string dir = Path.GetDirectoryName(dst);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    if (File.Exists(dst)) File.Copy(dst, dst + ".bak-" + stamp, true);
                    ze.ExtractToFile(dst, true);
                    n++;
                }
            }
            return n;
        }
        catch { return -1; }
    }
}

class ReleaseInfo
{
    public string Tag = "";
    public string AssetName = "";
    public string AssetUrl = "";
    public string LocalVersion = "";
}

class HardwareInfo
{
    public static string GpuName = "", GpuVendor = "未知", CpuName = "", CpuVendor = "未知", RamText = "", VramText = "", OsText = "";

    public static bool IsAmdGpu { get { return GpuVendor.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0; } }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool GetPhysicallyInstalledSystemMemory(out ulong kilobytes);

    static string VendorOf(string s)
    {
        if (string.IsNullOrEmpty(s)) return "未知";
        string u = s.ToUpperInvariant();
        if (u.Contains("NVIDIA") || u.Contains("GEFORCE") || u.Contains("QUADRO") || u.Contains("RTX") || u.Contains("GTX")) return "NVIDIA";
        if (u.Contains("AMD") || u.Contains("RADEON") || u.Contains("ADVANCED MICRO")) return "AMD";
        if (u.Contains("INTEL") || u.Contains("ARC")) return "Intel";
        return "未知";
    }

    public static void Load()
    {
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e968-e325-11ce-bfc1-08002be10318}"))
            {
                if (k != null)
                {
                    string bestName = ""; long bestMem = -1; string bestVendor = "未知";
                    foreach (string sub in k.GetSubKeyNames())
                    {
                        if (!System.Text.RegularExpressions.Regex.IsMatch(sub, "^[0-9]{4}$")) continue;
                        using (Microsoft.Win32.RegistryKey d = k.OpenSubKey(sub))
                        {
                            if (d == null) continue;
                            string desc = d.GetValue("DriverDesc") as string;
                            if (string.IsNullOrEmpty(desc)) continue;
                            string prov = (d.GetValue("ProviderName") as string) ?? "";
                            long mem = 0;
                            object q = d.GetValue("HardwareInformation.qwMemorySize");
                            try { if (q is long) mem = (long)q; else if (q is int) mem = (long)(int)q; } catch { }
                            if (mem > bestMem)
                            {
                                bestMem = mem;
                                bestName = desc;
                                bestVendor = VendorOf(desc + " " + prov);
                            }
                        }
                    }
                    if (bestName.Length > 0)
                    {
                        GpuName = bestName;
                        GpuVendor = bestVendor;
                        if (bestMem >= 1073741824L) VramText = Math.Round((double)bestMem / 1073741824.0) + " GB";
                        else if (bestMem > 0) VramText = Math.Round((double)bestMem / 1048576.0) + " MB";
                        else VramText = "未知";
                    }
                }
            }
        }
        catch { }
        if (GpuName.Length == 0) { GpuName = "未检测到"; if (VramText.Length == 0) VramText = "未知"; }
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0"))
            {
                if (k != null)
                {
                    CpuName = ((k.GetValue("ProcessorNameString") as string) ?? "").Trim();
                    string vid = ((k.GetValue("VendorIdentifier") as string) ?? "").Trim();
                    CpuVendor = vid.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0 ? "AMD"
                        : (vid.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0 ? "Intel" : VendorOf(vid));
                }
            }
        }
        catch { }
        try
        {
            ulong kb;
            if (GetPhysicallyInstalledSystemMemory(out kb) && kb > 0)
                RamText = Math.Round((double)kb / 1048576.0) + " GB";
        }
        catch { }
        if (RamText.Length == 0) RamText = "未知";
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion"))
            {
                if (k != null)
                {
                    string name = ((k.GetValue("ProductName") as string) ?? "Windows");
                    string disp = ((k.GetValue("DisplayVersion") as string) ?? "");
                    string build = ((k.GetValue("CurrentBuild") as string) ?? "");
                    int bv = 0; int.TryParse(build, out bv);
                    if (bv >= 22000) name = name.Replace("Windows 10", "Windows 11");
                    OsText = name + (disp.Length > 0 ? " " + disp : "");
                }
            }
        }
        catch { }
        if (OsText.Length == 0) OsText = Environment.OSVersion.VersionString;
    }
}
class Updater
{
    public static bool IncludeRc = false;
    public static string[] Mirrors = new string[] { "https://gh-proxy.com/", "https://ghproxy.net/", "https://ghfast.top/", "https://ghproxy.homeboyc.cn/", "https://gh.llkk.cc/", "https://github.moeyy.xyz/", "https://ghproxy.1888866.xyz/", "https://hub.gitmirror.com/", "https://gh-proxy.net/", "https://ghproxy.cfd/", "https://gitproxy.click/", "https://gh-proxy.llyke.com/" };

    public static void Init()
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
    }

    public static bool IsLarpDir(string p)
    {
        return !string.IsNullOrEmpty(p) && File.Exists(Path.Combine(p, "bin", "larp.exe"));
    }

    public static bool IsGameDir(string p)
    {
        return !string.IsNullOrEmpty(p) && File.Exists(Path.Combine(p, "game_scarlett_master.exe"));
    }

    public static bool LarpVerNewer(string a, string b)
    {
        Match ma = Regex.Match(a, @"(\d+(?:\.\d+){1,3})(?:-rc\.(\d+))?");
        Match mb = Regex.Match(b, @"(\d+(?:\.\d+){1,3})(?:-rc\.(\d+))?");
        if (!ma.Success) return false;
        if (!mb.Success) return true;
        string[] xa = ma.Groups[1].Value.Split('.');
        string[] xb = mb.Groups[1].Value.Split('.');
        int n = Math.Max(xa.Length, xb.Length);
        for (int i = 0; i < n; i++)
        {
            int x = 0, y = 0;
            if (i < xa.Length) int.TryParse(xa[i], out x);
            if (i < xb.Length) int.TryParse(xb[i], out y);
            if (x != y) return x > y;
        }
        int ra = ma.Groups[2].Success ? int.Parse(ma.Groups[2].Value) : -1;
        int rb = mb.Groups[2].Success ? int.Parse(mb.Groups[2].Value) : -1;
        if (ra < 0 && rb >= 0) return true;
        if (ra >= 0 && rb < 0) return false;
        return ra > rb;
    }

    static string FindLatestLarpAsset(string kind)
    {
        string used;
        string json = TryGet("https://api.github.com/repos/larpcity/larp/releases?per_page=40&x=" + DateTime.UtcNow.Ticks, 20000, out used);
        if (json == null) return null;
        string bestTag = "", bestName = "", bestUrl = "";
        MatchCollection pm = Regex.Matches(json, "\"prerelease\"\\s*:\\s*(true|false)");
        for (int i = 0; i < pm.Count; i++)
        {
            bool pre = pm[i].Groups[1].Value == "true";
            if (pre && !IncludeRc) continue;
            string seg = ReleaseSegment(json, pm, i);
            foreach (Match m in Regex.Matches(seg, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\""))
            {
                string url = m.Groups[1].Value;
                string fn = url.Substring(url.LastIndexOf('/') + 1);
                if (!fn.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                if (fn.IndexOf("-windows-", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (fn.IndexOf("-amd-", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (fn.IndexOf(kind, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (!IncludeRc && fn.IndexOf("-rc.", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                Match vm = Regex.Match(fn, @"larp-(v\d+(?:\.\d+){1,3}(?:-rc\.\d+)?)-windows-(?:UPDATE|FULL)\.zip", RegexOptions.IgnoreCase);
                if (!vm.Success) continue;
                string tag = vm.Groups[1].Value;
                if (bestTag.Length == 0 || LarpVerNewer(tag, bestTag))
                {
                    bestTag = tag;
                    bestName = fn;
                    bestUrl = url;
                }
            }
        }
        if (bestUrl.Length == 0) return null;
        return bestTag + "|" + bestName + "|" + bestUrl;
    }
    public static string CheckLatestFull()
    {
        if (AmdMode) return CheckLatestAmdFull();
        try
        {
            string found = FindLatestLarpAsset("FULL");
            if (found != null) return found;
        }
        catch { }
        string used;
        string json = TryGet("https://api.github.com/repos/larpcity/larp/releases/latest", 12000, out used);
        if (json == null) throw new Exception(L.T("连不上 GitHub（直连和代理都失败）。"));
        Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
        if (!tag.Success) throw new Exception(L.T("GitHub 返回内容无法解析。"));
        string fullName = "", fullUrl = "", anyName = "", anyUrl = "";
        foreach (Match m in Regex.Matches(json, "\"name\"\\s*:\\s*\"([^\"]+)\"[\\s\\S]*?\"browser_download_url\"\\s*:\\s*\"([^\"]+)\""))
        {
            string nm = m.Groups[1].Value, url = m.Groups[2].Value;
            if (!nm.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
            if (anyUrl.Length == 0) { anyName = nm; anyUrl = url; }
            if (nm.IndexOf("FULL", StringComparison.OrdinalIgnoreCase) >= 0) { fullName = nm; fullUrl = url; }
        }
        if (fullUrl.Length == 0 && anyUrl.Length > 0) { fullName = anyName; fullUrl = anyUrl; }
        if (fullUrl.Length == 0) throw new Exception(L.T("这个 release 里没有 zip 资产。"));
        return tag.Groups[1].Value + "|" + fullName + "|" + fullUrl;
    }

    static string FindLarpRoot(string dir)
    {
        if (File.Exists(Path.Combine(dir, "bin", "larp.exe"))) return dir;
        try
        {
            foreach (string d in Directory.GetDirectories(dir))
            {
                string r = FindLarpRoot(d);
                if (r != null) return r;
            }
        }
        catch { }
        return null;
    }

    static void CopyDir(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        foreach (string f in Directory.GetFiles(src)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
        foreach (string dd in Directory.GetDirectories(src)) CopyDir(dd, Path.Combine(dst, Path.GetFileName(dd)));
    }

    public static string InstallFull(string zipPath, string gameDir)
    {
        string tmp = Path.Combine(Path.GetTempPath(), "larp-full-" + DateTime.Now.ToString("yyyyMMddHHmmss"));
        try
        {
            Directory.CreateDirectory(tmp);
            ZipFile.ExtractToDirectory(zipPath, tmp);
            string larpRoot = FindLarpRoot(tmp);
            if (larpRoot == null) throw new Exception(L.T("FULL 包里没有 bin\\larp.exe。"));
            string target = Path.Combine(gameDir, "Larp");
            CopyDir(larpRoot, target);
            try { File.WriteAllText(Path.Combine(target, "game-dir.txt"), gameDir, new UTF8Encoding(false)); } catch { }
            return target;
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch { }
        }
    }
    public static string LocalVersion(string root)
    {
        try
        {
            string f = Path.Combine(root, "BUILD.txt");
            if (File.Exists(f))
            {
                string line = File.ReadAllLines(f)[0];
                Match m = Regex.Match(line, @"v?\d+(?:\.\d+){1,3}");
                if (m.Success) return m.Value;
                return line.Trim();
            }
        }
        catch { }
        return L.T("未知");
    }

    public const string DlssRepo = "NVIDIA-RTX/Streamline";
    public static readonly string[] DlssDlls = new string[] { "nvngx_dlss.dll", "nvngx_dlssd.dll", "nvngx_dlssg.dll" };

    public static string DlssDir(string root) { return Path.Combine(root, "bin", "dlss"); }

    public static bool DlssInstalled(string root)
    {
        try
        {
            string dir = DlssDir(root);
            foreach (string f in DlssDlls) if (!File.Exists(Path.Combine(dir, f))) return false;
            return true;
        }
        catch { return false; }
    }

    public static string CheckLatestDlss()
    {
        string used;
        string json = TryGet("https://api.github.com/repos/" + DlssRepo + "/releases/latest", 15000, out used);
        if (json == null) throw new Exception(L.T("连不上 GitHub（直连和代理都失败）。"));
        Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
        if (!tag.Success) throw new Exception(L.T("GitHub 返回内容无法解析（可能被代理改写）。"));
        string url = "";
        foreach (Match m in Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\""))
        {
            string u = m.Groups[1].Value;
            string fn = u.Substring(u.LastIndexOf('/') + 1);
            if (!fn.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
            if (fn.IndexOf("aarch64", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (fn.IndexOf("arm64ec", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (fn.IndexOf("streamline", StringComparison.OrdinalIgnoreCase) < 0) continue;
            url = u; break;
        }
        if (url.Length == 0) throw new Exception(L.T("这个 release 里没有 zip 资产。"));
        return tag.Groups[1].Value + "|" + url;
    }

    public static int InstallDlss(string zipPath, string root, out string detail)
    {
        detail = "";
        string dir = DlssDir(root);
        Directory.CreateDirectory(dir);
        int n = 0;
        using (ZipArchive za = ZipFile.OpenRead(zipPath))
        {
            foreach (ZipArchiveEntry e in za.Entries)
            {
                string rel = e.FullName.Replace('\\', '/');
                if (rel.IndexOf("development", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (rel.IndexOf("bin/x64/", StringComparison.OrdinalIgnoreCase) < 0) continue;
                string fn = Path.GetFileName(rel);
                if (string.IsNullOrEmpty(fn)) continue;
                if (!fn.StartsWith("nvngx_dlss", StringComparison.OrdinalIgnoreCase)) continue;
                if (!fn.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
                string dst = Path.Combine(dir, fn);
                try { if (File.Exists(dst)) File.SetAttributes(dst, FileAttributes.Normal); } catch { }
                e.ExtractToFile(dst, true);
                n++;
            }
        }
        if (n == 0) throw new Exception(L.T("DLSS 包里没有 nvngx_dlss DLL（可能不是完整包）。"));
        detail = n + " DLL";
        return n;
    }
    public static string CheckLatestLauncher()
    {
        string used;
        // nocache：避免代理镜像返回旧的 release 信息
        string cacheBust = "?x=" + DateTime.UtcNow.Ticks;
        string json = TryGet("https://api.github.com/repos/TanTanTanS/larp-launcher/releases/latest" + cacheBust, 12000, out used);
        if (json == null) throw new Exception(L.T("连不上 GitHub（直连和代理都失败）。"));
        Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
        if (!tag.Success) throw new Exception(L.T("GitHub 返回内容无法解析（可能被代理改写）。"));
        string tagName = tag.Groups[1].Value;
        string url = "", fallbackUrl = "";
        foreach (Match m in Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\""))
        {
            string u = m.Groups[1].Value;
            string fn = u.Substring(u.LastIndexOf('/') + 1);
            if (!fn.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
            if (fallbackUrl.Length == 0) fallbackUrl = u;
            if (u.IndexOf(tagName, StringComparison.OrdinalIgnoreCase) >= 0) { url = u; break; }
        }
        if (url.Length == 0) url = fallbackUrl;
        return tagName + "|" + url;
    }
    static string HttpGet(string url, int timeoutMs)
    {
        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "larp-launcher";
        req.Accept = "application/vnd.github+json";
        req.Timeout = timeoutMs;
        req.ReadWriteTimeout = timeoutMs;
        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
        using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            return sr.ReadToEnd();
    }

    public static string TryGet(string url, int timeoutMs, out string usedUrl)
    {
        usedUrl = url;
        try { return HttpGet(url, timeoutMs); } catch { }
        foreach (string m in Mirrors)
        {
            try { string body = HttpGet(m + url, timeoutMs); usedUrl = m + url; return body; } catch { }
        }
        return null;
    }

    public static string CheckLatest(string root)
    {
        if (AmdMode) return CheckLatestAmd(root);
        try
        {
            string found = FindLatestLarpAsset("UPDATE");
            if (found != null) return found + "|" + LocalVersion(root);
        }
        catch { }
        string used;
        string json = TryGet("https://api.github.com/repos/larpcity/larp/releases/latest", 12000, out used);
        if (json == null) throw new Exception(L.T("连不上 GitHub（直连和代理都失败）。请用「选择本机 UPDATE 包」离线更新。"));
        Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
        if (!tag.Success) throw new Exception(L.T("GitHub 返回内容无法解析（可能被代理改写）。"));
        string assetName = "", assetUrl = "";
        Match mUpdate = Regex.Match(json, "\"name\"\\s*:\\s*\"([^\"]*?UPDATE[^\"]*?\\.zip)\"[\\s\\S]*?\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase);
        if (mUpdate.Success) { assetName = mUpdate.Groups[1].Value; assetUrl = mUpdate.Groups[2].Value; }
        ReleaseInfo info = new ReleaseInfo();
        info.Tag = tag.Groups[1].Value;
        info.AssetName = assetName;
        info.AssetUrl = assetUrl;
        info.LocalVersion = LocalVersion(root);
        return info.Tag + "|" + info.AssetName + "|" + info.AssetUrl + "|" + info.LocalVersion;
    }

    public static bool AmdMode
    {
        get
        {
            try { return HardwareInfo.IsAmdGpu || Environment.GetEnvironmentVariable("GTA_FORCE_AMD") == "1"; }
            catch { return false; }
        }
    }

    public static bool LocalIsAmd(string root)
    {
        try
        {
            string f = Path.Combine(root, "BUILD.txt");
            return File.Exists(f) && File.ReadAllText(f).IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        catch { return false; }
    }

    static bool VerNewer(string a, string b)
    {
        string[] x = a.TrimStart('v', 'V').Split('.');
        string[] y = b.TrimStart('v', 'V').Split('.');
        int n = Math.Max(x.Length, y.Length);
        for (int i = 0; i < n; i++)
        {
            int m = 0, k = 0;
            if (i < x.Length) int.TryParse(x[i], out m);
            if (i < y.Length) int.TryParse(y[i], out k);
            if (m != k) return m > k;
        }
        return false;
    }

    // 在所有已发布 release 里找最新的 AMD 资产（AMD 版可能落后于 NVIDIA 最新版）
    // 在所有已发布 release 里找最新的 AMD 资产（默认只看正式版，可勾选包含 RC）
    static string[] BestAmdAsset(string kind)
    {
        string used;
        string json = TryGet("https://api.github.com/repos/larpcity/larp/releases?per_page=60&x=" + DateTime.UtcNow.Ticks, 20000, out used);
        if (json == null) throw new Exception(L.T("连不上 GitHub（直连和代理都失败）。"));
        string bestVer = "", bestTag = "", bestName = "", bestUrl = "";
        MatchCollection pm = Regex.Matches(json, "\"prerelease\"\\s*:\\s*(true|false)");
        for (int i = 0; i < pm.Count; i++)
        {
            bool pre = pm[i].Groups[1].Value == "true";
            if (pre && !IncludeRc) continue;
            string seg = ReleaseSegment(json, pm, i);
            foreach (Match m in Regex.Matches(seg, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\""))
            {
                string url = m.Groups[1].Value;
                string fn = url.Substring(url.LastIndexOf('/') + 1);
                if (!fn.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                if (fn.IndexOf("-amd-", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (fn.IndexOf(kind, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (!IncludeRc && fn.IndexOf("-rc.", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                Match vm = Regex.Match(fn, @"larp-(v\d+(?:\.\d+){1,3}(?:-amd(?:\.\d+)?)?)-windows-amd-", RegexOptions.IgnoreCase);
                if (!vm.Success) continue;
                string disp = vm.Groups[1].Value;
                Match nm = Regex.Match(disp, @"v(\d+(?:\.\d+){1,3})");
                string ver = nm.Success ? nm.Groups[1].Value : disp;
                if (bestUrl.Length == 0 || VerNewer(ver, bestVer))
                {
                    bestVer = ver;
                    bestTag = disp;
                    bestName = fn;
                    bestUrl = url;
                }
            }
        }
        if (bestUrl.Length == 0) throw new Exception(L.T("这个 release 里没有 zip 资产。"));
        return new string[] { bestTag, bestVer, bestName, bestUrl };
    }
    static string ReleaseSegment(string json, MatchCollection pm, int i)
    {
        int start = pm[i].Index;
        int end = (i + 1 < pm.Count) ? pm[i + 1].Index : json.Length;
        return json.Substring(start, end - start);
    }


    public static string CheckLatestAmd(string root)
    {
        string[] a = BestAmdAsset("UPDATE");
        return a[0] + "|" + a[2] + "|" + a[3] + "|" + LocalVersion(root) + "|" + a[1];
    }

    public static string CheckLatestAmdFull()
    {
        string[] a = BestAmdAsset("FULL");
        return a[0] + "|" + a[2] + "|" + a[3];
    }
    public static bool Download(string url, string dest, int timeoutMs, out string err)
    {
        err = "";
        try { DownloadFrom(url, dest, timeoutMs); return true; } catch (Exception ex1) { err = ex1.Message; }
        foreach (string m in Mirrors)
        {
            try { DownloadFrom(m + url, dest, timeoutMs); return true; } catch (Exception ex2) { err = ex2.Message; }
        }
        return false;
    }

    public static void DownloadWithProgress(string url, string dest, int timeoutMs, Action<long, long> progress)
    {
        // 直连 + 所有代理同时下载，谁先完成用谁（慢速网络下显著加速）
        string[] srcs = new string[Mirrors.Length + 1];
        srcs[0] = url;
        for (int i = 0; i < Mirrors.Length; i++) srcs[i + 1] = Mirrors[i] + url;
        object gate = new object();
        ManualResetEvent done = new ManualResetEvent(false);
        ManualResetEvent cancel = new ManualResetEvent(false);
        Exception[] errs = new Exception[srcs.Length];
        string[] parts = new string[srcs.Length];
        int winner = -1;
        for (int i = 0; i < srcs.Length; i++)
        {
            int idx = i;
            string src = srcs[idx];
            parts[idx] = dest + ".part" + idx;
            try { if (File.Exists(parts[idx])) File.Delete(parts[idx]); } catch { }
            Thread th = new Thread(delegate ()
            {
                try
                {
                    DownloadProgressFrom(src, parts[idx], timeoutMs, delegate (long got, long total)
                    {
                        if (progress != null) { try { progress(got, total); } catch { } }
                    }, delegate () { return cancel.WaitOne(0); });
                    lock (gate) { if (winner < 0) { winner = idx; done.Set(); cancel.Set(); } }
                }
                catch (Exception ex) { errs[idx] = ex; }
            });
            th.IsBackground = true;
            th.Start();
        }
        done.WaitOne(timeoutMs + 10000);
        int w;
        lock (gate) { w = winner; }
        if (w < 0)
        {
            string last = "";
            foreach (Exception ex in errs) if (ex != null) last = ex.Message;
            throw new Exception(L.T("下载失败：") + (last.Length > 0 ? last : L.T("GitHub 直连和所有代理都不通。")));
        }
        cancel.Set();
        try { if (File.Exists(dest)) File.Delete(dest); } catch { }
        File.Move(parts[w], dest);
        for (int i = 0; i < parts.Length; i++)
        {
            if (i == w) continue;
            try { if (File.Exists(parts[i])) File.Delete(parts[i]); } catch { }
        }
    }

    static void DownloadProgressFrom(string url, string dest, int timeoutMs, Action<long, long> progress)
    {
        DownloadProgressFrom(url, dest, timeoutMs, progress, null);
    }

    static void DownloadProgressFrom(string url, string dest, int timeoutMs, Action<long, long> progress, Func<bool> cancelled)
    {
        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "larp-launcher";
        req.Timeout = timeoutMs;
        req.ReadWriteTimeout = timeoutMs;
        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
        using (Stream s = resp.GetResponseStream())
        using (FileStream fs = File.Create(dest))
        {
            long total = resp.ContentLength;
            byte[] buf = new byte[81920];
            long got = 0;
            int r;
            while ((r = s.Read(buf, 0, buf.Length)) > 0)
                if (cancelled != null && cancelled()) throw new IOException(L.T("已取消"));
            {
                fs.Write(buf, 0, r);
                got += r;
                if (progress != null) progress(got, total);
            }
            if (total > 0 && got != total) throw new IOException(L.T("下载被中断（文件不完整）"));
        }
    }

    static void DownloadFrom(string url, string dest, int timeoutMs)
    {
        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "larp-launcher";
        req.Timeout = timeoutMs;
        req.ReadWriteTimeout = timeoutMs;
        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
        using (Stream s = resp.GetResponseStream())
        using (FileStream fs = File.Create(dest))
            s.CopyTo(fs);
    }

    public static int ApplyZip(string zipPath, string root, out string detail)
    {
        detail = "";
        if (Process.GetProcessesByName("larp").Length > 0)
            throw new Exception(L.T("游戏正在运行，请先退出游戏再更新（bin\\larp.exe 被占用无法覆盖）。"));
        int n = 0;
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string[] skipRoots = new string[] { "data", "cache", "logs", "saves" };
        using (ZipArchive zip = ZipFile.OpenRead(zipPath))
        {
            foreach (ZipArchiveEntry ze in zip.Entries)
            {
                string name = ze.FullName.Replace('\\', '/');
                if (name.Length == 0 || name.EndsWith("/")) continue;
                if (name.StartsWith("/") || name.Contains("..") || name.Contains(":")) continue;
                // 官方 UPDATE 包内部是 Larp/... 前缀，去掉它才能覆盖到游戏根目录
                if (name.Length > 5 && string.Equals(name.Substring(0, 5), "Larp/", StringComparison.OrdinalIgnoreCase))
                    name = name.Substring(5);
                string first = name.Split('/')[0].ToLowerInvariant();
                bool skip = false;
                foreach (string s in skipRoots) if (first == s) { skip = true; break; }
                if (skip) continue;
                string dst = Path.Combine(root, name.Replace('/', Path.DirectorySeparatorChar));
                string dir = Path.GetDirectoryName(dst);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                if (File.Exists(dst))
                {
                    string low = name.ToLowerInvariant();
                    if (low == "options.ini" || low == "controls.ini" || low == "game-dir.txt")
                    {
                        try { File.Copy(dst, dst + ".bak-" + stamp, true); } catch { }
                    }
                }
                ze.ExtractToFile(dst, true);
                n++;
            }
        }
        if (!File.Exists(Path.Combine(root, "bin", "larp.exe")))
            throw new Exception(L.T("更新包里没有 bin\\larp.exe，可能不是完整的 Larp UPDATE 包。"));
        detail = L.T("已覆盖 ") + n + L.T("个文件");
        return n;
    }
}

class UpdateDialog : Form
{
    readonly string root;
    TextBox log;
    Label lblLocal, lblLatest;
    Button btnCheck, btnInstall, btnLocalZip;
    string latestUrl = "", latestTag = "";

    public UpdateDialog(string larpRoot)
    {
        root = larpRoot;
        Text = "更新 Larp";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(600, 430);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Microsoft YaHei UI", 9f);
        BackColor = Color.FromArgb(24, 24, 30);
        ForeColor = Color.White;

        lblLocal = new Label();
        lblLocal.Text = "本地版本：" + Updater.LocalVersion(root);
        lblLocal.SetBounds(20, 16, 560, 24);
        Controls.Add(lblLocal);

        lblLatest = new Label();
        lblLatest.Text = "最新版本：未检查";
        lblLatest.SetBounds(20, 44, 560, 24);
        Controls.Add(lblLatest);

        btnCheck = new Button();
        btnCheck.Text = "检查更新";
        btnCheck.SetBounds(20, 84, 150, 40);
        btnCheck.Click += delegate { CheckAsync(); };
        Controls.Add(btnCheck);

        btnInstall = new Button();
        btnInstall.Text = "下载并安装";
        btnInstall.SetBounds(180, 84, 150, 40);
        btnInstall.Enabled = false;
        btnInstall.Click += delegate { InstallAsync(); };
        Controls.Add(btnInstall);

        btnLocalZip = new Button();
        btnLocalZip.Text = "选择本机 UPDATE 包…";
        btnLocalZip.SetBounds(340, 84, 240, 40);
        btnLocalZip.Click += delegate { LocalZip(); };
        Controls.Add(btnLocalZip);

        log = new TextBox();
        log.Multiline = true;
        log.ReadOnly = true;
        log.ScrollBars = ScrollBars.Vertical;
        log.BackColor = Color.FromArgb(16, 16, 22);
        log.ForeColor = Color.Gainsboro;
        log.Font = new Font("Consolas", 9f);
        log.SetBounds(20, 140, 560, 230);
        Controls.Add(log);

        Button btnClose = new Button();
        btnClose.Text = "关闭";
        btnClose.SetBounds(480, 382, 100, 34);
        btnClose.Click += delegate { Close(); };
        Controls.Add(btnClose);

        Log(L.T("国内网络会自动尝试 GitHub 代理：gh-proxy.com / ghproxy.net / ghfast.top"));
        Log(L.T("也可以从浏览器/网盘下载 Larp 的 UPDATE zip，再用左边「选择本机 UPDATE 包」离线覆盖。"));
    }

    void Log(string s)
    {
        if (log.InvokeRequired) { log.BeginInvoke((MethodInvoker)delegate { Log(s); }); return; }
        log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine);
    }

    void CheckAsync()
    {
        btnCheck.Enabled = false;
        Log(L.T("正在检查 github.com/larpcity/larp 最新 release …"));
        Thread t = new Thread(delegate ()
        {
            try
            {
                string packed = Updater.CheckLatest(root);
                string[] parts = packed.Split('|');
                latestTag = parts[0];
                string assetName = parts[1];
                latestUrl = parts[2];
                string local = parts[3];
                BeginInvoke((MethodInvoker)delegate
                {
                    lblLatest.Text = "最新版本：" + latestTag + (latestUrl.Length == 0 ? L.T("（未找到 UPDATE zip 资产）") : "  ·  " + assetName);
                    btnInstall.Enabled = latestUrl.Length > 0;
                    if (latestTag.TrimStart('v') == local.TrimStart('v')) Log(L.T("当前已是最新版本（") + local + "）。");
                    else if (latestUrl.Length == 0) Log(L.T("发现新版本 ") + latestTag + L.T("，但该 release 里没有 UPDATE zip。"));
                    else Log(L.T("发现新版本 ") + latestTag + L.T("（本地 ") + local + L.T("），点「下载并安装」。"));
                });
            }
            catch (Exception ex)
            {
                BeginInvoke((MethodInvoker)delegate { Log(L.T("检查失败：") + ex.Message); });
            }
            finally
            {
                BeginInvoke((MethodInvoker)delegate { btnCheck.Enabled = true; });
            }
        });
        t.IsBackground = true;
        t.Start();
    }

    void InstallAsync()
    {
        if (latestUrl.Length == 0) return;
        btnCheck.Enabled = false; btnInstall.Enabled = false; btnLocalZip.Enabled = false;
        Log(L.T("开始下载：") + latestUrl);
        Thread t = new Thread(delegate ()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "larp-update-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".zip");
            try
            {
                string err;
                Log(L.T("下载中（大文件可能需要几分钟）…"));
                if (!Updater.Download(latestUrl, tmp, 120000, out err))
                    throw new Exception(L.T("下载失败：") + err);
                long size = new FileInfo(tmp).Length;
                Log(L.T("下载完成 ") + Math.Round(size / 1048576.0, 1) + L.T("MB，开始覆盖…"));
                string detail;
                Updater.ApplyZip(tmp, root, out detail);
                Log(L.T("更新完成：") + detail + L.T("（配置类旧文件已备份 .bak-时间）"));
                Log(L.T(L.T("更新到 ")) + latestTag + "，重启游戏/启动器后生效。");
            }
            catch (Exception ex)
            {
                Log(L.T("更新失败：") + ex.Message);
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                BeginInvoke((MethodInvoker)delegate { btnCheck.Enabled = true; btnLocalZip.Enabled = true; });
            }
        });
        t.IsBackground = true;
        t.Start();
    }

    void LocalZip()
    {
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Filter = "Larp UPDATE 包 (*.zip)|*.zip|所有文件 (*.*)|*.*";
            if (ofd.ShowDialog() != DialogResult.OK) return;
            try
            {
                Log(L.T("开始用本机包覆盖：") + ofd.FileName);
                string detail;
                Updater.ApplyZip(ofd.FileName, root, out detail);
                Log(L.T("更新完成：") + detail);
                Log(L.T("重启游戏/启动器后生效。"));
                lblLocal.Text = "本地版本：" + Updater.LocalVersion(root);
            }
            catch (Exception ex)
            {
                Log(L.T("更新失败：") + ex.Message);
            }
        }
    }
}
class LauncherConfig
{
    public string GameDir = "";
    public string LarpDir = "";
    public string Lang = "zhCN";
    public bool Notice = true;
    public string Bg = "auto";
    public string SavePaths = "";
    public string DlssVersion = "";
    public bool IncludeRc = false;

    public static string FilePath { get { return Path.Combine(LarpLauncher.ExeDir, "launcher.ini"); } }

    public static LauncherConfig Load()
    {
        LauncherConfig c = new LauncherConfig();
        try
        {
            if (File.Exists(FilePath))
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim().ToLowerInvariant();
                    string v = line.Substring(i + 1).Trim();
                    if (k == "game_dir") c.GameDir = v;
                    else if (k == "larp_dir") c.LarpDir = v;
                    else if (k == "lang") c.Lang = v;
                    else if (k == "notice") c.Notice = v != "0";
                    else if (k == "bg") c.Bg = v;
                    else if (k == "save_paths") c.SavePaths = v;
                    else if (k == "dlss_version") c.DlssVersion = v;
                    else if (k == "include_rc") c.IncludeRc = v == "1";
                }
        }
        catch { }
        return c;
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(FilePath, "game_dir=" + GameDir + Environment.NewLine + "larp_dir=" + LarpDir + Environment.NewLine + "lang=" + Lang + Environment.NewLine + "notice=" + (Notice ? "1" : "0") + Environment.NewLine + "bg=" + Bg + Environment.NewLine + "save_paths=" + SavePaths + Environment.NewLine + "dlss_version=" + DlssVersion + Environment.NewLine + "include_rc=" + (IncludeRc ? "1" : "0") + Environment.NewLine, new UTF8Encoding(false));
        }
        catch { }
    }
}
class Btn
{
    public Rectangle Rect;
    public string Text;
    public int Id;
    public bool Hover;
    public bool Drawer;
}

class DarkDialog : Form
{
    readonly string dlgTitle;
    readonly string dlgMessage;
    readonly string[] dlgButtons;
    Rectangle[] rects;
    Rectangle closeRect;
    int hover = -1;
    bool drag;
    Point dragStart;
    public int Choice = -1;
    public bool DontShowAgain { get { return checkOn; } }
    readonly bool withCheck;
    bool checkOn;
    Rectangle checkRect, checkLabelRect;
    float k = 1f;

    public DarkDialog(string title, string message, string[] buttons) : this(title, message, buttons, false) { }

    public DarkDialog(string title, string message, string[] buttons, bool withCheckbox)
    {
        withCheck = withCheckbox;
        dlgTitle = title; dlgMessage = message; dlgButtons = buttons;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Color.FromArgb(18, 18, 26);
        using (Graphics gg = Graphics.FromHwnd(IntPtr.Zero)) k = Math.Max(1f, gg.DpiX / 96f);
        Font msgFont = new Font("Microsoft YaHei UI", 10.5f);
        Size ts = TextRenderer.MeasureText(message, msgFont, new Size(S(560), S(4000)), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        int bw = S(120), bh = S(44), gap = S(14);
        int contentW = Math.Max(S(440), ts.Width + S(10));
        int w = contentW + S(64);
        int checkSpace = withCheckbox ? S(48) : 0;
        int h = S(96) + ts.Height + S(40) + bh + S(26) + checkSpace;
        ClientSize = new Size(w, h);
        try { using (GraphicsPath gp = RoundPath(new Rectangle(0, 0, w, h), S(16))) Region = new Region(gp); } catch { }
        int total = buttons.Length * bw + (buttons.Length - 1) * gap;
        int sx = (w - total) / 2;
        int by = h - S(26) - bh;
        if (withCheckbox)
        {
            checkRect = new Rectangle(S(28), by - S(42), S(24), S(24));
            checkLabelRect = new Rectangle(S(60), by - S(44), w - S(120), S(28));
        }
        rects = new Rectangle[buttons.Length];
        for (int i = 0; i < buttons.Length; i++) rects[i] = new Rectangle(sx + i * (bw + gap), by, bw, bh);
        closeRect = new Rectangle(w - S(42), S(14), S(26), S(26));
    }
    int S(int v) { return (int)Math.Round(v * k); }
    static GraphicsPath RoundPath(Rectangle r, int rad)
    {
        GraphicsPath p = new GraphicsPath();
        int dd = Math.Max(2, rad * 2);
        if (dd > r.Width) dd = r.Width;
        if (dd > r.Height) dd = r.Height;
        p.AddArc(r.X, r.Y, dd, dd, 180, 90);
        p.AddArc(r.Right - dd, r.Y, dd, dd, 270, 90);
        p.AddArc(r.Right - dd, r.Bottom - dd, dd, dd, 0, 90);
        p.AddArc(r.X, r.Bottom - dd, dd, dd, 90, 90);
        p.CloseFigure();
        return p;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 22, 22, 30))) g.FillRectangle(b, ClientRectangle);
        using (Pen p = new Pen(Color.FromArgb(95, 255, 255, 255), 1f)) g.DrawPath(p, RoundPath(new Rectangle(0, 0, Width - 1, Height - 1), S(16)));
        using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 45, 111))) g.FillRectangle(b, S(1), S(66), Width - S(2), S(3));
        TextRenderer.DrawText(g, dlgTitle, new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold), new Rectangle(S(28), S(22), Width - S(86), S(30)), Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        bool ch = closeRect.Contains(PointToClient(Cursor.Position));
        if (ch) { using (SolidBrush b = new SolidBrush(Color.FromArgb(170, 220, 40, 70))) g.FillEllipse(b, closeRect); }
        TextRenderer.DrawText(g, "X", new Font("Segoe UI", 10f, FontStyle.Bold), closeRect, ch ? Color.White : Color.FromArgb(200, 200, 205, 215), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, dlgMessage, new Font("Microsoft YaHei UI", 10.5f), new Rectangle(S(28), S(84), Width - S(56), Height - S(84) - S(96)), Color.FromArgb(232, 214, 216, 226), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.Left | TextFormatFlags.Top);
        if (withCheck)
        {
            using (GraphicsPath gp = RoundPath(checkRect, S(5)))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 30, 30, 42))) g.FillPath(b, gp);
                using (Pen p = new Pen(checkOn ? Color.FromArgb(255, 255, 45, 111) : Color.FromArgb(110, 130, 136, 152), 1.6f)) g.DrawPath(p, gp);
            }
            if (checkOn)
            {
                Rectangle inner = new Rectangle(checkRect.X + S(6), checkRect.Y + S(6), checkRect.Width - S(12), checkRect.Height - S(12));
                using (GraphicsPath gpi = RoundPath(inner, S(3)))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 255, 45, 111))) g.FillPath(b, gpi);
            }
            TextRenderer.DrawText(g, L.T("不再提示"), new Font("Microsoft YaHei UI", 9.5f), checkLabelRect, Color.FromArgb(225, 214, 216, 226), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
        for (int i = 0; i < rects.Length; i++)
        {
            Rectangle r = rects[i];
            bool primary = i == 0;
            bool hov = i == hover;
            using (GraphicsPath gp = RoundPath(r, S(12)))
            {
                Color fill = primary ? (hov ? Color.FromArgb(255, 90, 142) : Color.FromArgb(255, 45, 111)) : (hov ? Color.FromArgb(240, 46, 46, 60) : Color.FromArgb(230, 34, 34, 46));
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
                if (!primary) using (Pen p = new Pen(Color.FromArgb(75, 255, 255, 255), 1f)) g.DrawPath(p, gp);
            }
            TextRenderer.DrawText(g, dlgButtons[i], new Font("Microsoft YaHei UI", 10.5f), r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (drag)
        {
            Point cp = Cursor.Position;
            Location = new Point(Location.X + cp.X - dragStart.X, Location.Y + cp.Y - dragStart.Y);
            dragStart = cp;
            return;
        }
        int nh = -1;
        for (int i = 0; i < rects.Length; i++) if (rects[i].Contains(e.Location)) nh = i;
        if (nh != hover) { hover = nh; Invalidate(); }
        Cursor = (nh >= 0 || closeRect.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (closeRect.Contains(e.Location)) { Choice = -1; DialogResult = DialogResult.Cancel; Close(); return; }
        if (withCheck && (checkRect.Contains(e.Location) || checkLabelRect.Contains(e.Location))) { checkOn = !checkOn; Invalidate(); return; }
        foreach (Rectangle r in rects) if (r.Contains(e.Location)) return;
        drag = true; dragStart = Cursor.Position;
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        drag = false;
        for (int i = 0; i < rects.Length; i++)
        {
            if (!rects[i].Contains(e.Location)) continue;
            Choice = i;
            DialogResult = i == 0 ? DialogResult.OK : DialogResult.Cancel;
            Close();
            return;
        }
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) { Choice = -1; DialogResult = DialogResult.Cancel; Close(); }
        else if (e.KeyCode == Keys.Enter) { Choice = 0; DialogResult = DialogResult.OK; Close(); }
    }
}

static class Dlg
{
    public const string Title = "Grand Theft Auto VI";
    public static bool InfoWithCheck(IWin32Window owner, string text, string title = null)
    {
        using (DarkDialog d = new DarkDialog(title ?? Title, text, new string[] { L.T("确定") }, true))
        {
            if (owner != null) d.StartPosition = FormStartPosition.CenterParent;
            d.ShowDialog(owner);
            return d.DontShowAgain;
        }
    }
    public static void Info(IWin32Window owner, string text, string title = null)
    {
        using (DarkDialog d = new DarkDialog(title ?? Title, text, new string[] { L.T("确定") }))
        {
            if (owner != null) d.StartPosition = FormStartPosition.CenterParent;
            d.ShowDialog(owner);
        }
    }
    public static bool Confirm(IWin32Window owner, string text, string title = null)
    {
        using (DarkDialog d = new DarkDialog(title ?? Title, text, new string[] { L.T("是"), L.T("否") }))
        {
            if (owner != null) d.StartPosition = FormStartPosition.CenterParent;
            return d.ShowDialog(owner) == DialogResult.OK;
        }
    }
    public static int Ask3(IWin32Window owner, string text, string title = null)
    {
        using (DarkDialog d = new DarkDialog(title ?? Title, text, new string[] { L.T("是"), L.T("否"), L.T("取消") }))
        {
            if (owner != null) d.StartPosition = FormStartPosition.CenterParent;
            d.ShowDialog(owner);
            return d.Choice;
        }
    }
}
class SaveManagerForm : Form
{
    class SaveItem
    {
        public string Title;
        public string Dir;
        public string Location;
        public bool IsCurrent;
        public long Bytes;
        public int Files;
        public DateTime Modified;
        public override string ToString() { return Title; }
    }

    readonly string dataRoot;
    readonly string savesDir;
    readonly LauncherConfig cfg;
    readonly List<string> roots = new List<string>();
    readonly ListView list = new ListView();
    readonly Button btnRescan = new Button(), btnAddDir = new Button(), btnLoad = new Button(), btnExport = new Button(), btnImport = new Button(), btnClose = new Button();
    readonly Label lblInfo = new Label();
    bool dragging; Point dragStart;
    volatile bool scanning;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public SaveManagerForm(string larpRoot, LauncherConfig config = null)
    {
        cfg = config;
        string root = larpRoot;
        string dr = Path.Combine(root, "data", "7952987A");
        if (!Directory.Exists(Path.Combine(dr, "saves")))
        {
            try
            {
                foreach (string sub in Directory.GetDirectories(root))
                {
                    string cand = Path.Combine(sub, "data", "7952987A");
                    if (Directory.Exists(Path.Combine(cand, "saves"))) { dr = cand; break; }
                }
            }
            catch { }
        }
        dataRoot = dr;
        savesDir = Path.Combine(dataRoot, "saves");

        // 收集所有已知存档位置：Larp、Darner、VIctory、游戏目录、自定义位置
        AddRoot(dataRoot);
        try
        {
            string lad = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            AddRoot(Path.Combine(lad, "darner", "data", "7952987A"));
            string vil = Path.Combine(lad, "VILauncher", "data");
            if (Directory.Exists(vil))
                foreach (string sub in Directory.GetDirectories(vil)) AddRoot(Path.Combine(sub, "7952987A"));
        }
        catch { }
        if (cfg != null)
        {
            if (!string.IsNullOrEmpty(cfg.GameDir)) AddRoot(Path.Combine(cfg.GameDir, "data", "7952987A"));
            if (!string.IsNullOrEmpty(cfg.SavePaths))
                foreach (string p in cfg.SavePaths.Split(';'))
                    if (p.Trim().Length > 0) AddRoot(p.Trim());
        }

        Text = "存档管理";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Color.FromArgb(18, 18, 26);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        Size = new Size(LarpLauncher.S(1000), LarpLauncher.S(560));
        try
        {
            using (GraphicsPath gp = Round(new Rectangle(0, 0, Width, Height), LarpLauncher.S(16))) Region = new Region(gp);
        }
        catch { }

        Label lblTitle = new Label();
        lblTitle.Text = L.T("存档管理");
        lblTitle.Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold);
        lblTitle.ForeColor = Color.FromArgb(255, 45, 111);
        lblTitle.AutoSize = false;
        lblTitle.SetBounds(LarpLauncher.S(24), LarpLauncher.S(18), LarpLauncher.S(500), LarpLauncher.S(40));
        lblTitle.MouseDown += DragStart; Controls.Add(lblTitle);

        lblInfo.AutoSize = false;
        lblInfo.ForeColor = Color.FromArgb(200, 200, 205, 218);
        lblInfo.Font = new Font("Microsoft YaHei UI", 9f);
        lblInfo.SetBounds(LarpLauncher.S(24), LarpLauncher.S(58), LarpLauncher.S(952), LarpLauncher.S(24));
        Controls.Add(lblInfo);

        list.View = View.Details;
        list.FullRowSelect = true;
        list.GridLines = false;
        list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        list.BackColor = Color.FromArgb(24, 24, 34);
        list.ForeColor = Color.White;
        list.Font = new Font("Microsoft YaHei UI", 9.5f);
        list.BorderStyle = BorderStyle.None;
        list.SetBounds(LarpLauncher.S(24), LarpLauncher.S(88), LarpLauncher.S(952), LarpLauncher.S(360));
        list.Columns.Add(L.T("名称"), LarpLauncher.S(320));
        list.Columns.Add(L.T("来源"), LarpLauncher.S(180));
        list.Columns.Add(L.T("类型"), LarpLauncher.S(100));
        list.Columns.Add(L.T("修改时间"), LarpLauncher.S(150));
        list.Columns.Add(L.T("大小"), LarpLauncher.S(80));
        list.Columns.Add(L.T("文件数"), LarpLauncher.S(60));
        list.DoubleClick += delegate { BtnLoadClick(null, null); };
        Controls.Add(list);

        int by = LarpLauncher.S(470), bh = LarpLauncher.S(46), gap = LarpLauncher.S(10), bx = LarpLauncher.S(24);
        SetupButton(btnRescan, L.T("重新扫描"), bx, by, LarpLauncher.S(130), bh); bx += LarpLauncher.S(130) + gap;
        SetupButton(btnAddDir, L.T("添加位置"), bx, by, LarpLauncher.S(130), bh); bx += LarpLauncher.S(130) + gap;
        SetupButton(btnLoad, L.T("加载到 Larp"), bx, by, LarpLauncher.S(170), bh); bx += LarpLauncher.S(170) + gap;
        SetupButton(btnExport, L.T("导出选中"), bx, by, LarpLauncher.S(130), bh); bx += LarpLauncher.S(130) + gap;
        SetupButton(btnImport, L.T("导入并加载"), bx, by, LarpLauncher.S(160), bh); bx += LarpLauncher.S(160) + gap;
        SetupButton(btnClose, L.T("关闭"), bx, by, LarpLauncher.S(120), bh);

        btnRescan.Click += delegate { Rescan(); };
        btnAddDir.Click += BtnAddDirClick;
        btnLoad.Click += BtnLoadClick;
        btnExport.Click += BtnExportClick;
        btnImport.Click += BtnImportClick;
        btnClose.Click += delegate { Close(); };

        Rescan();
        StartAutoDiscover();
    }

    void AddRoot(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            string full = Path.GetFullPath(path).TrimEnd('\\');
            foreach (string r in roots) if (string.Equals(r, full, StringComparison.OrdinalIgnoreCase)) return;
            roots.Add(full);
        }
        catch { }
    }

    string RootLabel(string root)
    {
        if (string.Equals(root, dataRoot, StringComparison.OrdinalIgnoreCase)) return "Larp";
        string low = root.ToLowerInvariant();
        if (low.Contains("darner")) return "Darner";
        if (low.Contains("vilauncher")) return "VIctory";
        try
        {
            string cur = Path.GetDirectoryName(root.TrimEnd('\\'));
            for (int i = 0; i < 3 && !string.IsNullOrEmpty(cur); i++)
            {
                string nm = Path.GetFileName(cur);
                if (!string.IsNullOrEmpty(nm) && !string.Equals(nm, "data", StringComparison.OrdinalIgnoreCase) && !string.Equals(nm, "saves", StringComparison.OrdinalIgnoreCase))
                    return nm;
                cur = Path.GetDirectoryName(cur);
            }
        }
        catch { }
        return L.T("自动发现");
    }

    void SaveRootsToCfg()
    {
        if (cfg == null) return;
        try
        {
            List<string> parts = new List<string>();
            if (!string.IsNullOrEmpty(cfg.SavePaths))
                foreach (string s2 in cfg.SavePaths.Split(';'))
                    if (s2.Trim().Length > 0) parts.Add(s2.Trim());
            foreach (string r in roots)
            {
                if (string.Equals(r, dataRoot, StringComparison.OrdinalIgnoreCase)) continue;
                bool exists = false;
                foreach (string p2 in parts) if (string.Equals(p2, r, StringComparison.OrdinalIgnoreCase)) exists = true;
                if (!exists) parts.Add(r);
            }
            cfg.SavePaths = string.Join(";", parts.ToArray());
            cfg.Save();
        }
        catch { }
    }

    void StartAutoDiscover()
    {
        if (scanning) return;
        scanning = true;
        try { lblInfo.Text = L.T("正在自动搜索存档位置…"); } catch { }
        System.Threading.Thread th = new System.Threading.Thread(delegate ()
        {
            List<string> found = new List<string>();
            try
            {
                List<string> bases = new List<string>();
                string lad = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string ad = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string up = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (lad.Length > 0) bases.Add(lad);
                if (ad.Length > 0) bases.Add(ad);
                if (up.Length > 0)
                {
                    bases.Add(Path.Combine(up, "Documents"));
                    bases.Add(Path.Combine(up, "Saved Games"));
                }
                try
                {
                    foreach (DriveInfo drv in DriveInfo.GetDrives())
                        if (drv.IsReady && drv.DriveType == DriveType.Fixed) bases.Add(drv.RootDirectory.FullName);
                }
                catch { }
                foreach (string b in bases)
                {
                    if (!Directory.Exists(b)) continue;
                    try { ScanTreeForSaves(b, 4, found); } catch { }
                    if (found.Count > 40) break;
                }
            }
            catch { }
            try
            {
                BeginInvoke(new Action(delegate
                {
                    int added = 0;
                    foreach (string f in found)
                    {
                        int before = roots.Count;
                        AddRoot(f);
                        if (roots.Count > before) added++;
                    }
                    if (added > 0) SaveRootsToCfg();
                    scanning = false;
                    Rescan();
                }));
            }
            catch { scanning = false; }
        });
        th.IsBackground = true;
        th.Start();
    }

    void ScanTreeForSaves(string baseDir, int maxDepth, List<string> found)
    {
        DateTime started = DateTime.Now;
        int visited = 0;
        Queue<KeyValuePair<string, int>> q = new Queue<KeyValuePair<string, int>>();
        q.Enqueue(new KeyValuePair<string, int>(baseDir, 0));
        string[] skip = new string[] { "Windows", "Program Files", "Program Files (x86)", "$Recycle.Bin", "System Volume Information", "Packages", "Temp", "node_modules", ".git", "cache", "logs", "bench", "mod-catalog" };
        while (q.Count > 0)
        {
            if (visited > 60000 || (DateTime.Now - started).TotalSeconds > 45) break;
            KeyValuePair<string, int> cur = q.Dequeue();
            visited++;
            string[] subs;
            try { subs = Directory.GetDirectories(cur.Key); } catch { continue; }
            foreach (string sub in subs)
            {
                string name = Path.GetFileName(sub);
                bool skipIt = false;
                foreach (string sk in skip) if (string.Equals(name, sk, StringComparison.OrdinalIgnoreCase)) { skipIt = true; break; }
                if (skipIt) continue;
                if (string.Equals(name, "7952987A", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        if (Directory.Exists(Path.Combine(sub, "saves")))
                        {
                            bool dup = false;
                            foreach (string f2 in found) if (string.Equals(f2, sub, StringComparison.OrdinalIgnoreCase)) dup = true;
                            if (!dup) found.Add(sub);
                        }
                    }
                    catch { }
                    continue;
                }
                if (cur.Value + 1 < maxDepth) q.Enqueue(new KeyValuePair<string, int>(sub, cur.Value + 1));
            }
        }
    }
    static string ResolveRoot(string p)
    {
        try
        {
            if (string.IsNullOrEmpty(p)) return null;
            string t = p.TrimEnd('\\');
            if (!Directory.Exists(t)) return null;
            if (t.EndsWith("7952987A", StringComparison.OrdinalIgnoreCase)) return t;
            if (Directory.Exists(Path.Combine(t, "saves"))) return t;
            string a = Path.Combine(t, "data", "7952987A");
            if (Directory.Exists(a)) return a;
            a = Path.Combine(t, "7952987A");
            if (Directory.Exists(a)) return a;
            return t;
        }
        catch { return null; }
    }

    static GraphicsPath Round(Rectangle r, int rad)
    {
        GraphicsPath p = new GraphicsPath();
        int dd = Math.Max(2, rad * 2);
        if (dd > r.Width) dd = r.Width;
        if (dd > r.Height) dd = r.Height;
        p.AddArc(r.X, r.Y, dd, dd, 180, 90);
        p.AddArc(r.Right - dd, r.Y, dd, dd, 270, 90);
        p.AddArc(r.Right - dd, r.Bottom - dd, dd, dd, 0, 90);
        p.AddArc(r.X, r.Bottom - dd, dd, dd, 90, 90);
        p.CloseFigure();
        return p;
    }

    void SetupButton(Button b, string text, int x, int y, int w, int h)
    {
        b.Text = text;
        b.SetBounds(x, y, w, h);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Color.FromArgb(80, 84, 96);
        b.BackColor = Color.FromArgb(34, 34, 46);
        b.ForeColor = Color.White;
        b.Font = new Font("Microsoft YaHei UI", 10f);
        Controls.Add(b);
    }

    void DragStart(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        dragging = true; dragStart = Cursor.Position;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (dragging)
        {
            Point cp = Cursor.Position;
            Location = new Point(Location.X + cp.X - dragStart.X, Location.Y + cp.Y - dragStart.Y);
            dragStart = cp;
        }
    }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape) Close(); }

    static bool GameRunning() { return Process.GetProcessesByName("larp").Length > 0; }

    static long DirSize(DirectoryInfo di)
    {
        long n = 0;
        try { foreach (FileInfo f in di.GetFiles()) n += f.Length; foreach (DirectoryInfo d in di.GetDirectories()) n += DirSize(d); } catch { }
        return n;
    }
    static int DirFiles(DirectoryInfo di)
    {
        int n = 0;
        try { n = di.GetFiles("*", SearchOption.AllDirectories).Length; } catch { }
        return n;
    }

    SaveItem MakeItem(string dir, string root, bool current)
    {
        DirectoryInfo di = new DirectoryInfo(dir);
        SaveItem it = new SaveItem();
        bool isLarp = string.Equals(root, dataRoot, StringComparison.OrdinalIgnoreCase);
        it.Location = RootLabel(root);
        it.Dir = dir;
        it.IsCurrent = isLarp && current;
        it.Title = current ? (isLarp ? L.T("当前存档") : it.Location + " · " + L.T("当前存档")) : di.Name;
        it.Modified = di.LastWriteTime;
        it.Bytes = DirSize(di);
        it.Files = DirFiles(di);
        return it;
    }

    void Rescan()
    {
        list.Items.Clear();
        lblInfo.Text = L.T("正在扫描存档…");
        Application.DoEvents();
        int count = 0;
        try
        {
            foreach (string root in roots)
            {
                string sv = Path.Combine(root, "saves");
                if (Directory.Exists(sv)) { AddItem(MakeItem(sv, root, true)); count++; }
                if (Directory.Exists(root))
                    foreach (string sub in Directory.GetDirectories(root, "saves.bak*"))
                    {
                        SaveItem it = MakeItem(sub, root, false);
                        if (it.Files == 0) continue; // 空备份（0 文件）不显示
                        AddItem(it); count++;
                    }
            }
        }
        catch { }
        list.Sort();
        if (count == 0) lblInfo.Text = L.T("没有找到存档");
        else lblInfo.Text = L.T("存档位置") + "：" + roots.Count + "    " + count + " " + L.T("存档");
    }

    void AddItem(SaveItem it)
    {
        ListViewItem li = new ListViewItem(it.Title);
        li.SubItems.Add(it.Location);
        li.SubItems.Add(it.IsCurrent ? L.T("当前存档") : L.T("备份存档"));
        li.SubItems.Add(it.Modified.ToString("yyyy-MM-dd HH:mm"));
        li.SubItems.Add(it.Bytes >= 1048576 ? Math.Round(it.Bytes / 1048576.0, 1) + " MB" : Math.Round(it.Bytes / 1024.0) + " KB");
        li.SubItems.Add(it.Files.ToString());
        li.Tag = it;
        list.Items.Add(li);
    }

    SaveItem Selected()
    {
        if (list.SelectedItems.Count == 0) return null;
        return list.SelectedItems[0].Tag as SaveItem;
    }

    void BtnAddDirClick(object sender, EventArgs e)
    {
        using (FolderBrowserDialog fbd = new FolderBrowserDialog())
        {
            fbd.Description = L.T("选择存档文件夹");
            if (fbd.ShowDialog(this) != DialogResult.OK) return;
            string p = ResolveRoot(fbd.SelectedPath);
            if (p == null) { Dlg.Info(this, L.T("没有找到存档")); return; }
            AddRoot(p);
            if (cfg != null)
            {
                List<string> parts = new List<string>();
                if (!string.IsNullOrEmpty(cfg.SavePaths))
                    foreach (string s2 in cfg.SavePaths.Split(';'))
                        if (s2.Trim().Length > 0) parts.Add(s2.Trim());
                bool exists = false;
                foreach (string s2 in parts) if (string.Equals(s2, p, StringComparison.OrdinalIgnoreCase)) exists = true;
                if (!exists) parts.Add(p);
                cfg.SavePaths = string.Join(";", parts.ToArray());
                cfg.Save();
            }
            Rescan();
        }
    }

    static void CopyDir(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        foreach (string f in Directory.GetFiles(src)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
        foreach (string sd in Directory.GetDirectories(src)) CopyDir(sd, Path.Combine(dst, Path.GetFileName(sd)));
    }

    string NewBackupPath()
    {
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string p = Path.Combine(dataRoot, "saves.bak-" + stamp);
        int i = 2;
        while (Directory.Exists(p)) p = Path.Combine(dataRoot, "saves.bak-" + stamp + "-" + i++);
        return p;
    }

    void BtnLoadClick(object sender, EventArgs e)
    {
        SaveItem it = Selected();
        if (it == null) { return; }
        if (GameRunning()) { Dlg.Info(this, L.T("游戏正在运行，请先退出游戏再操作存档。")); return; }
        if (it.IsCurrent) { Dlg.Info(this, L.T("当前存档已经是加载状态。")); return; }
        try
        {
            string bak = NewBackupPath();
            if (Directory.Exists(savesDir)) Directory.Move(savesDir, bak);
            CopyDir(it.Dir, savesDir);
            Rescan();
            Dlg.Info(this, L.T("已加载存档：") + it.Title);
        }
        catch (Exception ex) { Dlg.Info(this, ex.Message); }
    }

    void BtnExportClick(object sender, EventArgs e)
    {
        SaveItem it = Selected();
        if (it == null) return;
        using (SaveFileDialog sfd = new SaveFileDialog())
        {
            sfd.Filter = "Zip (*.zip)|*.zip";
            sfd.FileName = "larp-save-" + it.Title.Replace(" ", "_") + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip";
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                File.Delete(sfd.FileName);
                ZipFile.CreateFromDirectory(it.Dir, sfd.FileName);
                Dlg.Info(this, L.T("已导出到：") + sfd.FileName);
            }
            catch (Exception ex) { Dlg.Info(this, ex.Message); }
        }
    }

    void BtnImportClick(object sender, EventArgs e)
    {
        if (GameRunning()) { Dlg.Info(this, L.T("游戏正在运行，请先退出游戏再操作存档。")); return; }
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Filter = "Zip (*.zip)|*.zip|All files (*.*)|*.*";
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            string tmp = Path.Combine(Path.GetTempPath(), "larp-save-import-" + DateTime.Now.ToString("yyyyMMddHHmmss"));
            try
            {
                Directory.CreateDirectory(tmp);
                ZipFile.ExtractToDirectory(ofd.FileName, tmp);
                string src = tmp;
                string direct = Path.Combine(tmp, "saves");
                if (Directory.Exists(direct)) src = direct;
                else
                {
                    string[] subs = Directory.GetDirectories(tmp);
                    if (subs.Length == 1)
                    {
                        string inner = Path.Combine(subs[0], "saves");
                        if (Directory.Exists(inner)) src = inner;
                        else if (Directory.Exists(Path.Combine(subs[0], "0009000000000001"))) src = subs[0];
                    }
                }
                if (!Directory.Exists(src) || Directory.GetFileSystemEntries(src).Length == 0) throw new Exception(L.T("没有找到存档"));
                string bak = NewBackupPath();
                if (Directory.Exists(savesDir)) Directory.Move(savesDir, bak);
                CopyDir(src, savesDir);
                try { Directory.Delete(tmp, true); } catch { }
                Rescan();
                Dlg.Info(this, L.T("已加载存档：") + Path.GetFileName(ofd.FileName));
            }
            catch (Exception ex)
            {
                try { Directory.Delete(tmp, true); } catch { }
                Dlg.Info(this, L.T("导入失败：") + ex.Message);
            }
        }
    }
}class BackgroundPickerForm : Form
{
    readonly List<Image> bgs;
    readonly Action<int> applyAction;
    bool autoSel;
    int selected;              // 0..bgs.Count-1
    readonly int count;
    Image[] thumbs;
    Rectangle previewRect, stripRect, applyRect, closeRect, toggleRect, leftRect, rightRect;
    int thumbW, thumbH, thumbGap;
    int hoverThumb = -1;
    int hoverBtn = 0;
    bool drag; Point dragStart;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public BackgroundPickerForm(List<Image> backgrounds, int current, Action<int> applyCb, int currentIndex)
    {
        bgs = backgrounds;
        applyAction = applyCb;
        count = Math.Max(1, bgs.Count);
        autoSel = current < 0;
        selected = autoSel ? currentIndex : current;
        if (selected < 0 || selected >= count) selected = 0;

        Text = L.T("背景选择");
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        KeyPreview = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        BackColor = Color.FromArgb(16, 16, 22);

        int formW = LarpLauncher.S(1104);
        int previewW = formW - LarpLauncher.S(24);
        int previewH = (int)(previewW * 9.0 / 16.0);
        thumbGap = LarpLauncher.S(6);
        thumbW = (previewW - (count - 1) * thumbGap) / count;
        thumbH = thumbW * 9 / 16;
        int stripTotal = count * thumbW + (count - 1) * thumbGap;
        int previewX = LarpLauncher.S(12), previewY = LarpLauncher.S(62);
        int stripY = previewY + previewH + LarpLauncher.S(14);
        int by = stripY + thumbH + LarpLauncher.S(24);
        int formH = by + LarpLauncher.S(46) + LarpLauncher.S(22);
        Size = new Size(formW, formH);
        try { using (GraphicsPath gp = Round(new Rectangle(0, 0, Width, Height), LarpLauncher.S(16))) Region = new Region(gp); } catch { }

        previewRect = new Rectangle(previewX, previewY, previewW, previewH);
        stripRect = new Rectangle((formW - stripTotal) / 2, stripY, stripTotal, thumbH);
        leftRect = new Rectangle(previewX + LarpLauncher.S(14), previewY + previewH / 2 - LarpLauncher.S(25), LarpLauncher.S(50), LarpLauncher.S(50));
        rightRect = new Rectangle(previewX + previewW - LarpLauncher.S(14) - LarpLauncher.S(50), leftRect.Y, LarpLauncher.S(50), LarpLauncher.S(50));

        int btnGap = LarpLauncher.S(18), bw = LarpLauncher.S(170), bh = LarpLauncher.S(46);
        int totalW = LarpLauncher.S(150) + 2 * bw + 2 * btnGap;
        int bx = (formW - totalW) / 2;
        toggleRect = new Rectangle(bx, by, LarpLauncher.S(150), bh); bx += LarpLauncher.S(150) + btnGap;
        applyRect = new Rectangle(bx, by, bw, bh); bx += bw + btnGap;
        closeRect = new Rectangle(bx, by, bw, bh);

        thumbs = new Image[count];
        for (int i = 0; i < count; i++) thumbs[i] = MakeThumb(bgs[i], thumbW * 2, thumbH * 2);
    }

    static GraphicsPath Round(Rectangle r, int rad)
    {
        GraphicsPath p = new GraphicsPath();
        int dd = Math.Max(2, rad * 2);
        if (dd > r.Width) dd = r.Width;
        if (dd > r.Height) dd = r.Height;
        p.AddArc(r.X, r.Y, dd, dd, 180, 90);
        p.AddArc(r.Right - dd, r.Y, dd, dd, 270, 90);
        p.AddArc(r.Right - dd, r.Bottom - dd, dd, dd, 0, 90);
        p.AddArc(r.X, r.Bottom - dd, dd, dd, 90, 90);
        p.CloseFigure();
        return p;
    }

    int ApplyValue() { return autoSel ? -1 : selected; }

    void ApplyAndClose()
    {
        if (applyAction != null) applyAction(ApplyValue());
        Close();
    }

    Image MakeThumb(Image src, int tw, int th)
    {
        Bitmap b = new Bitmap(tw, th);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            double sc = Math.Max((double)tw / src.Width, (double)th / src.Height);
            int iw = (int)(src.Width * sc), ih = (int)(src.Height * sc);
            g.DrawImage(src, (tw - iw) / 2, (th - ih) / 2, iw, ih);
        }
        return b;
    }

    Rectangle ThumbRect(int i)
    {
        return new Rectangle(stripRect.X + i * (thumbW + thumbGap), stripRect.Y, thumbW, thumbH);
    }

    void DrawImageFit(Graphics g, Image img, Rectangle area)
    {
        double sc = Math.Min((double)area.Width / img.Width, (double)area.Height / img.Height);
        int iw = Math.Max(1, (int)(img.Width * sc)), ih = Math.Max(1, (int)(img.Height * sc));
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(img, area.X + (area.Width - iw) / 2, area.Y + (area.Height - ih) / 2, iw, ih);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
        using (Pen border = new Pen(Color.FromArgb(80, 255, 255, 255), 1f)) g.DrawPath(border, Round(new Rectangle(0, 0, Width - 1, Height - 1), LarpLauncher.S(16)));

        TextRenderer.DrawText(g, L.T("背景选择"), new Font("Microsoft YaHei UI", 15f, FontStyle.Bold), new Rectangle(LarpLauncher.S(30), LarpLauncher.S(14), LarpLauncher.S(400), LarpLauncher.S(36)), Color.FromArgb(255, 45, 111), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        string hint = "◀ ▶ 切换   Enter 应用";
        TextRenderer.DrawText(g, hint, new Font("Microsoft YaHei UI", 8.5f), new Rectangle(Width - LarpLauncher.S(30) - LarpLauncher.S(320), LarpLauncher.S(18), LarpLauncher.S(320), LarpLauncher.S(28)), Color.FromArgb(165, 190, 196, 210), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

        DrawImageFit(g, bgs[selected], previewRect);

        DrawArrow(g, leftRect, "◀", hoverBtn == 1);
        DrawArrow(g, rightRect, "▶", hoverBtn == 2);

        for (int i = 0; i < count; i++)
        {
            Rectangle tr = ThumbRect(i);
            bool sel = !autoSel && i == selected;
            bool hov = i == hoverThumb;
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(thumbs[i], tr);
            if (sel) using (Pen sp = new Pen(Color.FromArgb(255, 45, 111), LarpLauncher.S(2))) g.DrawRectangle(sp, tr.X, tr.Y, tr.Width - 1, tr.Height - 1);
            else using (Pen sp = new Pen(Color.FromArgb(hov ? 170 : 70, 255, 255, 255), 1f)) g.DrawRectangle(sp, tr.X, tr.Y, tr.Width - 1, tr.Height - 1);
        }

        DrawButton(g, toggleRect, L.T("轮播"), autoSel, hoverBtn == 5, true);
        DrawButton(g, applyRect, L.T("应用"), true, hoverBtn == 3, false);
        DrawButton(g, closeRect, L.T("关闭"), false, hoverBtn == 4, false);
    }

    void DrawArrow(Graphics g, Rectangle r, string ch, bool hover)
    {
        if (hover) using (SolidBrush hb = new SolidBrush(Color.FromArgb(48, 255, 255, 255))) g.FillEllipse(hb, r);
        Color c = hover ? Color.FromArgb(255, 255, 255) : Color.FromArgb(225, 240, 241, 248);
        TextRenderer.DrawText(g, ch, new Font("Segoe UI", 18f, FontStyle.Bold), r, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    void DrawButton(Graphics g, Rectangle r, string text, bool primary, bool hover, bool toggleStyle)
    {
        using (GraphicsPath gp = Round(r, LarpLauncher.S(13)))
        {
            Color fill;
            if (toggleStyle && !primary) fill = hover ? Color.FromArgb(52, 52, 66) : Color.FromArgb(34, 34, 46);
            else fill = primary ? (hover ? Color.FromArgb(255, 90, 142) : Color.FromArgb(255, 45, 111)) : (hover ? Color.FromArgb(52, 52, 66) : Color.FromArgb(34, 34, 46));
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, gp);
            if (!primary) using (Pen p = new Pen(Color.FromArgb(85, 255, 255, 255), 1f)) g.DrawPath(p, gp);
        }
        TextRenderer.DrawText(g, text, new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold), r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (drag)
        {
            Point cp = Cursor.Position;
            Location = new Point(Location.X + cp.X - dragStart.X, Location.Y + cp.Y - dragStart.Y);
            dragStart = cp;
            return;
        }
        int oldThumb = hoverThumb, oldBtn = hoverBtn;
        hoverThumb = -1;
        for (int i = 0; i < count; i++) if (ThumbRect(i).Contains(e.Location)) { hoverThumb = i; break; }
        hoverBtn = leftRect.Contains(e.Location) ? 1 : rightRect.Contains(e.Location) ? 2 : applyRect.Contains(e.Location) ? 3 : closeRect.Contains(e.Location) ? 4 : (toggleRect.Contains(e.Location) ? 5 : 0);
        if (oldThumb != hoverThumb || oldBtn != hoverBtn) Invalidate();
        Cursor = (hoverThumb >= 0 || hoverBtn > 0) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (closeRect.Contains(e.Location)) { Close(); return; }
        if (applyRect.Contains(e.Location)) { ApplyAndClose(); return; }
        if (toggleRect.Contains(e.Location)) { autoSel = true; Invalidate(); return; }
        if (leftRect.Contains(e.Location)) { autoSel = false; selected = (selected + count - 1) % count; Invalidate(); return; }
        if (rightRect.Contains(e.Location)) { autoSel = false; selected = (selected + 1) % count; Invalidate(); return; }
        for (int i = 0; i < count; i++) if (ThumbRect(i).Contains(e.Location)) { autoSel = false; selected = i; Invalidate(); return; }
        drag = true; dragStart = Cursor.Position;
    }

    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); drag = false; }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
        else if (e.KeyCode == Keys.Left) { autoSel = false; selected = (selected + count - 1) % count; Invalidate(); }
        else if (e.KeyCode == Keys.Right) { autoSel = false; selected = (selected + 1) % count; Invalidate(); }
        else if (e.KeyCode == Keys.Enter) ApplyAndClose();
    }
}
class GtaForm : Form
{
    const int ID_PLAY = 1, ID_LARP = 2, ID_GAME = 3, ID_EXPORT = 4, ID_IMPORT = 5, ID_HELP = 6, ID_LOG = 7, ID_MIN = 8, ID_CLOSE = 9, ID_DRAWER = 10, ID_SHEET = 11, ID_UPDATE = 12, ID_RECHECK = 13, ID_LANG = 14, ID_GAMELINK = 15, ID_SAVES = 16, ID_GITHUB = 17, ID_BG = 18, ID_HOME = 19, ID_ABOUT = 20, ID_LAUNCHER_UPDATE = 21, ID_RC_TOGGLE = 22;

    readonly List<Btn> buttons = new List<Btn>();
    readonly TextBox logBox = new TextBox();
    bool langOpen;
    int langHover = -1;
    Rectangle langRect, langListRect;
    int langItemH;
    static readonly string[] LangNames = new string[] { "简体中文", "繁體中文", "English", "Русский", "Français", "日本語" };
    bool drawerOpen;
    string status = L.T("就绪 · 配置自动写入 Larp 目录");
    string localVer = "";
    string latestTag = "";
    string updateUrl = "";
    bool updateAvailable;
    string updateStatus = "正在检查更新…";
    string primaryBusyText = "";
    string dlssLatestTag = "";
    string dlssLatestUrl = "";
    bool dlssNeedInstall;
    bool dlssUpdateAvailable;
    bool launcherUpdateAvailable;
    bool autoLauncherAfterCheck;
    string launcherLatestTag = "";
    string launcherLatestUrl = "";
    bool bgAuto = true;
    int bgIndex;
    System.Windows.Forms.Timer bgTimer;
    Rectangle drawerRect, logRect;
    LauncherConfig cfg;

    bool HasLarp { get { return Updater.IsLarpDir(LarpLauncher.Root); } }
    bool HasGame { get { return Updater.IsGameDir(LarpLauncher.GameDir); } }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, IntPtr dwExtraInfo);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [System.Runtime.InteropServices.DllImport("imm32.dll")]
    static extern IntPtr ImmAssociateContext(IntPtr hWnd, IntPtr hIMC);
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr LoadKeyboardLayout(string pwszKLID, uint Flags);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    // 把窗口输入法切成英文并摘掉 IME 上下文（中文输入法会吃掉游戏按键）
    static void ForceEnglishInput(IntPtr hwnd)
    {
        try
        {
            ImmAssociateContext(hwnd, IntPtr.Zero);
            IntPtr en = LoadKeyboardLayout("00000409", 1);
            if (en != IntPtr.Zero) PostMessage(hwnd, 0x0051, IntPtr.Zero, en); // WM_INPUTLANGCHANGEREQUEST
        }
        catch { }
    }

    static void ForceForeground(IntPtr hwnd)
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == hwnd) return;
            uint pid;
            uint fgThread = GetWindowThreadProcessId(fg, out pid);
            uint cur = GetCurrentThreadId();
            bool attached = fgThread != 0 && AttachThreadInput(cur, fgThread, true);
            try
            {
                ShowWindow(hwnd, 9);
                SetForegroundWindow(hwnd);
            }
            finally
            {
                if (attached) AttachThreadInput(cur, fgThread, false);
            }
        }
        catch { }
    }

    static void TapKey(byte vk, int holdMs)
    {
        keybd_event(vk, 0, 0, IntPtr.Zero);
        Thread.Sleep(holdMs);
        keybd_event(vk, 0, 2, IntPtr.Zero);
    }

    static int TitleDraws(string title)
    {
        if (string.IsNullOrEmpty(title)) return -1;
        int i = title.IndexOf(" draws/frame");
        if (i <= 0) return -1;
        int j = i - 1;
        while (j >= 0 && (title[j] == ' ' || (title[j] >= '0' && title[j] <= '9'))) j--;
        string num = title.Substring(j + 1, i - j - 1).Trim();
        int v;
        return int.TryParse(num, out v) ? v : -1;
    }

    public GtaForm(LauncherConfig launcherCfg)
    {
        cfg = launcherCfg;
        if (!string.IsNullOrEmpty(cfg.Bg) && cfg.Bg != "auto")
        {
            int bi;
            if (int.TryParse(cfg.Bg, out bi)) { bgAuto = false; bgIndex = Math.Max(0, bi); }
        }
        if (LarpLauncher.Bgs.Count > 1)
        {
            if (bgAuto) { try { bgIndex = new Random().Next(LarpLauncher.Bgs.Count); } catch { } }
            bgTimer = new System.Windows.Forms.Timer();
            bgTimer.Interval = 12000;
            bgTimer.Tick += delegate
            {
                if (!bgAuto || LarpLauncher.Bgs.Count < 2) return;
                bgIndex = (bgIndex + 1) % LarpLauncher.Bgs.Count;
                Invalidate();
            };
            bgTimer.Start();
        }
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) LarpLauncher.K = Math.Max(1.0, g.DpiX / 96.0);
        int W = LarpLauncher.S(1360), H = LarpLauncher.S(860);
        ClientSize = new Size(W, H);
        Text = "Grand Theft Auto VI";
        BackColor = Color.FromArgb(10, 10, 14);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        try { using (GraphicsPath wpath = Round(new Rectangle(0, 0, W, H), LarpLauncher.S(14))) Region = new Region(wpath); } catch { }

        drawerRect = new Rectangle(W - LarpLauncher.S(520), 0, LarpLauncher.S(520), H);
        logRect = new Rectangle(drawerRect.X + LarpLauncher.S(32), LarpLauncher.S(706), LarpLauncher.S(456), H - LarpLauncher.S(706) - LarpLauncher.S(32));

        // 主界面：左下角开始游戏
        buttons.Add(new Btn { Rect = new Rectangle(LarpLauncher.S(40), H - LarpLauncher.S(106), LarpLauncher.S(336), LarpLauncher.S(70)), Text = "开始游戏", Id = ID_PLAY });
        // 右上角：设置 / 最小化 / 关闭
        // 第一行：窗口按钮（右上角，间距拉开）
        int wy = LarpLauncher.S(8), wh = LarpLauncher.S(24), topGap = LarpLauncher.S(14), topRight = LarpLauncher.S(14);
        int winW = LarpLauncher.S(26);
        int closeX = W - topRight - winW;
        int minX = closeX - topGap - winW;
        buttons.Add(new Btn { Rect = new Rectangle(closeX, wy, winW, wh), Text = "✕", Id = ID_CLOSE });
        buttons.Add(new Btn { Rect = new Rectangle(minX, wy, winW, wh), Text = "—", Id = ID_MIN });
        // 第二行右侧：只保留「设置」标签
        int tabY = LarpLauncher.S(56), tabH = LarpLauncher.S(44), tabW = LarpLauncher.S(96);
        int setX = W - LarpLauncher.S(188);
        buttons.Add(new Btn { Rect = new Rectangle(setX, tabY, tabW, tabH), Text = "设置", Id = ID_DRAWER });

        // 抽屉内容
        int dx = drawerRect.X + LarpLauncher.S(32);
        int cw = drawerRect.Right - LarpLauncher.S(32) - LarpLauncher.S(92);
        buttons.Add(new Btn { Rect = new Rectangle(cw, LarpLauncher.S(196), LarpLauncher.S(92), LarpLauncher.S(34)), Text = "选择", Id = ID_LARP, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(cw, LarpLauncher.S(280), LarpLauncher.S(92), LarpLauncher.S(34)), Text = "选择", Id = ID_GAME, Drawer = true });
        int listRight = drawerRect.Right - LarpLauncher.S(32);
        int rowW = LarpLauncher.S(102), rowGap = LarpLauncher.S(6), rowH = LarpLauncher.S(32);
        int c1 = listRight - rowW, c0 = c1 - rowGap - rowW;
        buttons.Add(new Btn { Rect = new Rectangle(c0, LarpLauncher.S(360), rowW, rowH), Text = "导出配置", Id = ID_EXPORT, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(c1, LarpLauncher.S(360), rowW, rowH), Text = "导入配置", Id = ID_IMPORT, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(c0, LarpLauncher.S(422), rowW, rowH), Text = "使用说明", Id = ID_HELP, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(c1, LarpLauncher.S(422), rowW, rowH), Text = "离线更新包", Id = ID_UPDATE, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(c0, LarpLauncher.S(484), rowW, rowH), Text = "获取游戏本体", Id = ID_GAMELINK, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(c1, LarpLauncher.S(484), rowW, rowH), Text = "存档管理", Id = ID_SAVES, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(c0, LarpLauncher.S(546), rowW, rowH), Text = "GitHub 发布页", Id = ID_GITHUB, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(c1, LarpLauncher.S(546), rowW, rowH), Text = "背景", Id = ID_BG, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(dx, LarpLauncher.S(600), listRight - dx, LarpLauncher.S(40)), Text = "包含 RC 版本", Id = ID_RC_TOGGLE, Drawer = true });
                int dIcon = LarpLauncher.S(36), dGap = LarpLauncher.S(14), dRight = LarpLauncher.S(30);
        int dCloseX = drawerRect.Right - dRight - dIcon;
        int dUpdX = dCloseX - dGap - dIcon;
        buttons.Add(new Btn { Rect = new Rectangle(dUpdX, LarpLauncher.S(26), dIcon, dIcon), Text = "↻", Id = ID_LAUNCHER_UPDATE, Drawer = true });
        buttons.Add(new Btn { Rect = new Rectangle(dCloseX, LarpLauncher.S(26), dIcon, dIcon), Text = "✕", Id = ID_SHEET, Drawer = true });

        logBox.Multiline = true;
        logBox.ReadOnly = true;
        logBox.BorderStyle = BorderStyle.None;
        logBox.BackColor = Color.FromArgb(22, 22, 30);
        logBox.ForeColor = Color.Gainsboro;
        logBox.Font = new Font("Consolas", 9f);
        logBox.ScrollBars = ScrollBars.Vertical;
        logBox.Visible = false;
        logBox.SetBounds(logRect.X, logRect.Y, logRect.Width, logRect.Height);
        Controls.Add(logBox);

        langRect = new Rectangle(drawerRect.X + LarpLauncher.S(112), LarpLauncher.S(656), LarpLauncher.S(376), LarpLauncher.S(36));
        langItemH = LarpLauncher.S(36);
        langListRect = new Rectangle(langRect.X, langRect.Bottom + LarpLauncher.S(6), langRect.Width, langItemH * 6);
        RefreshUi();
    }

    void RefreshUi()
    {
        status = L.T("就绪 · 配置自动写入 Larp 目录");
        launcherUpdateAvailable = false;
        if (HasLarp)
        {
            localVer = Updater.LocalVersion(LarpLauncher.Root);
            updateAvailable = false;
            updateStatus = L.T("本地版本 ") + localVer + L.T(" · 检查更新中…");
            Thread uc = new Thread(CheckUpdatesThread);
            uc.IsBackground = true;
            uc.Start();
        }
        else
        {
            localVer = "";
            updateAvailable = false;
            dlssNeedInstall = false;
            dlssUpdateAvailable = false;
            updateStatus = HasGame ? L.T("尚未安装 Larp —— 点「安装 Larp」联网安装") : L.T("尚未设置游戏路径 —— 点「配置游戏」");
        }
        Invalidate();
    }

        static bool VersionGreater(string remote, string local)
    {
        return Updater.LarpVerNewer(remote, local);
    }

    void CheckUpdatesThread()
    {
        string st = "";
        string tag = "", url = "", local = "";
        bool newer = false, needDlss = false, updDlss = false, launcherUpd = false;
        string dTag = "", dUrl = "", dSt = "", adoptDlss = "", lTag = "", lUrl = "";
        try
        {
            bool amd = Updater.AmdMode;
            string packed = Updater.CheckLatest(LarpLauncher.Root);
            string[] parts = packed.Split('|');
            tag = parts[0]; url = parts[2]; local = parts[3];
            string numTag = parts.Length > 4 ? parts[4] : tag;
            newer = VersionGreater(numTag, local) || (amd && !Updater.LocalIsAmd(LarpLauncher.Root) && tag.Length > 0);
            if (newer && url.Length > 0) st = L.T("本地版本 ") + local + L.T(" · 发现新版本 ") + tag + L.T("，可一键更新");
            else if (newer) st = L.T("本地版本 ") + local + L.T(" · 发现 ") + tag + L.T("（无 UPDATE 包）");
            else st = L.T("本地版本 ") + local + L.T(" · 已是最新");
            if (amd) st += " (AMD)";
            // DLSS（NVIDIA Streamline）检查
            if (Updater.IsLarpDir(LarpLauncher.Root))
            {
                try
                {
                    string packedD = Updater.CheckLatestDlss();
                    string[] dp = packedD.Split('|');
                    dTag = dp[0];
                    dUrl = dp.Length > 1 ? dp[1] : "";
                    if (!Updater.DlssInstalled(LarpLauncher.Root))
                    {
                        needDlss = true;
                        dSt = L.T("DLSS 未安装");
                    }
                    else
                    {
                        string localD = cfg != null ? cfg.DlssVersion : "";
                        if (string.IsNullOrEmpty(localD))
                        {
                            adoptDlss = dTag;
                            dSt = L.T("DLSS 已是最新");
                        }
                        else if (VersionGreater(dTag, localD))
                        {
                            updDlss = true;
                            dSt = L.T("DLSS 有更新 ") + dTag;
                        }
                        else dSt = L.T("DLSS 已是最新");
                    }
                }
                catch { }
            }
            // 启动器自身更新
            try
            {
                string packedL = Updater.CheckLatestLauncher();
                string[] lp = packedL.Split('|');
                lTag = lp[0];
                lUrl = lp.Length > 1 ? lp[1] : "";
                launcherUpd = lUrl.Length > 0 && VersionGreater(lTag, LarpLauncher.LauncherVersion);
            }
            catch { }
        }
        catch
        {
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    updateStatus = L.T("本地版本 ") + localVer + L.T(" · 离线（检查更新失败）");
                    Invalidate();
                });
            }
            catch { }
            return;
        }
        if (dSt.Length > 0) st += " · " + dSt;
        if (lTag.Length > 0) st += " · " + (launcherUpd ? (L.T("启动器有更新") + " " + lTag) : L.T("启动器已是最新"));
        try
        {
            BeginInvoke((MethodInvoker)delegate
            {
                localVer = local;
                latestTag = tag;
                updateUrl = url;
                updateAvailable = newer && url.Length > 0;
                dlssLatestTag = dTag;
                dlssLatestUrl = dUrl;
                dlssNeedInstall = needDlss;
                dlssUpdateAvailable = updDlss;
                launcherUpdateAvailable = launcherUpd;
                launcherLatestTag = lTag;
                launcherLatestUrl = lUrl;
                if (autoLauncherAfterCheck)
                {
                    autoLauncherAfterCheck = false;
                    if (launcherUpd) StartLauncherUpdate();
                }
                if (adoptDlss.Length > 0 && cfg != null && string.IsNullOrEmpty(cfg.DlssVersion))
                {
                    cfg.DlssVersion = adoptDlss;
                    cfg.Save();
                }
                updateStatus = st;
                Invalidate();
            });
        }
        catch { }
    }

    void Recheck()
    {
        if (LarpLauncher.Busy) return;
        if (!HasLarp) { ConfigureGame(); return; }
        updateStatus = L.T("本地版本 ") + localVer + L.T(" · 检查更新中…");
        Invalidate();
        Thread t = new Thread(CheckUpdatesThread);
        t.IsBackground = true;
        t.Start();
    }

    void StartUpdate()
    {
        if (Process.GetProcessesByName("larp").Length > 0)
        {
            Dlg.Info(this, L.T("游戏正在运行，请先退出游戏再更新。"));
            return;
        }
        string tag = latestTag, url = updateUrl;
        LarpLauncher.Busy = true;
        primaryBusyText = "正在更新…";
        updateStatus = "正在下载 " + tag + " …";
        Invalidate();
        Thread t = new Thread(delegate ()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "larp-update-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".zip");
            try
            {
                Updater.DownloadWithProgress(url, tmp, 180000, delegate (long got, long total)
                {
                    try
                    {
                        string pct = total > 0 ? " " + (got * 100 / total) + "%" : " " + Math.Round(got / 1048576.0, 1) + " MB";
                        BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在下载 ") + tag + "…" + pct; Invalidate(); });
                    }
                    catch { }
                });
                string detail;
                Updater.ApplyZip(tmp, LarpLauncher.Root, out detail);
                try { File.Delete(tmp); } catch { }
                BeginInvoke((MethodInvoker)delegate
                {
                    localVer = Updater.LocalVersion(LarpLauncher.Root);
                    updateAvailable = false;
                    primaryBusyText = "";
                    LarpLauncher.Busy = false;
                    updateStatus = L.T("已更新到 ") + tag + L.T("，重启游戏生效");
                    Log(L.T("已更新到 ") + tag + "：" + detail);
                    status = "";
                    Invalidate();
                });
            }
            catch (Exception ex)
            {
                try { File.Delete(tmp); } catch { }
                BeginInvoke((MethodInvoker)delegate
                {
                    primaryBusyText = "";
                    LarpLauncher.Busy = false;
                    updateStatus = L.T("更新失败：") + ex.Message;
                    Invalidate();
                    Dlg.Info(this, L.T("更新失败：") + ex.Message + "\n\n可以在「设置」里用「离线更新包」手动覆盖。");
                });
            }
        });
        t.IsBackground = true;
        t.Start();
    }
    void StartDlssInstall()
    {
        if (LarpLauncher.Busy) return;
        if (!HasLarp) { InstallLarp(); return; }
        if (Process.GetProcessesByName("larp").Length > 0)
        {
            Dlg.Info(this, L.T("游戏正在运行，请先退出游戏再安装 DLSS。"));
            return;
        }
        string tag0 = dlssLatestTag, url0 = dlssLatestUrl;
        LarpLauncher.Busy = true;
        primaryBusyText = dlssNeedInstall ? "正在安装 DLSS…" : "正在更新 DLSS…";
        updateStatus = L.T("正在获取 DLSS 最新版本…");
        Invalidate();
        Thread t = new Thread(delegate ()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "streamline-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".zip");
            try
            {
                string tag = tag0, url = url0;
                if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(tag))
                {
                    string packedD = Updater.CheckLatestDlss();
                    string[] dp = packedD.Split('|');
                    tag = dp[0]; url = dp.Length > 1 ? dp[1] : "";
                }
                // 旧 DLL 先备份
                try
                {
                    string dir = Updater.DlssDir(LarpLauncher.Root);
                    if (Directory.Exists(dir))
                    {
                        string bak = Path.Combine(LarpLauncher.Root, "bin", "dlss.bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                        Directory.CreateDirectory(bak);
                        foreach (string f in Directory.GetFiles(dir, "*.dll"))
                            File.Copy(f, Path.Combine(bak, Path.GetFileName(f)), true);
                    }
                }
                catch { }
                BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在下载 DLSS ") + tag + " …"; Invalidate(); });
                Updater.DownloadWithProgress(url, tmp, 900000, delegate (long got, long total)
                {
                    try
                    {
                        string pct = total > 0 ? " " + (got * 100 / total) + "%" : " " + Math.Round(got / 1048576.0, 1) + " MB";
                        BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在下载 DLSS ") + tag + "…" + pct; Invalidate(); });
                    }
                    catch { }
                });
                BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在解压 DLSS…"); Invalidate(); });
                string detail;
                Updater.InstallDlss(tmp, LarpLauncher.Root, out detail);
                try { File.Delete(tmp); } catch { }
                BeginInvoke((MethodInvoker)delegate
                {
                    LarpLauncher.Busy = false;
                    primaryBusyText = "";
                    dlssNeedInstall = false;
                    dlssUpdateAvailable = false;
                    dlssLatestTag = tag;
                    if (cfg != null) { cfg.DlssVersion = tag; cfg.Save(); }
                    updateStatus = L.T("DLSS 已更新到 ") + tag + L.T("，重启游戏生效");
                    Log(L.T("DLSS 已更新到 ") + tag + "：" + detail);
                    status = "";
                    Invalidate();
                });
            }
            catch (Exception ex)
            {
                try { File.Delete(tmp); } catch { }
                BeginInvoke((MethodInvoker)delegate
                {
                    LarpLauncher.Busy = false;
                    primaryBusyText = "";
                    updateStatus = L.T("DLSS 安装失败：") + ex.Message;
                    Invalidate();
                    Dlg.Info(this, L.T("DLSS 安装失败：") + ex.Message);
                });
            }
        });
        t.IsBackground = true;
        t.Start();
    }
    void StartLauncherUpdate()
    {
        if (LarpLauncher.Busy) return;
        string url = launcherLatestUrl, tag = launcherLatestTag;
        LarpLauncher.Busy = true;
        primaryBusyText = "正在更新启动器…";
        updateStatus = L.T("正在下载启动器…");
        Invalidate();
        Thread t = new Thread(delegate ()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "larp-launcher-update-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".exe");
            try
            {
                if (string.IsNullOrEmpty(url))
                {
                    string packedL = Updater.CheckLatestLauncher();
                    string[] lp = packedL.Split('|');
                    tag = lp[0];
                    url = lp.Length > 1 ? lp[1] : "";
                }
                BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在下载启动器") + " " + tag + " …"; Invalidate(); });
                Action<long, long> prog = delegate (long got, long total)
                {
                    try
                    {
                        string pct = total > 0 ? " " + (got * 100 / total) + "%" : " " + Math.Round(got / 1048576.0, 1) + " MB";
                        BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在下载启动器") + " " + tag + "…" + pct; Invalidate(); });
                    }
                    catch { }
                };
                try { Updater.DownloadWithProgress(url, tmp, 300000, prog); }
                catch { Thread.Sleep(1500); Updater.DownloadWithProgress(url, tmp, 300000, prog); }
                if (!File.Exists(tmp) || new FileInfo(tmp).Length < 3000000) throw new Exception(L.T("下载被中断（文件不完整），已取消替换。请重试，或到 Releases 手动下载。"));
                // 校验下载到的启动器版本（防止代理缓存返回旧文件）
                Version newVer = null, curVer = Version.Parse(LarpLauncher.LauncherVersion);
                try
                {
                    string fv = FileVersionInfo.GetVersionInfo(tmp).FileVersion;
                    if (!string.IsNullOrEmpty(fv)) Version.TryParse(fv.Split(' ')[0], out newVer);
                }
                catch { }
                if (newVer == null || newVer <= curVer)
                    throw new Exception(L.T("下载到的启动器版本不正确（可能是代理缓存旧文件），已取消替换。必要时请到 Releases 手动下载。"));
                string exe = Application.ExecutablePath;
                string procName = Path.GetFileNameWithoutExtension(exe);
                string log = Path.Combine(Path.GetTempPath(), "larp_launcher_update.log");
                string qLog = log.Replace("\x27", "\x27\x27"), qProc = procName.Replace("\x27", "\x27\x27"), qTmp = tmp.Replace("\x27", "\x27\x27"), qExe = exe.Replace("\x27", "\x27\x27");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("$ErrorActionPreference='SilentlyContinue'");
                sb.AppendLine("function W($m){ \"$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $m\" | Out-File -LiteralPath '" + qLog + "' -Append -Encoding UTF8 }");
                sb.AppendLine("W 'swap start'");
                sb.AppendLine("Start-Sleep -Milliseconds 800");
                sb.AppendLine("$deadline=(Get-Date).AddSeconds(60)");
                sb.AppendLine("while((Get-Date) -lt $deadline){ $p=Get-Process -Name '" + qProc + "' -ErrorAction SilentlyContinue; if(-not $p){break}; Start-Sleep -Milliseconds 700 }");
                sb.AppendLine("$ok=$false; $err=''");
                sb.AppendLine("for($i=0;$i -lt 40;$i++){ try{ Copy-Item -LiteralPath '" + qTmp + "' -Destination '" + qExe + "' -Force -ErrorAction Stop; $ok=$true; break }catch{ $err=$_.Exception.Message; Start-Sleep -Milliseconds 500 } }");
                sb.AppendLine("if($ok){ W 'copied'; try{ Start-Process -FilePath '" + qExe + "' }catch{ W ('start failed: '+$_.Exception.Message) }; W 'started'; Remove-Item -LiteralPath '" + qTmp + "' -Force }");
                sb.AppendLine("else { W ('copy failed: '+$err); $ef=Join-Path (Split-Path -Parent '" + qExe + "') 'larp-update-error.txt'; ('更新启动器失败：'+$err) | Out-File -LiteralPath $ef -Encoding UTF8 }");
                sb.AppendLine("Remove-Item -LiteralPath $PSCommandPath -Force");
                string ps1 = Path.Combine(Path.GetTempPath(), "larp-launcher-swap-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".ps1");
                File.WriteAllText(ps1, sb.ToString(), new UTF8Encoding(true));
                Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + ps1 + "\"") { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden });
                try { BeginInvoke((MethodInvoker)delegate { Application.Exit(); }); } catch { Environment.Exit(0); }
            }
            catch (Exception ex)
            {
                try { File.Delete(tmp); } catch { }
                BeginInvoke((MethodInvoker)delegate
                {
                    LarpLauncher.Busy = false;
                    primaryBusyText = "";
                    updateStatus = L.T("启动器更新失败：") + ex.Message;
                    Invalidate();
                    Dlg.Info(this, L.T("启动器更新失败：") + ex.Message + "\n\n也可以到 GitHub Releases 手动下载替换。");
                });
            }
        });
        t.IsBackground = true;
        t.Start();
    }
    static GraphicsPath Round(Rectangle r, int rad)
    {
        GraphicsPath p = new GraphicsPath();
        int dd = Math.Max(2, rad * 2);
        if (dd > r.Width) dd = r.Width;
        if (dd > r.Height) dd = r.Height;
        p.AddArc(r.X, r.Y, dd, dd, 180, 90);
        p.AddArc(r.Right - dd, r.Y, dd, dd, 270, 90);
        p.AddArc(r.Right - dd, r.Bottom - dd, dd, dd, 0, 90);
        p.AddArc(r.X, r.Bottom - dd, dd, dd, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void FillRound(Graphics g, Rectangle r, int rad, Color c)
    {
        using (GraphicsPath p = Round(r, rad)) using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
    }

    static void StrokeRound(Graphics g, Rectangle r, int rad, Color c)
    {
        using (GraphicsPath p = Round(r, rad)) using (Pen pen = new Pen(c, 1f)) g.DrawPath(pen, p);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        int W = ClientSize.Width, H = ClientSize.Height;
        g.Clear(Color.FromArgb(10, 10, 14));

        Image bgImg = CurrentBg();
        if (bgImg != null)
        {
            double sc = Math.Max((double)W / bgImg.Width, (double)H / bgImg.Height);
            int iw = (int)(bgImg.Width * sc), ih = (int)(bgImg.Height * sc);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(bgImg, (W - iw) / 2, (H - ih) / 2, iw, ih);
        }
        using (LinearGradientBrush br = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(2, W), Math.Max(2, H)),
            Color.FromArgb(225, 6, 6, 11), Color.FromArgb(0, 6, 6, 11), LinearGradientMode.Horizontal))
        {
            ColorBlend cb = new ColorBlend(5);
            cb.Colors = new Color[] { Color.FromArgb(225, 6, 6, 11), Color.FromArgb(0, 6, 6, 11), Color.FromArgb(0, 6, 6, 11), Color.FromArgb(45, 6, 6, 11), Color.FromArgb(135, 6, 6, 11) };
            cb.Positions = new float[] { 0f, 0.58f, 0.74f, 0.88f, 1f };
            br.InterpolationColors = cb;
            g.FillRectangle(br, 0, 0, W, H);
        }
        int gh = (int)(H * 0.32);
        using (LinearGradientBrush br2 = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(2, W), Math.Max(2, H)),
            Color.FromArgb(0, 0, 0, 0), Color.FromArgb(200, 0, 0, 0), LinearGradientMode.Vertical))
        {
            ColorBlend cb2 = new ColorBlend(3);
            cb2.Colors = new Color[] { Color.FromArgb(0, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(200, 0, 0, 0) };
            cb2.Positions = new float[] { 0f, 1f - (float)gh / Math.Max(1, H), 1f };
            br2.InterpolationColors = cb2;
            g.FillRectangle(br2, 0, 0, W, H);
        }

        // 标志 + 标题
        if (LarpLauncher.Logo != null)
        {
            int bx = LarpLauncher.S(40), byy = LarpLauncher.S(36), bs = LarpLauncher.S(84);
            using (GraphicsPath clip = Round(new Rectangle(bx, byy, bs, bs), LarpLauncher.S(16)))
            {
                g.SetClip(clip);
                g.DrawImage(LarpLauncher.Logo, bx, byy, bs, bs);
                g.ResetClip();
            }
        }
        TextRenderer.DrawText(g, "Grand Theft Auto VI", new Font("Microsoft YaHei UI", 27f, FontStyle.Bold), new Rectangle(LarpLauncher.S(142), LarpLauncher.S(36), LarpLauncher.S(860), LarpLauncher.S(84)), Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);


        // 未配置提示
        if (!HasGame)
            TextRenderer.DrawText(g, L.T("未设置游戏路径 —— 点左下角「配置游戏」选择游戏根目录"), new Font("Microsoft YaHei UI", 9.5f), new Point(LarpLauncher.S(40), H - LarpLauncher.S(240)), Color.FromArgb(255, 196, 90));
        else if (!HasLarp)
            TextRenderer.DrawText(g, L.T("已设置游戏，但没有 Larp —— 点左下角「安装 Larp」联网安装，或在设置里选择已有目录"), new Font("Microsoft YaHei UI", 9.5f), new Point(LarpLauncher.S(40), H - LarpLauncher.S(240)), Color.FromArgb(255, 196, 90));

        // 状态（左下按钮上方）
        if (status.Length > 0 && status != L.T("就绪 · 配置自动写入 Larp 目录"))
            TextRenderer.DrawText(g, L.T(status), new Font("Microsoft YaHei UI", 10f), new Point(LarpLauncher.S(40), H - LarpLauncher.S(206)), Color.FromArgb(235, 210, 212, 224));
        TextRenderer.DrawText(g, updateStatus, new Font("Microsoft YaHei UI", 9f), new Rectangle(LarpLauncher.S(40), H - LarpLauncher.S(132), LarpLauncher.S(900), LarpLauncher.S(24)), updateAvailable ? Color.FromArgb(235, 255, 205, 130) : Color.FromArgb(215, 210, 214, 226), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        // 底部提示（右下角）
        string hint = L.T("F10 游戏内菜单 · F9 帧率面板 · 地图鼠标已关");
        Size hs = TextRenderer.MeasureText(hint, new Font("Microsoft YaHei UI", 9f));
        TextRenderer.DrawText(g, hint, new Font("Microsoft YaHei UI", 9f), new Point(W - LarpLauncher.S(40) - hs.Width, H - LarpLauncher.S(40)), Color.FromArgb(180, 165, 168, 182));

        if (!drawerOpen) { foreach (Btn b in buttons) if (!b.Drawer) PaintButton(g, b); PaintHwInfo(g); return; }

        // 抽屉
        using (LinearGradientBrush br = new LinearGradientBrush(drawerRect, Color.FromArgb(248, 10, 10, 15), Color.FromArgb(238, 14, 14, 20), LinearGradientMode.Horizontal))
            g.FillRectangle(br, drawerRect);
        using (Pen p = new Pen(Color.FromArgb(80, 255, 255, 255), 1f)) g.DrawLine(p, drawerRect.X, drawerRect.Y, drawerRect.X, drawerRect.Bottom);

        int dx = drawerRect.X + LarpLauncher.S(32);
        TextRenderer.DrawText(g, L.T("设置"), new Font("Microsoft YaHei UI", 20f, FontStyle.Bold), new Point(dx, LarpLauncher.S(34)), Color.White);
        TextRenderer.DrawText(g, L.T("Grand Theft Auto VI · Larp 启动器"), new Font("Microsoft YaHei UI", 9.5f), new Point(dx, LarpLauncher.S(78)), Color.FromArgb(190, 185, 190, 205));

        TextRenderer.DrawText(g, L.T("LARP 目录"), new Font("Microsoft YaHei UI", 9.5f), new Point(dx, LarpLauncher.S(160)), Color.FromArgb(215, 175, 180, 195));
        TextRenderer.DrawText(g, LarpLauncher.Root, new Font("Microsoft YaHei UI", 10.5f), new Rectangle(dx, LarpLauncher.S(184), LarpLauncher.S(340), LarpLauncher.S(28)), Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(g, L.T("游戏目录"), new Font("Microsoft YaHei UI", 9.5f), new Point(dx, LarpLauncher.S(244)), Color.FromArgb(215, 175, 180, 195));
        TextRenderer.DrawText(g, LarpLauncher.GameDir == null ? L.T("（未指定，点右侧选择）") : LarpLauncher.GameDir, new Font("Microsoft YaHei UI", 10.5f), new Rectangle(dx, LarpLauncher.S(268), LarpLauncher.S(340), LarpLauncher.S(28)), Color.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        int listRight = drawerRect.Right - LarpLauncher.S(32);
        int[] rowYs = new int[] { LarpLauncher.S(348), LarpLauncher.S(410), LarpLauncher.S(472), LarpLauncher.S(534), LarpLauncher.S(592) };
        string[] rowTitles = new string[] { L.T("配置文件"), L.T("帮助与更新"), L.T("游戏与存档"), L.T("链接与外观"), L.T("包含 RC 版本") };
        string[] rowSubs = new string[] { L.T("导出或导入启动器配置"), L.T("使用说明、离线更新包"), L.T("获取游戏本体、存档管理"), L.T("GitHub 发布页、背景图"), L.T("检测 Pre-release / RC 版本") };
        for (int ri = 0; ri < rowYs.Length; ri++)
        {
            int ry = rowYs[ri];
            using (Pen dp = new Pen(Color.FromArgb(36, 255, 255, 255), 1f)) g.DrawLine(dp, dx, ry - LarpLauncher.S(12), listRight, ry - LarpLauncher.S(12));
            TextRenderer.DrawText(g, rowTitles[ri], new Font("Microsoft YaHei UI", 11f), new Point(dx, ry), Color.White);
            TextRenderer.DrawText(g, rowSubs[ri], new Font("Microsoft YaHei UI", 8.5f), new Rectangle(dx, ry + LarpLauncher.S(22), LarpLauncher.S(260), LarpLauncher.S(20)), Color.FromArgb(175, 185, 190, 205), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        TextRenderer.DrawText(g, L.T("语言"), new Font("Microsoft YaHei UI", 9.5f), new Rectangle(drawerRect.X + LarpLauncher.S(32), LarpLauncher.S(656), LarpLauncher.S(70), LarpLauncher.S(36)), Color.FromArgb(225, 195, 200, 214), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        PaintLang(g);
        if (logVisible)
        {
            FillRound(g, logRect, LarpLauncher.S(12), Color.FromArgb(240, 18, 18, 25));
            StrokeRound(g, logRect, LarpLauncher.S(12), Color.FromArgb(60, 255, 255, 255));
        }

        foreach (Btn b in buttons)
        {
            if (b.Id == ID_MIN || b.Id == ID_CLOSE || b.Id == ID_HOME || b.Id == ID_DRAWER || b.Id == ID_ABOUT) continue;
            PaintButton(g, b);
        }
    }

    void OpenGameLink()
    {
        const string url = "https://pan.quark.cn/s/b7668b9db1ac";
        const string code = "37LA";
        try { Clipboard.SetText(code); } catch { }
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Dlg.Info(this, L.T("启动失败: ") + ex.Message);
            return;
        }
        Dlg.Info(this, L.T("已在浏览器打开夸克网盘（pan.quark.cn），提取码 37LA 已复制到剪贴板。"));
    }
    static string WithVendor(string vendor, string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        string vu = (vendor ?? "").ToUpperInvariant();
        if (vu.Length > 0 && vu != "未知" && name.ToUpperInvariant().Contains(vu)) return name;
        return (vendor == null || vendor.Length == 0 || vendor == "未知" ? "" : vendor + " ") + name;
    }

    static void DrawPlainText(Graphics g, string text, Font f, Rectangle r, Color c, TextFormatFlags flags)
    {
        TextRenderer.DrawText(g, text, f, r, c, flags);
    }
    void PaintHwInfo(Graphics g)
    {
        int W = ClientSize.Width, H = ClientSize.Height;
        int cw = LarpLauncher.S(348), rowH = LarpLauncher.S(30), titleH = LarpLauncher.S(30);
        string[][] rows = new string[][] {
            new string[] { L.T("显卡"), WithVendor(HardwareInfo.GpuVendor, HardwareInfo.GpuName) },
            new string[] { L.T("处理器"), WithVendor(HardwareInfo.CpuVendor, HardwareInfo.CpuName) },
            new string[] { L.T("系统内存"), HardwareInfo.RamText },
            new string[] { L.T("显存"), HardwareInfo.VramText },
            new string[] { L.T("系统"), HardwareInfo.OsText },
        };
        int ch = titleH + rows.Length * rowH + LarpLauncher.S(14);
        int x = W - cw - LarpLauncher.S(36), y = H - ch - LarpLauncher.S(70);
        Font titleFont = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
        Font labelFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
        Font valueFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
        Color pink = Color.FromArgb(255, 255, 100, 175);
        DrawPlainText(g, L.T("本机配置"), titleFont, new Rectangle(x, y + LarpLauncher.S(6), cw, titleH),
            Color.FromArgb(255, 255, 100, 175), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        int yy = y + titleH + LarpLauncher.S(8);
        foreach (string[] r in rows)
        {
            DrawPlainText(g, r[0], labelFont, new Rectangle(x, yy, LarpLauncher.S(64), rowH),
                pink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            DrawPlainText(g, r[1], valueFont, new Rectangle(x + LarpLauncher.S(64), yy, cw - LarpLauncher.S(70), rowH),
                pink, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            yy += rowH;
        }
    }
    void PaintLang(Graphics g)
    {
        bool hover = langRect.Contains(PointToClient(Cursor.Position));
        Color fill = hover ? Color.FromArgb(235, 40, 40, 54) : Color.FromArgb(215, 30, 30, 40);
        FillRound(g, langRect, LarpLauncher.S(12), fill);
        StrokeRound(g, langRect, LarpLauncher.S(12), Color.FromArgb(80, 255, 255, 255));
        TextRenderer.DrawText(g, LangNames[(int)L.Current], new Font("Microsoft YaHei UI", 10.5f),
            new Rectangle(langRect.X + LarpLauncher.S(14), langRect.Y, langRect.Width - LarpLauncher.S(44), langRect.Height),
            Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g, "▾", new Font("Segoe UI", 11f),
            new Rectangle(langRect.Right - LarpLauncher.S(34), langRect.Y, LarpLauncher.S(24), langRect.Height),
            Color.FromArgb(220, 210, 214, 226), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        if (!langOpen) return;
        FillRound(g, langListRect, LarpLauncher.S(12), Color.FromArgb(245, 18, 18, 25));
        StrokeRound(g, langListRect, LarpLauncher.S(12), Color.FromArgb(90, 255, 255, 255));
        for (int i = 0; i < LangNames.Length; i++)
        {
            Rectangle ir = new Rectangle(langListRect.X + LarpLauncher.S(4), langListRect.Y + i * langItemH + LarpLauncher.S(2), langListRect.Width - LarpLauncher.S(8), langItemH - LarpLauncher.S(4));
            if (i == langHover) FillRound(g, ir, LarpLauncher.S(8), Color.FromArgb(255, 45, 111));
            else if (i == (int)L.Current) FillRound(g, ir, LarpLauncher.S(8), Color.FromArgb(70, 255, 255, 255));
            TextRenderer.DrawText(g, LangNames[i], new Font("Microsoft YaHei UI", 10.5f),
                new Rectangle(ir.X + LarpLauncher.S(14), ir.Y, ir.Width - LarpLauncher.S(20), ir.Height),
                Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
    }

    void SetLang(int idx)
    {
        if (idx < 0 || idx >= LangNames.Length) return;
        L.Current = (L.Lang)idx;
        if (cfg != null) { cfg.Lang = L.Tag; cfg.Save(); }
        langOpen = false;
        langHover = -1;
        RefreshUi();
        Invalidate();
    }
    Image CurrentBg()
    {
        if (LarpLauncher.Bgs.Count == 0) return LarpLauncher.Bg;
        if (bgIndex < 0 || bgIndex >= LarpLauncher.Bgs.Count) bgIndex = 0;
        return LarpLauncher.Bgs[bgIndex];
    }

    string BgName()
    {
        if (LarpLauncher.Bgs.Count == 0 || bgAuto) return L.T("轮播");
        return L.T("背景") + " " + (bgIndex + 1);
    }

    void SetBg(int idx)
    {
        if (idx < 0 || LarpLauncher.Bgs.Count == 0) { bgAuto = true; bgIndex = 0; }
        else { bgAuto = false; bgIndex = Math.Max(0, Math.Min(idx, LarpLauncher.Bgs.Count - 1)); }
        if (cfg != null) { cfg.Bg = bgAuto ? "auto" : bgIndex.ToString(); cfg.Save(); }
        Invalidate();
    }

    void CycleBg()
    {
        if (LarpLauncher.Bgs.Count == 0) return;
        if (bgAuto) { bgAuto = false; bgIndex = 0; }
        else
        {
            bgIndex++;
            if (bgIndex >= LarpLauncher.Bgs.Count) { bgAuto = true; bgIndex = 0; }
        }
        if (cfg != null) { cfg.Bg = bgAuto ? "auto" : bgIndex.ToString(); cfg.Save(); }
        Invalidate();
    }
    void PaintButton(Graphics g, Btn b)
    {
        if (b.Id == ID_RECHECK && !HasLarp) return;
        Rectangle r = b.Rect;
        bool primary = b.Id == ID_PLAY;
        bool danger = b.Id == ID_CLOSE;
        bool tab = b.Id == ID_HOME || b.Id == ID_DRAWER;
        bool topRight = b.Id == ID_MIN || b.Id == ID_CLOSE;
        int rad = LarpLauncher.S(primary ? 20 : (topRight ? 10 : 12));
        bool needConfig = primary && !HasGame;
        bool needInstall = primary && HasGame && !HasLarp;
        bool asUpdate = primary && HasLarp && updateAvailable && !LarpLauncher.Busy;
        bool dlssAction = primary && HasLarp && !updateAvailable && !LarpLauncher.Busy && (dlssNeedInstall || dlssUpdateAvailable);
        bool busyPrimary = primary && LarpLauncher.Busy && primaryBusyText.Length > 0;
        string label = b.Text;
        if (b.Id == ID_BG) label = L.T("背景") + "：" + BgName();
        if (busyPrimary) label = L.T(primaryBusyText);

        if (b.Id == ID_RC_TOGGLE)
        {
            int swW = LarpLauncher.S(46), swH = LarpLauncher.S(24);
            Rectangle sw = new Rectangle(r.Right - swW, r.Y + (r.Height - swH) / 2, swW, swH);
            FillRound(g, sw, swH / 2, Updater.IncludeRc ? Color.FromArgb(255, 45, 111) : Color.FromArgb(74, 76, 92));
            int knob = swH - LarpLauncher.S(6);
            int kx = Updater.IncludeRc ? sw.Right - LarpLauncher.S(3) - knob : sw.Left + LarpLauncher.S(3);
            using (SolidBrush kb = new SolidBrush(Color.White))
                g.FillEllipse(kb, new Rectangle(kx, sw.Y + LarpLauncher.S(3), knob, knob));
            return;
        }
        if (b.Id == ID_SHEET)
        {
            Color gc2 = b.Hover ? Color.White : Color.FromArgb(225, 240, 241, 248);
            using (Font f3 = new Font("Microsoft YaHei UI", 13f))
                TextRenderer.DrawText(g, "✕", f3, r, gc2, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        if (b.Id == ID_LAUNCHER_UPDATE)
        {
            Color gc = launcherUpdateAvailable ? Color.FromArgb(255, 190, 70) : (b.Hover ? Color.White : Color.FromArgb(225, 240, 241, 248));
            using (Font f2 = new Font("Segoe UI Symbol", 13f))
                TextRenderer.DrawText(g, "↻", f2, r, gc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        if (b.Id == ID_ABOUT)
        {
            Rectangle orb = new Rectangle(r.X, r.Y + (r.Height - LarpLauncher.S(30)) / 2, LarpLauncher.S(30), LarpLauncher.S(30));
            if (LarpLauncher.Logo != null)
            {
                using (GraphicsPath cp = new GraphicsPath())
                {
                    cp.AddEllipse(orb);
                    g.SetClip(cp);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(LarpLauncher.Logo, orb);
                    g.ResetClip();
                }
            }
            using (Pen op = new Pen(Color.FromArgb(b.Hover ? 220 : 120, 255, 255, 255), 1.2f)) g.DrawEllipse(op, orb);
            return;
        }
        if (tab)
        {
            bool active = (b.Id == ID_HOME && !drawerOpen) || (b.Id == ID_DRAWER && drawerOpen);
            if (b.Hover) using (SolidBrush hb = new SolidBrush(Color.FromArgb(38, 255, 255, 255))) g.FillRectangle(hb, r);
            Color tc2 = active ? Color.White : Color.FromArgb(165, 230, 232, 242);
            TextRenderer.DrawText(g, label, new Font("Microsoft YaHei UI", 20f, FontStyle.Bold), r, tc2, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            return;
        }
        if (primary)
        {
            if (needConfig) label = L.T("配置游戏");
            else if (needInstall) label = L.T("安装 Larp");
            else if (asUpdate) label = L.T(L.T("更新到 ")) + latestTag;
            else if (dlssAction) label = dlssNeedInstall ? L.T("安装 DLSS") : L.T("更新 DLSS");
        }
        Color fill;
        if (primary)
        {
            if (busyPrimary) fill = Color.FromArgb(125, 96, 98, 112);
            else if (needConfig) fill = b.Hover ? Color.FromArgb(120, 170, 255) : Color.FromArgb(70, 130, 235);
            else if (needInstall || asUpdate || dlssAction) fill = b.Hover ? Color.FromArgb(255, 200, 90) : Color.FromArgb(255, 168, 40);
            else fill = b.Hover ? Color.FromArgb(255, 90, 142) : Color.FromArgb(255, 45, 111);
        }
        else if (topRight) fill = b.Hover ? (danger ? Color.FromArgb(160, 220, 40, 70) : Color.FromArgb(95, 255, 255, 255)) : Color.Transparent;
        else if (b.Id == ID_RECHECK || b.Id == ID_LAUNCHER_UPDATE || b.Id == ID_SHEET || b.Id == ID_RC_TOGGLE) fill = Color.Transparent;
        else fill = b.Hover ? Color.FromArgb(250, 255, 45, 111) : Color.FromArgb(230, 54, 54, 72);
        if (fill.A > 0) FillRound(g, r, rad, fill);
        if (!primary && !topRight && fill.A > 0) StrokeRound(g, r, rad, Color.FromArgb(70, 255, 255, 255));
        if (b.Id == ID_RECHECK)
        {
            if (!HasLarp) return;
            Rectangle cr = b.Rect;
            if (b.Hover) { using (SolidBrush sb = new SolidBrush(Color.FromArgb(45, 255, 255, 255))) g.FillEllipse(sb, cr); }
            if (updateAvailable || b.Hover)
            {
                Color ring = updateAvailable ? Color.FromArgb(230, 255, 168, 40) : Color.FromArgb(130, 255, 255, 255);
                using (Pen p = new Pen(ring, Math.Max(1f, (float)LarpLauncher.S(1)))) g.DrawEllipse(p, cr);
            }
            using (Font f2 = new Font("Segoe UI Symbol", 12f))
                TextRenderer.DrawText(g, "↻", f2, cr, updateAvailable ? Color.FromArgb(255, 190, 70) : Color.FromArgb(235, 240, 242, 250), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        Font f = primary ? new Font("Microsoft YaHei UI", 18f, FontStyle.Bold)
                         : (topRight ? new Font("Microsoft YaHei UI", 9.5f) : new Font("Microsoft YaHei UI", 10.5f));
        Color tc = primary || topRight ? Color.White : Color.FromArgb(240, 238, 240, 246);
        if (topRight)
            TextRenderer.DrawText(g, label, f, new Rectangle(r.X + 1, r.Y + 2, r.Width, r.Height), Color.FromArgb(160, 0, 0, 0), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(g, L.T(label), f, r, tc, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    Btn Hit(Point p)
    {
        if (drawerOpen && (langRect.Contains(p) || (langOpen && langListRect.Contains(p)))) return null;
        foreach (Btn b in buttons)
        {
            if (b.Drawer && !drawerOpen) continue;
            if (!drawerOpen && (b.Id == ID_SHEET)) continue;
            if (drawerOpen && (b.Id == ID_MIN || b.Id == ID_CLOSE || b.Id == ID_HOME || b.Id == ID_DRAWER || b.Id == ID_ABOUT)) continue;
                if (b.Id == ID_RECHECK && !HasLarp) continue;
            if (b.Rect.Contains(p)) return b;
        }
        return null;
    }

    bool logVisible;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool any = false;
        foreach (Btn b in buttons)
        {
            bool vis = !b.Drawer || drawerOpen;
            bool h = vis && b.Rect.Contains(e.Location);
            if (h != b.Hover) { b.Hover = h; Invalidate(b.Rect); }
            any |= h;
        }
        Cursor = any ? Cursors.Hand : Cursors.Default;
        if (drawerOpen)
        {
            int nh = -1;
            if (langOpen && langListRect.Contains(e.Location))
            {
                nh = (e.Location.Y - langListRect.Y) / langItemH;
                if (nh < 0 || nh > 5) nh = -1;
            }
            if (nh != langHover) { langHover = nh; Invalidate(); }
            if (langOpen) Invalidate(langListRect);
            if (langRect.Contains(e.Location)) { Cursor = Cursors.Hand; Invalidate(langRect); }
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (drawerOpen && (langRect.Contains(e.Location) || (langOpen && langListRect.Contains(e.Location)))) return;
        if (Hit(e.Location) == null)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        if (drawerOpen)
        {
            if (langOpen && langListRect.Contains(e.Location))
            {
                SetLang((e.Location.Y - langListRect.Y) / langItemH);
                return;
            }
            if (langRect.Contains(e.Location)) { langOpen = !langOpen; langHover = -1; Invalidate(); return; }
            if (langOpen) { langOpen = false; langHover = -1; Invalidate(); return; }
        }
        Btn b = Hit(e.Location);
        if (b == null)
        {
            if (drawerOpen && !drawerRect.Contains(e.Location)) { drawerOpen = false; logBox.Visible = false; langOpen = false; Invalidate(); }
            return;
        }
        HandleClick(b.Id);
    }

    void HandleClick(int id)
    {
        switch (id)
        {
            case ID_PLAY:
                if (LarpLauncher.Busy) break;
                if (!HasGame) ConfigureGame();
                else if (!HasLarp) InstallLarp();
                else if (updateAvailable) StartUpdate();
                else if (dlssNeedInstall || dlssUpdateAvailable) StartDlssInstall();
                else StartGame();
                break;
            case ID_LARP: SelectLarp(); break;
            case ID_GAME: SelectGame(); break;
            case ID_EXPORT: DoExport(); break;
            case ID_IMPORT: DoImport(); break;
            case ID_HELP: DoHelp(); break;
            case ID_UPDATE: new UpdateDialog(LarpLauncher.Root).ShowDialog(this); break;
            case ID_RECHECK: Recheck(); break;
            case ID_HOME: drawerOpen = false; logBox.Visible = false; langOpen = false; Invalidate(); break;
            case ID_RC_TOGGLE:
                if (LarpLauncher.Busy) break;
                cfg.IncludeRc = !cfg.IncludeRc;
                cfg.Save();
                Updater.IncludeRc = cfg.IncludeRc;
                Recheck();
                Invalidate();
                break;
            case ID_LAUNCHER_UPDATE:
                if (launcherUpdateAvailable) StartLauncherUpdate();
                else { if (!LarpLauncher.Busy) { autoLauncherAfterCheck = true; Recheck(); } }
                break;
            case ID_SHEET: drawerOpen = false; logBox.Visible = false; Invalidate(); break;
            case ID_DRAWER: drawerOpen = !drawerOpen; if (!drawerOpen) { logBox.Visible = false; langOpen = false; } Invalidate(); break;
            case ID_GAMELINK: OpenGameLink(); break;
            case ID_ABOUT:
                try { Process.Start(new ProcessStartInfo("https://github.com/TanTanTanS/larp-launcher/releases/latest") { UseShellExecute = true }); } catch { }
                break;
            case ID_GITHUB:
                try { Process.Start(new ProcessStartInfo("https://github.com/TanTanTanS/larp-launcher/releases/latest") { UseShellExecute = true }); } catch { }
                break;
            case ID_BG:
                using (BackgroundPickerForm pf = new BackgroundPickerForm(LarpLauncher.Bgs, bgAuto ? -1 : bgIndex, SetBg, bgIndex)) pf.ShowDialog(this);
                Invalidate();
                break;
            case ID_SAVES:
                if (!HasLarp) { Dlg.Info(this, L.T("尚未安装 Larp —— 点「安装 Larp」联网安装")); break; }
                using (SaveManagerForm sm = new SaveManagerForm(LarpLauncher.Root, cfg)) sm.ShowDialog(this);
                RefreshUi();
                break;
            case ID_MIN: WindowState = FormWindowState.Minimized; break;
            case ID_CLOSE:
                if (LarpLauncher.Busy) { Dlg.Info(this, L.T("游戏运行中，先退出游戏。")); return; }
                Close(); break;
        }
    }

    void ToggleLog()
    {
        logVisible = !logVisible;
        logBox.Visible = logVisible;
        if (logVisible) { logBox.BringToFront(); }
        Invalidate();
    }

    public void Log(string s)
    {
        status = s;
        logBox.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine);
        Invalidate();
    }

    void SelectLarp()
    {
        using (FolderBrowserDialog fbd = new FolderBrowserDialog())
        {
            fbd.Description = L.T("选择 Larp 文件夹（里面有 bin\\larp.exe 的那个）");
            fbd.ShowNewFolderButton = false;
            if (fbd.ShowDialog() != DialogResult.OK) return;
            string p = Path.GetFullPath(fbd.SelectedPath);
            if (!File.Exists(Path.Combine(p, "bin", "larp.exe"))) { Dlg.Info(this, L.T("这个文件夹里没有 bin\\larp.exe。")); return; }
            LarpLauncher.Root = p;
            cfg.LarpDir = p;
            try { if (!string.Equals(p, LarpLauncher.ExeDir, StringComparison.OrdinalIgnoreCase)) File.WriteAllText(Path.Combine(LarpLauncher.ExeDir, "larp-dir.txt"), p, new UTF8Encoding(false)); } catch { }
            LarpLauncher.GameDir = LarpLauncher.ResolveGame(p);
            if (LarpLauncher.GameDir != null) cfg.GameDir = LarpLauncher.GameDir;
            cfg.Save();
            Log(L.T("Larp 目录已改为: ") + p);
            RefreshUi();
        }
    }

    void SelectGame()
    {
        using (FolderBrowserDialog fbd = new FolderBrowserDialog())
        {
            fbd.Description = L.T("选择游戏文件夹（里面有 game_scarlett_master.exe 的那个）");
            fbd.ShowNewFolderButton = false;
            if (fbd.ShowDialog() != DialogResult.OK) return;
            string p = Path.GetFullPath(fbd.SelectedPath);
            if (!File.Exists(Path.Combine(p, "game_scarlett_master.exe"))) { Dlg.Info(this, L.T("这个文件夹里没有 game_scarlett_master.exe。")); return; }
            LarpLauncher.GameDir = p;
            cfg.GameDir = p;
            if (HasLarp)
            {
                try { File.WriteAllText(Path.Combine(LarpLauncher.Root, "game-dir.txt"), p, new UTF8Encoding(false)); } catch { }
            }
            cfg.Save();
            Log(L.T("游戏目录已设为: ") + p);
            RefreshUi();
        }
    }

    void DoExport()
    {
        if (LarpLauncher.Busy) return;
        using (SaveFileDialog sfd = new SaveFileDialog())
        {
            sfd.Filter = "Larp 配置 (*.zip)|*.zip";
            sfd.FileName = "larp-config-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".zip";
            if (sfd.ShowDialog() != DialogResult.OK) return;
            int n = LarpLauncher.ExportTo(sfd.FileName);
            if (n < 0) Dlg.Info(this, L.T("导出失败。"));
            else Log(L.T("已导出 ") + n + L.T("个配置文件: ") + sfd.FileName);
        }
    }

    void DoImport()
    {
        if (LarpLauncher.Busy) return;
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Filter = "Larp 配置 (*.zip)|*.zip|所有文件 (*.*)|*.*";
            if (ofd.ShowDialog() != DialogResult.OK) return;
            int n = LarpLauncher.ImportFrom(ofd.FileName);
            if (n < 0) Dlg.Info(this, L.T("导入失败。"));
            else Log(L.T("已导入 ") + n + L.T("个配置文件（旧文件备份 .bak-时间），重启游戏生效。"));
        }
    }

    void DoHelp()
    {
        Dlg.Info(this,
            L.T("开始游戏：按当前配置启动（首次会补齐画面配置、修 NVIDIA 着色器堆）。\n\n") +
            L.T("设置抽屉里可：改 Larp/游戏目录、导出/导入配置、获取游戏本体与更新。\n\n") +
            L.T("导出：settings.ini（画面）+ controls.ini（按键鼠标）+ options.ini 打包 zip。\n") +
            L.T("导入：读取 zip 覆盖（旧文件自动备份），换电脑时用。\n\n") +
            L.T("游戏内：F10 菜单，F9 帧率面板，F7 第一人称。地图鼠标已关，手柄优先。"));
    }

    void ConfigureGame()
    {
        using (FolderBrowserDialog fbd = new FolderBrowserDialog())
        {
            fbd.Description = L.T("选择游戏根目录（里面有 game_scarlett_master.exe）");
            fbd.ShowNewFolderButton = false;
            if (fbd.ShowDialog() != DialogResult.OK) return;
            string p = Path.GetFullPath(fbd.SelectedPath);
            if (!Updater.IsGameDir(p)) { Dlg.Info(this, L.T("这个文件夹里没有 game_scarlett_master.exe。")); return; }
            LarpLauncher.GameDir = p;
            cfg.GameDir = p;
            cfg.Save();
            Log(L.T("游戏目录已设为: ") + p);

            string found = Updater.IsLarpDir(p) ? p : null;
            if (found == null)
            {
                try { foreach (string dd in Directory.GetDirectories(p)) if (Updater.IsLarpDir(dd)) { found = dd; break; } } catch { }
            }
            if (found != null)
            {
                LarpLauncher.Root = found;
                cfg.LarpDir = found;
                cfg.Save();
                Log("已找到 Larp: " + found);
                RefreshUi();
                return;
            }

            int r = Dlg.Ask3(this,
                L.T("游戏目录里没有找到 Larp（bin\\larp.exe）。\n\n") +
                L.T("「是」：联网下载并安装 Larp（GitHub FULL 包，自动解压到游戏目录）\n") +
                L.T("「否」：手动选择已有的 Larp 文件夹\n") +
                L.T("「取消」：稍后再说"),
                L.T("配置游戏"));
            if (r == 0) InstallLarp();
            else if (r == 1) SelectLarp();
        }
    }

    void InstallLarp()
    {
        if (!HasGame) { ConfigureGame(); return; }
        if (LarpLauncher.Busy) return;
        if (!Dlg.Confirm(this, L.T("将从 GitHub 下载 Larp FULL 包并安装到：\n") + Path.Combine(LarpLauncher.GameDir, "Larp") + L.T("\n\n继续？（国内网络会自动走代理）"),
            L.T("安装 Larp"))) return;
        LarpLauncher.Busy = true;
        primaryBusyText = "正在安装…";
        updateStatus = L.T("正在获取 Larp 最新版本…");
        Invalidate();
        Thread t = new Thread(delegate ()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "larp-full-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".zip");
            try
            {
                string packed = Updater.CheckLatestFull();
                string[] parts = packed.Split('|');
                string tag = parts[0], name = parts[1], url = parts[2];
                BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在下载 Larp ") + tag + " …"; Invalidate(); });
                Updater.DownloadWithProgress(url, tmp, 300000, delegate (long got, long total)
                {
                    try
                    {
                        string pct = total > 0 ? " " + (got * 100 / total) + "%" : " " + Math.Round(got / 1048576.0, 1) + " MB";
                        BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在下载 Larp ") + tag + "…" + pct; Invalidate(); });
                    }
                    catch { }
                });
                BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在解压安装 Larp…"); Invalidate(); });
                string installed = Updater.InstallFull(tmp, LarpLauncher.GameDir);
                try { File.Delete(tmp); } catch { }
                // 与 Larp 一起安装 DLSS
                string dlssTagInstalled = "", dlssFail = "";
                if (!Updater.DlssInstalled(installed))
                {
                    string dzip = Path.Combine(Path.GetTempPath(), "streamline-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".zip");
                    try
                    {
                        string packedD = Updater.CheckLatestDlss();
                        string[] dp = packedD.Split('|');
                        dlssTagInstalled = dp[0];
                        BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在下载 DLSS ") + dp[0] + " …"; Invalidate(); });
                        Updater.DownloadWithProgress(dp[1], dzip, 900000, delegate (long got, long total)
                        {
                            try
                            {
                                string pct = total > 0 ? " " + (got * 100 / total) + "%" : " " + Math.Round(got / 1048576.0, 1) + " MB";
                                BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在下载 DLSS ") + dp[0] + "…" + pct; Invalidate(); });
                            }
                            catch { }
                        });
                        BeginInvoke((MethodInvoker)delegate { updateStatus = L.T("正在解压 DLSS…"); Invalidate(); });
                        string ddetail;
                        Updater.InstallDlss(dzip, installed, out ddetail);
                        try { File.Delete(dzip); } catch { }
                    }
                    catch (Exception exD)
                    {
                        try { File.Delete(dzip); } catch { }
                        dlssFail = exD.Message;
                    }
                }
                BeginInvoke((MethodInvoker)delegate
                {
                    primaryBusyText = "";
                    LarpLauncher.Root = installed;
                    cfg.LarpDir = installed;
                    if (dlssTagInstalled.Length > 0 && dlssFail.Length == 0) cfg.DlssVersion = dlssTagInstalled;
                    cfg.Save();
                    LarpLauncher.Busy = false;
                    if (dlssTagInstalled.Length > 0 && dlssFail.Length == 0)
                        Log(L.T("Larp 已安装到: ") + installed + "  ·  DLSS " + dlssTagInstalled);
                    else if (dlssFail.Length > 0)
                        Log(L.T("Larp 已安装到: ") + installed + "  ·  " + L.T("DLSS 安装失败：") + dlssFail);
                    else
                        Log(L.T("Larp 已安装到: ") + installed);
                    RefreshUi();
                });
            }
            catch (Exception ex)
            {
                try { File.Delete(tmp); } catch { }
                BeginInvoke((MethodInvoker)delegate
                {
                    primaryBusyText = "";
                    LarpLauncher.Busy = false;
                    updateStatus = L.T("安装失败：") + ex.Message;
                    Invalidate();
                    Dlg.Info(this, L.T("安装 Larp 失败：") + ex.Message + L.T("\n\n可手动下载 FULL 包解压到游戏目录，再在设置里选择 Larp 目录。"));
                });
            }
        });
        t.IsBackground = true;
        t.Start();
    }
    public void StartGame()
    {
        if (LarpLauncher.GameDir == null || !File.Exists(Path.Combine(LarpLauncher.GameDir, "game_scarlett_master.exe")))
        {
            Dlg.Info(this, L.T("还没有指定有效的游戏目录，请打开右上角「设置」选择。"));
            return;
        }
        LarpLauncher.Busy = true;
        Invalidate();
        WindowState = FormWindowState.Minimized;
        Log(L.T("启动游戏…（F9 帧率面板，F10 设置）"));
        Thread t = new Thread(delegate ()
        {
            int code = -1;
            try
            {
                string logDir = Path.Combine(LarpLauncher.Root, "logs");
                Directory.CreateDirectory(logDir);
                string logFile = Path.Combine(logDir, "play.log");
                var psi = new ProcessStartInfo(Path.Combine(LarpLauncher.Root, "bin", "larp.exe"),
                    "run \"" + Path.Combine(LarpLauncher.GameDir, "game_scarlett_master.exe") + "\" --execute -- -skipToIIS");
                psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.WorkingDirectory = LarpLauncher.Root;
                psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8; psi.StandardErrorEncoding = Encoding.UTF8;
                psi.EnvironmentVariables["LARP_CACHE_DIR"] = Path.Combine(LarpLauncher.Root, "cache");
                psi.EnvironmentVariables["LARP_DATA_DIR"] = Path.Combine(LarpLauncher.Root, "data");
                psi.EnvironmentVariables["LARP_DLSS_PATH"] = Path.Combine(LarpLauncher.Root, "bin", "dlss");
                psi.EnvironmentVariables["LARP_FSR_PATH"] = Path.Combine(LarpLauncher.Root, "bin", "fsr");
                psi.EnvironmentVariables["LARP_DS_TRIGGERS"] = "1";
                psi.EnvironmentVariables["LARP_PROMPTS"] = "auto";
                psi.EnvironmentVariables["LARP_TRAINER"] = "1";
                psi.EnvironmentVariables["LARP_PERF_OVERLAY"] = "on";
                psi.EnvironmentVariables["LARP_MOUSE_CAMERA"] = "direct";


                psi.EnvironmentVariables["LARP_MAP_MOUSE"] = "0";
                using (var sw = new StreamWriter(logFile, false, new UTF8Encoding(false)))
                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.OutputDataReceived += delegate (object s, DataReceivedEventArgs de) { if (de.Data != null) { lock (sw) { sw.WriteLine(de.Data); } } };
                    p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs de) { if (de.Data != null) { lock (sw) { sw.WriteLine(de.Data); } } };
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    // 等游戏窗口出现 + 自动过“选择账户 [F] / PLAYER [Shift]”这一屏
                    bool autopass = Environment.GetEnvironmentVariable("GTA_AUTOPASS") != "0";
                    int tries = 0;
                    for (int i = 0; i < 600; i++)
                    {
                        Thread.Sleep(500);
                        try
                        {
                            Process[] ls = Process.GetProcessesByName("larp");
                            if (ls.Length == 0) break;
                            IntPtr wh = ls[0].MainWindowHandle;
                            if (wh == IntPtr.Zero) continue;
                            ForceForeground(wh);
                            if (i < 60 || i % 10 == 0) ForceEnglishInput(wh);
                            int draws = TitleDraws(ls[0].MainWindowTitle);
                            if (draws > 200) break;
                            if (autopass && draws > 0 && draws <= 20 && i % 6 == 0 && tries < 60)
                            {
                                TapKey(0x46, 130);      // F = 选择账户
                                Thread.Sleep(900);
                                TapKey(0x10, 280);      // Shift = PLAYER 确认
                                tries++;
                                if (tries % 5 == 0) Thread.Sleep(1200); // 偶尔多等一下
                            }
                        }
                        catch { }
                    }
                    p.WaitForExit();
                    code = p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                try { BeginInvoke((MethodInvoker)delegate { Dlg.Info(this, L.T("启动失败: ") + ex.Message); }); } catch { }
            }
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    LarpLauncher.Busy = false;
                    WindowState = FormWindowState.Normal;
                    Activate();
                    Invalidate();
                    Log(L.T("游戏已退出（exit code ") + code + "）");
                });
            }
            catch { }
        });
        t.IsBackground = false;
        t.Start();
    }
}