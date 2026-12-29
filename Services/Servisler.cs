using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Kedi242.Models;
using Kedi242.Repositories;
using Kedi242.Validators;
using MySqlConnector;

namespace Kedi242.Services;

/// <summary>İşlemin sonucu: hata listesi boşsa başarılıdır.</summary>
public class Sonuc
{
    public List<string> Hatalar { get; } = new();
    public bool Basarili => Hatalar.Count == 0;
    public string Mesaj => string.Join("\n", Hatalar);
    public static Sonuc Tamam() => new();
    public static Sonuc Hata(IEnumerable<string> h) { var s = new Sonuc(); s.Hatalar.AddRange(h); return s; }
    public static Sonuc Hata(string h) => Hata(new[] { h });
}

/// <summary>Service katmanı: önce Validator ile biçimi denetler, sonra iş kurallarını uygular,
/// en sonda Repository ile veritabanına yazar. Formlar yalnızca bu katmanı çağırır.</summary>
public class Servis<T> where T : Varlik, new()
{
    protected readonly IRepository<T> Depo;
    readonly IDogrulayici<T> dogrulayici;

    public Servis(IRepository<T> depo, IDogrulayici<T> dogrulayici)
    {
        Depo = depo;
        this.dogrulayici = dogrulayici;
    }

    public List<T> Listele() => Depo.TumunuGetir();
    public T Getir(int id) => Depo.GetirId(id);
    public int Sayi() => Depo.Say();

    /// <summary>İş kuralları (örn. çip numarası tekrarı). Alt sınıflar doldurur.</summary>
    protected virtual List<string> IsKurali(T kayit) => new();

    /// <summary>Id 0 ise ekler, değilse günceller.</summary>
    public virtual Sonuc Kaydet(T kayit)
    {
        var hatalar = dogrulayici.Dogrula(kayit);
        if (hatalar.Count == 0) hatalar.AddRange(IsKurali(kayit));
        if (hatalar.Count > 0) return Sonuc.Hata(hatalar);
        try
        {
            if (kayit.Id == 0) Depo.Ekle(kayit); else Depo.Guncelle(kayit);
            return Sonuc.Tamam();
        }
        catch (MySqlException ex) { return Sonuc.Hata(VeritabaniHatasi(ex)); }
    }

    public virtual Sonuc Sil(int id)
    {
        try { Depo.Sil(id); return Sonuc.Tamam(); }
        catch (MySqlException ex) { return Sonuc.Hata(VeritabaniHatasi(ex)); }
    }

    protected static string VeritabaniHatasi(MySqlException ex) => ex.Number switch
    {
        1451 => "Bu kayıt başka kayıtlar tarafından kullanıldığı için silinemez. (Örneğin bir sahibin hayvanları varsa önce onları silin.)",
        1452 => "Seçilen ilişkili kayıt bulunamadı.",
        1062 => "Bu bilgi zaten kayıtlı (aynı değer ikinci kez girilemez).",
        _ => "Veritabanı hatası: " + ex.Message
    };
}

public class SahipServisi : Servis<Sahip>
{
    public SahipServisi() : base(new SahipRepository(), new SahipDogrulayici()) { }
}

public class HastaServisi : Servis<Hasta>
{
    readonly HastaRepository hasta;
    public HastaServisi() : this(new HastaRepository()) { }
    HastaServisi(HastaRepository r) : base(r, new HastaDogrulayici()) { hasta = r; }

    protected override List<string> IsKurali(Hasta k)
    {
        var h = new List<string>();
        if (k.CipNo != "")
        {
            var bulunan = hasta.CipNoyaGore(k.CipNo);
            if (bulunan != null && bulunan.Id != k.Id)
                h.Add($"Bu çip numarası zaten kayıtlı: {bulunan.Ad} ({bulunan.SahipAd}).");
        }
        return h;
    }

    public Hasta CipNoyaGore(string cip) => hasta.CipNoyaGore(cip.Replace(" ", ""));
    public int CipluSayisi() => hasta.CipluSayisi();
    public List<(string tur, int adet)> TureGoreSayilar() => hasta.TureGoreSayilar();
}

