using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using Kedi242.Models;
using Kedi242.Services;

namespace Kedi242.Forms;

/// <summary>Ana pencere: yan menü ve ana sayfa 1672x899 tasarım ölçüsünde çizilir, pencereye göre ölçeklenir.
/// Liste sayfaları AnaForm.Liste.cs, ayar/makbuz/rapor işleri AnaForm.Araclar.cs dosyasındadır.</summary>
public partial class AnaForm : Form
{
    const float G = 1672, Y = 899, Ust = 42;
    static readonly CultureInfo Tr = new("tr-TR");
    static Color R(int hex) => Color.FromArgb(255, Color.FromArgb(hex));

    static readonly Color Yazi = R(0x3D2A0F), Mor = R(0x9A6200), Yan = R(0xFFD23F), Secili = R(0xFFF3C4),
        Zemin = R(0xFFFBEF), Kart = R(0xFFFFFF), Acik = R(0xFFEDB3), Cubuk = R(0xF5B700);

    /// <summary>Ana sayfada gösterilen veriler; her çizimde veritabanına gitmemek için önbellekte tutulur.</summary>
    class AnaVeri
    {
        public int HastaSayi, RandevuSayi, AsiSayi, SahipSayi;
        public List<Randevu> Bugun = new();
        public List<Asi> Yaklasan = new();
        public List<(DateTime ay, int adet)> Aylar = new();
        public List<string> Uyarilar = new();
        public string Kullanici = "", Gorev = "", Tema = "Sarı";
    }

    AnaVeri veri = new();
    readonly Dictionary<string, Image> resim = new();
    readonly List<(RectangleF alan, Action islem)> tiklanabilir = new();
    readonly Panel liste = new() { Visible = false, BackColor = Zemin };
    string sayfa = "Ana Sayfa";
    RectangleF gezen;
    Graphics g;

    public AnaForm()
    {
        Text = "Kedi242 - Veterinerlik Yönetim Sistemi";
        ClientSize = new Size(1337, 719);
        MinimumSize = new Size(1000, 580);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Zemin;
        foreach (var ad in new[] { "logo", "hayvanlar", "kedi", "kopek", "susleme" })
            resim[ad] = Image.FromFile(Path.Combine(AppContext.BaseDirectory, "Resimler", ad + ".png"));
        Controls.Add(liste);
        Resize += (_, _) => Yerlestir();
        Yerlestir();
        Yenile();
        Shown += (_, _) => { if (veri.Uyarilar.Count > 0) UyariGoster(); };
    }

