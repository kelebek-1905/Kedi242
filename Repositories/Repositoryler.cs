using Kedi242.Data;
using Kedi242.Models;
using MySqlConnector;

namespace Kedi242.Repositories;

public class SahipRepository : BaseRepository<Sahip>
{
    protected override string Tablo => "Sahipler";
    protected override string SecSql => "SELECT Id, AdSoyad, Telefon, Adres FROM Sahipler";
    protected override string Siralama => "AdSoyad";
    protected override string EkleSql => "INSERT INTO Sahipler (AdSoyad, Telefon, Adres) VALUES (@Ad, @Tel, @Adres)";
    protected override string GuncelleSql => "UPDATE Sahipler SET AdSoyad=@Ad, Telefon=@Tel, Adres=@Adres WHERE Id=@Id";
    protected override Sahip Esle(MySqlDataReader r) => new()
        { Id = r.Sayi("Id"), AdSoyad = r.Metin("AdSoyad"), Telefon = r.Metin("Telefon"), Adres = r.Metin("Adres") };
    protected override (string, object)[] Parametreler(Sahip k) =>
        new (string, object)[] { ("@Ad", k.AdSoyad), ("@Tel", k.Telefon), ("@Adres", k.Adres) };
}

public class HastaRepository : BaseRepository<Hasta>
{
    protected override string Tablo => "Hastalar";
    protected override string KimlikSutunu => "h.Id";
    protected override string SecSql =>
        "SELECT h.Id, h.Ad, h.Tur, h.Cins, h.Yas, h.SahipId, s.AdSoyad AS SahipAd, h.CipNo, h.Cinsiyet, h.Kilo, h.Foto " +
        "FROM Hastalar h JOIN Sahipler s ON s.Id = h.SahipId";
    protected override string Siralama => "h.Ad";
    protected override string EkleSql =>
        "INSERT INTO Hastalar (Ad, Tur, Cins, Yas, SahipId, CipNo, Cinsiyet, Kilo, Foto) " +
        "VALUES (@Ad, @Tur, @Cins, @Yas, @SahipId, @Cip, @Cinsiyet, @Kilo, @Foto)";
    protected override string GuncelleSql =>
        "UPDATE Hastalar SET Ad=@Ad, Tur=@Tur, Cins=@Cins, Yas=@Yas, SahipId=@SahipId, CipNo=@Cip, " +
        "Cinsiyet=@Cinsiyet, Kilo=@Kilo, Foto=@Foto WHERE Id=@Id";
    protected override Hasta Esle(MySqlDataReader r) => new()
    {
        Id = r.Sayi("Id"), Ad = r.Metin("Ad"), Tur = r.Metin("Tur"), Cins = r.Metin("Cins"), Yas = r.Metin("Yas"),
        SahipId = r.Sayi("SahipId"), SahipAd = r.Metin("SahipAd"), CipNo = r.Metin("CipNo"),
        Cinsiyet = r.Metin("Cinsiyet"), Kilo = r.Ondalik("Kilo"), Foto = r.Metin("Foto")
    };
    protected override (string, object)[] Parametreler(Hasta k) => new (string, object)[]
    {
        ("@Ad", k.Ad), ("@Tur", k.Tur), ("@Cins", k.Cins), ("@Yas", k.Yas), ("@SahipId", k.SahipId),
        ("@Cip", Veritabani.BosIseNull(k.CipNo)), ("@Cinsiyet", k.Cinsiyet), ("@Kilo", k.Kilo), ("@Foto", k.Foto)
    };

    public Hasta CipNoyaGore(string cip) =>
        Veritabani.Liste(SecSql + " WHERE h.CipNo=@Cip", Esle, ("@Cip", cip)).FirstOrDefault();

    public int CipluSayisi() => Veritabani.Tek<int>("SELECT COUNT(*) FROM Hastalar WHERE CipNo IS NOT NULL");

    public List<(string tur, int adet)> TureGoreSayilar() =>
        Veritabani.Liste("SELECT Tur, COUNT(*) AS n FROM Hastalar GROUP BY Tur ORDER BY n DESC",
            r => (r.Metin("Tur"), r.Sayi("n")));
}

