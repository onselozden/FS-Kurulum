using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Format Sonrası Kurulum")]
[assembly: AssemblyProduct("Format Sonrası Kurulum")]
[assembly: AssemblyCompany("Önsel Özden")]
[assembly: AssemblyCopyright("Hazırlayan: Önsel Özden")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

static class Program
{
    [STAThread]
    static void Main()
    {
        if (!YoneticiMi())
        {
            try
            {
                var psi = new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" };
                Process.Start(psi);
            }
            catch
            {
                MessageBox.Show("Program yönetici izniyle çalışmalı.", "Format Sonrası Kurulum", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return;
        }
        try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288; }
        catch { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new AnaForm());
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
    public static Icon Ikon()
    {
        try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { return null; }
    }
}

static class Ayar
{
    const string Yol = @"Software\TopluKurulum";
    public static string Oku(string ad, string vars)
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(Yol)) { if (k != null) { var v = k.GetValue(ad) as string; if (v != null) return v; } } } catch { }
        return vars;
    }
    public static void Yaz(string ad, string deger)
    {
        try { using (var k = Registry.CurrentUser.CreateSubKey(Yol)) k.SetValue(ad, deger); } catch { }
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

class AnaForm : Form
{
    Tema tema;
    MenuStrip menu;
    ToolStripMenuItem miAcik, miKoyu;
    Label lblBaslik, lblAlt, lblIslem;
    Panel pnlKart;
    Button btnKur, btnTumu;
    ProgressBar pbIslem, pbGenel;
    List<Uygulama> liste = new List<Uygulama>();
    bool calisiyor;

    public AnaForm()
    {
        Text = "Format Sonrası Kurulum - Önsel";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(460, 520);
        Font = new Font("Segoe UI", 10f);
        var ik = Logo.Ikon(); if (ik != null) Icon = ik;

        menu = new MenuStrip();
        var mTema = new ToolStripMenuItem("Tema");
        miAcik = new ToolStripMenuItem("Beyaz (açık)", null, delegate { TemaUygula(Tema.Acik, true); });
        miKoyu = new ToolStripMenuItem("Siyah (koyu)", null, delegate { TemaUygula(Tema.KoyuT, true); });
        mTema.DropDownItems.Add(miAcik);
        mTema.DropDownItems.Add(miKoyu);
        var mHak = new ToolStripMenuItem("Hakkında", null, delegate { using (var h = new HakkindaForm(tema)) h.ShowDialog(this); });
        menu.Items.Add(mTema);
        menu.Items.Add(mHak);
        MainMenuStrip = menu;

        int y0 = 34;
        var pbLogo = new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(20, y0 + 6), Size = new Size(48, 48) };
        Controls.Add(pbLogo);
        lblBaslik = new Label { Text = "Format Sonrası Kurulum", Font = new Font("Segoe UI", 15f, FontStyle.Bold), Location = new Point(78, y0 + 6), AutoSize = true };
        lblAlt = new Label { Text = "Seç, Kur'a bas. Sorusuz, sessiz kurulur.", Font = new Font("Segoe UI", 9f), Location = new Point(80, y0 + 36), AutoSize = true };
        Controls.Add(lblBaslik); Controls.Add(lblAlt);
        var lblAd = new Label { Text = "Önsel", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Location = new Point(330, y0 + 36), Size = new Size(110, 20), TextAlign = ContentAlignment.MiddleRight, Tag = "soluk" };
        Controls.Add(lblAd);

        liste.Add(new Chrome());
        liste.Add(new WinRar());
        liste.Add(new Office());
        liste.Add(new DosbilDestek());
        liste.Add(new Java());

        pnlKart = new Panel { Location = new Point(20, y0 + 70), Size = new Size(420, 20 + liste.Count * 40) };
        int ry = 12;
        foreach (var u in liste)
        {
            u.Kutu = new CheckBox { Text = u.Ad, Location = new Point(14, ry), Size = new Size(230, 28), Checked = true };
            u.Durum = new Label { Text = "", Location = new Point(245, ry + 4), Size = new Size(165, 22), TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 9f) };
            pnlKart.Controls.Add(u.Kutu); pnlKart.Controls.Add(u.Durum);
            if (u is Java) u.Kutu.Checked = false;
            ry += 40;
        }
        Controls.Add(pnlKart);


        int y = pnlKart.Bottom + 16;
        lblIslem = new Label { Text = "Hazır", Location = new Point(20, y), Size = new Size(420, 22) };
        pbIslem = new ProgressBar { Location = new Point(20, y + 26), Size = new Size(420, 18) };
        var lg = new Label { Text = "Genel ilerleme", Location = new Point(20, y + 54), Size = new Size(420, 22), Font = new Font("Segoe UI", 9f) };
        pbGenel = new ProgressBar { Location = new Point(20, y + 78), Size = new Size(420, 18) };
        Controls.AddRange(new Control[] { lblIslem, pbIslem, lg, pbGenel });
        lg.Tag = "soluk";

        btnTumu = new Button { Text = "Tümünü seç", Location = new Point(20, y + 112), Size = new Size(130, 38), FlatStyle = FlatStyle.Flat };
        btnTumu.Click += delegate
        {
            bool hepsi = liste.TrueForAll(x => x.Kutu.Checked || !x.Kutu.Enabled);
            foreach (var u in liste) if (u.Kutu.Enabled) u.Kutu.Checked = !hepsi;
        };
        btnKur = new Button { Text = "Kur", Location = new Point(300, y + 112), Size = new Size(140, 38), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = Color.White };
        btnKur.FlatAppearance.BorderSize = 0;
        btnKur.Click += delegate { Baslat(); };
        Controls.Add(btnTumu); Controls.Add(btnKur);
        Controls.Add(menu);

        ClientSize = new Size(460, btnKur.Bottom + 20);
        TemaUygula(Ayar.Oku("Tema", "acik") == "koyu" ? Tema.KoyuT : Tema.Acik, false);
    }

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
        lblBaslik.ForeColor = t.Yazi; lblAlt.ForeColor = t.Soluk; lblIslem.ForeColor = t.Yazi;
        foreach (Control c in Controls) if ("soluk".Equals(c.Tag)) c.ForeColor = t.Soluk;
        pnlKart.BackColor = t.Kart;
        foreach (var u in liste) { u.Kutu.ForeColor = t.Yazi; u.Kutu.BackColor = t.Kart; u.Durum.BackColor = t.Kart; if (u.Durum.Tag == null) u.Durum.ForeColor = t.Soluk; else DurumRenk(u, (string)u.Durum.Tag); }
        btnKur.BackColor = t.Vurgu;
        btnTumu.BackColor = t.Kart; btnTumu.ForeColor = t.Yazi; btnTumu.FlatAppearance.BorderColor = t.Kenar;
        if (kaydet) Ayar.Yaz("Tema", t.Koyu ? "koyu" : "acik");
    }

    void DurumRenk(Uygulama u, string tur)
    {
        u.Durum.Tag = tur;
        u.Durum.ForeColor = tur == "ok" ? tema.Basari : tur == "hata" ? tema.Hata : tur == "aktif" ? tema.Vurgu : tema.Soluk;
    }

    void UI(Action a) { if (IsHandleCreated) BeginInvoke(a); }

    void Baslat()
    {
        var secili = liste.FindAll(x => x.Kutu.Checked);
        if (secili.Count == 0) { MessageBox.Show(this, "En az bir program seç.", Text); return; }

        calisiyor = true;
        btnKur.Enabled = false; btnTumu.Enabled = false;
        foreach (var u in liste) { u.Kutu.Enabled = false; if (!u.Kutu.Checked) { u.Durum.Text = ""; u.Durum.Tag = null; u.Durum.ForeColor = tema.Soluk; } }
        foreach (var u in secili) { u.Durum.Text = "Bekliyor"; DurumRenk(u, "bekle"); }
        pbGenel.Maximum = secili.Count * 100; pbGenel.Value = 0;

        var th = new Thread(() =>
        {
            string klasor = Path.Combine(Path.GetTempPath(), "TopluKurulum");
            try { Directory.CreateDirectory(klasor); } catch { }
            int basarili = 0, sira = 0;
            foreach (var u in secili)
            {
                var uu = u; int s = sira;
                var k = new Kurucu
                {
                    Klasor = klasor,
                    DurumYaz = msg => UI(() => { uu.Durum.Text = msg; lblIslem.Text = uu.Ad + ": " + msg; }),
                    Yuzde = p => UI(() =>
                    {
                        if (p < 0) { pbIslem.Style = ProgressBarStyle.Marquee; }
                        else
                        {
                            pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = Math.Min(100, p);
                            pbGenel.Value = Math.Min(pbGenel.Maximum, s * 100 + p / 2);
                        }
                    })
                };
                UI(() => { DurumRenk(uu, "aktif"); uu.Durum.Text = "Başlıyor..."; lblIslem.Text = uu.Ad; pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = 0; });
                try
                {
                    uu.Kur(k);
                    basarili++;
                    UI(() => { uu.Durum.Text = "✓ Kuruldu"; DurumRenk(uu, "ok"); });
                }
                catch (Exception ex)
                {
                    string m = ex.Message.Length > 40 ? ex.Message.Substring(0, 40) : ex.Message;
                    UI(() => { uu.Durum.Text = "✗ Hata"; DurumRenk(uu, "hata"); new ToolTip().SetToolTip(uu.Durum, m); });
                }
                sira++;
                int s2 = sira;
                UI(() => { pbGenel.Value = Math.Min(pbGenel.Maximum, s2 * 100); });
            }
            try { Directory.Delete(klasor, true); } catch { }
            int toplam = secili.Count, b = basarili;
            UI(() =>
            {
                calisiyor = false;
                pbIslem.Style = ProgressBarStyle.Continuous; pbIslem.Value = 100;
                lblIslem.Text = "Bitti: " + b + " / " + toplam + " kuruldu";
                btnKur.Enabled = true; btnTumu.Enabled = true;
                foreach (var x in liste) x.Kutu.Enabled = true;
            });
        });
        th.IsBackground = true;
        th.Start();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (calisiyor && MessageBox.Show(this, "Kurulum sürüyor. Yine de kapatılsın mı?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            e.Cancel = true;
        base.OnFormClosing(e);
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
        var ad = new Label { Text = "Format Sonrası Kurulum", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = t.Yazi, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 108), Size = new Size(340, 28) };
        var sur = new Label { Text = "Sürüm 1.0", ForeColor = t.Soluk, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 136), Size = new Size(340, 22) };
        var haz = new Label { Text = "Hazırlayan: Önsel Özden", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = t.Yazi, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 166), Size = new Size(340, 24) };
        var tamam = new Button { Text = "Tamam", DialogResult = DialogResult.OK, Size = new Size(100, 32), Location = new Point(120, 210), FlatStyle = FlatStyle.Flat, BackColor = t.Vurgu, ForeColor = Color.White };
        tamam.FlatAppearance.BorderSize = 0;
        AcceptButton = tamam; CancelButton = tamam;
        Controls.AddRange(new Control[] { pb, ad, sur, haz, tamam });
    }
}
