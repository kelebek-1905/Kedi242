using System.Data;
using System.Globalization;
using Kedi242.Models;
using Kedi242.Services;

namespace Kedi242.Forms;

public partial class AnaForm
{
    // ---------- genel liste sayfası (kartlar) ----------
    void ListeOlustur<T>(Sayfa<T> s) where T : Varlik, new()
    {
        var kartlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10), BackColor = Zemin };
        var ara = new TextBox { Width = 260, PlaceholderText = "Ara..." };
        var renkler = new[] { R(0xFFF0B8), R(0xFFDCC7), R(0xD9F2D0), R(0xD6EBFF), R(0xFADCEB) };

        void Doldur()
        {
            foreach (var eski in kartlar.Controls.Cast<Control>().ToArray()) eski.Dispose();
            List<T> kayitlar;
            try { kayitlar = s.Servis.Listele(); }
            catch (Exception ex) { MessageBox.Show("Kayıtlar okunamadı: " + ex.Message); return; }

            int n = 0;
            foreach (var kayit in kayitlar)
            {
                var metin = s.Alanlar.Select(a => a.Goster?.Invoke(kayit) ?? "").ToList();
                if (ara.Text != "" && !metin.Any(m => Tr.CompareInfo.IndexOf(m, ara.Text, CompareOptions.IgnoreCase) >= 0)) continue;

                var renk = renkler[n++ % renkler.Length];
                var kart = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false,
                    AutoSize = true, MinimumSize = new Size(270, 0), BackColor = renk,
                    Padding = new Padding(12), Margin = new Padding(8) };

                object nesne = kayit;
                if (nesne is Hasta hayvan) kart.Controls.Add(FotoVeyaRozet(hayvan, renk));

                kart.Controls.Add(new Label { Text = s.KartBasligi?.Invoke(kayit) ?? metin[0], AutoSize = true,
                    MaximumSize = new Size(300, 0), ForeColor = Yazi, UseMnemonic = false,
                    Font = new Font("Segoe UI", 14, FontStyle.Bold) });
                for (int i = s.KartBasligi == null ? 1 : 0; i < s.Alanlar.Count; i++)
                {
                    if (s.Alanlar[i].Goster == null || s.Alanlar[i].Tip == AlanTipi.Foto || metin[i] == "") continue;
                    kart.Controls.Add(new Label { Text = s.Alanlar[i].Etiket + ": " + metin[i], AutoSize = true,
                        MaximumSize = new Size(300, 0), ForeColor = Yazi, UseMnemonic = false, Font = new Font("Segoe UI", 10) });
                }

                var alt = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
                if (nesne is Hasta h)
                {
                    alt.Controls.Add(Buton("Dosya", Mor, Color.White, () => HastaDosyasi(h)));
                    alt.Controls.Add(Buton("Muayene Et", R(0x2E7D5B), Color.White, () =>
                        Duzenle(Sayfalar.Muayeneler, null, m => m.HastaId = h.Id)));
                }
                if (nesne is Muayene mu) alt.Controls.Add(Buton("Makbuz", Mor, Color.White, () => Makbuz(mu)));
                if (nesne is Kullanici kul)
                    alt.Controls.Add(Buton("Şifre = 1234", Mor, Color.White, () =>
                    {
                        if (MessageBox.Show("Bu kullanıcının şifresi 1234 yapılsın mı?", "Şifre", MessageBoxButtons.YesNo) == DialogResult.Yes)
                            Servisler.Kullanici.SifreSifirla(kul.Id);
                    }));
                var k = kayit;
                alt.Controls.Add(Buton("Düzenle", Color.White, Yazi, () => { if (Duzenle(s, k)) BeginInvoke(Doldur); }));
                alt.Controls.Add(Buton("Sil", R(0xE5584F), Color.White, () =>
                {
                    if (MessageBox.Show("Kayıt silinsin mi?", "Sil", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                    var sonuc = s.Servis.Sil(k.Id);
                    if (!sonuc.Basarili) MessageBox.Show(sonuc.Mesaj, "Silinemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    BeginInvoke(Doldur);
                }));
                kart.Controls.Add(alt);
                kartlar.Controls.Add(kart);
            }
            if (n == 0) kartlar.Controls.Add(new Label { Text = "Kayıt bulunamadı.", AutoSize = true, ForeColor = Yazi });
        }

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(14), BackColor = Acik };
        var baslik = new Label { Text = s.Baslik, AutoSize = true, ForeColor = Yazi, Font = new Font("Segoe UI", 18, FontStyle.Bold) };
        ust.Controls.Add(baslik);
        ust.SetFlowBreak(baslik, true);
        ust.Controls.Add(Buton("+ Yeni Ekle", Mor, Color.White, () => { if (Duzenle(s)) Doldur(); }));
        ust.Controls.Add(ara);
        ara.TextChanged += (_, _) => Doldur();

        liste.Controls.Add(kartlar);
        liste.Controls.Add(ust);
        Doldur();
    }

    // ---------- çip sorgulama ----------
    Control HastaKarti(Hasta h, Action yenile)
    {
        var renk = Acikla(TurRengi(h.Tur));
        var kart = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
            MinimumSize = new Size(300, 0), BackColor = renk, Padding = new Padding(12), Margin = new Padding(8) };
        Label L(string t, int boyut = 10, bool kalin = false) => new Label { Text = t, AutoSize = true,
            MaximumSize = new Size(320, 0), ForeColor = Yazi, UseMnemonic = false,
            Font = new Font("Segoe UI", boyut, kalin ? FontStyle.Bold : FontStyle.Regular) };
        kart.Controls.Add(FotoVeyaRozet(h, renk));
        kart.Controls.Add(L(h.Ad, 14, true));
        kart.Controls.Add(L("Çip No: " + (h.CipNo == "" ? "kayıtlı değil" : h.CipNo), 11, true));
        kart.Controls.Add(L($"{h.Tur} • {h.Cins} • {h.Cinsiyet}"));
        kart.Controls.Add(L("Sahibi: " + h.SahipAd));
        var alt = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
        alt.Controls.Add(Buton("Dosya", Mor, Color.White, () => HastaDosyasi(h)));
        alt.Controls.Add(Buton("Muayene Et", R(0x2E7D5B), Color.White, () =>
            { if (Duzenle(Sayfalar.Muayeneler, null, m => m.HastaId = h.Id)) BeginInvoke(yenile); }));
        alt.Controls.Add(Buton("Düzenle", Color.White, Yazi, () => { if (Duzenle(Sayfalar.Hastalar, h)) BeginInvoke(yenile); }));
        kart.Controls.Add(alt);
        return kart;
    }

    void CipSayfasi()
    {
        SayfayiTemizle();
        sayfa = "Çip Sorgula";
        liste.Visible = true;
        var sonuc = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10), BackColor = Zemin };
        var ara = new TextBox { Width = 400, PlaceholderText = "Çip numarası, hayvan adı veya sahip adı" };

        void Bul()
        {
            foreach (var eski in sonuc.Controls.Cast<Control>().ToArray()) eski.Dispose();
            string q = ara.Text.Trim(), qc = q.Replace(" ", "");
            int n = 0;
            List<Hasta> hepsi;
            try { hepsi = Servisler.Hasta.Listele(); }
            catch (Exception ex) { MessageBox.Show("Kayıtlar okunamadı: " + ex.Message); return; }
            foreach (var h in hepsi)
            {
                bool uygun = q == ""
                    || Tr.CompareInfo.IndexOf(h.Ad, q, CompareOptions.IgnoreCase) >= 0
                    || Tr.CompareInfo.IndexOf(h.SahipAd, q, CompareOptions.IgnoreCase) >= 0
                    || (qc != "" && h.CipNo.Contains(qc));
                if (!uygun) continue;
                n++;
                sonuc.Controls.Add(HastaKarti(h, Bul));
            }
            if (n == 0) sonuc.Controls.Add(new Label { Text = "Bu bilgiyle kayıtlı hayvan bulunamadı.", AutoSize = true, ForeColor = Yazi });
        }

        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(14), BackColor = Acik };
        var baslik = new Label { Text = "Çip Sorgula", AutoSize = true, ForeColor = Yazi, Font = new Font("Segoe UI", 18, FontStyle.Bold) };
        ust.Controls.Add(baslik);
        ust.SetFlowBreak(baslik, true);
        ust.Controls.Add(ara);
        ust.Controls.Add(Buton("Ara", Mor, Color.White, Bul));
        ust.Controls.Add(Buton("+ Yeni Hasta", R(0x2E7D5B), Color.White, () => { if (Duzenle(Sayfalar.Hastalar)) Bul(); }));
        ara.TextChanged += (_, _) => Bul();
        ara.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) Bul(); };
        liste.Controls.Add(sonuc);
        liste.Controls.Add(ust);
        Bul();
        Invalidate();
    }

    // ---------- hasta dosyası ----------
    static DataGridView Izgara<T>(List<T> kayitlar, params (string baslik, Func<T, string> al)[] sutunlar)
    {
        var tablo = new DataTable();
        foreach (var (baslik, _) in sutunlar) tablo.Columns.Add(baslik, typeof(string));
        foreach (var k in kayitlar) tablo.Rows.Add(sutunlar.Select(c => (object)c.al(k)).ToArray());
        return new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None, SelectionMode = DataGridViewSelectionMode.FullRowSelect, DataSource = tablo };
    }

    /// <summary>Bir hayvanın tüm geçmişi: muayeneler, aşılar, randevular.</summary>
    void HastaDosyasi(Hasta h)
    {
        var sahip = Servisler.Sahip.Getir(h.SahipId);
        string telefon = string.IsNullOrEmpty(sahip?.Telefon) ? "-" : sahip.Telefon;
        using var f = new Form { Text = h.Ad + " - Hasta Dosyası", Size = new Size(960, 640),
            StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 10), BackColor = Zemin };
        var ust = new Panel { Dock = DockStyle.Top, Height = 150, BackColor = TurRengi(h.Tur), Padding = new Padding(20, 12, 20, 12) };
        var foto = FotoDeposu.Yukle(h.Foto);
        if (foto != null) ust.Controls.Add(new PictureBox { Dock = DockStyle.Right, Width = 150, Image = foto, SizeMode = PictureBoxSizeMode.Zoom });
        ust.Controls.Add(new Label { Dock = DockStyle.Fill, ForeColor = Color.White, UseMnemonic = false,
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            Text = $"{h.Ad}  •  {h.Tur}\nÇip No: {(h.CipNo == "" ? "kayıtlı değil" : h.CipNo)}\n" +
                   $"Cins: {h.Cins}   Yaş: {h.Yas}   Cinsiyet: {h.Cinsiyet}   Kilo: {h.Kilo?.ToString("0.##", Tr) ?? "-"} kg\n" +
                   $"Sahibi: {h.SahipAd}   Telefon: {telefon}" });

        var sekme = new TabControl { Dock = DockStyle.Fill };
        void Ekle<T>(string baslik, List<T> l, params (string, Func<T, string>)[] sutunlar)
        {
            var sf = new TabPage($"{baslik} ({l.Count})");
            sf.Controls.Add(Izgara(l, sutunlar));
            sekme.TabPages.Add(sf);
        }
        Ekle<Muayene>("Muayeneler", Servisler.Muayene.HastayaGore(h.Id),
            ("Tarih", m => m.Tarih.ToString("dd.MM.yyyy")), ("Şikayet", m => m.Sikayet), ("Teşhis", m => m.Teshis),
            ("Tedavi", m => m.Tedavi), ("Kilo (kg)", m => m.Kilo?.ToString("0.##", Tr) ?? ""),
            ("Ateş (°C)", m => m.Ates?.ToString("0.#", Tr) ?? ""), ("Ücret (₺)", m => m.Ucret?.ToString("N2", Tr) ?? ""));
        Ekle<Asi>("Aşılar", Servisler.Asi.HastayaGore(h.Id),
            ("Tarih", a => a.Tarih.ToString("dd.MM.yyyy")), ("Aşı", a => a.AsiAdi));
        Ekle<Randevu>("Randevular", Servisler.Randevu.HastayaGore(h.Id),
            ("Tarih", r => r.Tarih.ToString("dd.MM.yyyy")), ("Saat", r => r.Saat), ("İşlem", r => r.Islem), ("Durum", r => r.Durum));
        f.Controls.Add(sekme);
        f.Controls.Add(ust);
        f.ShowDialog(this);
    }
}