public class RandevuRepository : BaseRepository<Randevu>
{
    protected override string Tablo => "Randevular";
    protected override string KimlikSutunu => "r.Id";
    protected override string SecSql =>
        "SELECT r.Id, r.Tarih, r.Saat, r.HastaId, h.Ad AS HastaAd, h.Tur AS Tur, s.AdSoyad AS SahipAd, r.Islem, r.Durum " +
        "FROM Randevular r JOIN Hastalar h ON h.Id = r.HastaId JOIN Sahipler s ON s.Id = h.SahipId";
    protected override string Siralama => "r.Tarih DESC, r.Saat";
    protected override string EkleSql =>
        "INSERT INTO Randevular (Tarih, Saat, HastaId, Islem, Durum) VALUES (@Tarih, @Saat, @HastaId, @Islem, @Durum)";
    protected override string GuncelleSql =>
        "UPDATE Randevular SET Tarih=@Tarih, Saat=@Saat, HastaId=@HastaId, Islem=@Islem, Durum=@Durum WHERE Id=@Id";
    protected override Randevu Esle(MySqlDataReader r) => new()
    {
        Id = r.Sayi("Id"), Tarih = r.Tarih("Tarih"), Saat = r.Metin("Saat"), HastaId = r.Sayi("HastaId"),
        HastaAd = r.Metin("HastaAd"), Tur = r.Metin("Tur"), SahipAd = r.Metin("SahipAd"),
        Islem = r.Metin("Islem"), Durum = r.Metin("Durum")
    };
    protected override (string, object)[] Parametreler(Randevu k) => new (string, object)[]
    {
        ("@Tarih", k.Tarih.Date), ("@Saat", k.Saat), ("@HastaId", k.HastaId), ("@Islem", k.Islem), ("@Durum", k.Durum)
    };

    public List<Randevu> GunluGetir(DateTime gun, int en = 100) =>
        Veritabani.Liste(SecSql + " WHERE r.Tarih=@T ORDER BY r.Saat LIMIT " + en, Esle, ("@T", gun.Date));

    public List<Randevu> HastayaGore(int hastaId) =>
        Veritabani.Liste(SecSql + " WHERE r.HastaId=@H ORDER BY r.Tarih DESC, r.Saat", Esle, ("@H", hastaId));

    public int GunSayisi(DateTime gun, string durum = null) => durum == null
        ? Veritabani.Tek<int>("SELECT COUNT(*) FROM Randevular WHERE Tarih=@T", ("@T", gun.Date))
        : Veritabani.Tek<int>("SELECT COUNT(*) FROM Randevular WHERE Tarih=@T AND Durum=@D", ("@T", gun.Date), ("@D", durum));

    public bool CakisanVarMi(DateTime gun, string saat, int haricId) =>
        Veritabani.Tek<int>("SELECT COUNT(*) FROM Randevular WHERE Tarih=@T AND Saat=@S AND Durum<>'İptal' AND Id<>@Id",
            ("@T", gun.Date), ("@S", saat), ("@Id", haricId)) > 0;

    /// <summary>"yyyy-MM" → o aydaki randevu sayısı</summary>
    public Dictionary<string, int> AylikSayilar(DateTime baslangic) =>
        Veritabani.Liste("SELECT DATE_FORMAT(Tarih,'%Y-%m') AS Ay, COUNT(*) AS n FROM Randevular WHERE Tarih>=@B GROUP BY Ay",
            r => (r.Metin("Ay"), r.Sayi("n")), ("@B", baslangic.Date)).ToDictionary(x => x.Item1, x => x.Item2);
}

