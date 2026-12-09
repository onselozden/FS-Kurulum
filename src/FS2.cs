using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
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

[assembly: AssemblyTitle("FS2")]
[assembly: AssemblyProduct("FS2")]
[assembly: AssemblyCompany("Önsel Özden")]
[assembly: AssemblyCopyright("Hazırlayan: Önsel Özden")]
[assembly: AssemblyVersion("2.2.0.0")]
[assembly: AssemblyFileVersion("2.2.0.0")]

static class Program
{
    [STAThread]
    static void Main()
    {
        if (!YoneticiMi())
        {
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" }); }
            catch { MessageBox.Show("Program yönetici izniyle çalışmalı.", "FS2", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            return;
        }
        bool yeni;
        using (var m = new Mutex(true, "Global\\FS2_v2", out yeni))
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
    public Color Zemin, Kart, Yazi, Soluk, Vurgu, Kenar, Basari, Hata, Uyari;
    public bool Koyu;
    public static readonly Tema Acik = new Tema { Zemin = Color.FromArgb(245, 247, 250), Kart = Color.White, Yazi = Color.FromArgb(20, 24, 31), Soluk = Color.FromArgb(110, 118, 130), Vurgu = Color.FromArgb(10, 92, 255), Kenar = Color.FromArgb(220, 224, 230), Basari = Color.FromArgb(0, 140, 70), Hata = Color.FromArgb(200, 40, 40), Uyari = Color.FromArgb(205, 115, 0), Koyu = false };
    public static readonly Tema KoyuT = new Tema { Zemin = Color.FromArgb(20, 24, 31), Kart = Color.FromArgb(32, 37, 46), Yazi = Color.FromArgb(235, 238, 243), Soluk = Color.FromArgb(150, 158, 170), Vurgu = Color.FromArgb(40, 115, 255), Kenar = Color.FromArgb(55, 62, 74), Basari = Color.FromArgb(60, 200, 120), Hata = Color.FromArgb(255, 90, 90), Uyari = Color.FromArgb(255, 170, 60), Koyu = true };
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
    static Icon ico;
    public static Icon Ikon()
    {
        if (ico != null) return ico;
        try
        {
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.ico");
            if (s != null) ico = new Icon(s);
        }
        catch { }
        if (ico == null) { try { ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { } }
        return ico;
    }
}

static class Ayar
{
    const string Yol = @"Software\FS2";
    public static string Oku(string ad, string vars)
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(Yol)) { if (k != null) { var v = k.GetValue(ad) as string; if (v != null) return v; } } } catch { }
        return vars;
    }
    public static void Yaz(string ad, string deger) { try { using (var k = Registry.CurrentUser.CreateSubKey(Yol)) k.SetValue(ad, deger); } catch { } }
}

// Rapor klasörü + yeniden başlatma yardımcıları
static class Durum
{
    public static string Klasor { get { return Path.Combine(Path.GetTempPath(), "FS2-rapor"); } }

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
        if (!InitiateSystemShutdownEx(null, "FS2 kuruluma devam etmek icin yeniden baslatiyor.", (uint)sn, true, true, 0x80040002))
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
        try { Ver(oturum, "ClientApplicationID", "FS2"); } catch { }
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
    // Paket klasöründeki dosya adı (64/32 bit'e göre değişebilir)
    public abstract string PaketAdi { get; }
    // İnternetten indirme adresini bulur
    public abstract string Url(Kurucu k);
    // İndirilmiş / paketteki dosyayı sessiz kurar
    public abstract void Kurulum(Kurucu k, string dosya);

    public virtual void Kur(Kurucu k) { Kurulum(k, k.Al(PaketAdi, () => Url(k))); }
    // Pakette kurulum dosyası var mı (offline kurulabilir mi)
    public virtual bool Pakette(string paket) { return paket != null && File.Exists(Path.Combine(paket, PaketAdi)); }
    public virtual void Hazirla(Kurucu k) { k.PaketeIndir(PaketAdi, Url(k)); }
}

class Kurucu
{
    public Action<string> DurumYaz;      // satırdaki durum
    public Action<int> Yuzde;            // -1 = belirsiz
    public string Klasor;                // geçici indirme klasörü
    public string Paket;                 // Paket klasörü (yoksa null)
    public bool Paketten;                // bu kurulum paketten mi yapıldı

    public string PaketYolu(string ad)
    {
        if (Paket == null) return null;
        string p = Path.Combine(Paket, ad);
        return File.Exists(p) ? p : null;
    }

    // Pakette varsa oradan, yoksa internetten
    public string Al(string ad, Func<string> url)
    {
        string p = PaketYolu(ad);
        if (p != null) { Paketten = true; DurumYaz("Paketten"); return p; }
        return Indir(url(), ad);
    }

    public void PaketeIndir(string ad, string url)
    {
        Directory.CreateDirectory(Paket);
        IndirYol(url, Path.Combine(Paket, ad));
    }

    public string Indir(string url, string dosyaAdi)
    {
        return IndirYol(url, Path.Combine(Klasor, dosyaAdi));
    }

    public string IndirYol(string url, string hedef)
    {
        string gecici = hedef + ".part";
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
        req.AllowAutoRedirect = true;
        req.Timeout = 60000; req.ReadWriteTimeout = 120000;
        using (var resp = (HttpWebResponse)req.GetResponse())
        using (var rs = resp.GetResponseStream())
        using (var fs = File.Create(gecici))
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
        if (File.Exists(hedef)) File.Delete(hedef);
        File.Move(gecici, hedef);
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
        Yuzde(-1); DurumYaz(Paketten ? "Paketten kuruluyor..." : "Kuruluyor...");
        var psi = new ProcessStartInfo(dosya, arg) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(dosya) };
        for (int deneme = 0; ; deneme++)
        {
            int kod;
            using (var p = Process.Start(psi)) { p.WaitForExit(); kod = p.ExitCode; }
            // 1618: başka bir kurulum sürüyor (paralel kurulumda olabilir) → bekle, tekrar dene
            if (kod == 1618 && deneme < 30) { DurumYaz("Başka kurulum bitince denenecek..."); System.Threading.Thread.Sleep(10000); continue; }
            return kod;
        }
    }

