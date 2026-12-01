using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("FSV2")]
[assembly: AssemblyProduct("FSV2")]
[assembly: AssemblyCompany("Önsel Özden")]
[assembly: AssemblyCopyright("Hazırlayan: Önsel Özden")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]

static class Program
{
    public static bool Devam;

    [STAThread]
    static void Main(string[] args)
    {
        foreach (var a in args) if (a.Equals("/devam", StringComparison.OrdinalIgnoreCase)) Devam = true;
        if (!YoneticiMi())
        {
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, Devam ? "/devam" : "") { UseShellExecute = true, Verb = "runas" }); }
            catch { MessageBox.Show("Program yönetici izniyle çalışmalı.", "FSV2", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            return;
        }
        bool yeni;
        using (var m = new Mutex(true, "Global\\FSV2_v2", out yeni))
        {
            if (!yeni) return;
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288; }
            catch { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new AnaForm());
        }
    }

    static bool YoneticiMi()
    {
        try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
        catch { return false; }
    }
}

class Tema
{
    public Color Zemin, Kart, Yazi, Soluk, Vurgu, Kenar, Basari, Hata;
    public bool Koyu;
    public static readonly Tema Acik = new Tema { Zemin = Color.FromArgb(245, 247, 250), Kart = Color.White, Yazi = Color.FromArgb(20, 24, 31), Soluk = Color.FromArgb(110, 118, 130), Vurgu = Color.FromArgb(10, 92, 255), Kenar = Color.FromArgb(220, 224, 230), Basari = Color.FromArgb(0, 140, 70), Hata = Color.FromArgb(200, 40, 40), Koyu = false };
    public static readonly Tema KoyuT = new Tema { Zemin = Color.FromArgb(20, 24, 31), Kart = Color.FromArgb(32, 37, 46), Yazi = Color.FromArgb(235, 238, 243), Soluk = Color.FromArgb(150, 158, 170), Vurgu = Color.FromArgb(40, 115, 255), Kenar = Color.FromArgb(55, 62, 74), Basari = Color.FromArgb(60, 200, 120), Hata = Color.FromArgb(255, 90, 90), Koyu = true };
}

static class Logo
{
    static Image img;
    public static Image Al()
    {
        if (img == null)
        {
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo96.png");
            if (s != null) img = Image.FromStream(s);
        }
        return img;
    }
    public static Icon Ikon() { try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { return null; } }
}

static class Ayar
{
    const string Yol = @"Software\FSV2";
    public static string Oku(string ad, string vars)
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(Yol)) { if (k != null) { var v = k.GetValue(ad) as string; if (v != null) return v; } } } catch { }
        return vars;
    }
    public static void Yaz(string ad, string deger) { try { using (var k = Registry.CurrentUser.CreateSubKey(Yol)) k.SetValue(ad, deger); } catch { } }
}