public class MuayeneRepository : BaseRepository<Muayene>
{
    protected override string Tablo => "Muayeneler";
    protected override string KimlikSutunu => "m.Id";
    protected override string SecSql =>
        "SELECT m.Id, m.Tarih, m.HastaId, h.Ad AS HastaAd, m.Sikayet, m.Teshis, m.Tedavi, m.Kilo, m.Ates, m.Ucret " +
        "FROM Muayeneler m JOIN Hastalar h ON h.Id = m.HastaId";
    protected override string Siralama => "m.Tarih DESC, m.Id DESC";
    protected override string EkleSql =>
        "INSERT INTO Muayeneler (Tarih, HastaId, Sikayet, Teshis, Tedavi, Kilo, Ates, Ucret) " +
        "VALUES (@Tarih, @HastaId, @Sikayet, @Teshis, @Tedavi, @Kilo, @Ates, @Ucret)";
    protected override string GuncelleSql =>
        "UPDATE Muayeneler SET Tarih=@Tarih, HastaId=@HastaId, Sikayet=@Sikayet, Teshis=@Teshis, Tedavi=@Tedavi, " +
        "Kilo=@Kilo, Ates=@Ates, Ucret=@Ucret WHERE Id=@Id";
    protected override Muayene Esle(MySqlDataReader r) => new()
    {
        Id = r.Sayi("Id"), Tarih = r.Tarih("Tarih"), HastaId = r.Sayi("HastaId"), HastaAd = r.Metin("HastaAd"),
        Sikayet = r.Metin("Sikayet"), Teshis = r.Metin("Teshis"), Tedavi = r.Metin("Tedavi"),
        Kilo = r.Ondalik("Kilo"), Ates = r.Ondalik("Ates"), Ucret = r.Ondalik("Ucret")
    };
    protected override (string, object)[] Parametreler(Muayene k) => new (string, object)[]
    {
        ("@Tarih", k.Tarih.Date), ("@HastaId", k.HastaId), ("@Sikayet", k.Sikayet), ("@Teshis", k.Teshis),
        ("@Tedavi", k.Tedavi), ("@Kilo", k.Kilo), ("@Ates", k.Ates), ("@Ucret", k.Ucret)
    };

    public List<Muayene> HastayaGore(int hastaId) =>
        Veritabani.Liste(SecSql + " WHERE m.HastaId=@H ORDER BY m.Tarih DESC", Esle, ("@H", hastaId));

    public int AySayisi(DateTime ay) =>
        Veritabani.Tek<int>("SELECT COUNT(*) FROM Muayeneler WHERE YEAR(Tarih)=@Y AND MONTH(Tarih)=@M", ("@Y", ay.Year), ("@M", ay.Month));

    public decimal AyGeliri(DateTime ay) =>
        Veritabani.Tek<decimal>("SELECT SUM(Ucret) FROM Muayeneler WHERE YEAR(Tarih)=@Y AND MONTH(Tarih)=@M", ("@Y", ay.Year), ("@M", ay.Month));

    public decimal ToplamGelir() => Veritabani.Tek<decimal>("SELECT SUM(Ucret) FROM Muayeneler");
}

public class AsiRepository : BaseRepository<Asi>
{
    protected override string Tablo => "Asilar";
    protected override string KimlikSutunu => "a.Id";
    protected override string SecSql =>
        "SELECT a.Id, a.Tarih, a.HastaId, h.Ad AS HastaAd, a.AsiAdi FROM Asilar a JOIN Hastalar h ON h.Id = a.HastaId";
    protected override string Siralama => "a.Tarih";
    protected override string EkleSql => "INSERT INTO Asilar (Tarih, HastaId, AsiAdi) VALUES (@Tarih, @HastaId, @Asi)";
    protected override string GuncelleSql => "UPDATE Asilar SET Tarih=@Tarih, HastaId=@HastaId, AsiAdi=@Asi WHERE Id=@Id";
    protected override Asi Esle(MySqlDataReader r) => new()
        { Id = r.Sayi("Id"), Tarih = r.Tarih("Tarih"), HastaId = r.Sayi("HastaId"), HastaAd = r.Metin("HastaAd"), AsiAdi = r.Metin("AsiAdi") };
    protected override (string, object)[] Parametreler(Asi k) =>
        new (string, object)[] { ("@Tarih", k.Tarih.Date), ("@HastaId", k.HastaId), ("@Asi", k.AsiAdi) };

