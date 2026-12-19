namespace UCB_Hold.Server.Modules.Inventario.Application;

public sealed class GrupoEquipoImportacionDto
{
    public string Nombre { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string? UrlImagen { get; set; }
    public string? UrlDataSheet { get; set; }
    public string UrlOrigen { get; set; } = string.Empty;
}