    public void MsiKur(string msi, string ekArg)
    {
        int kod = Calistir("msiexec.exe", "/i \"" + msi + "\" /qn /norestart " + (ekArg ?? ""));
        if (kod != 0 && kod != 3010 && kod != 1641) throw new Exception("Kurulum hata kodu: " + kod);
    }

    public static bool X64 { get { return Environment.Is64BitOperatingSystem; } }
    public static string Bit { get { return X64 ? "x64" : "x86"; } }
}

class Chrome : Uygulama
{
    public Chrome() { Ad = "Google Chrome"; }
    public override string PaketAdi { get { return "Chrome-" + Kurucu.Bit + ".msi"; } }
    public override string Url(Kurucu k)
    {
        return Kurucu.X64
            ? "https://dl.google.com/dl/chrome/install/googlechromestandaloneenterprise64.msi"
            : "https://dl.google.com/dl/chrome/install/googlechromestandaloneenterprise.msi";
    }
    public override void Kurulum(Kurucu k, string dosya) { k.MsiKur(dosya, null); }
}

class WinRar : Uygulama
{
    public WinRar() { Ad = "WinRAR (Türkçe)"; }
    public override string PaketAdi { get { return "WinRAR-tr-" + Kurucu.Bit + ".exe"; } }
    public override string Url(Kurucu k)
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
        return "https://www.rarlab.com/rar/" + (Kurucu.X64 ? "winrar-x64-" : "winrar-x32-") + surum + "tr.exe";
    }
    public override void Kurulum(Kurucu k, string dosya)
    {
        int kod = k.Calistir(dosya, "/S");
        if (kod != 0) throw new Exception("Kurulum hata kodu: " + kod);
    }
}

class Office : Uygulama
{
    public Office() { Ad = "Microsoft 365 (Office)"; }
    public override string PaketAdi { get { return "Office"; } }
    public override string Url(Kurucu k) { return "https://officecdn.microsoft.com/pr/wsus/setup.exe"; }
    public override void Kurulum(Kurucu k, string dosya) { }

    // Microsoft 365 ProPlus, Türkçe, sessiz
    static string Xml(string kaynak, bool x64)
    {
        return
            "<Configuration>\r\n" +
            "  <Add OfficeClientEdition=\"" + (x64 ? "64" : "32") + "\" Channel=\"Current\"" + (kaynak != null ? " SourcePath=\"" + kaynak + "\"" : "") + ">\r\n" +
            "    <Product ID=\"O365ProPlusRetail\">\r\n" +
            "      <Language ID=\"tr-tr\" />\r\n" +
            "      <ExcludeApp ID=\"Groove\" />\r\n" +
            "      <ExcludeApp ID=\"Lync\" />\r\n" +
            "      <ExcludeApp ID=\"Bing\" />\r\n" +
            "    </Product>\r\n" +
            "  </Add>\r\n" +
            "  <Updates Enabled=\"TRUE\" />\r\n" +
            "  <Display Level=\"None\" AcceptEULA=\"TRUE\" />\r\n" +
            "  <Property Name=\"FORCEAPPSHUTDOWN\" Value=\"TRUE\" />\r\n" +
            "</Configuration>\r\n";
    }

    static string PaketKlasoru(Kurucu k) { return k.Paket == null ? null : Path.Combine(k.Paket, "Office"); }

    static bool PaketteVar(Kurucu k) { return OfficeVar(k.Paket); }
    static bool OfficeVar(string paket)
    {
        if (paket == null || !Kurucu.X64) return false;
        string d = Path.Combine(paket, "Office");
        return File.Exists(Path.Combine(d, "setup.exe")) && Directory.Exists(Path.Combine(d, @"Office\Data"));
    }
    public override bool Pakette(string paket) { return OfficeVar(paket); }

    static int Setup(Kurucu k, string setup, string arg, string izle)
    {
        var psi = new ProcessStartInfo(setup, arg) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(setup) };
        using (var p = Process.Start(psi))
        {
            while (!p.WaitForExit(2000))
            {
                if (izle != null)
                {
                    long b = 0;
                    try { if (Directory.Exists(izle)) foreach (var f in Directory.GetFiles(izle, "*", SearchOption.AllDirectories)) b += new FileInfo(f).Length; } catch { }
                    k.DurumYaz("İndiriliyor " + (b / 1048576.0 / 1024).ToString("0.00") + " GB");
                }
            }
            return p.ExitCode;
        }
    }

    public override void Kur(Kurucu k)
    {
        k.Yuzde(-1);
        string setup, kaynak = null;
        if (PaketteVar(k))
        {
            k.Paketten = true;
            kaynak = PaketKlasoru(k);
            setup = Path.Combine(kaynak, "setup.exe");
            k.DurumYaz("Paketten kuruluyor (uzun sürer)...");
        }
        else
        {
            setup = k.Indir(Url(k), "officesetup.exe");
            k.DurumYaz("İndirilip kuruluyor (uzun sürer)...");
        }
        string cfg = Path.Combine(k.Klasor, "office.xml");
        File.WriteAllText(cfg, Xml(kaynak, Kurucu.X64), Encoding.UTF8);
        int kod = Setup(k, setup, "/configure \"" + cfg + "\"", null);
        if (kod != 0) throw new Exception("Kurulum hata kodu: " + kod);
    }

    public override void Hazirla(Kurucu k)
    {
        string d = PaketKlasoru(k);
        Directory.CreateDirectory(d);
        // Eski sürüm dosyaları birikmesin
        try { if (Directory.Exists(Path.Combine(d, "Office"))) Directory.Delete(Path.Combine(d, "Office"), true); } catch { }
        k.IndirYol(Url(k), Path.Combine(d, "setup.exe"));
        string cfg = Path.Combine(k.Klasor, "office-indir.xml");
        File.WriteAllText(cfg, Xml(d, true), Encoding.UTF8);
        k.Yuzde(-1);
        int kod = Setup(k, Path.Combine(d, "setup.exe"), "/download \"" + cfg + "\"", Path.Combine(d, "Office"));
        if (kod != 0) throw new Exception("İndirme hata kodu: " + kod);
    }
}

