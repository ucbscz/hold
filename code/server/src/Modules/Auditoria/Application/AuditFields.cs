using System.Reflection;

namespace UCB_Hold.Server.Modules.Auditoria.Application;

internal static class AuditFields
{
    private static readonly HashSet<string> IgnoredProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id",
        "EstadoEliminado",
        "CodigoExterno",
        "EmailVerificacionEnviada",
        "AceptaTerminos",
    };

    private static readonly HashSet<string> ProtectedProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Carnet",
        "CarnetAdministrador",
        "Contrasena",
        "ImagenPerfil",
        "ImagenFrenteCarnet",
        "ImagenAtrasCarnet",
        "ImagenFirma",
        "RefreshToken",
        "IdentidadExternaId",
        "TokenVerificacionHash",
    };

    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CodigoImt"] = "Código interno",
        ["CodigoUcb"] = "Código institucional",
        ["NumeroSerial"] = "Número de serie",
        ["EstadoEquipo"] = "Estado del equipo",
        ["IdAmbiente"] = "Ambiente",
        ["IdProcedencia"] = "Procedencia",
        ["IdGrupoEquipo"] = "Grupo de equipos",
        ["IdGavetero"] = "Gavetero",
        ["CostoReferencia"] = "Costo de referencia",
        ["FechaIngresoEquipo"] = "Fecha de ingreso",
        ["EstadoPrestamo"] = "Estado del préstamo",
        ["CarreraNombre"] = "Carrera",
        ["Bloqueado"] = "Estado de bloqueo",
        ["Observacion"] = "Observación",
        ["ApellidoPaterno"] = "Apellido paterno",
        ["ApellidoMaterno"] = "Apellido materno",
        ["IdCarrera"] = "Carrera",
        ["ImagenPerfil"] = "Foto de perfil",
        ["ImagenFrenteCarnet"] = "Anverso del carnet",
        ["ImagenAtrasCarnet"] = "Reverso del carnet",
        ["ImagenFirma"] = "Firma",
        ["Contrasena"] = "Contraseña",
    };

    public static IEnumerable<PropertyInfo> Visible<T>() =>
        typeof(T)
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(IsVisible);

    public static bool IsProtected(PropertyInfo property) =>
        ProtectedProperties.Contains(property.Name);

    public static string LabelOf(PropertyInfo property) =>
        Labels.GetValueOrDefault(property.Name, SplitName(property.Name));

    private static bool IsVisible(PropertyInfo property) =>
        property.CanRead
        && !IgnoredProperties.Contains(property.Name)
        && !property.Name.StartsWith("Id", StringComparison.OrdinalIgnoreCase);

    private static string SplitName(string value) =>
        string.Concat(value.Select((character, index) =>
            index > 0 && char.IsUpper(character) ? $" {char.ToLowerInvariant(character)}" : character.ToString()));
}