// Yeniden başlatmalar arasında kalınan yer (HKLM)
static class Durum
{
    const string Yol = @"SOFTWARE\FSV2";
    public const string Gorev = "FSV2";
    public static string Klasor { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "FSV2"); } }
    public static string Exe { get { return Path.Combine(Klasor, "FSV2.exe"); } }

    public static string Oku(string ad)
    {
        try { using (var k = Registry.LocalMachine.OpenSubKey(Yol)) { if (k != null) return k.GetValue(ad) as string; } } catch { }
        return null;
    }
    public static void Yaz(string ad, string deger) { using (var k = Registry.LocalMachine.CreateSubKey(Yol)) k.SetValue(ad, deger); }
    public static void Temizle() { try { Registry.LocalMachine.DeleteSubKeyTree(Yol, false); } catch { } }

    static string X(string s) { return System.Security.SecurityElement.Escape(s); }

    static object GorevKlasoru()
    {
        object s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
        s.GetType().InvokeMember("Connect", BindingFlags.InvokeMethod, null, s, new object[0]);
        return s.GetType().InvokeMember("GetFolder", BindingFlags.InvokeMethod, null, s, new object[] { "\\" });
    }

    // Exe'yi sabit yere kopyala, oturum acilisinda yonetici olarak devam edecek gorevi kaydet (Gorev Zamanlayici COM)
    public static void GorevKur()
    {
        Directory.CreateDirectory(Klasor);
        if (!string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase))
            File.Copy(Application.ExecutablePath, Exe, true);
        string kullanici = WindowsIdentity.GetCurrent().Name;
        string xml =
            "<?xml version=\"1.0\" encoding=\"UTF-16\"?>" +
            "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
            "<RegistrationInfo><Author>Onsel Ozden</Author><Description>FSV2 kuruluma yeniden baslatmadan sonra devam eder. Is bitince kendini siler.</Description></RegistrationInfo>" +
            "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + X(kullanici) + "</UserId></LogonTrigger></Triggers>" +
            "<Principals><Principal id=\"Author\"><UserId>" + X(kullanici) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
            "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Enabled>true</Enabled></Settings>" +
            "<Actions Context=\"Author\"><Exec><Command>" + X(Exe) + "</Command><Arguments>/devam</Arguments></Exec></Actions>" +
            "</Task>";
        try
        {
            object f = GorevKlasoru();
            f.GetType().InvokeMember("RegisterTask", BindingFlags.InvokeMethod, null, f, new object[] { Gorev, xml, 6, null, null, 3, null }); // 6=CREATE_OR_UPDATE, 3=INTERACTIVE_TOKEN
        }
        catch (Exception ex)
        {
            var ie = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
            throw new Exception("Otomatik devam gorevi olusturulamadi: " + ie.Message);
        }
    }

    public static void GorevSil()
    {
        try { object f = GorevKlasoru(); f.GetType().InvokeMember("DeleteTask", BindingFlags.InvokeMethod, null, f, new object[] { Gorev, 0 }); } catch { }
    }

    // ---- Yeniden baslatma: Windows API ----
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct TokPriv { public int Count; public long Luid; public int Attr; }
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr h, int acc, out IntPtr tok);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool LookupPrivilegeValue(string host, string name, ref long luid);
    [DllImport("advapi32.dll", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr tok, bool dis, ref TokPriv yeni, int len, IntPtr prev, IntPtr relen);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool InitiateSystemShutdownEx(string makine, string mesaj, uint sn, bool zorla, bool yeniden, uint neden);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool AbortSystemShutdown(string makine);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();

    static void KapatmaYetkisi()
    {
        IntPtr tok;
        if (!OpenProcessToken(GetCurrentProcess(), 0x0020 | 0x0008, out tok)) return;
        var tp = new TokPriv { Count = 1, Attr = 2 };
        LookupPrivilegeValue(null, "SeShutdownPrivilege", ref tp.Luid);
        AdjustTokenPrivileges(tok, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
    }

    public static void YenidenBaslat(int sn)
    {
        KapatmaYetkisi();
        if (!InitiateSystemShutdownEx(null, "FSV2 kuruluma devam etmek icin yeniden baslatiyor.", (uint)sn, true, true, 0x80040002))
            throw new Exception("Yeniden baslatilamadi (" + Marshal.GetLastWin32Error() + ")");
    }

    public static void Iptal() { try { KapatmaYetkisi(); AbortSystemShutdown(null); } catch { } }

    // ---- Klasoru sil (calisan exe'yi yeniden baslatmada temizle) ----
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool MoveFileEx(string eski, string yeni, int bayrak);
    public static void KlasoruSil()
    {
        try { if (Directory.Exists(Klasor)) Directory.Delete(Klasor, true); return; } catch { }
        try
        {
            foreach (var f in Directory.GetFiles(Klasor)) { try { File.Delete(f); } catch { MoveFileEx(f, null, 4); } } // 4=DELAY_UNTIL_REBOOT
            MoveFileEx(Klasor, null, 4);
        }
        catch { }
    }
}

// Windows Update Agent (COM)
static class WU
{
    public static object Yeni(string progId) { return Activator.CreateInstance(Type.GetTypeFromProgID(progId, true)); }
    public static object Al(object o, string ad) { return o.GetType().InvokeMember(ad, BindingFlags.GetProperty, null, o, null); }
    public static void Ver(object o, string ad, object deger) { o.GetType().InvokeMember(ad, BindingFlags.SetProperty, null, o, new[] { deger }); }
    public static object Cagir(object o, string ad, params object[] a) { return o.GetType().InvokeMember(ad, BindingFlags.InvokeMethod, null, o, a); }
    public static object Eleman(object k, int i) { return k.GetType().InvokeMember("Item", BindingFlags.GetProperty, null, k, new object[] { i }); }

    public class Sonuc { public int Bulunan, Kurulan; public bool Restart; }

    // Ölçüte uyan güncellemeleri tek tek indirip kurar.
    // oge(sira, baslik, durum): durum = "liste" | "indir" | "kur" | "ok" | "hata"
    public static Sonuc Kur(string olcut, Action<string> durum, Action<int> yuzde, Action<int, string, string> oge)
    {
        var r = new Sonuc();
        object oturum = Yeni("Microsoft.Update.Session");
        try { Ver(oturum, "ClientApplicationID", "FSV2"); } catch { }
        object arayici = Cagir(oturum, "CreateUpdateSearcher");
        try { Ver(arayici, "ServerSelection", 2); Ver(arayici, "Online", true); } catch { }
        durum("Aranıyor (birkaç dakika sürebilir)..."); yuzde(-1);
        object guncel = Al(Cagir(arayici, "Search", olcut), "Updates");
        int n = (int)Al(guncel, "Count");
        r.Bulunan = n;
        if (n == 0) return r;
        var basliklar = new string[n];
        for (int i = 0; i < n; i++)
        {
            try { basliklar[i] = Al(Eleman(guncel, i), "Title") as string ?? "Güncelleştirme"; } catch { basliklar[i] = "Güncelleştirme"; }
            oge(i, basliklar[i], "liste");
        }
        for (int i = 0; i < n; i++)
        {
            object u = Eleman(guncel, i);
            string bas = (i + 1) + "/" + n;
            try
            {
                try { if (!(bool)Al(u, "EulaAccepted")) Cagir(u, "AcceptEula"); } catch { }
                object kol = Yeni("Microsoft.Update.UpdateColl");
                Cagir(kol, "Add", u);
                durum(bas + " indiriliyor"); yuzde(i * 100 / n); oge(i, basliklar[i], "indir");
                object ind = Cagir(oturum, "CreateUpdateDownloader");
                Ver(ind, "Updates", kol);
                int irk = (int)Al(Cagir(ind, "Download"), "ResultCode");
                if (irk != 2 && irk != 3) { oge(i, basliklar[i], "hata"); continue; }
                durum(bas + " kuruluyor"); yuzde(i * 100 / n + 50 / n); oge(i, basliklar[i], "kur");
                object kur = Cagir(oturum, "CreateUpdateInstaller");
                try { Ver(kur, "AllowSourcePrompts", false); } catch { }
                try { Ver(kur, "ForceQuiet", true); } catch { }
                Ver(kur, "Updates", kol);
                object kr = Cagir(kur, "Install");
                int krk = (int)Al(kr, "ResultCode");
                try { if ((bool)Al(kr, "RebootRequired")) r.Restart = true; } catch { }
                if (krk == 2 || krk == 3) { r.Kurulan++; oge(i, basliklar[i], "ok"); }
                else oge(i, basliklar[i], "hata");
            }
            catch { oge(i, basliklar[i], "hata"); }
        }
        yuzde(100);
        return r;
    }
}

// ---------- Uygulamalar ----------

abstract class Uygulama
{
    public string Ad;
    public CheckBox Kutu;
    public Label Durum;
    public abstract void Kur(Kurucu k);
}

class Kurucu
{
    public Action<string> DurumYaz;      // satırdaki durum
    public Action<int> Yuzde;            // -1 = belirsiz
    public string Klasor;

    public string Indir(string url, string dosyaAdi)
    {
        string hedef = Path.Combine(Klasor, dosyaAdi);
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
        req.AllowAutoRedirect = true;
        req.Timeout = 60000; req.ReadWriteTimeout = 120000;
        using (var resp = (HttpWebResponse)req.GetResponse())
        using (var rs = resp.GetResponseStream())
        using (var fs = File.Create(hedef))
        {
            long toplam = resp.ContentLength, alinan = 0;
            var buf = new byte[81920]; int n, son = -2;
            while ((n = rs.Read(buf, 0, buf.Length)) > 0)
            {
                fs.Write(buf, 0, n); alinan += n;
                if (toplam > 0)
                {
                    int p = (int)(alinan * 100 / toplam);
                    if (p != son) { son = p; Yuzde(p); DurumYaz("İndiriliyor %" + p); }
                }
                else if (son != -1) { son = -1; Yuzde(-1); DurumYaz("İndiriliyor..."); }
            }
        }
        return hedef;
    }

    public string Sayfa(string url)
    {
        using (var wc = new WebClient())
        {
            wc.Encoding = Encoding.UTF8;
            wc.Headers[HttpRequestHeader.UserAgent] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
            return wc.DownloadString(url);
        }
    }

    public int Calistir(string dosya, string arg)
    {
        Yuzde(-1); DurumYaz("Kuruluyor...");
        var psi = new ProcessStartInfo(dosya, arg) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(dosya) };
        using (var p = Process.Start(psi)) { p.WaitForExit(); return p.ExitCode; }
    }

    public void MsiKur(string msi, string ekArg)
    {
        int kod = Calistir("msiexec.exe", "/i \"" + msi + "\" /qn /norestart " + (ekArg ?? ""));
        if (kod != 0 && kod != 3010 && kod != 1641) throw new Exception("Kurulum hata kodu: " + kod);
    }

    public static bool X64 { get { return Environment.Is64BitOperatingSystem; } }
}

