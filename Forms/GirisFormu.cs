using Kedi242.Services;

namespace Kedi242.Forms;

/// <summary>Açılışta kullanıcı seçip şifre girilen pencere.</summary>
public class GirisFormu : Form
{
    static readonly Color Yazi = Color.FromArgb(0x3D, 0x2A, 0x0F), Sari = Color.FromArgb(0xFF, 0xD2, 0x3F),
        Koyu = Color.FromArgb(0xE0, 0x9A, 0x00);

    public GirisFormu()
    {
        Text = "Kedi242 - Giriş";
        ClientSize = new Size(880, 520);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 11);
        BackColor = Color.White;

        string R(string ad) => Path.Combine(AppContext.BaseDirectory, "Resimler", ad + ".png");
        var sol = new Panel { Dock = DockStyle.Left, Width = 400, BackColor = Sari };
        sol.Controls.Add(new PictureBox { Image = Image.FromFile(R("logo")), SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(280, 198), Location = new Point(60, 40), BackColor = Color.Transparent });
        sol.Controls.Add(new PictureBox { Image = Image.FromFile(R("hayvanlar")), SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(380, 149), Location = new Point(10, 290), BackColor = Color.Transparent });

        Label Et(string s, int y) => new Label { Text = s, AutoSize = true, ForeColor = Yazi,
            Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(460, y) };

        var baslik = new Label { Text = "Giriş Yap", AutoSize = true, ForeColor = Yazi,
            Font = new Font("Segoe UI", 26, FontStyle.Bold), Location = new Point(456, 80) };
        var alt = new Label { Text = "Hesabınızı seçip şifrenizi girin.", AutoSize = true,
            ForeColor = Color.Gray, Location = new Point(460, 140) };

        var kisi = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360, Location = new Point(460, 215) };
        foreach (var k in Servisler.Kullanici.Listele()) kisi.Items.Add(k.AdSoyad);
        kisi.SelectedItem = Servisler.Ayar.AktifKullanici;
        if (kisi.SelectedIndex < 0 && kisi.Items.Count > 0) kisi.SelectedIndex = 0;

        var sifre = new TextBox { UseSystemPasswordChar = true, Width = 360, Location = new Point(460, 290) };
        var hata = new Label { AutoSize = true, ForeColor = Color.FromArgb(0xC6, 0x2F, 0x45), Location = new Point(460, 328) };
        var giris = new Button { Text = "Giriş Yap", Size = new Size(360, 48), Location = new Point(460, 360),
            FlatStyle = FlatStyle.Flat, BackColor = Koyu, ForeColor = Color.White,
            Font = new Font("Segoe UI", 13, FontStyle.Bold), Cursor = Cursors.Hand };
        giris.FlatAppearance.BorderSize = 0;
        var ipucu = new Label { Text = "İlk giriş şifresi: 1234  (Ayarlar bölümünden değiştirin)", AutoSize = true,
            ForeColor = Color.Gray, Font = new Font("Segoe UI", 9), Location = new Point(460, 425) };

        giris.Click += (_, _) =>
        {
            if (kisi.SelectedItem != null && Servisler.Kullanici.GirisYap(kisi.Text, sifre.Text))
            {
                Servisler.Ayar.AktifKullanici = kisi.Text;
                DialogResult = DialogResult.OK;
            }
            else
            {
                hata.Text = "Şifre yanlış, tekrar deneyin.";
                sifre.Clear();
                sifre.Focus();
            }
        };
        AcceptButton = giris;

        Controls.Add(sol);
        foreach (Control c in new Control[] { baslik, alt, Et("Kullanıcı", 190), kisi, Et("Şifre", 265), sifre, hata, giris, ipucu })
            Controls.Add(c);
        Shown += (_, _) => sifre.Focus();
    }
}
