namespace Kedi242.Forms;

/// <summary>Hayvan fotoğraflarını %LOCALAPPDATA%\Kedi242\Fotolar klasöründe saklar; veritabanında sadece dosya adı tutulur.</summary>
public static class FotoDeposu
{
    public static string Klasor => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kedi242", "Fotolar");

    /// <summary>Seçilen dosyayı klasöre kopyalar ve yeni dosya adını döndürür. Zaten kayıtlı ad ise aynen döner.</summary>
    public static string Sakla(string yol)
    {
        if (string.IsNullOrEmpty(yol) || !Path.IsPathRooted(yol)) return yol ?? "";
        if (!File.Exists(yol)) throw new FormatException("Fotoğraf dosyası bulunamadı.");
        Directory.CreateDirectory(Klasor);
        string ad = Guid.NewGuid().ToString("N") + Path.GetExtension(yol).ToLowerInvariant();
        File.Copy(yol, Path.Combine(Klasor, ad));
        return ad;
    }

    public static Image Yukle(string dosya)
    {
        try
        {
            if (string.IsNullOrEmpty(dosya)) return null;
            string yol = Path.Combine(Klasor, dosya);
            if (!File.Exists(yol)) return null;
            using var ms = new MemoryStream(File.ReadAllBytes(yol));
            using var tmp = Image.FromStream(ms);
            return new Bitmap(tmp);
        }
        catch { return null; }
    }
}
