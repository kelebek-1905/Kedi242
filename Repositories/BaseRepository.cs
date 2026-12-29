using Kedi242.Data;
using Kedi242.Models;
using MySqlConnector;

namespace Kedi242.Repositories;

public interface IRepository<T> where T : Varlik
{
    List<T> TumunuGetir();
    T GetirId(int id);
    int Ekle(T kayit);
    void Guncelle(T kayit);
    void Sil(int id);
    int Say();
}

/// <summary>Ekleme, güncelleme, silme ve listeleme işlerini tek yerde toplar.
/// Her tablonun alt sınıfı sadece SQL cümlelerini ve satır eşlemesini verir.</summary>
public abstract class BaseRepository<T> : IRepository<T> where T : Varlik, new()
{
    protected abstract string Tablo { get; }
    protected abstract string SecSql { get; }                    // SELECT ... FROM ... (JOIN'li olabilir)
    protected virtual string KimlikSutunu => "Id";
    protected abstract string Siralama { get; }
    protected abstract string EkleSql { get; }
    protected abstract string GuncelleSql { get; }               // WHERE Id=@Id içermeli
    protected abstract T Esle(MySqlDataReader r);
    protected abstract (string, object)[] Parametreler(T k);

    public List<T> TumunuGetir() => Veritabani.Liste(SecSql + " ORDER BY " + Siralama, Esle);

    public T GetirId(int id) =>
        Veritabani.Liste(SecSql + " WHERE " + KimlikSutunu + "=@Id", Esle, ("@Id", id)).FirstOrDefault();

    public int Ekle(T k)
    {
        using var c = Veritabani.Ac();
        using var cmd = Veritabani.Komut(c, EkleSql, Parametreler(k));
        cmd.ExecuteNonQuery();
        k.Id = (int)cmd.LastInsertedId;
        return k.Id;
    }

    public void Guncelle(T k)
    {
        var p = Parametreler(k).Append(("@Id", (object)k.Id)).ToArray();
        Veritabani.Calistir(GuncelleSql, p);
    }

    public void Sil(int id) => Veritabani.Calistir($"DELETE FROM {Tablo} WHERE Id=@Id", ("@Id", id));

    public int Say() => Veritabani.Tek<int>($"SELECT COUNT(*) FROM {Tablo}");
}
