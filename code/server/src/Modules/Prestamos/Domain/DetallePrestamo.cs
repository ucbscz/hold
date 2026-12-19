using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Prestamos.Domain;

public class DetallePrestamo : Entity
{
    private EstadoEquipo? _estadoEquipoRetorno;

    public int IdPrestamo { get; set; }
    public int? IdEquipo { get; set; }
    public int IdGrupoEquipo { get; set; }

    public EstadoEquipo? EstadoEquipoRetorno
    {
        get => _estadoEquipoRetorno;
        init => _estadoEquipoRetorno = value;
    }

    public void RegistrarRetorno(EstadoEquipo estado) => _estadoEquipoRetorno = estado;
}