    public List<Asi> AralikGetir(DateTime ilk, DateTime son, int en = 100) =>
        Veritabani.Liste(SecSql + " WHERE a.Tarih BETWEEN @I AND @S ORDER BY a.Tarih LIMIT " + en, Esle, ("@I", ilk.Date), ("@S", son.Date));

    public int AralikSayisi(DateTime ilk, DateTime son) =>
        Veritabani.Tek<int>("SELECT COUNT(*) FROM Asilar WHERE Tarih BETWEEN @I AND @S", ("@I", ilk.Date), ("@S", son.Date));

    public List<Asi> HastayaGore(int hastaId) =>
        Veritabani.Liste(SecSql + " WHERE a.HastaId=@H ORDER BY a.Tarih DESC", Esle, ("@H", hastaId));
}

public class StokRepository : BaseRepository<StokUrunu>
{
    protected override string Tablo => "Stok";
    protected override string SecSql => "SELECT Id, Urun, Adet, SonKullanma FROM Stok";
    protected override string Siralama => "Urun";
    protected override string EkleSql => "INSERT INTO Stok (Urun, Adet, SonKullanma) VALUES (@Urun, @Adet, @SK)";
    protected override string GuncelleSql => "UPDATE Stok SET Urun=@Urun, Adet=@Adet, SonKullanma=@SK WHERE Id=@Id";
    protected override StokUrunu Esle(MySqlDataReader r) => new()
        { Id = r.Sayi("Id"), Urun = r.Metin("Urun"), Adet = r.Sayi("Adet"), SonKullanma = r.TarihN("SonKullanma") };
    protected override (string, object)[] Parametreler(StokUrunu k) =>
        new (string, object)[] { ("@Urun", k.Urun), ("@Adet", k.Adet), ("@SK", k.SonKullanma?.Date) };
}

public class KullaniciRepository : BaseRepository<Kullanici>
{
    protected override string Tablo => "Kullanicilar";
    protected override string SecSql => "SELECT Id, AdSoyad, Gorev, Telefon, Sifre FROM Kullanicilar";
    protected override string Siralama => "AdSoyad";
    protected override string EkleSql => "INSERT INTO Kullanicilar (AdSoyad, Gorev, Telefon, Sifre) VALUES (@Ad, @Gorev, @Tel, @Sifre)";
    // Güncellemede şifre değişmez; şifre için SifreYaz kullanılır.
    protected override string GuncelleSql => "UPDATE Kullanicilar SET AdSoyad=@Ad, Gorev=@Gorev, Telefon=@Tel WHERE Id=@Id";
    protected override Kullanici Esle(MySqlDataReader r) => new()
        { Id = r.Sayi("Id"), AdSoyad = r.Metin("AdSoyad"), Gorev = r.Metin("Gorev"), Telefon = r.Metin("Telefon"), SifreOzeti = r.Metin("Sifre") };
    protected override (string, object)[] Parametreler(Kullanici k)
    {
        var l = new List<(string, object)> { ("@Ad", k.AdSoyad), ("@Gorev", k.Gorev), ("@Tel", k.Telefon) };
        if (k.Id == 0) l.Add(("@Sifre", k.SifreOzeti));   // sadece INSERT bu parametreyi kullanır
        return l.ToArray();
    }

    public void SifreYaz(int id, string ozet) =>
        Veritabani.Calistir("UPDATE Kullanicilar SET Sifre=@S WHERE Id=@Id", ("@S", ozet), ("@Id", id));
}

public class AyarRepository
{
    public string Al(string ad, string varsayilan)
    {
        var l = Veritabani.Liste("SELECT Deger FROM Ayarlar WHERE Ad=@A", r => r.Metin("Deger"), ("@A", ad));
        return l.Count > 0 ? l[0] : varsayilan;
    }

    public void Kaydet(string ad, string deger) => Veritabani.Calistir(
        "INSERT INTO Ayarlar (Ad, Deger) VALUES (@A, @D) ON DUPLICATE KEY UPDATE Deger=@D", ("@A", ad), ("@D", deger));
}
