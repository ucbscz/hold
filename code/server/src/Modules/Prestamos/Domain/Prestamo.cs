using UCB_Hold.Server.Modules.Prestamos.Domain.State;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Prestamos.Domain;

public class Prestamo : Entity
{
    private const int MaxObservacion = 1024;

    private DateTime _fechaSolicitud;
    private DateTime _fechaPrestamoEsperada;
    private DateTime? _fechaPrestamo;
    private DateTime _fechaDevolucionEsperada;
    private DateTime? _fechaDevolucion;
    private EstadoPrestamo _estadoPrestamo;
    private string? _observacion;
    private string? _motivoRechazo;
    private string? _autorizadoPor;
    private string? _entregadoPor;

    public DateTime FechaSolicitud { get => _fechaSolicitud; init => _fechaSolicitud = value; }
    public DateTime FechaPrestamoEsperada { get => _fechaPrestamoEsperada; init => _fechaPrestamoEsperada = value; }
    public DateTime? FechaPrestamo { get => _fechaPrestamo; init => _fechaPrestamo = value; }
    public DateTime FechaDevolucionEsperada { get => _fechaDevolucionEsperada; init => _fechaDevolucionEsperada = value; }
    public DateTime? FechaDevolucion { get => _fechaDevolucion; init => _fechaDevolucion = value; }
    public string? Carnet { get; set; } = string.Empty;
    public EstadoPrestamo EstadoPrestamo { get => _estadoPrestamo; init => _estadoPrestamo = value; }
    public string? Observacion { get => _observacion; init => _observacion = value; }
    public string? MotivoRechazo { get => _motivoRechazo; init => _motivoRechazo = value; }
    public string? AutorizadoPor { get => _autorizadoPor; init => _autorizadoPor = value; }
    public string? EntregadoPor { get => _entregadoPor; init => _entregadoPor = value; }
    public int? IdContrato { get; set; }
    public bool RecordatorioEnviado { get; init; }
    public string DestinoPrestamo { get; set; } = DestinoUso.Universidad;
    public int? IdCarrera { get; set; }
    public string? NombreMateria { get; set; }
    public bool Guardado { get; set; }

    public Usuario? Usuario { get; set; }
    public Contrato? Contrato { get; set; }
    public Carrera? Carrera { get; set; }

    private static string? ObservacionInvalida(string? observacion) =>
        observacion?.Length > MaxObservacion
            ? $"La observación no puede superar {MaxObservacion} caracteres"
            : null;

    public void IniciarSolicitud(DateTime solicitud, DateTime? prestamo, DateTime inicio, DateTime fin)
    {
        _fechaSolicitud = solicitud;
        _fechaPrestamo = prestamo ?? inicio;
        _fechaPrestamoEsperada = inicio;
        _fechaDevolucionEsperada = fin;
        _estadoPrestamo = EstadoPrestamo.Pendiente;
        _autorizadoPor = null;
        _entregadoPor = null;
        _motivoRechazo = null;
        _fechaDevolucion = null;
    }

    public string? Anotar(string? observacion)
    {
        if (ObservacionInvalida(observacion) is { } error)
            return error;

        _observacion = observacion?.Trim();
        return null;
    }

    public string? RechazoDeTransicion(EstadoPrestamo destino, string? observacion, DateTime ahora)
    {
        if (destino == EstadoPrestamo.Rechazado && string.IsNullOrWhiteSpace(observacion))
            return "Indica el motivo del rechazo";

        if (ObservacionInvalida(observacion) is { } error)
            return error;

        if (!PrestamoState.CanTransition(_estadoPrestamo, destino))
            return TransicionNoPermitida(destino);

        return destino == EstadoPrestamo.Aprobado && _fechaPrestamoEsperada <= ahora
            ? "No se puede aprobar una reserva cuyo horario de inicio ya venció"
            : null;
    }

    public void Transicionar(EstadoPrestamo destino, string actor, string? observacion, DateTime ahora)
    {
        if (destino != _estadoPrestamo && !PrestamoState.CanTransition(_estadoPrestamo, destino))
            throw new InvalidOperationException(TransicionNoPermitida(destino));

        _estadoPrestamo = destino;
        RegistrarGestion(destino, actor, observacion, ahora);
    }

    public void DarDeBaja()
    {
        _estadoPrestamo = EstadoPrestamo.Cancelado;
        Eliminar();
    }

    private string TransicionNoPermitida(EstadoPrestamo destino) =>
        $"Transición '{PrestamoState.ToText(_estadoPrestamo)}' → '{PrestamoState.ToText(destino)}' no permitida";

    private void RegistrarGestion(EstadoPrestamo destino, string actor, string? observacion, DateTime ahora)
    {
        if (destino == EstadoPrestamo.Aprobado)
            _autorizadoPor = actor;
        if (destino == EstadoPrestamo.Activo)
            _entregadoPor = actor;
        if (destino == EstadoPrestamo.Rechazado)
            _motivoRechazo = observacion!.Trim();
        if (observacion != null)
            _observacion = observacion;
        if (destino == EstadoPrestamo.Finalizado)
            _fechaDevolucion = ahora;
    }
}
