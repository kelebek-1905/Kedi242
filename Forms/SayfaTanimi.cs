using System.Globalization;
using Kedi242.Models;
using Kedi242.Services;

namespace Kedi242.Forms;

public enum AlanTipi { Metin, Tarih, SabitListe, SerbestListe, Secim, Foto, SadeceGoster }

/// <summary>Açılır listelerde (id, görünen ad) çifti.</summary>
public record Secenek(int Id, string Ad)
{
    public override string ToString() => Ad;
}

/// <summary>Bir model alanının formda ve kartta nasıl görüneceğini tarif eder.</summary>
public class Alan<T>
{
    public string Etiket;
    public AlanTipi Tip;
    public bool BosOlabilir;                 // boş bırakılabilen tarih
    public Func<T, string> Al;               // forma konacak ham değer
    public Action<T, string> Koy;            // formdan modele yazma (hatalı sayıda FormatException atar)
    public Func<T, string> Goster;           // kartta görünen metin (null ise kartta gösterilmez)
    public Func<string[]> Secenekler;        // liste alanları için
    public Func<List<Secenek>> SecimListesi; // Secim alanı için (id + ad)
}

/// <summary>Bir sayfanın (Randevular, Hastalar...) başlığı, servisi ve alanları.</summary>
public class Sayfa<T> where T : Varlik, new()
{
    public string Baslik;
    public Servis<T> Servis;
    public List<Alan<T>> Alanlar;
    public Func<T, string> KartBasligi;     // verilmezse ilk alan başlık olur
}

/// <summary>Alan tanımlarını kısa yazmak için yardımcı metotlar.</summary>
public static class A
{
    static readonly CultureInfo Tr = new("tr-TR");
    const string Iso = "yyyy-MM-dd";

    public static Alan<T> Metin<T>(string et, Func<T, string> al, Action<T, string> koy) =>
        new() { Etiket = et, Tip = AlanTipi.Metin, Al = al, Koy = koy, Goster = al };

    public static Alan<T> Tarih<T>(string et, Func<T, DateTime?> al, Action<T, DateTime?> koy, bool bosOlabilir = false) => new()
    {
        Etiket = et, Tip = AlanTipi.Tarih, BosOlabilir = bosOlabilir,
        Al = t => al(t)?.ToString(Iso, CultureInfo.InvariantCulture) ?? "",
        Koy = (t, s) => koy(t, s == "" ? null : DateTime.ParseExact(s, Iso, CultureInfo.InvariantCulture)),
        Goster = t => al(t)?.ToString("dd.MM.yyyy") ?? ""
    };

    public static Alan<T> Ondalik<T>(string et, Func<T, decimal?> al, Action<T, decimal?> koy) => new()
    {
        Etiket = et, Tip = AlanTipi.Metin,
        Al = t => al(t)?.ToString(CultureInfo.InvariantCulture) ?? "",
        Koy = (t, s) =>
        {
            s = s.Trim().Replace(',', '.');
            if (s == "") { koy(t, null); return; }
            if (!decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var d))
                throw new FormatException(et + " sayı olmalı.");
            koy(t, d);
        },
        Goster = t => al(t)?.ToString("0.##", Tr) ?? ""
    };

    public static Alan<T> Tamsayi<T>(string et, Func<T, int> al, Action<T, int> koy) => new()
    {
        Etiket = et, Tip = AlanTipi.Metin,
        Al = t => al(t).ToString(),
        Koy = (t, s) =>
        {
            if (!int.TryParse(s.Trim(), out var i)) throw new FormatException(et + " tam sayı olmalı.");
            koy(t, i);
        },
        Goster = t => al(t).ToString()
    };

    public static Alan<T> Liste<T>(string et, Func<T, string> al, Action<T, string> koy, Func<string[]> secenekler, bool serbest) => new()
    {
        Etiket = et, Tip = serbest ? AlanTipi.SerbestListe : AlanTipi.SabitListe,
        Al = al, Koy = koy, Goster = al, Secenekler = secenekler
    };

    public static Alan<T> Secim<T>(string et, Func<T, int> al, Action<T, int> koy, Func<List<Secenek>> liste, Func<T, string> goster) => new()
    {
        Etiket = et, Tip = AlanTipi.Secim,
        Al = t => al(t).ToString(),
        Koy = (t, s) => koy(t, int.TryParse(s, out var i) ? i : 0),
        Goster = goster, SecimListesi = liste
    };

    public static Alan<T> Foto<T>(string et, Func<T, string> al, Action<T, string> koy) =>
        new() { Etiket = et, Tip = AlanTipi.Foto, Al = al, Koy = koy };

    public static Alan<T> SadeceGoster<T>(string et, Func<T, string> goster) =>
        new() { Etiket = et, Tip = AlanTipi.SadeceGoster, Goster = goster, Al = goster };
}