class Chrome : Uygulama
{
    public Chrome() { Ad = "Google Chrome"; }
    public override void Kur(Kurucu k)
    {
        string url = Kurucu.X64
            ? "https://dl.google.com/dl/chrome/install/googlechromestandaloneenterprise64.msi"
            : "https://dl.google.com/dl/chrome/install/googlechromestandaloneenterprise.msi";
        k.MsiKur(k.Indir(url, "chrome.msi"), null);
    }
}

class WinRar : Uygulama
{
    public WinRar() { Ad = "WinRAR (Türkçe)"; }
    public override void Kur(Kurucu k)
    {
        string surum = "723";
        try
        {
            k.DurumYaz("Son sürüm aranıyor...");
            string html = k.Sayfa("https://www.rarlab.com/download.htm");
            int enb = 0;
            foreach (Match m in Regex.Matches(html, @"winrar-x64-(\d{3,4})tr\.exe", RegexOptions.IgnoreCase))
            {
                int v = int.Parse(m.Groups[1].Value);
                if (v > enb) enb = v;
            }
            if (enb > 0) surum = enb.ToString();
        }
        catch { }
        string dosya = Kurucu.X64 ? "winrar-x64-" + surum + "tr.exe" : "winrar-x32-" + surum + "tr.exe";
        string exe = k.Indir("https://www.rarlab.com/rar/" + dosya, dosya);
        int kod = k.Calistir(exe, "/S");
        if (kod != 0) throw new Exception("Kurulum hata kodu: " + kod);
    }
}

class Office : Uygulama
{
    public Office() { Ad = "Microsoft 365 (Office)"; }
    public override void Kur(Kurucu k)
    {
        string setup = k.Indir("https://officecdn.microsoft.com/pr/wsus/setup.exe", "officesetup.exe");
        string xml =
            "<Configuration>\r\n" +
            "  <Add OfficeClientEdition=\"" + (Kurucu.X64 ? "64" : "32") + "\" Channel=\"Current\">\r\n" +
            "    <Product ID=\"O365BusinessRetail\">\r\n" +
            "      <Language ID=\"tr-tr\" />\r\n" +
            "      <ExcludeApp ID=\"Groove\" />\r\n" +
            "      <ExcludeApp ID=\"Lync\" />\r\n" +
            "    </Product>\r\n" +
            "  </Add>\r\n" +
            "  <Updates Enabled=\"TRUE\" />\r\n" +
            "  <Display Level=\"None\" AcceptEULA=\"TRUE\" />\r\n" +
            "  <Property Name=\"FORCEAPPSHUTDOWN\" Value=\"TRUE\" />\r\n" +
            "</Configuration>\r\n";
        string cfg = Path.Combine(k.Klasor, "office.xml");
        File.WriteAllText(cfg, xml, Encoding.UTF8);
        k.DurumYaz("İndirilip kuruluyor (uzun sürer)...");
        k.Yuzde(-1);
        var psi = new ProcessStartInfo(setup, "/configure \"" + cfg + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = k.Klasor };
        int kod;
        using (var p = Process.Start(psi)) { p.WaitForExit(); kod = p.ExitCode; }
        if (kod != 0) throw new Exception("Kurulum hata kodu: " + kod);
    }
}

class DosbilDestek : Uygulama
{
    public DosbilDestek() { Ad = "Dosbil Destek"; }

    public override void Kur(Kurucu k)
    {
        string hedef = k.Indir("https://dosbil.com.tr/media/indir/20261105-8082bb/Dosbil_Uzaktan_Destek.exe", "Dosbil_Uzaktan_Destek.exe");
        k.Calistir(hedef, "--silent-install");
        Thread.Sleep(8000);
    }
}

