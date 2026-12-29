using System.Text.RegularExpressions;
using Kedi242.Models;

namespace Kedi242.Validators;

/// <summary>Validator katmanı: yalnızca girdinin biçimini ve boş olup olmadığını denetler.
/// Veritabanına bakmaz (o iş Service katmanındadır).</summary>
public interface IDogrulayici<T>
{
    List<string> Dogrula(T kayit);
}

public class SahipDogrulayici : IDogrulayici<Sahip>
{
    public List<string> Dogrula(Sahip k)
    {
        var h = new List<string>();
        if (string.IsNullOrWhiteSpace(k.AdSoyad)) h.Add("Ad Soyad boş olamaz.");
        if (k.AdSoyad.Length > 100) h.Add("Ad Soyad en fazla 100 karakter olabilir.");
        if (k.Telefon != "" && !Regex.IsMatch(k.Telefon, @"^[0-9 +()\-]{7,20}$"))
            h.Add("Telefon yalnızca rakam, boşluk, +, ( ) ve - içerebilir (7-20 karakter).");
        return h;
    }
}

public class HastaDogrulayici : IDogrulayici<Hasta>
{
    public List<string> Dogrula(Hasta k)
    {
        var h = new List<string>();
        if (string.IsNullOrWhiteSpace(k.Ad)) h.Add("Hayvanın adı boş olamaz.");
        if (string.IsNullOrWhiteSpace(k.Tur)) h.Add("Tür boş olamaz.");
        if (k.SahipId <= 0) h.Add("Sahibi seçmelisiniz.");
        if (k.CipNo != "" && !Regex.IsMatch(k.CipNo, @"^\d{9,15}$"))
            h.Add("Çip numarası 9-15 haneli rakamlardan oluşmalı (standart: 15 hane).");
        if (k.Kilo is < 0 or > 2000) h.Add("Kilo geçerli bir sayı olmalı.");
        return h;
    }
}

public class RandevuDogrulayici : IDogrulayici<Randevu>
{
    public List<string> Dogrula(Randevu k)
    {
        var h = new List<string>();
        if (k.HastaId <= 0) h.Add("Hayvanı seçmelisiniz.");
        if (!TimeOnly.TryParseExact(k.Saat ?? "", "HH:mm", out _)) h.Add("Saat 14:30 biçiminde olmalı.");
        if (string.IsNullOrWhiteSpace(k.Islem)) h.Add("İşlem boş olamaz.");
        return h;
    }
}

public class MuayeneDogrulayici : IDogrulayici<Muayene>
{
    public List<string> Dogrula(Muayene k)
    {
        var h = new List<string>();
        if (k.HastaId <= 0) h.Add("Hayvanı seçmelisiniz.");
        if (k.Kilo is < 0 or > 2000) h.Add("Kilo geçerli bir sayı olmalı.");
        if (k.Ates is < 30 or > 45) h.Add("Ateş 30-45 °C arasında olmalı.");
        if (k.Ucret is < 0) h.Add("Ücret eksi olamaz.");
        return h;
    }
}

public class AsiDogrulayici : IDogrulayici<Asi>
{
    public List<string> Dogrula(Asi k)
    {
        var h = new List<string>();
        if (k.HastaId <= 0) h.Add("Hayvanı seçmelisiniz.");
        if (string.IsNullOrWhiteSpace(k.AsiAdi)) h.Add("Aşı adı boş olamaz.");
        return h;
    }
}

public class StokDogrulayici : IDogrulayici<StokUrunu>
{
    public List<string> Dogrula(StokUrunu k)
    {
        var h = new List<string>();
        if (string.IsNullOrWhiteSpace(k.Urun)) h.Add("Ürün adı boş olamaz.");
        if (k.Adet < 0) h.Add("Adet eksi olamaz.");
        return h;
    }
}

public class KullaniciDogrulayici : IDogrulayici<Kullanici>
{
    public List<string> Dogrula(Kullanici k)
    {
        var h = new List<string>();
        if (string.IsNullOrWhiteSpace(k.AdSoyad)) h.Add("Ad Soyad boş olamaz.");
        if (string.IsNullOrWhiteSpace(k.Gorev)) h.Add("Görev boş olamaz.");
        return h;
    }
}