class DosbilDestek : Uygulama
{
    public DosbilDestek() { Ad = "Dosbil Destek"; }
    public override string PaketAdi { get { return Kurucu.X64 ? "DosbilDestek-Kurulum.exe" : "DosbilDestek-Kurulum-32bit.exe"; } }
    public override string Url(Kurucu k) { return "https://github.com/onselozden/Dosbil-Destek-Indir/releases/latest/download/" + PaketAdi; }
    // Kurulum exe'si DOSBİL standart ayarlarını (sunucu, anahtar, varsayılanlar) içinde taşır; kendisi sessiz kurar ve bitmesini bekler.
    public override void Kurulum(Kurucu k, string dosya) { k.Calistir(dosya, ""); }
}

class Java : Uygulama
{
    public Java() { Ad = "Java 8"; }
    const string Arg = "/s INSTALL_SILENT=1 AUTO_UPDATE=0 REBOOT=0 SPONSORS=0";
    const string MsiArg = "ADDLOCAL=FeatureMain,FeatureEnvironment,FeatureJarFileRunWith,FeatureJavaHome";
    public override string PaketAdi { get { return "Java-" + Kurucu.Bit + ".exe"; } }
    string MsiAdi { get { return "Java-" + Kurucu.Bit + ".msi"; } }
    public override bool Pakette(string paket) { return paket != null && (File.Exists(Path.Combine(paket, PaketAdi)) || File.Exists(Path.Combine(paket, MsiAdi))); }

    public override string Url(Kurucu k)
    {
        try
        {
            k.DurumYaz("Son sürüm aranıyor...");
            string html = k.Sayfa("https://www.java.com/en/download/manual.jsp");
            string etiket = Kurucu.X64 ? @"Windows Offline \(64-bit\)" : @"Windows Offline\s*<";
            var m = Regex.Match(html, "href=\"(https://javadl\\.oracle\\.com/webapps/download/AutoDL\\?BundleId=[^\"]+)\"[^>]*>\\s*" + etiket, RegexOptions.IgnoreCase);
            if (m.Success) return WebUtility.HtmlDecode(m.Groups[1].Value);
        }
        catch { }
        return Kurucu.X64
            ? "https://javadl.oracle.com/webapps/download/AutoDL?BundleId=254205_0d75e87f2be44001b911a40e63560df4"
            : "https://javadl.oracle.com/webapps/download/AutoDL?BundleId=254204_0d75e87f2be44001b911a40e63560df4";
    }

    static string TemurinUrl { get { return "https://api.adoptium.net/v3/installer/latest/8/ga/windows/" + Kurucu.Bit + "/jre/hotspot/normal/eclipse?project=jdk"; } }

    public override void Kurulum(Kurucu k, string dosya)
    {
        int kod = k.Calistir(dosya, Arg);
        if (kod != 0 && kod != 3010) throw new Exception("Kurulum hata kodu: " + kod);
    }

    public override void Kur(Kurucu k)
    {
        string exe = k.PaketYolu(PaketAdi), msi = k.PaketYolu(MsiAdi);
        if (exe != null) { k.Paketten = true; Kurulum(k, exe); return; }
        if (msi != null) { k.Paketten = true; k.MsiKur(msi, MsiArg); return; }
        try { Kurulum(k, k.Indir(Url(k), "java-setup.exe")); }
        catch
        {
            // Yedek: Eclipse Temurin 8 JRE
            k.DurumYaz("Yedek kaynak deneniyor...");
            k.MsiKur(k.Indir(TemurinUrl, "temurin8.msi"), MsiArg);
        }
    }

    public override void Hazirla(Kurucu k)
    {
        try { k.PaketeIndir(PaketAdi, Url(k)); }
        catch
        {
            k.DurumYaz("Yedek kaynak deneniyor...");
            k.PaketeIndir(MsiAdi, TemurinUrl);
        }
    }
}

class AdobeReader : Uygulama
{
    public AdobeReader() { Ad = "Adobe Reader (Türkçe)"; }
    public override string PaketAdi { get { return "AdobeReader-tr.exe"; } }
    // Türkçe çevrimdışı kurulum (Adobe kurumsal dağıtım)
    public override string Url(Kurucu k) { return "https://ardownload2.adobe.com/pub/adobe/reader/win/AcrobatDC/2500120693/AcroRdrDC2500120693_tr_TR.exe"; }
    public override void Kurulum(Kurucu k, string dosya)
    {
        int kod = k.Calistir(dosya, "/sAll /rs /rps /msi /norestart EULA_ACCEPT=YES");
        if (kod != 0 && kod != 3010) throw new Exception("Kurulum hata kodu: " + kod);
    }
}

