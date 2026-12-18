using Microsoft.Extensions.Options;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Shared.Configuration;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Tests.Helpers;

internal static class TestBranding
{
    public const string InternalCodeLabel = "IMT";
    public const string OrganizationCodeLabel = "UCB";

    public static readonly BrandingSettings Settings = new()
    {
        ProductName = "Plataforma",
        InternalCodeLabel = InternalCodeLabel,
        OrganizationCodeLabel = OrganizationCodeLabel,
    };

    public static readonly DataProtectionSettings DataProtection = new()
    {
        ApplicationName = "Plataforma",
        PayloadMarker = "PLT1",
        TextMarker = "plataforma:v1:",
    };

    public static readonly RegionSettings Region = new()
    {
        Name = "Bolivia",
        TimeZoneId = "America/La_Paz",
        UtcOffsetHours = -4,
    };

    public static RegionClock Clock => new(Options.Create(Region));

    public static HorarioReserva Horario => new(Clock);

    public static EquipmentLabels Labels => new(Options.Create(Settings));

    public static IOptions<DataProtectionSettings> DataProtectionOptions =>
        Options.Create(DataProtection);
}
