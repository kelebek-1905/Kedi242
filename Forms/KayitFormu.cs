using Kedi242.Models;

namespace Kedi242.Forms;

/// <summary>Ekleme ve düzenleme penceresi. Alanları Sayfa tanımından kendisi çizer;
/// kaydetme işini Service katmanına bırakır (Form → Validator → Service → Repository).</summary>
public class KayitFormu<T> : Form where T : Varlik, new()
{
    readonly Sayfa<T> sayfa;
    readonly T calisma;                 // kullanıcı iptal ederse asıl kayıt bozulmasın diye kopya
    readonly Control[] kontroller;

    public KayitFormu(Sayfa<T> sayfa, T kayit = null, Action<T> ilkDegerler = null)
    {
        this.sayfa = sayfa;
        if (kayit == null)
        {
            calisma = new T();
            ilkDegerler?.Invoke(calisma);
        }
        else calisma = (T)kayit.Kopya();

        Text = (kayit == null ? "Yeni Kayıt - " : "Düzenle - ") + sayfa.Baslik;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(255, 249, 230);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        var p = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Padding = new Padding(16) };
        kontroller = new Control[sayfa.Alanlar.Count];
        for (int i = 0; i < kontroller.Length; i++)
        {
            var alan = sayfa.Alanlar[i];
            if (alan.Tip == AlanTipi.SadeceGoster) continue;
            kontroller[i] = Olustur(alan);
            p.Controls.Add(new Label { Text = alan.Etiket, AutoSize = true, Anchor = AnchorStyles.Left });
            p.Controls.Add(kontroller[i]);
        }

        var kaydet = new Button { Text = "Kaydet", AutoSize = true };
        kaydet.Click += (_, _) => Kaydet();
        p.Controls.Add(new Label());
        p.Controls.Add(kaydet);
        AcceptButton = kaydet;
        Controls.Add(p);
    }

    Control Olustur(Alan<T> alan)
    {
        string deger = alan.Al(calisma);
        switch (alan.Tip)
        {
            case AlanTipi.Tarih:
                var d = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 260, ShowCheckBox = alan.BosOlabilir };
                if (DateTime.TryParseExact(deger, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None, out var v)) d.Value = v;
                else if (alan.BosOlabilir) { d.Value = DateTime.Today; d.Checked = false; }
                return d;

            case AlanTipi.SabitListe:
            case AlanTipi.SerbestListe:
                var c = new ComboBox { Width = 260,
                    DropDownStyle = alan.Tip == AlanTipi.SabitListe ? ComboBoxStyle.DropDownList : ComboBoxStyle.DropDown };
                c.Items.AddRange(alan.Secenekler());
                c.Text = deger;
                if (alan.Tip == AlanTipi.SabitListe && c.SelectedIndex < 0 && c.Items.Count > 0) c.SelectedIndex = 0;
                return c;

            case AlanTipi.Secim:
                var s = new ComboBox { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (var o in alan.SecimListesi()) s.Items.Add(o);
                int id = int.TryParse(deger, out var n) ? n : 0;
                foreach (Secenek o in s.Items) if (o.Id == id) s.SelectedItem = o;
                return s;

            case AlanTipi.Foto:
                return new FotoAlani(deger);

            default:
                return new TextBox { Text = deger, Width = 260 };
        }
    }

    static string Oku(Alan<T> alan, Control k)
    {
        switch (k)
        {
            case DateTimePicker d:
                return d.ShowCheckBox && !d.Checked ? "" : d.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            case ComboBox c when alan.Tip == AlanTipi.Secim:
                return c.SelectedItem is Secenek o ? o.Id.ToString() : "0";
            default:
                return k.Text;
        }
    }

    void Kaydet()
    {
        try
        {
            for (int i = 0; i < kontroller.Length; i++)
            {
                if (kontroller[i] == null) continue;
                var alan = sayfa.Alanlar[i];
                string deger = Oku(alan, kontroller[i]);
                if (alan.Tip == AlanTipi.Foto) deger = FotoDeposu.Sakla(deger);
                alan.Koy(calisma, deger);
            }
        }
        catch (FormatException ex)
        {
            MessageBox.Show(ex.Message, "Hatalı giriş", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var sonuc = sayfa.Servis.Kaydet(calisma);   // Validator + iş kuralları + Repository burada
        if (!sonuc.Basarili)
        {
            MessageBox.Show(sonuc.Mesaj, "Kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        DialogResult = DialogResult.OK;
    }
}

/// <summary>Fotoğraf dosyası adı gösterilen ve "Seç..." düğmeli alan.</summary>
public class FotoAlani : Panel
{
    readonly TextBox kutu = new() { Width = 170, Location = new Point(0, 2), ReadOnly = true };

    public FotoAlani(string deger)
    {
        Size = new Size(260, 30);
        kutu.Text = deger;
        var sec = new Button { Text = "Seç...", Location = new Point(176, 0), Size = new Size(84, 28) };
        sec.Click += (_, _) =>
        {
            using var d = new OpenFileDialog { Filter = "Resim|*.jpg;*.jpeg;*.png;*.bmp;*.gif", Title = "Hayvan fotoğrafı seç" };
            if (d.ShowDialog() == DialogResult.OK) kutu.Text = d.FileName;
        };
        Controls.Add(kutu);
        Controls.Add(sec);
    }

    public override string Text { get => kutu.Text; set => kutu.Text = value; }
}
