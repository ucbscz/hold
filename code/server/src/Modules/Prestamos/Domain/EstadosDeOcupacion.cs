namespace UCB_Hold.Server.Modules.Prestamos.Domain;

public static class EstadosDeOcupacion
{
    public static readonly EstadoPrestamo[] Bloqueantes =
    [
        EstadoPrestamo.Aprobado,
        EstadoPrestamo.Activo,
        EstadoPrestamo.Atrasado,
    ];
}