    /// <summary>Ana sayfa verilerini Service katmanından yeniden okur.</summary>
    void Yenile()
    {
        try
        {
            var v = new AnaVeri
            {
                HastaSayi = Servisler.Hasta.Sayi(),
                RandevuSayi = Servisler.Randevu.BugunSayisi(),
                AsiSayi = Servisler.Asi.YaklasanSayisi(30),
                SahipSayi = Servisler.Sahip.Sayi(),
                Bugun = Servisler.Randevu.Bugun(4),
                Yaklasan = Servisler.Asi.Yaklasan(30, 3),
                Aylar = Servisler.Randevu.SonAylar(6),
                Uyarilar = Servisler.Uyari.Uret(Servisler.Asi, Servisler.Stok, Servisler.Randevu),
                Kullanici = Servisler.Ayar.AktifKullanici,
                Tema = Servisler.Ayar.Tema
            };
            v.Gorev = Servisler.Kullanici.AdaGore(v.Kullanici)?.Gorev ?? "";
            veri = v;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Veriler okunamadı (MySQL çalışıyor mu?):\n" + ex.Message, "Kedi242",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    float Sx => ClientSize.Width / G;
    float Sy => ClientSize.Height / Y;

    void Yerlestir() => liste.SetBounds((int)(307 * Sx), 0, ClientSize.Width - (int)(307 * Sx), ClientSize.Height);

    protected override void OnMouseClick(MouseEventArgs e)
    {
        var n = new PointF(e.X / Sx, e.Y / Sy + Ust);
        foreach (var (alan, islem) in tiklanabilir.ToList())
            if (alan.Contains(n)) { islem(); return; }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var n = new PointF(e.X / Sx, e.Y / Sy + Ust);
        var bulunan = tiklanabilir.Where(t => t.alan.Contains(n)).Select(t => t.alan).FirstOrDefault();
        Cursor = bulunan.IsEmpty ? Cursors.Default : Cursors.Hand;
        if (bulunan != gezen) { gezen = bulunan; Invalidate(); }
    }

    // ---------- çizim yardımcıları ----------
    static GraphicsPath Yuvarlak(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = r * 2;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    void Kutu(float x, float y, float w, float h, Color renk, float r = 14)
    {
        if (renk == Kart)   // kartlara yumuşak gölge
            for (int i = 3; i >= 1; i--)
            {
                using var sp = Yuvarlak(x + 1 - i, y + i * 2, w + 2 * i - 2, h, r);
                using var sb = new SolidBrush(Color.FromArgb(14, 90, 60, 0));
                g.FillPath(sb, sp);
            }
        using var p = Yuvarlak(x, y, w, h, r);
        using var b = new SolidBrush(renk);
        g.FillPath(b, p);
    }

    void Metin(string s, float x, float y, float boyut, Color renk, bool kalin = false)
    {
        using var f = new Font("Segoe UI", boyut, kalin ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        using var b = new SolidBrush(renk);
        g.DrawString(s, f, b, x, y);
    }

    // Windows ile gelen simge yazı tipi
    void Simge(int kod, float x, float y, float boyut, Color renk)
    {
        using var f = new Font("Segoe MDL2 Assets", boyut, GraphicsUnit.Pixel);
        using var b = new SolidBrush(renk);
        g.DrawString(char.ConvertFromUtf32(kod), f, b, x, y);
    }

    void Pati(float x, float y, float s, Color renk)
    {
        using var b = new SolidBrush(renk);
        g.FillEllipse(b, x + s * .22f, y + s * .48f, s * .56f, s * .46f);
        g.FillEllipse(b, x, y + s * .32f, s * .23f, s * .28f);
        g.FillEllipse(b, x + s * .21f, y + s * .05f, s * .25f, s * .32f);
        g.FillEllipse(b, x + s * .54f, y + s * .05f, s * .25f, s * .32f);
        g.FillEllipse(b, x + s * .77f, y + s * .32f, s * .23f, s * .28f);
    }

    void Sirinca(float x, float y, float s, Color renk)
    {
        var durum = g.Save();
        g.TranslateTransform(x + s / 2, y + s / 2);
        g.RotateTransform(45);
        using var k = new Pen(renk, s * .08f);
        g.DrawRectangle(k, -s * .15f, -s * .25f, s * .3f, s * .52f);
        g.DrawLine(k, 0, -s * .25f, 0, -s * .5f);
        g.DrawLine(k, -s * .16f, -s * .5f, s * .16f, -s * .5f);
        g.DrawLine(k, 0, s * .27f, 0, s * .55f);
        g.Restore(durum);
    }

    void Ikon(string tur, float x, float y, float s, Color renk)
    {
        if (tur == "pati") Pati(x, y, s, renk);
        else if (tur == "asi") Sirinca(x, y, s, renk);
        else Simge(Convert.ToInt32(tur, 16), x - s * .12f, y, s * .9f, renk);
    }

    void Tikla(float x, float y, float w, float h, Action a) => tiklanabilir.Add((new RectangleF(x, y, w, h), a));

    static Color TurRengi(string tur) => tur switch {
        "Kedi" => R(0xF28C28), "Köpek" => R(0x2E86DE), "Kuş" => R(0x27AE60),
        "Tavşan" => R(0xE0569B), "Hamster" => R(0x8E5BD0), _ => R(0x16A5A5) };

    void Rozet(string tur, float x, float y, float s)
    {
        Kutu(x, y, s, s, TurRengi(tur), s / 2 - 1);
        Pati(x + s * .2f, y + s * .2f, s * .6f, Color.White);
    }

    // ---------- ekran ----------
    protected override void OnPaint(PaintEventArgs e)
    {
        g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.ScaleTransform(Sx, Sy);
        g.TranslateTransform(0, -Ust);
        tiklanabilir.Clear();
        YanMenu();
        if (sayfa == "Ana Sayfa") AnaSayfa();
    }

    // İnek deseni: düzensiz siyah benekler
    void Benekler()
    {
        using var f = new SolidBrush(R(0x2B2B2B));
        var benek = new (float x, float y, float s)[] {
            (-30, 60, 110), (230, 150, 120), (-45, 420, 95), (255, 520, 100), (-20, 760, 130), (200, 880, 110) };
        foreach (var (x, y, s) in benek)
            g.FillClosedCurve(f, new[] {
                new PointF(x, y + s * .3f), new PointF(x + s * .45f, y), new PointF(x + s * .65f, y + s * .3f),
                new PointF(x + s, y + s * .45f), new PointF(x + s * .7f, y + s), new PointF(x + s * .2f, y + s * .75f) });
    }

    void YanMenu()
    {
        bool inek = veri.Tema == "İnek Desenli";
        using (Brush b = inek ? new SolidBrush(Color.White)
                              : new LinearGradientBrush(new RectangleF(0, Ust, 307, Y), R(0xFFE070), R(0xFFB800), 90f))
            g.FillRectangle(b, 0, Ust, 307, Y);
        var durum = g.Save();
        g.SetClip(new RectangleF(0, Ust, 307, Y), CombineMode.Intersect);
        if (inek)
        {
            Benekler();
            Kutu(38, 56, 230, 168, Color.White, 30);
        }
        g.Restore(durum);
        g.DrawImage(resim["logo"], 40, 58, 226, 160);
        var menu = new (string ad, string ikon, Action a)[] {
            ("Ana Sayfa", "E80F", AnaSayfayaDon),
            ("Randevular", "E787", () => Git(Sayfalar.Randevular)),
            ("Hastalar (Hayvanlar)", "pati", () => Git(Sayfalar.Hastalar)),
            ("Çip Sorgula", "E721", CipSayfasi),
            ("Sahipler", "E716", () => Git(Sayfalar.Sahipler)),
            ("Aşı Takvimi", "asi", () => Git(Sayfalar.Asilar)),
            ("Muayene Kayıtları", "E8A5", () => Git(Sayfalar.Muayeneler)),
            ("İlaç ve Stok", "E7B8", () => Git(Sayfalar.Stoklar)),
            ("Kullanıcılar", "E77B", () => Git(Sayfalar.Kullanicilar)),
            ("Raporlar", "E9D2", Rapor),
            ("Ayarlar", "E713", Ayarlar) };
        for (int i = 0; i < menu.Length; i++)
        {
            float y = 232 + i * 54f;
            var (ad, ikon, a) = menu[i];
            if (ad == sayfa || inek) Kutu(14, y, 278, 48, ad == sayfa ? (inek ? Yan : Secili) : Color.White, 16);
            if (ad != sayfa && gezen == new RectangleF(14, y, 278, 48)) Kutu(14, y, 278, 48, inek ? Secili : R(0xFFF0A8), 16);
            Ikon(ikon, 37, y + 13, 28, Yazi);
            Metin(ad, 84, y + 13, 19, Yazi, ad == sayfa);
            Tikla(14, y, 278, 48, a);
        }
        if (inek) Kutu(33, 875, 241, 48, Color.White, 14);
        using (var p = Yuvarlak(33, 875, 241, 48, 14))
        using (var k = new Pen(Yazi, 2)) g.DrawPath(k, p);
        Simge(0xF3B1, 66, 887, 24, Yazi);
        Metin("Çıkış Yap", 102, 885, 20, Yazi, true);
        Tikla(33, 875, 241, 48, Close);
    }

    void Baslik(string ikon, string s, float x, float y)
    {
        Ikon(ikon, x, y + 2, 28, Mor);
        Metin(s, x + 42, y, 22, Yazi, true);
    }

    void AnaSayfa()
    {
        g.DrawImage(resim["hayvanlar"], 820, 42, 470, 184);
        string ilkAd = (veri.Kullanici.Split(' ').FirstOrDefault() ?? "");
        Metin("Hoş Geldiniz, " + ilkAd, 330, 96, 42, Yazi, true);
        Metin("Kedi242 Veterinerlik Yönetim Sistemi'ne hoş geldiniz.", 334, 157, 21, Yazi);

        // bildirim ve profil
        Kutu(1268, 68, 68, 68, Kart, 34);
        Simge(0xEA8F, 1286, 86, 30, Yazi);
        int uyari = veri.Uyarilar.Count;
        if (uyari > 0)
        {
            using (var b = new SolidBrush(R(0xE53935))) g.FillEllipse(b, 1304, 72, 22, 22);
            Metin(uyari > 9 ? "!" : uyari.ToString(), uyari > 9 ? 1312 : 1310, 74, 15, Color.White, true);
        }
        Tikla(1268, 68, 68, 68, UyariGoster);
        Kutu(1358, 69, 296, 66, Kart, 32);
        Kutu(1371, 78, 47, 47, Cubuk, 23);
        Simge(0xE77B, 1382, 89, 24, Mor);
        Metin(veri.Kullanici, 1431, 78, 19, Yazi, true);
        Metin(veri.Gorev, 1431, 104, 17, Yazi);
        Tikla(1358, 69, 296, 66, Ayarlar);

        // sayaçlar
        var sayac = new (string ad, int n, string ikon, Color zemin, Color renk)[] {
            ("Toplam Hasta", veri.HastaSayi, "pati", R(0xFFE9A8), Mor),
            ("Bugünkü Randevu", veri.RandevuSayi, "E787", R(0xFADDE3), R(0xC62F45)),
            ("Yaklaşan Aşı", veri.AsiSayi, "asi", R(0xD5F0E2), R(0x2E7D5B)),
            ("Kayıtlı Sahip", veri.SahipSayi, "E716", R(0xDDE3FA), R(0x3949AB)) };
        for (int i = 0; i < 4; i++)
        {
            float x = 330 + i * 336.5f;
            var s = sayac[i];
            Kutu(x, 226, 315, 105, Kart);
            Kutu(x + 14, 240, 79, 76, s.zemin);
            Ikon(s.ikon, x + 32, 257, 43, s.renk);
            Metin(s.ad, x + 111, 246, 18, Yazi);
            Metin(s.n.ToString(), x + 108, 270, 34, Yazi, true);
        }

        // bugünkü randevular
        Kutu(330, 354, 811, 309, Kart);
        Baslik("E787", "Bugünkü Randevular", 354, 372);
        Metin("Tümünü Gör", 1020, 377, 17, Mor, true);
        Tikla(1015, 372, 110, 30, () => Git(Sayfalar.Randevular));
        for (int i = 0; i < veri.Bugun.Count; i++)
        {
            float y = 415 + i * 59;
            var r = veri.Bugun[i];
            Kutu(352, y + 10, 87, 39, Acik, 18);
            Metin(r.Saat, 372, y + 18, 18, Yazi, true);
            if (r.Tur == "Kedi") g.DrawImage(resim["kedi"], 461, y + 5, 55, 49);
            else if (r.Tur == "Köpek") g.DrawImage(resim["kopek"], 461, y + 5, 55, 49);
            else Rozet(r.Tur, 465, y + 6, 47);
            Metin(r.HastaAd, 529, y + 7, 19, Yazi, true);
            Metin($"{r.Tur} • {r.Islem}", 529, y + 31, 16, Yazi);
            Metin("Sahibi: " + r.SahipAd, 752, y + 19, 17, Yazi);
            var (zemin, renk) = r.Durum switch {
                "Tamamlandı" => (R(0xDCF2E0), R(0x1E7B3A)),
                "Devam Ediyor" => (R(0xFFE9A8), Mor),
                "İptal" => (R(0xFADDE3), R(0xC62F45)),
                _ => (R(0xFDEBD8), R(0xA85A10)) };
            Kutu(966, y + 10, 153, 38, zemin, 18);
            Metin(r.Durum, 990, y + 18, 17, renk, true);
            using var cizgi = new Pen(Acik);
            if (i < 3) g.DrawLine(cizgi, 352, y + 59, 1119, y + 59);
        }

        // yaklaşan aşılar
        Kutu(1163, 354, 493, 307, Kart);
        Baslik("asi", "Yaklaşan Aşılar", 1187, 372);
        Metin("Tümünü Gör", 1537, 377, 17, Mor, true);
        Tikla(1532, 372, 110, 30, () => Git(Sayfalar.Asilar));
        for (int i = 0; i < veri.Yaklasan.Count; i++)
        {
            float y = 415 + i * 70;
            var a = veri.Yaklasan[i];
            Kutu(1185, y + 6, 61, 52, Acik, 22);
            Pati(1200, y + 16, 31, Mor);
            Metin(a.HastaAd, 1257, y + 7, 19, Yazi, true);
            Metin(a.AsiAdi, 1257, y + 33, 17, Yazi);
            Kutu(1483, y + 11, 152, 41, Acik, 16);
            Simge(0xE787, 1496, y + 21, 19, Yazi);
            Metin(a.Tarih.ToString("dd MMM yyyy", Tr), 1522, y + 20, 17, Yazi, true);
        }

        Grafik();

        // hızlı işlemler
        Kutu(869, 684, 543, 236, Kart);
        Baslik("E945", "Hızlı İşlemler", 890, 700);
        var hizli = new (string ad, string ikon, Action a)[] {
            ("Yeni Randevu", "E787", () => Duzenle(Sayfalar.Randevular)),
            ("Yeni Hasta Kaydı", "pati", () => Duzenle(Sayfalar.Hastalar)),
            ("Aşı Kaydı Ekle", "asi", () => Duzenle(Sayfalar.Asilar)),
            ("Muayene Kaydı", "E8A5", () => Duzenle(Sayfalar.Muayeneler)) };
        for (int i = 0; i < 4; i++)
        {
            float x = 890 + (i % 2) * 261, y = 742 + (i / 2) * 75;
            var h = hizli[i];
            Kutu(x, y, 244, 61, Acik, 12);
            Ikon(h.ikon, x + 18, y + 14, 34, Mor);
            Metin(h.ad, x + 74, y + 18, 18, Yazi, true);
            Tikla(x, y, 244, 61, () => { h.a(); Yenile(); Invalidate(); });
        }

        g.DrawImage(resim["susleme"], 1425, 672, 243, 263);
    }

    void Grafik()
    {
        Kutu(331, 684, 517, 236, Kart);
        Baslik("E9D2", "Aylık Randevu İstatistiği", 354, 700);
        var aylar = veri.Aylar;
        if (aylar.Count == 0) return;
        int tavan = Math.Max(40, (aylar.Max(a => a.adet) + 39) / 40 * 40);
        using var cizgi = new Pen(Acik);
        using var b = new SolidBrush(Cubuk);
        for (int i = 0; i <= 4; i++)
        {
            float y = 874 - i * 30;
            g.DrawLine(cizgi, 392, y, 827, y);
            Metin((tavan * i / 4).ToString(), 357, y - 11, 15, Yazi);
        }
        for (int i = 0; i < aylar.Count; i++)
        {
            float x = 404 + i * 72.5f, h = 120f * aylar[i].adet / tavan;
            g.FillRectangle(b, x, 874 - h, 50, h);
            Metin(aylar[i].ay.ToString("MMM", Tr), x + 10, 884, 16, Yazi);
        }
    }

    // ---------- sayfa geçişleri ----------
    void SayfayiTemizle()
    {
        foreach (var c in liste.Controls.Cast<Control>().ToArray()) c.Dispose();
        liste.Controls.Clear();
    }

    void AnaSayfayaDon()
    {
        SayfayiTemizle();
        sayfa = "Ana Sayfa";
        liste.Visible = false;
        Yenile();
        Invalidate();
    }

    void Git<T>(Sayfa<T> s) where T : Varlik, new()
    {
        SayfayiTemizle();
        sayfa = s.Baslik;
        liste.Visible = true;
        ListeOlustur(s);
        Invalidate();
    }

    /// <summary>Ekleme/düzenleme penceresini açar. Kaydedildiyse true döner.</summary>
    bool Duzenle<T>(Sayfa<T> s, T kayit = null, Action<T> ilkDegerler = null) where T : Varlik, new()
    {
        using var f = new KayitFormu<T>(s, kayit, ilkDegerler);
        return f.ShowDialog(this) == DialogResult.OK;
    }
}