class Java : Uygulama
{
    public Java() { Ad = "Java 8"; }
    public override void Kur(Kurucu k)
    {
        string url = null;
        try
        {
            k.DurumYaz("Son sürüm aranıyor...");
            string html = k.Sayfa("https://www.java.com/en/download/manual.jsp");
            string etiket = Kurucu.X64 ? @"Windows Offline \(64-bit\)" : @"Windows Offline\s*<";
            var m = Regex.Match(html, "href=\"(https://javadl\\.oracle\\.com/webapps/download/AutoDL\\?BundleId=[^\"]+)\"[^>]*>\\s*" + etiket, RegexOptions.IgnoreCase);
            if (m.Success) url = WebUtility.HtmlDecode(m.Groups[1].Value);
        }
        catch { }
        if (url == null)
            url = Kurucu.X64
                ? "https://javadl.oracle.com/webapps/download/AutoDL?BundleId=254205_0d75e87f2be44001b911a40e63560df4"
                : "https://javadl.oracle.com/webapps/download/AutoDL?BundleId=254204_0d75e87f2be44001b911a40e63560df4";

        try
        {
            string exe = k.Indir(url, "java-setup.exe");
            int kod = k.Calistir(exe, "/s INSTALL_SILENT=1 AUTO_UPDATE=0 REBOOT=0 SPONSORS=0");
            if (kod != 0 && kod != 3010) throw new Exception("Kurulum hata kodu: " + kod);
        }
        catch
        {
            // Yedek: Eclipse Temurin 8 JRE
            k.DurumYaz("Yedek kaynak deneniyor...");
            string t = "https://api.adoptium.net/v3/installer/latest/8/ga/windows/" + (Kurucu.X64 ? "x64" : "x86") + "/jre/hotspot/normal/eclipse?project=jdk";
            string msi = k.Indir(t, "temurin8.msi");
            k.MsiKur(msi, "ADDLOCAL=FeatureMain,FeatureEnvironment,FeatureJarFileRunWith,FeatureJavaHome");
        }
    }
}


// ---------- Ana pencere ----------

class Satir
{
    public string Ad;
    public CheckBox Kutu;
    public Label Durum;
    public Uygulama Uyg;
}

// Yapılanların kalıcı raporu (yeniden başlatmalardan sonra da görünür)
static class Rapor
{
    static string Dosya(int b) { return Path.Combine(Durum.Klasor, "rapor" + b + ".txt"); }
    public static void Ekle(int b, string tur, string metin)
    {
        try { Directory.CreateDirectory(Durum.Klasor); File.AppendAllText(Dosya(b), tur + "|" + metin.Replace("\r", " ").Replace("\n", " ") + "\r\n", Encoding.UTF8); } catch { }
    }
    public static List<string[]> Oku(int b)
    {
        var l = new List<string[]>();
        try { if (File.Exists(Dosya(b))) foreach (var s in File.ReadAllLines(Dosya(b), Encoding.UTF8)) { int i = s.IndexOf('|'); if (i > 0) l.Add(new[] { s.Substring(0, i), s.Substring(i + 1) }); } } catch { }
        return l;
    }
}

class Bolum : Panel
{
    public Label Baslik, Durum;
    public CheckBox Kutu;
    public ListView Liste;
    public bool Aktif;
    public Tema T;

    public Bolum(string baslik, int x, int y, int w, int h)
    {
        Location = new Point(x, y); Size = new Size(w, h);
        DoubleBuffered = true;
        Baslik = new Label { Text = baslik, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(12, 10), Size = new Size(w - 24, 22) };
        Durum = new Label { Text = "Bekliyor", Font = new Font("Segoe UI", 8.5f), Location = new Point(12, 32), Size = new Size(w - 24, 18) };
        Controls.Add(Baslik); Controls.Add(Durum);
    }

    public void ListeEkle(int y)
    {
        Liste = new ListView
        {
            Location = new Point(10, y), Size = new Size(Width - 20, Height - y - 10),
            View = View.Details, HeaderStyle = ColumnHeaderStyle.None, FullRowSelect = true,
            BorderStyle = BorderStyle.None, ShowItemToolTips = true, Font = new Font("Segoe UI", 8.5f)
        };
        Liste.Columns.Add("", 22);
        Liste.Columns.Add("", Liste.Width - 26);
        Controls.Add(Liste);
    }

    public ListViewItem Satir(string isaret, string metin, Color renk)
    {
        var it = new ListViewItem(new[] { isaret, metin }) { ForeColor = renk, ToolTipText = metin };
        Liste.Items.Add(it);
        it.EnsureVisible();
        return it;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (T == null) return;
        using (var p = new Pen(Aktif ? T.Vurgu : T.Kenar, Aktif ? 2 : 1))
            e.Graphics.DrawRectangle(p, Aktif ? 1 : 0, Aktif ? 1 : 0, Width - (Aktif ? 2 : 1), Height - (Aktif ? 2 : 1));
    }
}