class KLite : Uygulama
{
    public KLite() { Ad = "K-Lite Codec Pack"; }
    public override string PaketAdi { get { return "K-Lite-Standard.exe"; } }
    public override string Url(Kurucu k)
    {
        string dosya = "K-Lite_Codec_Pack_2020_Standard.exe";
        try
        {
            k.DurumYaz("Son sürüm aranıyor...");
            string html = k.Sayfa("https://www.codecguide.com/download_k-lite_codec_pack_standard.htm");
            var mm = Regex.Match(html, @"K-Lite_Codec_Pack_(\d+)_Standard\.exe", RegexOptions.IgnoreCase);
            if (mm.Success) dosya = mm.Value;
        }
        catch { }
        return "https://files2.codecguide.com/" + dosya;
    }
    public override void Kurulum(Kurucu k, string dosya)
    {
        int kod = k.Calistir(dosya, "/verysilent /norestart");
        if (kod != 0 && kod != 3010) throw new Exception("Kurulum hata kodu: " + kod);
    }
}

class AnyDesk : Uygulama
{
    public AnyDesk() { Ad = "AnyDesk"; }
    public override string PaketAdi { get { return "AnyDesk.exe"; } }
    // download.anydesk.com/AnyDesk.exe her zaman son sürüm
    public override string Url(Kurucu k) { return "https://download.anydesk.com/AnyDesk.exe"; }
    public override void Kurulum(Kurucu k, string dosya)
    {
        string hedef = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "AnyDesk");
        int kod = k.Calistir(dosya, "--install \"" + hedef + "\" --start-with-win --create-shortcuts --silent");
        if (kod != 0) throw new Exception("Kurulum hata kodu: " + kod);
    }
}

