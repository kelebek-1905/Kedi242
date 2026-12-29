using Kedi242.Models;
using Kedi242.Repositories;
using MySqlConnector;

namespace Kedi242.Data;

/// <summary>Program ilk açıldığında veritabanını ve tabloları oluşturur, boşsa örnek kayıt ekler.
/// Aynı şemanın elle çalıştırılabilir hali Veritabani/kedi242.sql dosyasındadır.</summary>
public static class VeritabaniKurulum
{
    static readonly string[] Tablolar =
    {
        @"CREATE TABLE IF NOT EXISTS Sahipler (
            Id INT AUTO_INCREMENT PRIMARY KEY,
            AdSoyad VARCHAR(100) NOT NULL,
            Telefon VARCHAR(30) NOT NULL DEFAULT '',
            Adres VARCHAR(255) NOT NULL DEFAULT '') ENGINE=InnoDB",

        @"CREATE TABLE IF NOT EXISTS Hastalar (
            Id INT AUTO_INCREMENT PRIMARY KEY,
            Ad VARCHAR(80) NOT NULL,
            Tur VARCHAR(40) NOT NULL,
            Cins VARCHAR(60) NOT NULL DEFAULT '',
            Yas VARCHAR(30) NOT NULL DEFAULT '',
            SahipId INT NOT NULL,
            CipNo VARCHAR(15) NULL UNIQUE,
            Cinsiyet VARCHAR(15) NOT NULL DEFAULT 'Bilinmiyor',
            Kilo DECIMAL(6,2) NULL,
            Foto VARCHAR(100) NOT NULL DEFAULT '',
            CONSTRAINT fk_hasta_sahip FOREIGN KEY (SahipId) REFERENCES Sahipler(Id) ON DELETE RESTRICT) ENGINE=InnoDB",

        @"CREATE TABLE IF NOT EXISTS Randevular (
            Id INT AUTO_INCREMENT PRIMARY KEY,
            Tarih DATE NOT NULL,
            Saat VARCHAR(5) NOT NULL,
            HastaId INT NOT NULL,
            Islem VARCHAR(100) NOT NULL DEFAULT '',
            Durum VARCHAR(20) NOT NULL DEFAULT 'Bekliyor',
            CONSTRAINT fk_randevu_hasta FOREIGN KEY (HastaId) REFERENCES Hastalar(Id) ON DELETE CASCADE) ENGINE=InnoDB",

        @"CREATE TABLE IF NOT EXISTS Muayeneler (
            Id INT AUTO_INCREMENT PRIMARY KEY,
            Tarih DATE NOT NULL,
            HastaId INT NOT NULL,
            Sikayet VARCHAR(500) NOT NULL DEFAULT '',
            Teshis VARCHAR(500) NOT NULL DEFAULT '',
            Tedavi VARCHAR(500) NOT NULL DEFAULT '',
            Kilo DECIMAL(6,2) NULL,
            Ates DECIMAL(4,1) NULL,
            Ucret DECIMAL(10,2) NULL,
            CONSTRAINT fk_muayene_hasta FOREIGN KEY (HastaId) REFERENCES Hastalar(Id) ON DELETE CASCADE) ENGINE=InnoDB",

        @"CREATE TABLE IF NOT EXISTS Asilar (
            Id INT AUTO_INCREMENT PRIMARY KEY,
            Tarih DATE NOT NULL,
            HastaId INT NOT NULL,
            AsiAdi VARCHAR(100) NOT NULL,
            CONSTRAINT fk_asi_hasta FOREIGN KEY (HastaId) REFERENCES Hastalar(Id) ON DELETE CASCADE) ENGINE=InnoDB",

        @"CREATE TABLE IF NOT EXISTS Stok (
            Id INT AUTO_INCREMENT PRIMARY KEY,
            Urun VARCHAR(100) NOT NULL,
            Adet INT NOT NULL DEFAULT 0,
            SonKullanma DATE NULL) ENGINE=InnoDB",

        @"CREATE TABLE IF NOT EXISTS Kullanicilar (
            Id INT AUTO_INCREMENT PRIMARY KEY,
            AdSoyad VARCHAR(100) NOT NULL,
            Gorev VARCHAR(50) NOT NULL DEFAULT 'Veteriner Hekim',
            Telefon VARCHAR(30) NOT NULL DEFAULT '',
            Sifre VARCHAR(64) NOT NULL DEFAULT '') ENGINE=InnoDB",

        @"CREATE TABLE IF NOT EXISTS Ayarlar (
            Ad VARCHAR(50) PRIMARY KEY,
            Deger VARCHAR(200) NOT NULL DEFAULT '') ENGINE=InnoDB"
    };

    public static void Kur()
    {
        using (var c = new MySqlConnection(BaglantiAyari.SunucuBaglantisi))
        {
            c.Open();
            using var k = c.CreateCommand();
            k.CommandText = $"CREATE DATABASE IF NOT EXISTS `{BaglantiAyari.Veritabani}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci";
            k.ExecuteNonQuery();
        }
        foreach (var sql in Tablolar) Veritabani.Calistir(sql);
        OrnekVeriEkle();
    }

    static void OrnekVeriEkle()
    {
        var kullanicilar = new KullaniciRepository();
        if (kullanicilar.Say() == 0)
            kullanicilar.Ekle(new Kullanici { AdSoyad = "Hümeyra Albayrak", Gorev = "Veteriner Hekim" });

        var sahipler = new SahipRepository();
        var hastalar = new HastaRepository();
        if (sahipler.Say() > 0 || hastalar.Say() > 0) return;

        var bugun = DateTime.Today;
        var ornek = new[]
        {
            ("Ayşe Demir", "Misket", "Kedi", "Tekir", "10:00", "Genel Kontrol", "Tamamlandı"),
            ("Murat Kaya", "Linda", "Köpek", "Golden", "11:30", "Aşı Uygulaması", "Devam Ediyor"),
            ("Ebru Yılmaz", "Pamuk", "Kedi", "Tekir", "14:00", "Muayene", "Bekliyor"),
            ("Can Arslan", "Badi", "Köpek", "Golden", "15:30", "Kontrol", "Bekliyor")
        };
        var randevular = new RandevuRepository();
        var asilar = new AsiRepository();
        int sira = 0;
        var ids = new Dictionary<string, int>();
        foreach (var (sahip, ad, tur, cins, saat, islem, durum) in ornek)
        {
            var s = new Sahip { AdSoyad = sahip };
            sahipler.Ekle(s);
            var h = new Hasta { Ad = ad, Tur = tur, Cins = cins, SahipId = s.Id, CipNo = "98514100000000" + (++sira) };
            hastalar.Ekle(h);
            ids[ad] = h.Id;
            randevular.Ekle(new Randevu { Tarih = bugun, Saat = saat, HastaId = h.Id, Islem = islem, Durum = durum });
        }
        asilar.Ekle(new Asi { Tarih = bugun.AddDays(9), HastaId = ids["Misket"], AsiAdi = "Karma Aşı" });
        asilar.Ekle(new Asi { Tarih = bugun.AddDays(11), HastaId = ids["Badi"], AsiAdi = "Kuduz Aşısı" });
        asilar.Ekle(new Asi { Tarih = bugun.AddDays(14), HastaId = ids["Pamuk"], AsiAdi = "Karma Aşı" });

        var stok = new StokRepository();
        stok.Ekle(new StokUrunu { Urun = "Kuduz Aşısı", Adet = 25, SonKullanma = bugun.AddYears(1) });
        stok.Ekle(new StokUrunu { Urun = "Karma Aşı", Adet = 4, SonKullanma = bugun.AddMonths(8) });
    }
}