class AnaForm : Form
{
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);

    const int MaxGuncellemeTuru = 5;

    Tema tema;
    MenuStrip menu;
    ToolStripMenuItem miAcik, miKoyu;
    Label lblBaslik, lblAlt, lblIslem;
    Bolum b1, b2, b3;
    Button btnBaslat, btnTumu;
    ProgressBar pbIslem;
    List<Satir> programlar = new List<Satir>();
    bool calisiyor, restartBekliyor;
    System.Windows.Forms.Timer sayac;
    int kalanSn;

    public AnaForm()
    {
        Text = "FSV2 - Önsel";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.Dpi;
        var ik = Logo.Ikon(); if (ik != null) Icon = ik;

        menu = new MenuStrip();
        var mTema = new ToolStripMenuItem("Tema");
        miAcik = new ToolStripMenuItem("Beyaz (açık)", null, delegate { TemaUygula(Tema.Acik, true); });
        miKoyu = new ToolStripMenuItem("Siyah (koyu)", null, delegate { TemaUygula(Tema.KoyuT, true); });
        mTema.DropDownItems.Add(miAcik); mTema.DropDownItems.Add(miKoyu);
        var mHak = new ToolStripMenuItem("Hakkında", null, delegate { using (var h = new HakkindaForm(tema)) h.ShowDialog(this); });
        menu.Items.Add(mTema); menu.Items.Add(mHak);
        MainMenuStrip = menu;

        const int W = 980, BW = 316, GAP = 16, BH = 380;
        int y0 = 30;
        Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(20, y0 + 4), Size = new Size(40, 40) });
        lblBaslik = new Label { Text = "FSV2", Font = new Font("Segoe UI", 14f, FontStyle.Bold), Location = new Point(68, y0 + 2), AutoSize = true };
        lblAlt = new Label { Text = "Sürücü → Program → Windows Update. Yeniden başlatmaları kendisi yapar, kaldığı yerden devam eder.", Font = new Font("Segoe UI", 8.5f), Location = new Point(70, y0 + 28), AutoSize = true };
        Controls.Add(lblBaslik); Controls.Add(lblAlt);
        Controls.Add(new Label { Text = "Önsel", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Location = new Point(W - 130, y0 + 6), Size = new Size(110, 20), TextAlign = ContentAlignment.MiddleRight, Tag = "soluk" });

        int by = y0 + 56;
        b1 = new Bolum("1 · Sürücüler", 20, by, BW, BH);
        b2 = new Bolum("2 · Programlar", 20 + BW + GAP, by, BW, BH);
        b3 = new Bolum("3 · Windows Update", 20 + 2 * (BW + GAP), by, BW, BH);

        b1.Kutu = new CheckBox { Text = "Eksik sürücüleri Windows Update'ten kur", Location = new Point(12, 56), Size = new Size(BW - 24, 24), Checked = true };
        b1.Controls.Add(b1.Kutu); b1.ListeEkle(88);

        int ry = 56;
        foreach (Uygulama u in new Uygulama[] { new Chrome(), new WinRar(), new Office(), new DosbilDestek(), new Java() })
        {
            var s = new Satir { Ad = u.Ad, Uyg = u };
            s.Kutu = new CheckBox { Text = u.Ad, Location = new Point(12, ry), Size = new Size(180, 24), Checked = !(u is Java) };
            s.Durum = new Label { Text = "", Location = new Point(192, ry + 3), Size = new Size(BW - 204, 20), TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 8.5f) };
            u.Kutu = s.Kutu; u.Durum = s.Durum;
            b2.Controls.Add(s.Kutu); b2.Controls.Add(s.Durum);
            programlar.Add(s);
            ry += 30;
        }
        b2.ListeEkle(ry + 8);

        b3.Kutu = new CheckBox { Text = "Windows güncellemelerini kur", Location = new Point(12, 56), Size = new Size(BW - 24, 24), Checked = true };
        b3.Controls.Add(b3.Kutu); b3.ListeEkle(88);

        Controls.Add(b1); Controls.Add(b2); Controls.Add(b3);

        int y = by + BH + 12;
        lblIslem = new Label { Text = "Hazır", Location = new Point(20, y), Size = new Size(W - 40, 20) };
        pbIslem = new ProgressBar { Location = new Point(20, y + 22), Size = new Size(W - 40 - 300, 26) };
        btnTumu = new Button { Text = "Tüm programlar", Location = new Point(W - 20 - 290, y + 16), Size = new Size(130, 34), FlatStyle = FlatStyle.Flat };
        btnTumu.Click += delegate
        {
            bool hepsi = programlar.TrueForAll(x => x.Kutu.Checked);
            foreach (var s in programlar) s.Kutu.Checked = !hepsi;
        };
        btnBaslat = new Button { Text = "Başlat", Location = new Point(W - 20 - 150, y + 16), Size = new Size(150, 34), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = Color.White };
        btnBaslat.FlatAppearance.BorderSize = 0;
        btnBaslat.Click += delegate { if (restartBekliyor) RestartIptal(); else IlkBaslat(); };
        Controls.AddRange(new Control[] { lblIslem, pbIslem, btnTumu, btnBaslat });
        Controls.Add(menu);

        ClientSize = new Size(W, btnBaslat.Bottom + 16);   // ~980 x 560: 1366x768'e sığar
        TemaUygula(Ayar.Oku("Tema", "acik") == "koyu" ? Tema.KoyuT : Tema.Acik, false);

        sayac = new System.Windows.Forms.Timer { Interval = 1000 };
        sayac.Tick += delegate
        {
            kalanSn--;
            lblIslem.Text = "Yeniden başlatılıyor: " + Math.Max(0, kalanSn) + " sn  (İptal'e basarsan sonraki açılışta devam eder)";
            if (kalanSn <= 0) sayac.Stop();
        };

        Shown += delegate
        {
            string asama = Durum.Oku("Asama");
            if (asama != null)
            {
                SecimYukle();
                RaporYukle();
                Kilitle(true);
                Calistir(int.Parse(asama));
            }
        };
    }

    // ---- Seçim / rapor ----

    void SecimKaydet()
    {
        var sb = new StringBuilder();
        sb.Append(b1.Kutu.Checked ? '1' : '0');
        foreach (var s in programlar) sb.Append(s.Kutu.Checked ? '1' : '0');
        sb.Append(b3.Kutu.Checked ? '1' : '0');
        Durum.Yaz("Secim", sb.ToString());
    }

    void SecimYukle()
    {
        string s = Durum.Oku("Secim") ?? "";
        if (s.Length < programlar.Count + 2) return;
        b1.Kutu.Checked = s[0] == '1';
        for (int i = 0; i < programlar.Count; i++) programlar[i].Kutu.Checked = s[i + 1] == '1';
        b3.Kutu.Checked = s[s.Length - 1] == '1';
    }

    void RaporYukle()
    {
        foreach (var b in new[] { b1, b2, b3 })
        {
            int no = b == b1 ? 1 : b == b2 ? 2 : 3;
            foreach (var r in Rapor.Oku(no)) RaporSatiri(b, r[0], r[1]);
        }
        // program satır durumları
        foreach (var r in Rapor.Oku(2))
            foreach (var s in programlar)
                if (r[1].StartsWith(s.Ad))
                {
                    s.Durum.Text = r[0] == "ok" ? "✓ Kuruldu" : r[0] == "hata" ? "✗ Hata" : s.Durum.Text;
                    Renk(s.Durum, r[0] == "ok" ? "ok" : r[0] == "hata" ? "hata" : "bekle");
                }
        foreach (var b in new[] { b1, b2, b3 })
        {
            string d = Durum.Oku("Bolum" + (b == b1 ? 1 : b == b2 ? 2 : 3));
            if (d != null) BolumDurum(b, d, d.StartsWith("✓") ? "ok" : "bekle");
        }
    }

    void RaporSatiri(Bolum b, string tur, string metin)
    {
        string isaret = tur == "ok" ? "✓" : tur == "hata" ? "✗" : tur == "baslik" ? "" : "•";
        Color renk = tur == "ok" ? tema.Basari : tur == "hata" ? tema.Hata : tur == "baslik" ? tema.Vurgu : tema.Soluk;
        var it = b.Satir(isaret, metin, renk);
        if (tur == "baslik") it.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        it.Tag = tur;
    }

    void Kaydet(Bolum b, string tur, string metin)
    {
        Rapor.Ekle(b == b1 ? 1 : b == b2 ? 2 : 3, tur, metin);
        UI(() => RaporSatiri(b, tur, metin));
    }

    void BolumDurum(Bolum b, string metin, string tur)
    {
        b.Durum.Text = metin;
        Renk(b.Durum, tur);
        b.Aktif = tur == "aktif";
        b.Invalidate();
        if (tur != "aktif") Durum.Yaz("Bolum" + (b == b1 ? 1 : b == b2 ? 2 : 3), metin);
    }

    // ---- Akış ----

    void IlkBaslat()
    {
        if (!b1.Kutu.Checked && !b3.Kutu.Checked && !programlar.Exists(x => x.Kutu.Checked)) { MessageBox.Show(this, "En az bir adım seç.", Text); return; }
        if (MessageBox.Show(this, "Kurulum başlayacak ve bilgisayar gerektiğinde kendiliğinden yeniden başlatılacak. Açık dosyaları kaydet.\n\nDevam edilsin mi?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            Durum.Temizle();
            try { foreach (var f in Directory.GetFiles(Durum.Klasor, "rapor*.txt")) File.Delete(f); } catch { }
            SecimKaydet();
            Durum.Yaz("Asama", "1");
            Durum.Yaz("Tur", "0");
            Durum.Yaz("SurucuTur", "0");
            Durum.GorevKur();
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
        foreach (var b in new[] { b1, b2, b3 }) b.Liste.Items.Clear();
        foreach (var s in programlar) { s.Durum.Text = s.Kutu.Checked ? "Bekliyor" : ""; Renk(s.Durum, "bekle"); }
        Kilitle(true);
        Calistir(1);
    }

    void Kilitle(bool k)
    {
        calisiyor = k;
        btnBaslat.Enabled = !k; btnTumu.Enabled = !k;
        b1.Kutu.Enabled = b3.Kutu.Enabled = !k;
        foreach (var s in programlar) s.Kutu.Enabled = !k;
    }

    void UI(Action a) { if (IsHandleCreated) BeginInvoke(a); }

    void Calistir(int asama)
    {
        var th = new Thread(() =>
        {
            SetThreadExecutionState(0x80000000 | 0x00000001); // uyku engeli
            try { Akis(asama); }
            catch (Exception ex) { UI(() => { lblIslem.Text = "Hata: " + ex.Message; Kilitle(false); }); }
        });
        th.IsBackground = true;
        th.Start();
    }

    bool Secili(CheckBox c) { bool v = false; Invoke((Action)(() => v = c.Checked)); return v; }

    void Akis(int asama)
    {
        InternetBekle();

        if (asama == 1)
        {
            // Sürücüler: kur → yeniden başlat → tekrar ara; yeni sürücü kalmayana kadar
            int stur = 0; int.TryParse(Durum.Oku("SurucuTur") ?? "0", out stur);
            if (Secili(b1.Kutu) && stur < MaxGuncellemeTuru)
            {
                UI(() => BolumDurum(b1, "Sürüyor... (tur " + (stur + 1) + ")", "aktif"));
                Kaydet(b1, "baslik", "Tur " + (stur + 1));
                var r = WuBolum(b1, "IsInstalled=0 and Type='Driver' and IsHidden=0", "sürücü");
                if (r != null && r.Kurulan > 0)
                {
                    Durum.Yaz("SurucuTur", (stur + 1).ToString());
                    Kaydet(b1, "bilgi", "Yeniden başlatıldı, kalan sürücülere bakılacak");
                    UI(() => BolumDurum(b1, "Tur " + (stur + 1) + ": " + r.Kurulan + " kuruldu, yeniden başlatılıyor", "aktif"));
                    Restart();
                    return;
                }
                UI(() => BolumDurum(b1, r == null ? "✗ Hata" : "✓ Sürücüler tamam", r == null ? "hata" : "ok"));
            }
            else if (!Secili(b1.Kutu)) UI(() => BolumDurum(b1, "Atlandı", "bekle"));
            else UI(() => BolumDurum(b1, "✓ " + MaxGuncellemeTuru + " tur tamamlandı", "ok"));
            Durum.Yaz("Asama", "2");
            asama = 2;
        }

        if (asama == 2)
        {
            var secili = programlar.FindAll(s => Secili(s.Kutu));
            if (secili.Count > 0)
            {
                UI(() => BolumDurum(b2, "Sürüyor...", "aktif"));
                string klasor = Path.Combine(Path.GetTempPath(), "FSV2");
                try { Directory.CreateDirectory(klasor); } catch { }
                var bitenler = Rapor.Oku(2);
                int ok = 0;
                foreach (var s in secili)
                {
                    var ss = s;
                    if (bitenler.Exists(r => r[1].StartsWith(ss.Ad) && r[0] != "bilgi")) { if (bitenler.Exists(r => r[1].StartsWith(ss.Ad) && r[0] == "ok")) ok++; continue; }
                    var k = new Kurucu
                    {
                        Klasor = klasor,
                        DurumYaz = m => UI(() => { ss.Durum.Text = m; lblIslem.Text = ss.Ad + ": " + m; }),
                        Yuzde = p => UI(() => Ilerleme(p))
                    };
                    UI(() => { Renk(ss.Durum, "aktif"); ss.Durum.Text = "Başlıyor..."; lblIslem.Text = ss.Ad; });
                    try
                    {
                        ss.Uyg.Kur(k);
                        ok++;
                        Kaydet(b2, "ok", ss.Ad + " kuruldu");
                        UI(() => { ss.Durum.Text = "✓ Kuruldu"; Renk(ss.Durum, "ok"); });
                    }
                    catch (Exception ex)
                    {
                        Kaydet(b2, "hata", ss.Ad + " kurulamadı: " + ex.Message);
                        UI(() => { ss.Durum.Text = "✗ Hata"; Renk(ss.Durum, "hata"); });
                    }
                }
                try { Directory.Delete(klasor, true); } catch { }
                int okk = ok, top = secili.Count;
                UI(() => BolumDurum(b2, "✓ " + okk + "/" + top + " program kuruldu", "ok"));
                Durum.Yaz("Asama", "3");
                Kaydet(b2, "bilgi", "Yeniden başlatıldı");
                Restart();
                return;
            }
            UI(() => BolumDurum(b2, "Atlandı", "bekle"));
            Durum.Yaz("Asama", "3");
            asama = 3;
        }

        if (asama == 3)
        {
            int tur = 0; int.TryParse(Durum.Oku("Tur") ?? "0", out tur);
            if (Secili(b3.Kutu) && tur < MaxGuncellemeTuru)
            {
                UI(() => BolumDurum(b3, "Sürüyor... (tur " + (tur + 1) + ")", "aktif"));
                Kaydet(b3, "baslik", "Tur " + (tur + 1));
                var r = WuBolum(b3, "IsInstalled=0 and Type='Software' and IsHidden=0 and BrowseOnly=0", "güncelleme");
                if (r != null && r.Kurulan > 0)
                {
                    Durum.Yaz("Tur", (tur + 1).ToString());
                    Kaydet(b3, "bilgi", "Yeniden başlatıldı, kalan güncellemelere bakılacak");
                    UI(() => BolumDurum(b3, "Tur " + (tur + 1) + ": " + r.Kurulan + " kuruldu, yeniden başlatılıyor", "aktif"));
                    Restart();
                    return;
                }
                UI(() => BolumDurum(b3, r == null ? "✗ Hata" : "✓ Windows güncel", r == null ? "hata" : "ok"));
            }
            else if (!Secili(b3.Kutu)) UI(() => BolumDurum(b3, "Atlandı", "bekle"));
            else UI(() => BolumDurum(b3, "✓ " + MaxGuncellemeTuru + " tur tamamlandı", "ok"));
            Bitir();
        }
    }

    WU.Sonuc WuBolum(Bolum b, string olcut, string tur)
    {
        var ogeler = new Dictionary<int, ListViewItem>();
        try
        {
            var r = WU.Kur(olcut,
                m => UI(() => lblIslem.Text = b.Baslik.Text.Substring(4) + ": " + m),
                p => UI(() => Ilerleme(p)),
                (i, ad, d) =>
                {
                    if (d == "ok" || d == "hata") { Rapor.Ekle(b == b1 ? 1 : 3, d, ad); }
                    UI(() =>
                    {
                        ListViewItem it;
                        if (!ogeler.TryGetValue(i, out it)) { it = b.Satir("•", ad, tema.Soluk); it.Tag = "bekle"; ogeler[i] = it; }
                        if (d == "indir") { it.Text = "↓"; it.ForeColor = tema.Vurgu; it.Tag = "aktif"; it.EnsureVisible(); }
                        else if (d == "kur") { it.Text = "…"; it.ForeColor = tema.Vurgu; it.Tag = "aktif"; }
                        else if (d == "ok") { it.Text = "✓"; it.ForeColor = tema.Basari; it.Tag = "ok"; }
                        else if (d == "hata") { it.Text = "✗"; it.ForeColor = tema.Hata; it.Tag = "hata"; }
                    });
                });
            if (r.Bulunan == 0) Kaydet(b, "bilgi", "Eksik " + tur + " bulunamadı");
            return r;
        }
        catch (Exception ex)
        {
            var ie = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
            Kaydet(b, "hata", "Windows Update hatası: " + ie.Message);
            return null;
        }
    }

    void InternetBekle()
    {
        for (int i = 0; i < 60; i++)
        {
            try { Dns.GetHostEntry("www.microsoft.com"); return; } catch { }
            UI(() => lblIslem.Text = "İnternet bağlantısı bekleniyor...");
            Thread.Sleep(3000);
        }
    }

    void Ilerleme(int p)
    {
        if (p < 0) pbIslem.Style = ProgressBarStyle.Marquee;
        else { pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = Math.Max(0, Math.Min(100, p)); }
    }

    void Restart()
    {
        UI(() =>
        {
            restartBekliyor = true;
            kalanSn = 15;
            pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = 100;
            lblIslem.Text = "Yeniden başlatılıyor: 15 sn";
            btnBaslat.Text = "İptal"; btnBaslat.Enabled = true;
            sayac.Start();
            try { Durum.YenidenBaslat(15); } catch { }
        });
    }

    void RestartIptal()
    {
        Durum.Iptal();
        sayac.Stop();
        restartBekliyor = false;
        btnBaslat.Text = "Başlat"; btnBaslat.Enabled = false;
        lblIslem.Text = "Yeniden başlatma iptal edildi. Bilgisayar açıldığında kaldığı yerden devam edecek.";
    }

    void Bitir()
    {
        Durum.GorevSil();
        Durum.Temizle();
        UI(() =>
        {
            calisiyor = false;
            lblIslem.Text = "✓ Tüm işlemler bitti. Bilgisayar hazır.";
            Renk(lblIslem, "ok");
            pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = 100;
            btnBaslat.Enabled = false;
            SetThreadExecutionState(0x80000000);
            Durum.Temizle();
        });
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (Durum.Oku("Asama") == null) Durum.KlasoruSil();
        base.OnFormClosed(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (calisiyor && !restartBekliyor && MessageBox.Show(this, "İşlem sürüyor. Kapatırsan bir sonraki açılışta kaldığı yerden devam eder. Kapatılsın mı?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            e.Cancel = true;
        base.OnFormClosing(e);
    }

    // ---- Görünüm ----

    void TemaUygula(Tema t, bool kaydet)
    {
        tema = t;
        BackColor = t.Zemin;
        menu.BackColor = t.Kart; menu.ForeColor = t.Yazi;
        menu.Renderer = new ToolStripProfessionalRenderer(new MenuRenk(t));
        foreach (ToolStripMenuItem m in menu.Items)
        {
            m.ForeColor = t.Yazi;
            foreach (ToolStripItem a in m.DropDownItems) { a.BackColor = t.Kart; a.ForeColor = t.Yazi; }
        }
        miAcik.Checked = !t.Koyu; miKoyu.Checked = t.Koyu;
        lblBaslik.ForeColor = t.Yazi; lblAlt.ForeColor = t.Soluk;
        Renk(lblIslem, lblIslem.Tag as string ?? "yazi");
        foreach (Control c in Controls) if ("soluk".Equals(c.Tag)) c.ForeColor = t.Soluk;
        foreach (var b in new[] { b1, b2, b3 })
        {
            b.T = t; b.BackColor = t.Kart; b.Baslik.ForeColor = t.Yazi;
            Renk(b.Durum, b.Durum.Tag as string ?? "bekle");
            if (b.Kutu != null) { b.Kutu.ForeColor = t.Yazi; b.Kutu.BackColor = t.Kart; }
            b.Liste.BackColor = t.Kart; b.Liste.ForeColor = t.Yazi;
            foreach (ListViewItem it in b.Liste.Items)
            {
                string tur = it.Tag as string;
                it.ForeColor = tur == "ok" ? t.Basari : tur == "hata" ? t.Hata : tur == "aktif" || tur == "baslik" ? t.Vurgu : t.Soluk;
            }
            b.Invalidate();
        }
        foreach (var s in programlar) { s.Kutu.ForeColor = t.Yazi; s.Kutu.BackColor = t.Kart; s.Durum.BackColor = t.Kart; Renk(s.Durum, s.Durum.Tag as string ?? "bekle"); }
        btnBaslat.BackColor = t.Vurgu;
        btnTumu.BackColor = t.Kart; btnTumu.ForeColor = t.Yazi; btnTumu.FlatAppearance.BorderColor = t.Kenar;
        if (kaydet) Ayar.Yaz("Tema", t.Koyu ? "koyu" : "acik");
    }

    void Renk(Label l, string tur)
    {
        l.Tag = tur;
        l.ForeColor = tur == "ok" ? tema.Basari : tur == "hata" ? tema.Hata : tur == "aktif" ? tema.Vurgu : tur == "yazi" ? tema.Yazi : tema.Soluk;
    }
}

class MenuRenk : ProfessionalColorTable
{
    Tema t;
    public MenuRenk(Tema t) { this.t = t; UseSystemColors = false; }
    public override Color MenuStripGradientBegin { get { return t.Kart; } }
    public override Color MenuStripGradientEnd { get { return t.Kart; } }
    public override Color ToolStripDropDownBackground { get { return t.Kart; } }
    public override Color ImageMarginGradientBegin { get { return t.Kart; } }
    public override Color ImageMarginGradientMiddle { get { return t.Kart; } }
    public override Color ImageMarginGradientEnd { get { return t.Kart; } }
    public override Color MenuItemSelected { get { return t.Kenar; } }
    public override Color MenuItemSelectedGradientBegin { get { return t.Kenar; } }
    public override Color MenuItemSelectedGradientEnd { get { return t.Kenar; } }
    public override Color MenuItemPressedGradientBegin { get { return t.Kenar; } }
    public override Color MenuItemPressedGradientEnd { get { return t.Kenar; } }
    public override Color MenuItemBorder { get { return t.Kenar; } }
    public override Color MenuBorder { get { return t.Kenar; } }
    public override Color CheckBackground { get { return t.Kenar; } }
    public override Color CheckSelectedBackground { get { return t.Kenar; } }
}


class HakkindaForm : Form
{
    public HakkindaForm(Tema t)
    {
        Text = "Hakkında";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(340, 260);
        Font = new Font("Segoe UI", 10f);
        BackColor = t.Zemin;
        var ik = Logo.Ikon(); if (ik != null) Icon = ik;
        var pb = new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(80, 80), Location = new Point(130, 20) };
        var ad = new Label { Text = "FSV2", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = t.Yazi, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 108), Size = new Size(340, 28) };
        var sur = new Label { Text = "Sürüm 2.1", ForeColor = t.Soluk, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 136), Size = new Size(340, 22) };
        var haz = new Label { Text = "Hazırlayan: Önsel Özden", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = t.Yazi, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 166), Size = new Size(340, 24) };
        var tamam = new Button { Text = "Tamam", DialogResult = DialogResult.OK, Size = new Size(100, 32), Location = new Point(120, 210), FlatStyle = FlatStyle.Flat, BackColor = t.Vurgu, ForeColor = Color.White };
        tamam.FlatAppearance.BorderSize = 0;
        AcceptButton = tamam; CancelButton = tamam;
        Controls.AddRange(new Control[] { pb, ad, sur, haz, tamam });
    }
}