/// <summary>Programdaki tüm sayfaların tanımı. Yeni alan eklemek = buraya bir satır + Model + SQL sütunu.</summary>
public static class Sayfalar
{
    public static readonly string[] Turler = { "Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Kemirgen", "Sürüngen",
                                                "At", "Büyükbaş", "Koyun/Keçi", "Balık", "Diğer" };

    public static List<Secenek> SahipListesi() =>
        Servisler.Sahip.Listele().Select(s => new Secenek(s.Id, s.AdSoyad)).ToList();

    public static List<Secenek> HastaListesi() =>
        Servisler.Hasta.Listele().Select(h => new Secenek(h.Id, $"{h.Ad} ({h.SahipAd})")).ToList();

    public static readonly Sayfa<Sahip> Sahipler = new()
    {
        Baslik = "Sahipler", Servis = Servisler.Sahip,
        Alanlar = new()
        {
            A.Metin<Sahip>("Ad Soyad", t => t.AdSoyad, (t, s) => t.AdSoyad = s.Trim()),
            A.Metin<Sahip>("Telefon", t => t.Telefon, (t, s) => t.Telefon = s.Trim()),
            A.Metin<Sahip>("Adres", t => t.Adres, (t, s) => t.Adres = s.Trim())
        }
    };

    public static readonly Sayfa<Hasta> Hastalar = new()
    {
        Baslik = "Hastalar (Hayvanlar)", Servis = Servisler.Hasta,
        Alanlar = new()
        {
            A.Metin<Hasta>("Ad", t => t.Ad, (t, s) => t.Ad = s.Trim()),
            A.Liste<Hasta>("Tür", t => t.Tur, (t, s) => t.Tur = s.Trim(), () => Turler, true),
            A.Metin<Hasta>("Cins / Irk", t => t.Cins, (t, s) => t.Cins = s.Trim()),
            A.Metin<Hasta>("Yaş", t => t.Yas, (t, s) => t.Yas = s.Trim()),
            A.Secim<Hasta>("Sahibi", t => t.SahipId, (t, i) => t.SahipId = i, SahipListesi, t => t.SahipAd),
            A.Metin<Hasta>("Çip No", t => t.CipNo, (t, s) => t.CipNo = s.Replace(" ", "")),
            A.Liste<Hasta>("Cinsiyet", t => t.Cinsiyet, (t, s) => t.Cinsiyet = s, () => new[] { "Dişi", "Erkek", "Bilinmiyor" }, false),
            A.Ondalik<Hasta>("Kilo (kg)", t => t.Kilo, (t, d) => t.Kilo = d),
            A.Foto<Hasta>("Fotoğraf", t => t.Foto, (t, s) => t.Foto = s)
        }
    };