// Paket klasörü (exe'nin yanında) + tarih
static class PaketBilgi
{
    public static string Klasor { get { return Path.Combine(Application.StartupPath, "Paket"); } }
    static string Dosya { get { return Path.Combine(Klasor, "paket.txt"); } }
    public static bool Var { get { try { return Directory.Exists(Klasor) && Directory.GetFileSystemEntries(Klasor).Length > 0; } catch { return false; } } }
    public static string Tarih()
    {
        try { foreach (var s in File.ReadAllLines(Dosya)) if (s.StartsWith("Tarih=")) return s.Substring(6).Trim(); } catch { }
        return null;
    }
    public static void TarihYaz() { try { File.WriteAllText(Dosya, "Tarih=" + DateTime.Now.ToString("dd.MM.yyyy") + "\r\n"); } catch { } }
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
        Baslik = new Label { Text = baslik, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), Location = new Point(12, 10), Size = new Size(w - 24, 22), BackColor = Color.Transparent };
        Durum = new Label { Text = "Bekliyor", Font = new Font("Segoe UI", 8.5f), Location = new Point(12, 32), Size = new Size(w - 24, 18), BackColor = Color.Transparent };
        Controls.Add(Baslik); Controls.Add(Durum);
    }

    public void ListeEkle(int y)
    {
        Liste = new ListView
        {
            Location = new Point(10, y), Size = new Size(Width - 20, Height - y - 12),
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

    public static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
    {
        float d = yaricap * 2;
        var yol = new GraphicsPath();
        yol.AddArc(r.X, r.Y, d, d, 180, 90);
        yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        yol.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        yol.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    // Köşeleri yuvarlak kart
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (T == null) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var yol = Yuvarlak(new RectangleF(1f, 1f, Width - 3f, Height - 3f), 12))
        {
            using (var f = new SolidBrush(T.Kart)) g.FillPath(f, yol);
            using (var p = new Pen(Aktif ? T.Vurgu : T.Kenar, Aktif ? 2f : 1f)) g.DrawPath(p, yol);
        }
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
    YuvarlakButon btnBaslat, btnPaket;
    YuvarlakButon[] tbtn = new YuvarlakButon[3];
    Label lblPaket;
    bool[] acik = { true, true, true };
    ProgressBar pbIslem;
    List<Satir> programlar = new List<Satir>();
    bool calisiyor, restartBekliyor;
    System.Windows.Forms.Timer sayac;
    int kalanSn;

    public AnaForm()
    {
        Text = "FS2 - Önsel";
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

        const int W = 938, BW = 290, GAP = 14, BH = 320;
        int y0 = 22;
        Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(20, y0 + 2), Size = new Size(38, 38) });
        lblBaslik = new Label { Text = "FS2", Font = new Font("Segoe UI", 14f, FontStyle.Bold), Location = new Point(66, y0), AutoSize = true };
        lblAlt = new Label { Text = "Sürücü, program ve Windows Update aynı anda kurulur; gerekirse en sonda bir kez yeniden başlatır.", Font = new Font("Segoe UI", 8.5f), Location = new Point(68, y0 + 26), AutoSize = true };
        Controls.Add(lblBaslik); Controls.Add(lblAlt);
        Controls.Add(new Label { Text = "Önsel", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Location = new Point(W - 130, y0 + 2), Size = new Size(110, 20), TextAlign = ContentAlignment.MiddleRight, Tag = "soluk" });
        lblPaket = new Label { Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(W - 300, y0 + 25), Size = new Size(280, 18), TextAlign = ContentAlignment.MiddleRight };
        Controls.Add(lblPaket);

        // Üstte aç/kapa butonları
        int ty = y0 + 50;
        string[] tad = { "① Sürücüler", "② Programlar", "③ Windows Update" };
        for (int i = 0; i < 3; i++)
        {
            int ii = i;
            var tb = new YuvarlakButon { Location = new Point(20 + i * (BW + GAP), ty), Size = new Size(BW, 34), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Tag = tad[i] };
            tb.Click += delegate { if (!calisiyor) BolumAc(ii, !acik[ii]); };
            tbtn[i] = tb; Controls.Add(tb);
        }

        int by = ty + 44;
        b1 = new Bolum("1 · Sürücüler", 20, by, BW, BH);
        b2 = new Bolum("2 · Programlar", 20 + BW + GAP, by, BW, BH);
        b3 = new Bolum("3 · Windows Update", 20 + 2 * (BW + GAP), by, BW, BH);

        b1.Kutu = new CheckBox { Checked = true, Visible = false };
        b1.Controls.Add(b1.Kutu);
        b1.Controls.Add(new Label { Text = "Eksik sürücüleri Windows Update'ten bulur ve kurar.", Location = new Point(12, 54), Size = new Size(BW - 24, 36), Font = new Font("Segoe UI", 8.5f), Tag = "aciklama" });
        b1.ListeEkle(94);

        int ry = 52;
        foreach (Uygulama u in new Uygulama[] { new Chrome(), new WinRar(), new AdobeReader(), new KLite(), new AnyDesk(), new Office(), new DosbilDestek(), new Java() })
        {
            var s = new Satir { Ad = u.Ad, Uyg = u };
            s.Kutu = new CheckBox { Text = u.Ad, Location = new Point(12, ry), Size = new Size(158, 22), Checked = !(u is Java) };
            s.Durum = new Label { Text = "", Location = new Point(170, ry + 3), Size = new Size(BW - 182, 20), TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            u.Kutu = s.Kutu; u.Durum = s.Durum;
            b2.Controls.Add(s.Kutu); b2.Controls.Add(s.Durum);
            programlar.Add(s);
            ry += 25;
        }
        b2.ListeEkle(ry + 6);

        b3.Kutu = new CheckBox { Checked = true, Visible = false };
        b3.Controls.Add(b3.Kutu);
        b3.Controls.Add(new Label { Text = "Eksik Windows güncellemelerini kurar.", Location = new Point(12, 54), Size = new Size(BW - 24, 36), Font = new Font("Segoe UI", 8.5f), Tag = "aciklama" });
        b3.ListeEkle(94);

        Controls.Add(b1); Controls.Add(b2); Controls.Add(b3);

        int y = by + BH + 12;
        lblIslem = new Label { Text = "Hazır", Location = new Point(20, y + 4), Size = new Size(W - 40 - 330, 20) };
        pbIslem = new ProgressBar { Location = new Point(20, y + 30), Size = new Size(W - 40 - 330, 8) };
        btnPaket = new YuvarlakButon { Text = "Paket Oluştur", Location = new Point(W - 20 - 150 - 12 - 150, y + 6), Size = new Size(150, 38), Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
        btnPaket.Click += delegate { PaketOlustur(); };
        btnBaslat = new YuvarlakButon { Text = "Başlat", Location = new Point(W - 20 - 150, y + 6), Size = new Size(150, 38), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
        btnBaslat.Click += delegate { if (restartBekliyor) RestartIptal(); else IlkBaslat(); };
        btnBaslat.EnabledChanged += delegate { ButonRenkleri(); };
        btnPaket.EnabledChanged += delegate { ButonRenkleri(); };
        Controls.AddRange(new Control[] { lblIslem, pbIslem, btnPaket, btnBaslat });
        Controls.Add(menu);

        ClientSize = new Size(W, btnBaslat.Bottom + 18);   // ~980 x 560: 1366x768'e sığar
        TemaUygula(Ayar.Oku("Tema", "acik") == "koyu" ? Tema.KoyuT : Tema.Acik, false);
        PaketGoster();

        sayac = new System.Windows.Forms.Timer { Interval = 1000 };
        sayac.Tick += delegate
        {
            kalanSn--;
            lblIslem.Text = "Yeniden başlatılıyor: " + Math.Max(0, kalanSn) + " sn  (İptal edebilirsin)";
            if (kalanSn <= 0) sayac.Stop();
        };

    }

    // ---- Seçim / rapor ----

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
    }

    // ---- Akış ----

    void IlkBaslat()
    {
        if (!b1.Kutu.Checked && !b3.Kutu.Checked && !programlar.Exists(x => x.Kutu.Checked)) { MessageBox.Show(this, "En az bir adım seç.", Text); return; }
        if (MessageBox.Show(this, "Kurulum başlayacak. Hepsi kurulduktan sonra, yalnızca gerekiyorsa bir kez yeniden başlatılacak. Açık dosyaları kaydet.\n\nDevam edilsin mi?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { Directory.CreateDirectory(Durum.Klasor); foreach (var f in Directory.GetFiles(Durum.Klasor, "rapor*.txt")) File.Delete(f); } catch { }
        foreach (var b in new[] { b1, b2, b3 }) b.Liste.Items.Clear();
        foreach (var s in programlar) { s.Durum.Text = s.Kutu.Checked ? "Bekliyor" : ""; Renk(s.Durum, "bekle"); }
        Kilitle(true);
        Calistir();
    }

    void Kilitle(bool k)
    {
        calisiyor = k;
        btnBaslat.Enabled = !k;
        btnPaket.Enabled = !k;
        foreach (var tb in tbtn) tb.Enabled = !k;
        foreach (var s in programlar) s.Kutu.Enabled = !k && acik[1];
    }

    // Üst butonla bir bölümü aç/kapa
    void BolumAc(int idx, bool on)
    {
        acik[idx] = on;
        if (idx == 0) b1.Kutu.Checked = on;
        else if (idx == 2) b3.Kutu.Checked = on;
        else foreach (var p in programlar) p.Kutu.Checked = on && !(p.Uyg is Java);
        ToggleGorsel();
    }

    // Buton renkleri + bölüm sönükleştirme
    void ToggleGorsel()
    {
        if (tema == null) return;
        var bol = new[] { b1, b2, b3 };
        for (int i = 0; i < 3; i++)
        {
            var tb = tbtn[i];
            tb.Text = (tb.Tag as string) + (acik[i] ? "  ✓ Açık" : "  ✕ Kapalı");
            tb.Zemin = acik[i] ? tema.Vurgu : (tema.Koyu ? Color.FromArgb(36, 41, 50) : Color.FromArgb(228, 231, 236));
            tb.Yazi = acik[i] ? Color.White : tema.Soluk;
            tb.Invalidate();
            bol[i].Baslik.ForeColor = acik[i] ? tema.Yazi : tema.Soluk;
            foreach (Control c in bol[i].Controls)
                if ("aciklama".Equals(c.Tag)) c.ForeColor = acik[i] ? tema.Soluk : tema.Kenar;
        }
        foreach (var p in programlar) { p.Kutu.Enabled = acik[1] && !calisiyor; p.Kutu.ForeColor = acik[1] ? tema.Yazi : tema.Soluk; }
    }

    void UI(Action a) { if (IsHandleCreated) BeginInvoke(a); }

    void Calistir()
    {
        var th = new Thread(() =>
        {
            SetThreadExecutionState(0x80000000 | 0x00000001); // uyku engeli
            try { Akis(); }
            catch (Exception ex) { UI(() => { lblIslem.Text = "Hata: " + ex.Message; Kilitle(false); }); }
        });
        th.IsBackground = true;
        th.Start();
    }

    bool Secili(CheckBox c) { bool v = false; Invoke((Action)(() => v = c.Checked)); return v; }

    void Akis()
    {
        string paket = PaketBilgi.Var ? PaketBilgi.Klasor : null;
        // Paket yoksa internet beklenir; paket varsa kısa kontrol, yoksa internetsiz devam
        bool net = InternetBekle(paket == null ? 60 : 3);
        bool[] gerek = { false };

        bool surucuSec = Secili(b1.Kutu);
        bool updSec = Secili(b3.Kutu);
        if (!net)
        {
            if (surucuSec) { surucuSec = false; Kaydet(b1, "bilgi", "İnternet yok, sürücüler atlandı"); }
            if (updSec) { updSec = false; Kaydet(b3, "bilgi", "İnternet yok, güncellemeler atlandı"); }
        }
        var secProg = programlar.FindAll(s => Secili(s.Kutu));
        var hafif = secProg.FindAll(s => !(s.Uyg is Office));
        var office = secProg.Find(s => s.Uyg is Office);

        string klasor = Path.Combine(Path.GetTempPath(), "FS2");
        try { Directory.CreateDirectory(klasor); } catch { }

        UI(() => { pbIslem.Style = ProgressBarStyle.Marquee; lblIslem.Text = "Kuruluyor... (işlemler aynı anda yürüyor)"; });

        // İş kolu 1: Windows Update — sürücüler, sonra güncellemeler (WU aynı anda tek kurulum yapabilir)
        Thread tWU = new Thread(() =>
        {
            if (surucuSec)
            {
                UI(() => BolumDurum(b1, "Sürüyor...", "aktif"));
                var r = WuBolum(b1, "IsInstalled=0 and Type='Driver' and IsHidden=0", "sürücü", false);
                if (r == null) UI(() => BolumDurum(b1, "✗ Hata", "hata"));
                else { if (r.Restart) gerek[0] = true; UI(() => BolumDurum(b1, r.Bulunan == 0 ? "✓ Eksik sürücü yok" : "✓ " + r.Kurulan + "/" + r.Bulunan + " sürücü kuruldu", "ok")); }
            }
            else UI(() => BolumDurum(b1, net ? "Atlandı" : "Atlandı (internet yok)", "bekle"));

            if (updSec)
            {
                UI(() => BolumDurum(b3, "Sürüyor...", "aktif"));
                var r = WuBolum(b3, "IsInstalled=0 and Type='Software' and IsHidden=0 and BrowseOnly=0", "güncelleme", false);
                if (r == null) UI(() => BolumDurum(b3, "✗ Hata", "hata"));
                else { if (r.Restart) gerek[0] = true; UI(() => BolumDurum(b3, r.Bulunan == 0 ? "✓ Windows güncel" : "✓ " + r.Kurulan + "/" + r.Bulunan + " güncelleme kuruldu", "ok")); }
            }
            else UI(() => BolumDurum(b3, net ? "Atlandı" : "Atlandı (internet yok)", "bekle"));
        }) { IsBackground = true };
        tWU.Start();

        // İş kolu 2 (bu iş parçacığı): Programlar — önce hafifler, sonra Office. WU koluyla aynı anda.
        if (secProg.Count > 0) UI(() => BolumDurum(b2, "Sürüyor...", "aktif"));
        int progOk = 0;
        foreach (var s in hafif) { if (ProgramKur(s, klasor, paket, true)) progOk++; }
        if (office != null) { if (ProgramKur(office, klasor, paket, true)) progOk++; }
        if (secProg.Count > 0) { int okk = progOk, top = secProg.Count; UI(() => BolumDurum(b2, "✓ " + okk + "/" + top + " program kuruldu", "ok")); }
        else UI(() => BolumDurum(b2, "Atlandı", "bekle"));

        tWU.Join();
        try { Directory.Delete(klasor, true); } catch { }
        Bitir(gerek[0]);
    }

    // Tek bir programı kurar (rapor + satır durumu); başarılıysa true
    bool ProgramKur(Satir s, string klasor, string paket, bool sessiz)
    {
        var ss = s;
        var k = new Kurucu
        {
            Klasor = klasor,
            Paket = paket,
            DurumYaz = msg => UI(() => { ss.Durum.Text = msg; if (!sessiz) lblIslem.Text = ss.Ad + ": " + msg; }),
            Yuzde = p => { if (!sessiz) UI(() => Ilerleme(p)); }
        };
        UI(() => { Renk(ss.Durum, "aktif"); ss.Durum.Text = "Başlıyor..."; });
        try
        {
            ss.Uyg.Kur(k);
            Kaydet(b2, "ok", ss.Ad + (k.Paketten ? " kuruldu (paketten)" : " kuruldu"));
            UI(() => { ss.Durum.Text = "✓ Kuruldu"; Renk(ss.Durum, "ok"); });
            return true;
        }
        catch (Exception ex)
        {
            Kaydet(b2, "hata", ss.Ad + " kurulamadı: " + ex.Message);
            UI(() => { ss.Durum.Text = "✗ Hata"; Renk(ss.Durum, "hata"); });
            return false;
        }
    }

    WU.Sonuc WuBolum(Bolum b, string olcut, string tur, bool paylas)
    {
        var ogeler = new Dictionary<int, ListViewItem>();
        try
        {
            var r = WU.Kur(olcut,
                m => { if (paylas) UI(() => lblIslem.Text = b.Baslik.Text.Substring(4) + ": " + m); else UI(() => b.Durum.Text = m); },
                p => { if (paylas) UI(() => Ilerleme(p)); },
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

    bool InternetBekle(int deneme)
    {
        for (int i = 0; i < deneme; i++)
        {
            try { Dns.GetHostEntry("www.microsoft.com"); return true; } catch { }
            UI(() => lblIslem.Text = "İnternet bağlantısı bekleniyor...");
            Thread.Sleep(3000);
        }
        return false;
    }

    // ---- Paket (internetsiz kurulum) ----

    void PaketGoster()
    {
        if (lblPaket == null || tema == null) return;
        string t = PaketBilgi.Tarih();
        if (t != null) { lblPaket.Text = "Paket: " + t; lblPaket.ForeColor = tema.Vurgu; }
        else if (PaketBilgi.Var) { lblPaket.Text = "Paket: yarım (tarih yok)"; lblPaket.ForeColor = tema.Hata; }
        else { lblPaket.Text = "Paket yok · programlar internetten"; lblPaket.ForeColor = tema.Soluk; }
        if (!calisiyor) KurulumTuru();
    }

    // Her programın yanında: paketteyse "Offline kurulur" (yeşil), değilse "Sadece online" (turuncu)
    void KurulumTuru()
    {
        string paket = PaketBilgi.Var ? PaketBilgi.Klasor : null;
        foreach (var s in programlar)
        {
            bool off = s.Uyg.Pakette(paket);
            s.Durum.Text = off ? "Offline kurulur" : "Sadece online";
            Renk(s.Durum, off ? "offline" : "online");
        }
    }

    void PaketOlustur()
    {
        if (MessageBox.Show(this, "Tüm programlar ve Office (Microsoft 365 ProPlus, Türkçe, 64 bit) FS2.exe'nin yanındaki \"Paket\" klasörüne indirilecek. Office ile birlikte yaklaşık 4 GB tutar.\n\nPaket klasörünü FS2.exe ile birlikte zipleyip dağıtabilirsin. Paket varsa FS2 programları internetsiz kurar.\n\nDevam edilsin mi?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { Directory.CreateDirectory(PaketBilgi.Klasor); }
        catch (Exception ex) { MessageBox.Show(this, "Paket klasörü oluşturulamadı: " + ex.Message, Text); return; }
        b2.Liste.Items.Clear();
        foreach (var s in programlar) { s.Durum.Text = "Bekliyor"; Renk(s.Durum, "bekle"); }
        Kilitle(true);
        var th = new Thread(() =>
        {
            SetThreadExecutionState(0x80000000 | 0x00000001);
            string tmp = Path.Combine(Path.GetTempPath(), "FS2-paket");
            try { Directory.CreateDirectory(tmp); } catch { }
            UI(() => { BolumDurum(b2, "Paket hazırlanıyor...", "aktif"); pbIslem.Style = ProgressBarStyle.Marquee; lblIslem.Text = "Paket hazırlanıyor (Office uzun sürer)..."; });
            InternetBekle(60);
            int ok = 0;
            var sira = programlar.FindAll(x => !(x.Uyg is Office));
            sira.AddRange(programlar.FindAll(x => x.Uyg is Office));
            foreach (var s in sira)
            {
                var ss = s;
                var k = new Kurucu
                {
                    Klasor = tmp, Paket = PaketBilgi.Klasor,
                    DurumYaz = msg => UI(() => ss.Durum.Text = msg),
                    Yuzde = p => { }
                };
                UI(() => { Renk(ss.Durum, "aktif"); ss.Durum.Text = "Başlıyor..."; });
                try
                {
                    ss.Uyg.Hazirla(k);
                    ok++;
                    Kaydet(b2, "ok", ss.Ad + " pakete eklendi");
                    UI(() => { ss.Durum.Text = "✓ Pakette"; Renk(ss.Durum, "ok"); });
                }
                catch (Exception ex)
                {
                    Kaydet(b2, "hata", ss.Ad + " indirilemedi: " + ex.Message);
                    UI(() => { ss.Durum.Text = "✗ Hata"; Renk(ss.Durum, "hata"); });
                }
            }
            try { Directory.Delete(tmp, true); } catch { }
            if (ok > 0) PaketBilgi.TarihYaz();
            int okk = ok, top = sira.Count;
            UI(() =>
            {
                BolumDurum(b2, "✓ " + okk + "/" + top + " program pakette", okk == top ? "ok" : "hata");
                pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = 100;
                lblIslem.Text = "Paket hazır. FS2.exe ile Paket klasörünü birlikte zipleyip Drive'a yükle.";
                Renk(lblIslem, "ok");
                PaketGoster();
                Kilitle(false);
                foreach (var s in programlar) s.Kutu.Enabled = acik[1];
                SetThreadExecutionState(0x80000000);
            });
        }) { IsBackground = true };
        th.Start();
    }

    void ButonRenkleri()
    {
        if (tema == null || btnBaslat == null) return;
        bool koyu = tema.Koyu;
        Color pasifZemin = koyu ? Color.FromArgb(36, 41, 50) : Color.FromArgb(228, 231, 236);
        Color pasifYazi = koyu ? Color.FromArgb(95, 103, 117) : Color.FromArgb(155, 162, 175);
        btnBaslat.Zemin = btnBaslat.Enabled ? tema.Vurgu : pasifZemin;
        btnBaslat.Yazi = btnBaslat.Enabled ? Color.White : pasifYazi;
        btnPaket.Zemin = btnPaket.Enabled ? (koyu ? Color.FromArgb(27, 38, 58) : Color.FromArgb(226, 235, 255)) : pasifZemin;
        btnPaket.Yazi = btnPaket.Enabled ? (koyu ? Color.FromArgb(90, 150, 255) : tema.Vurgu) : pasifYazi;
        btnBaslat.Invalidate(); btnPaket.Invalidate();
    }

    void Ilerleme(int p)
    {
        if (p < 0) pbIslem.Style = ProgressBarStyle.Marquee;
        else { pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = Math.Max(0, Math.Min(100, p)); }
    }

    void Restart()
    {
        restartBekliyor = true;
        kalanSn = 15;
        pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = 100;
        lblIslem.Text = "Yeniden başlatılıyor: 15 sn";
        btnBaslat.Text = "İptal"; btnBaslat.Enabled = true;
        sayac.Start();
        try { Durum.YenidenBaslat(15); } catch { }
    }

    void RestartIptal()
    {
        Durum.Iptal();
        sayac.Stop();
        restartBekliyor = false;
        calisiyor = false;
        btnBaslat.Text = "Başlat"; btnBaslat.Enabled = false;
        lblIslem.Text = "Yeniden başlatma iptal edildi. Kurulum bitti; gerektiğinde elle yeniden başlatabilirsin.";
        SetThreadExecutionState(0x80000000);
    }

    void Bitir(bool gerek)
    {
        UI(() =>
        {
            pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = 100;
            foreach (var b in new[] { b1, b2, b3 }) { b.Aktif = false; b.Invalidate(); }
            if (gerek)
            {
                lblIslem.Text = "Kurulum bitti. Tamamlanması için bir kez yeniden başlatılıyor.";
                Renk(lblIslem, "ok");
                Restart();
            }
            else
            {
                calisiyor = false;
                lblIslem.Text = "✓ Tüm işlemler bitti. Yeniden başlatma gerekmedi.";
                Renk(lblIslem, "ok");
                btnBaslat.Enabled = false;
                SetThreadExecutionState(0x80000000);
            }
        });
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Durum.KlasoruSil();
        base.OnFormClosed(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (calisiyor && !restartBekliyor && MessageBox.Show(this, "İşlem sürüyor. Kapatırsan yarıda kalır. Kapatılsın mı?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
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
            b.T = t; b.BackColor = t.Zemin; b.Baslik.ForeColor = t.Yazi;
            Renk(b.Durum, b.Durum.Tag as string ?? "bekle");
            foreach (Control c in b.Controls) if ("aciklama".Equals(c.Tag)) c.BackColor = t.Kart;
            b.Liste.BackColor = t.Kart; b.Liste.ForeColor = t.Yazi;
            foreach (ListViewItem it in b.Liste.Items)
            {
                string tur = it.Tag as string;
                it.ForeColor = tur == "ok" ? t.Basari : tur == "hata" ? t.Hata : tur == "aktif" || tur == "baslik" ? t.Vurgu : t.Soluk;
            }
            b.Invalidate();
        }
        foreach (var s in programlar) { s.Kutu.BackColor = t.Kart; s.Durum.BackColor = t.Kart; Renk(s.Durum, s.Durum.Tag as string ?? "bekle"); }
        ButonRenkleri();
        PaketGoster();
        ToggleGorsel();
        if (kaydet) Ayar.Yaz("Tema", t.Koyu ? "koyu" : "acik");
    }

    void Renk(Label l, string tur)
    {
        l.Tag = tur;
        l.ForeColor = tur == "ok" || tur == "offline" ? tema.Basari : tur == "hata" ? tema.Hata : tur == "online" ? tema.Uyari : tur == "aktif" ? tema.Vurgu : tur == "yazi" ? tema.Yazi : tema.Soluk;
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
        var ad = new Label { Text = "FS2", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = t.Yazi, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 108), Size = new Size(340, 28) };
        var sur = new Label { Text = "Sürüm 2.2", ForeColor = t.Soluk, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 136), Size = new Size(340, 22) };
        var haz = new Label { Text = "Hazırlayan: Önsel Özden", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = t.Yazi, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 166), Size = new Size(340, 24) };
        var tamam = new YuvarlakButon { Text = "Tamam", DialogResult = DialogResult.OK, Size = new Size(100, 34), Location = new Point(120, 208), Zemin = t.Vurgu, Yazi = Color.White };
        AcceptButton = tamam; CancelButton = tamam;
        Controls.AddRange(new Control[] { pb, ad, sur, haz, tamam });
    }
}

class YuvarlakButon : Button
{
    public Color Zemin = Color.FromArgb(10, 92, 255), Yazi = Color.White;
    public int Yaricap = 9;
    bool ustunde, basili;

    public YuvarlakButon()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { ustunde = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { ustunde = false; basili = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { basili = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { basili = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    static Color Ton(Color c, int d)
    {
        return Color.FromArgb(c.A, Math.Max(0, Math.Min(255, c.R + d)), Math.Max(0, Math.Min(255, c.G + d)), Math.Max(0, Math.Min(255, c.B + d)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent != null ? Parent.BackColor : BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color z = Zemin;
        if (Enabled && basili) z = Ton(z, -18);
        else if (Enabled && ustunde) z = Ton(z, 14);
        using (var yol = Bolum.Yuvarlak(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Yaricap))
        using (var f = new SolidBrush(z)) g.FillPath(f, yol);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Yazi, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (Focused && ShowFocusCues)
        {
            var fr = ClientRectangle; fr.Inflate(-4, -4);
            ControlPaint.DrawFocusRectangle(g, fr);
        }
    }
}
