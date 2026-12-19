namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed record ConsultaPrestamos(
    string? Carnet,
    string? Estado,
    bool? Guardado,
    int Pagina,
    int TamanoPagina
)
{
    public const int MaxPageSize = 500;
}