    public static readonly Sayfa<Randevu> Randevular = new()
    {
        Baslik = "Randevular", Servis = Servisler.Randevu,
        KartBasligi = t => $"{t.Tarih:dd.MM.yyyy}  {t.Saat}  -  {t.HastaAd}",
        Alanlar = new()
        {
            A.Tarih<Randevu>("Tarih", t => t.Tarih, (t, d) => t.Tarih = d ?? DateTime.Today),
            A.Metin<Randevu>("Saat (SS:DD)", t => t.Saat, (t, s) => t.Saat = s.Trim()),
            A.Secim<Randevu>("Hasta", t => t.HastaId, (t, i) => t.HastaId = i, HastaListesi, t => t.HastaAd),
            A.SadeceGoster<Randevu>("Sahibi", t => t.SahipAd),
            A.Metin<Randevu>("İşlem", t => t.Islem, (t, s) => t.Islem = s.Trim()),
            A.Liste<Randevu>("Durum", t => t.Durum, (t, s) => t.Durum = s,
                () => new[] { "Bekliyor", "Devam Ediyor", "Tamamlandı", "İptal" }, false)
        }
    };

    public static readonly Sayfa<Muayene> Muayeneler = new()
    {
        Baslik = "Muayene Kayıtları", Servis = Servisler.Muayene,
        KartBasligi = t => $"{t.HastaAd}  -  {t.Tarih:dd.MM.yyyy}",
        Alanlar = new()
        {
            A.Tarih<Muayene>("Tarih", t => t.Tarih, (t, d) => t.Tarih = d ?? DateTime.Today),
            A.Secim<Muayene>("Hasta", t => t.HastaId, (t, i) => t.HastaId = i, HastaListesi, t => t.HastaAd),
            A.Metin<Muayene>("Şikayet", t => t.Sikayet, (t, s) => t.Sikayet = s.Trim()),
            A.Metin<Muayene>("Teşhis", t => t.Teshis, (t, s) => t.Teshis = s.Trim()),
            A.Metin<Muayene>("Tedavi", t => t.Tedavi, (t, s) => t.Tedavi = s.Trim()),
            A.Ondalik<Muayene>("Kilo (kg)", t => t.Kilo, (t, d) => t.Kilo = d),
            A.Ondalik<Muayene>("Ateş (°C)", t => t.Ates, (t, d) => t.Ates = d),
            A.Ondalik<Muayene>("Ücret (₺)", t => t.Ucret, (t, d) => t.Ucret = d)
        }
    };

    public static readonly Sayfa<Asi> Asilar = new()
    {
        Baslik = "Aşı Takvimi", Servis = Servisler.Asi,
        KartBasligi = t => $"{t.HastaAd}  -  {t.AsiAdi}",
        Alanlar = new()
        {
            A.Tarih<Asi>("Tarih", t => t.Tarih, (t, d) => t.Tarih = d ?? DateTime.Today),
            A.Secim<Asi>("Hasta", t => t.HastaId, (t, i) => t.HastaId = i, HastaListesi, t => t.HastaAd),
            A.Metin<Asi>("Aşı", t => t.AsiAdi, (t, s) => t.AsiAdi = s.Trim())
        }
    };

    public static readonly Sayfa<StokUrunu> Stoklar = new()
    {
        Baslik = "İlaç ve Stok", Servis = Servisler.Stok,
        Alanlar = new()
        {
            A.Metin<StokUrunu>("İlaç / Ürün", t => t.Urun, (t, s) => t.Urun = s.Trim()),
            A.Tamsayi<StokUrunu>("Adet", t => t.Adet, (t, i) => t.Adet = i),
            A.Tarih<StokUrunu>("Son Kullanma", t => t.SonKullanma, (t, d) => t.SonKullanma = d, true)
        }
    };

    public static readonly Sayfa<Kullanici> Kullanicilar = new()
    {
        Baslik = "Kullanıcılar", Servis = Servisler.Kullanici,
        Alanlar = new()
        {
            A.Metin<Kullanici>("Ad Soyad", t => t.AdSoyad, (t, s) => t.AdSoyad = s.Trim()),
            A.Liste<Kullanici>("Görev", t => t.Gorev, (t, s) => t.Gorev = s.Trim(),
                () => new[] { "Veteriner Hekim", "Veteriner Teknikeri", "Sekreter", "Yönetici" }, true),
            A.Metin<Kullanici>("Telefon", t => t.Telefon, (t, s) => t.Telefon = s.Trim())
        }
    };
}
