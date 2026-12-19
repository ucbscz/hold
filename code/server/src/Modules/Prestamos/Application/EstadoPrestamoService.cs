using UCB_Hold.Server.Modules.Configuracion.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public class EstadoPrestamoService
{
    private readonly IConfiguracionProvider _configuracion;
    private readonly PrestamosAtrasados _atrasados;
    private readonly PrestamosVencidos _vencidos;
    private readonly RecordatoriosDevolucion _recordatorios;
    private readonly AvisoDisponibilidadService _avisos;

    public EstadoPrestamoService(
        IConfiguracionProvider configuracion,
        PrestamosAtrasados atrasados,
        PrestamosVencidos vencidos,
        RecordatoriosDevolucion recordatorios,
        AvisoDisponibilidadService avisos
    )
    {
        _configuracion = configuracion;
        _atrasados = atrasados;
        _vencidos = vencidos;
        _recordatorios = recordatorios;
        _avisos = avisos;
    }

    public async Task Execute(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var config = await _configuracion.GetConfiguracion(cancellationToken);

        await _atrasados.Procesar(now, config.MinutosGraciaAtraso, cancellationToken);
        await _vencidos.Procesar(now, cancellationToken);
        await _recordatorios.Procesar(now, config.TiempoRecordatorioPrevioMinutos, cancellationToken);
        await _avisos.NotifyAvailable(config, cancellationToken);
    }
}
