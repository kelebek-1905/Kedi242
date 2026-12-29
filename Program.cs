using Kedi242.Data;
using Kedi242.Forms;

namespace Kedi242;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            VeritabaniKurulum.Kur();   // veritabanı ve tablolar yoksa oluşturur
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "MySQL sunucusuna bağlanılamadı.\n\n" +
                "1) XAMPP Control Panel'de MySQL satırında Start'a basın.\n" +
                "2) Şifre veya port farklıysa baglanti.txt dosyasını düzenleyin.\n\n" +
                "Ayrıntı: " + ex.Message, "Kedi242 - Veritabanı hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        using (var giris = new GirisFormu())
            if (giris.ShowDialog() != DialogResult.OK) return;
        Application.Run(new AnaForm());
    }
}
