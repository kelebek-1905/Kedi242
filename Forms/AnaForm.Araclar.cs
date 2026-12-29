using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Drawing.Text;
using System.Globalization;
using Kedi242.Models;
using Kedi242.Services;

namespace Kedi242.Forms;

public partial class AnaForm
{
    static Button Buton(string yazi, Color zemin, Color renk, Action a)
    {
        var d = new Button { Text = yazi, AutoSize = true, FlatStyle = FlatStyle.Flat, BackColor = zemin,
            ForeColor = renk, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand };
        d.FlatAppearance.BorderSize = 0;
        d.Click += (_, _) => a();
        return d;
    }

    static Color Acikla(Color c) => Color.FromArgb((c.R + 765) / 4, (c.G + 765) / 4, (c.B + 765) / 4);

    // ---------- fotoğraf veya renkli pati rozeti ----------
    Control FotoVeyaRozet(Hasta h, Color zemin)
    {
        var img = FotoDeposu.Yukle(h.Foto);
        if (img != null)
            return new PictureBox { Image = img, SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(110, 110), BackColor = zemin };
        var p = new Panel { Size = new Size(60, 60), BackColor = zemin };
        p.Paint += (_, e) =>
        {
            var onceki = g;
            g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rozet(h.Tur, 2, 2, 55);
            g = onceki;
        };
        return p;
    }

    // ---------- uyarılar ----------
    void UyariGoster()
    {
        Yenile();
        var l = veri.Uyarilar;
        string metin = l.Count == 0 ? "Bekleyen uyarı yok." :
            string.Join("\n", l.Take(15)) + (l.Count > 15 ? $"\n... ve {l.Count - 15} uyarı daha" : "");
        MessageBox.Show(metin + "\n\n(Yapılan aşıyı silin veya tarihini güncelleyin; uyarı kalkar.)", "Uyarılar");
        Invalidate();
    }

    // ---------- rapor ----------
    void Rapor()
    {
        try { MessageBox.Show(string.Join("\n", Servisler.Rapor.Ozet()), "Rapor"); }
        catch (Exception ex) { MessageBox.Show("Rapor hazırlanamadı: " + ex.Message); }
    }

