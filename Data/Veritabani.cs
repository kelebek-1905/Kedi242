using MySqlConnector;

namespace Kedi242.Data;

/// <summary>Bağlantı açma ve komut çalıştırma yardımcıları (Repository katmanı kullanır).</summary>
public static class Veritabani
{
    public static MySqlConnection Ac()
    {
        var c = new MySqlConnection(BaglantiAyari.Baglanti);
        c.Open();
        return c;
    }

    public static MySqlCommand Komut(MySqlConnection c, string sql, params (string ad, object deger)[] p)
    {
        var k = c.CreateCommand();
        k.CommandText = sql;
        foreach (var (ad, deger) in p) k.Parameters.AddWithValue(ad, deger ?? DBNull.Value);
        return k;
    }

    public static int Calistir(string sql, params (string ad, object deger)[] p)
    {
        using var c = Ac();
        using var k = Komut(c, sql, p);
        return k.ExecuteNonQuery();
    }

    public static T Tek<T>(string sql, params (string ad, object deger)[] p)
    {
        using var c = Ac();
        using var k = Komut(c, sql, p);
        object v = k.ExecuteScalar();
        return v == null || v is DBNull ? default : (T)Convert.ChangeType(v, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }

    public static List<T> Liste<T>(string sql, Func<MySqlDataReader, T> esle, params (string ad, object deger)[] p)
    {
        var l = new List<T>();
        using var c = Ac();
        using var k = Komut(c, sql, p);
        using var r = k.ExecuteReader();
        while (r.Read()) l.Add(esle(r));
        return l;
    }

    // DataReader okuma yardımcıları (NULL güvenli)
    public static string Metin(this MySqlDataReader r, string kolon)
    {
        int i = r.GetOrdinal(kolon);
        return r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i), System.Globalization.CultureInfo.InvariantCulture);
    }
    public static int Sayi(this MySqlDataReader r, string kolon)
    {
        int i = r.GetOrdinal(kolon);
        return r.IsDBNull(i) ? 0 : Convert.ToInt32(r.GetValue(i));
    }
    public static decimal? Ondalik(this MySqlDataReader r, string kolon)
    {
        int i = r.GetOrdinal(kolon);
        return r.IsDBNull(i) ? null : Convert.ToDecimal(r.GetValue(i));
    }
    public static DateTime Tarih(this MySqlDataReader r, string kolon) => r.GetDateTime(r.GetOrdinal(kolon));
    public static DateTime? TarihN(this MySqlDataReader r, string kolon)
    {
        int i = r.GetOrdinal(kolon);
        return r.IsDBNull(i) ? null : r.GetDateTime(i);
    }
    /// <summary>Boş metni veritabanında NULL olarak saklamak için.</summary>
    public static object BosIseNull(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
