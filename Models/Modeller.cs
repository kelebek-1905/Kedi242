namespace Kedi242.Models;

public class Sahip : Varlik
{
    public string AdSoyad { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Adres { get; set; } = "";
}

public class Hasta : Varlik
{
    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "Kedi";
    public string Cins { get; set; } = "";
    public string Yas { get; set; } = "";
    public int SahipId { get; set; }
    public string SahipAd { get; set; } = "";   // JOIN ile gelir, kaydedilmez
    public string CipNo { get; set; } = "";
    public string Cinsiyet { get; set; } = "Bilinmiyor";
    public decimal? Kilo { get; set; }
    public string Foto { get; set; } = "";
}

public class Randevu : Varlik
{
    public DateTime Tarih { get; set; } = DateTime.Today;
    public string Saat { get; set; } = "";
    public int HastaId { get; set; }
    public string HastaAd { get; set; } = "";   // JOIN
    public string Tur { get; set; } = "";       // JOIN
    public string SahipAd { get; set; } = "";   // JOIN
    public string Islem { get; set; } = "";
    public string Durum { get; set; } = "Bekliyor";
}

public class Muayene : Varlik
{
    public DateTime Tarih { get; set; } = DateTime.Today;
    public int HastaId { get; set; }
    public string HastaAd { get; set; } = "";   // JOIN
    public string Sikayet { get; set; } = "";
    public string Teshis { get; set; } = "";
    public string Tedavi { get; set; } = "";
    public decimal? Kilo { get; set; }
    public decimal? Ates { get; set; }
    public decimal? Ucret { get; set; }
}

public class Asi : Varlik
{
    public DateTime Tarih { get; set; } = DateTime.Today;
    public int HastaId { get; set; }
    public string HastaAd { get; set; } = "";   // JOIN
    public string AsiAdi { get; set; } = "";
}

public class StokUrunu : Varlik
{
    public string Urun { get; set; } = "";
    public int Adet { get; set; }
    public DateTime? SonKullanma { get; set; }
}

public class Kullanici : Varlik
{
    public string AdSoyad { get; set; } = "";
    public string Gorev { get; set; } = "Veteriner Hekim";
    public string Telefon { get; set; } = "";
    public string SifreOzeti { get; set; } = "";   // SHA-256; boşsa varsayılan şifre 1234
}