    // ---------- ayarlar ----------
    void Ayarlar()
    {
        using var f = new Form { Text = "Ayarlar", Font = new Font("Segoe UI", 10), AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = Zemin };
        var p = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Padding = new Padding(16) };
        var tema = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        tema.Items.AddRange(new object[] { "Sarı", "İnek Desenli" });
        tema.SelectedItem = Servisler.Ayar.Tema;
        var kaydet = new Button { Text = "Kaydet", AutoSize = true, DialogResult = DialogResult.OK };
        p.Controls.Add(new Label { Text = "Aktif kullanıcı", AutoSize = true });
        p.Controls.Add(new Label { Text = Servisler.Ayar.AktifKullanici, AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) });
        p.Controls.Add(new Label { Text = "Menü teması", AutoSize = true });
        p.Controls.Add(tema);
        p.Controls.Add(new Label { Text = "Güvenlik", AutoSize = true });
        p.Controls.Add(Buton("Şifremi Değiştir", Mor, Color.White, SifreDegistir));
        p.Controls.Add(new Label());
        p.Controls.Add(kaydet);
        f.Controls.Add(p);
        f.AcceptButton = kaydet;
        if (f.ShowDialog(this) != DialogResult.OK) return;
        if (tema.SelectedItem != null) Servisler.Ayar.Tema = tema.Text;
        Yenile();
        Invalidate();
    }

    void SifreDegistir()
    {
        string kisi = Servisler.Ayar.AktifKullanici;
        using var f = new Form { Text = "Şifre Değiştir", Font = new Font("Segoe UI", 10), AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = Zemin };
        var p = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Padding = new Padding(16) };
        TextBox Kutusu() => new TextBox { UseSystemPasswordChar = true, Width = 240 };
        var eski = Kutusu(); var yeni = Kutusu(); var tekrar = Kutusu();
        var tamam = new Button { Text = "Kaydet", AutoSize = true };
        tamam.Click += (_, _) =>
        {
            if (yeni.Text != tekrar.Text) { MessageBox.Show("Yeni şifreler aynı değil."); return; }
            var sonuc = Servisler.Kullanici.SifreDegistir(kisi, eski.Text, yeni.Text);
            if (!sonuc.Basarili) { MessageBox.Show(sonuc.Mesaj); return; }
            MessageBox.Show("Şifreniz değiştirildi.");
            f.DialogResult = DialogResult.OK;
        };
        p.Controls.Add(new Label { Text = "Eski şifre", AutoSize = true }); p.Controls.Add(eski);
        p.Controls.Add(new Label { Text = "Yeni şifre", AutoSize = true }); p.Controls.Add(yeni);
        p.Controls.Add(new Label { Text = "Yeni şifre (tekrar)", AutoSize = true }); p.Controls.Add(tekrar);
        p.Controls.Add(new Label()); p.Controls.Add(tamam);
        f.Controls.Add(p);
        f.AcceptButton = tamam;
        f.ShowDialog(this);
    }

    // ---------- makbuz ----------
    void Makbuz(Muayene m)
    {
        var h = Servisler.Hasta.Getir(m.HastaId);
        var sahip = h == null ? null : Servisler.Sahip.Getir(h.SahipId);
        string hasta = m.HastaAd, tur = h?.Tur ?? "-", chip = string.IsNullOrEmpty(h?.CipNo) ? "kayıtlı değil" : h.CipNo;
        string sahipAd = sahip?.AdSoyad ?? "-";
        string tarih = m.Tarih.ToString("dd MMMM yyyy", Tr);
        string ucret = m.Ucret == null ? "-" : m.Ucret.Value.ToString("N2", Tr) + " ₺";
        string K(decimal? x, string ek) => x == null ? "-" : x.Value.ToString("0.##", Tr) + ek;
        string hekim = Servisler.Ayar.AktifKullanici;

        var belge = new PrintDocument { DocumentName = "Muayene Makbuzu - " + hasta };
        belge.PrintPage += (_, e) =>
        {
            var gr = e.Graphics;
            gr.SmoothingMode = SmoothingMode.AntiAlias;
            gr.TextRenderingHint = TextRenderingHint.AntiAlias;
            using var koyu = new SolidBrush(Yazi);
            using var fBaslik = new Font("Segoe UI", 20, FontStyle.Bold);
            using var fNormal = new Font("Segoe UI", 12);
            using var fKalin = new Font("Segoe UI", 12, FontStyle.Bold);
            using (var sari = new SolidBrush(Yan)) gr.FillRectangle(sari, 50, 50, 727, 120);
            gr.DrawImage(resim["logo"], 65, 56, 160, 113);
            gr.DrawString("MUAYENE MAKBUZU", fBaslik, koyu, 330, 88);

            float y = 205;
            var bilgi = new[] { ("Tarih", tarih), ("Hasta adı", hasta), ("Tür", tur), ("Çip No", chip), ("Sahibi", sahipAd),
                ("Kilo", K(m.Kilo, " kg")), ("Ateş", K(m.Ates, " °C")) };
            foreach (var (et, de) in bilgi)
            {
                gr.DrawString(et + ":", fKalin, koyu, 60, y);
                gr.DrawString(de, fNormal, koyu, 220, y);
                y += 30;
            }
            y += 10;
            var notlar = new[] { ("Şikayet", m.Sikayet), ("Teşhis", m.Teshis), ("Tedavi", m.Tedavi) };
            foreach (var (et, de) in notlar)
            {
                gr.DrawString(et, fKalin, koyu, 60, y);
                y += 26;
                gr.DrawRectangle(Pens.Gray, 60, y, 707, 70);
                gr.DrawString(de == "" ? "-" : de, fNormal, koyu, new RectangleF(66, y + 4, 695, 64));
                y += 85;
            }
            using (var acik = new SolidBrush(Acik)) gr.FillRectangle(acik, 50, y, 727, 55);
            using (var fUcret = new Font("Segoe UI", 16, FontStyle.Bold))
                gr.DrawString("TOPLAM ÜCRET:  " + ucret, fUcret, koyu, 80, y + 12);
            y += 130;
            gr.DrawLine(Pens.Black, 520, y, 767, y);
            gr.DrawString("Veteriner Hekim", fNormal, koyu, 560, y + 6);
            gr.DrawString(hekim, fKalin, koyu, 560, y + 30);
            gr.DrawString("Kedi242 Veterinerlik Yönetim Sistemi", fNormal, Brushes.Gray, 60, 1100);
        };
        MessageBox.Show("Önizleme açılacak. PDF olarak kaydetmek için yazıcı olarak \"Microsoft Print to PDF\" seçin.", "Makbuz");
        using var onizleme = new PrintPreviewDialog { Document = belge, Width = 1000, Height = 800 };
        onizleme.ShowDialog(this);
    }
}
