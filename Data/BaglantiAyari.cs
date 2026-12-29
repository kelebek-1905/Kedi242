namespace Kedi242.Data;

/// <summary>MySQL bağlantı bilgileri. baglanti.txt dosyasından okunur; yoksa XAMPP varsayılanları kullanılır.</summary>
public static class BaglantiAyari
{
    static readonly Dictionary<string, string> Deger = Oku();

    static Dictionary<string, string> Oku()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["sunucu"] = "localhost", ["port"] = "3306", ["kullanici"] = "root", ["sifre"] = "", ["veritabani"] = "kedi242"
        };
        string yol = Path.Combine(AppContext.BaseDirectory, "baglanti.txt");
        if (File.Exists(yol))
            foreach (var satir in File.ReadAllLines(yol))
            {
                string s = satir.Trim();
                int i = s.IndexOf('=');
                if (s.StartsWith('#') || i < 1) continue;
                d[s[..i].Trim()] = s[(i + 1)..].Trim();
            }
        return d;
    }

    public static string Veritabani => Deger["veritabani"];

    static string Temel => $"Server={Deger["sunucu"]};Port={Deger["port"]};User ID={Deger["kullanici"]};" +
                           $"Password={Deger["sifre"]};CharSet=utf8mb4;AllowUserVariables=True;";

    /// <summary>Veritabanı henüz yokken kullanılan bağlantı.</summary>
    public static string SunucuBaglantisi => Temel;
    public static string Baglanti => Temel + $"Database={Veritabani};";
}
