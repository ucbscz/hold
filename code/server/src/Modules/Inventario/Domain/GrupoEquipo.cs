using System.ComponentModel.DataAnnotations.Schema;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Domain;

public class GrupoEquipo : Entity
{
    private int _cantidad;
    private decimal? _costoPromedio;

    public string Nombre { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public int IdCategoria { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public string UrlImagen { get; set; } = string.Empty;
    public string? UrlDataSheet { get; set; }
    public int Cantidad { get => _cantidad; init => _cantidad = value; }
    public decimal? CostoPromedio { get => _costoPromedio; init => _costoPromedio = value; }
    public int TiempoMaximoPrestamoDias { get; set; } = 7;
    public int? IdCarrera { get; set; }
    public Carrera? Carrera { get; set; }

    [ForeignKey("IdCategoria")]
    public Categoria? Categoria { get; set; }

    public void ActualizarExistencias(int cantidad, double costoTotal)
    {
        _cantidad = cantidad;
        _costoPromedio = cantidad == 0 ? 0 : (decimal)(costoTotal / cantidad);
    }
}