public class RandevuServisi : Servis<Randevu>
{
    readonly RandevuRepository randevu;
    public RandevuServisi() : this(new RandevuRepository()) { }
    RandevuServisi(RandevuRepository r) : base(r, new RandevuDogrulayici()) { randevu = r; }

    protected override List<string> IsKurali(Randevu k)
    {
        var h = new List<string>();
        if (k.Durum != "İptal" && randevu.CakisanVarMi(k.Tarih, k.Saat, k.Id))
            h.Add($"{k.Tarih:dd.MM.yyyy} günü saat {k.Saat} için zaten bir randevu var.");
        return h;
    }

    public List<Randevu> Bugun(int en = 4) => randevu.GunluGetir(DateTime.Today, en);
    public int BugunSayisi() => randevu.GunSayisi(DateTime.Today);
    public int BugunBekleyen() => randevu.GunSayisi(DateTime.Today, "Bekliyor");
    public List<Randevu> HastayaGore(int hastaId) => randevu.HastayaGore(hastaId);

    /// <summary>Son n ayın (bu ay dahil) randevu sayıları, eskiden yeniye.</summary>
    public List<(DateTime ay, int adet)> SonAylar(int n)
    {
        var ilk = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-(n - 1));
        var sayilar = randevu.AylikSayilar(ilk);
        var l = new List<(DateTime, int)>();
        for (int i = 0; i < n; i++)
        {
            var ay = ilk.AddMonths(i);
            l.Add((ay, sayilar.TryGetValue(ay.ToString("yyyy-MM", CultureInfo.InvariantCulture), out var s) ? s : 0));
        }
        return l;
    }
}

public class MuayeneServisi : Servis<Muayene>
{
    readonly MuayeneRepository muayene;
    public MuayeneServisi() : this(new MuayeneRepository()) { }
    MuayeneServisi(MuayeneRepository r) : base(r, new MuayeneDogrulayici()) { muayene = r; }

    public List<Muayene> HastayaGore(int hastaId) => muayene.HastayaGore(hastaId);
    public int AySayisi(DateTime ay) => muayene.AySayisi(ay);
    public decimal AyGeliri(DateTime ay) => muayene.AyGeliri(ay);
    public decimal ToplamGelir() => muayene.ToplamGelir();
}

public class AsiServisi : Servis<Asi>
{
    readonly AsiRepository asi;
    public AsiServisi() : this(new AsiRepository()) { }
    AsiServisi(AsiRepository r) : base(r, new AsiDogrulayici()) { asi = r; }

    public List<Asi> Yaklasan(int gun, int en = 100) => asi.AralikGetir(DateTime.Today, DateTime.Today.AddDays(gun), en);
    public int YaklasanSayisi(int gun) => asi.AralikSayisi(DateTime.Today, DateTime.Today.AddDays(gun));
    public List<Asi> Gecikmis(int gunGeriye) => asi.AralikGetir(DateTime.Today.AddDays(-gunGeriye), DateTime.Today.AddDays(-1));
    public List<Asi> HastayaGore(int hastaId) => asi.HastayaGore(hastaId);
}

public class StokServisi : Servis<StokUrunu>
{
    public StokServisi() : base(new StokRepository(), new StokDogrulayici()) { }
}

public class KullaniciServisi : Servis<Kullanici>
{
    readonly KullaniciRepository kullanici;
    public KullaniciServisi() : this(new KullaniciRepository()) { }
    KullaniciServisi(KullaniciRepository r) : base(r, new KullaniciDogrulayici()) { kullanici = r; }

    /// <summary>Şifre düz yazı olarak saklanmaz; SHA-256 özeti saklanır.</summary>
    public static string Ozet(string sifre) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("kedi242|" + sifre)));

    const string VarsayilanSifre = "1234";

    public Kullanici AdaGore(string adSoyad) => Listele().FirstOrDefault(k => k.AdSoyad == adSoyad);

    public bool GirisYap(string adSoyad, string sifre)
    {
        var k = AdaGore(adSoyad);
        if (k == null) return false;
        return Ozet(sifre) == (k.SifreOzeti == "" ? Ozet(VarsayilanSifre) : k.SifreOzeti);
    }

    public Sonuc SifreDegistir(string adSoyad, string eski, string yeni)
    {
        if (!GirisYap(adSoyad, eski)) return Sonuc.Hata("Eski şifre yanlış.");
        if (yeni.Length < 4) return Sonuc.Hata("Yeni şifre en az 4 karakter olmalı.");
        kullanici.SifreYaz(AdaGore(adSoyad).Id, Ozet(yeni));
        return Sonuc.Tamam();
    }

    public void SifreSifirla(int id) => kullanici.SifreYaz(id, "");

    public override Sonuc Sil(int id)
    {
        if (Sayi() <= 1) return Sonuc.Hata("Son kullanıcı silinemez; giriş yapacak kimse kalmaz.");
        return base.Sil(id);
    }
}

