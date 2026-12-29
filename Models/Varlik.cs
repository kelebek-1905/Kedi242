namespace Kedi242.Models;

/// <summary>Tüm model sınıflarının atası: her kaydın bir Id'si vardır.</summary>
public abstract class Varlik
{
    public int Id { get; set; }
    public Varlik Kopya() => (Varlik)MemberwiseClone();
}