public class AyarServisi
{
    readonly AyarRepository depo = new();
    public string Tema { get => depo.Al("Tema", "Sarı"); set => depo.Kaydet("Tema", value); }
    public string AktifKullanici { get => depo.Al("Kullanici", ""); set => depo.Kaydet("Kullanici", value); }
}

/// <summary>Zil simgesindeki uyarıları üretir (aşı, ilaç, stok, randevu).</summary>
public class UyariServisi
{
    public List<string> Uret(AsiServisi asi, StokServisi stok, RandevuServisi randevu)
    {
        var l = new List<string>();
        var bugun = DateTime.Today;
        foreach (var a in asi.Gecikmis(90)) l.Add($"GECİKMİŞ AŞI: {a.HastaAd} - {a.AsiAdi} ({a.Tarih:dd.MM.yyyy})");
        foreach (var a in asi.Yaklasan(7)) l.Add($"Bu hafta aşı: {a.HastaAd} - {a.AsiAdi} ({a.Tarih:dd.MM.yyyy})");
        foreach (var u in stok.Listele())
        {
            if (u.SonKullanma is DateTime sk)
            {
                if (sk.Date < bugun) l.Add($"SÜRESİ DOLMUŞ İLAÇ: {u.Urun} ({sk:dd.MM.yyyy})");
                else if (sk.Date <= bugun.AddDays(30)) l.Add($"Süresi yaklaşıyor: {u.Urun} ({sk:dd.MM.yyyy})");
            }
            if (u.Adet <= 5) l.Add($"Stok azalıyor: {u.Urun} ({u.Adet} adet)");
        }
        int bekleyen = randevu.BugunBekleyen();
        if (bekleyen > 0) l.Add($"Bugün bekleyen randevu: {bekleyen}");
        return l;
    }
}

public class RaporServisi
{
    static readonly CultureInfo Tr = new("tr-TR");

    public List<string> Ozet()
    {
        var bugun = DateTime.Today;
        string Tl(decimal d) => d.ToString("N2", Tr) + " ₺";
        var l = new List<string>
        {
            "Toplam hasta: " + Servisler.Hasta.Sayi(),
            "Çip numarası kayıtlı hasta: " + Servisler.Hasta.CipluSayisi(),
            "Kayıtlı sahip: " + Servisler.Sahip.Sayi(),
            "Bugünkü randevu: " + Servisler.Randevu.BugunSayisi(),
            "Toplam muayene: " + Servisler.Muayene.Sayi(),
            "Bu ay muayene: " + Servisler.Muayene.AySayisi(bugun),
            "Bu ay muayene geliri: " + Tl(Servisler.Muayene.AyGeliri(bugun)),
            "Toplam muayene geliri: " + Tl(Servisler.Muayene.ToplamGelir()),
            "",
            "Türlere göre hasta sayısı:"
        };
        foreach (var (tur, adet) in Servisler.Hasta.TureGoreSayilar()) l.Add($"   {tur}: {adet}");
        return l;
    }
}

/// <summary>Formların kullandığı servis örneklerini tek yerde tutar.</summary>
public static class Servisler
{
    public static readonly SahipServisi Sahip = new();
    public static readonly HastaServisi Hasta = new();
    public static readonly RandevuServisi Randevu = new();
    public static readonly MuayeneServisi Muayene = new();
    public static readonly AsiServisi Asi = new();
    public static readonly StokServisi Stok = new();
    public static readonly KullaniciServisi Kullanici = new();
    public static readonly AyarServisi Ayar = new();
    public static readonly UyariServisi Uyari = new();
    public static readonly RaporServisi Rapor = new();
}
