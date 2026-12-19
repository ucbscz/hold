using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;

namespace UCB_Hold.Server.Shared.Security;

public static class DataProtectionConfiguration
{
    public static void Configure(
        IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment
    )
    {
        var section = configuration.GetSection(DataProtectionSettings.SectionName);
        var settings = section.Get<DataProtectionSettings>() ?? new DataProtectionSettings();
        RequireIdentity(settings);
        services.Configure<DataProtectionSettings>(section);

        var builder = services.AddDataProtection().SetApplicationName(settings.ApplicationName);
        if (string.IsNullOrWhiteSpace(settings.KeysPath))
            return;

        builder.PersistKeysToFileSystem(new DirectoryInfo(settings.KeysPath));
        ProtectPersistedKeys(builder, settings, environment);
    }

    private static void ProtectPersistedKeys(
        IDataProtectionBuilder builder,
        DataProtectionSettings settings,
        IWebHostEnvironment environment
    )
    {
        if (string.IsNullOrWhiteSpace(settings.CertificatePath)
            || string.IsNullOrWhiteSpace(settings.CertificatePasswordFile))
        {
            if (environment.IsProduction())
                throw new InvalidOperationException(
                    "A Data Protection certificate and password file are required in production."
                );
            return;
        }

        builder.ProtectKeysWithCertificate(LoadCertificate(settings));
    }

    private static X509Certificate2 LoadCertificate(DataProtectionSettings settings)
    {
        if (!File.Exists(settings.CertificatePath) || !File.Exists(settings.CertificatePasswordFile))
            throw new InvalidOperationException("Data Protection secret files were not found.");

        var password = File.ReadAllText(settings.CertificatePasswordFile).Trim();
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("The Data Protection certificate password is empty.");

        var certificate = new X509Certificate2(
            settings.CertificatePath,
            password,
            X509KeyStorageFlags.EphemeralKeySet
        );
        if (!certificate.HasPrivateKey)
            throw new InvalidOperationException("The Data Protection certificate has no private key.");

        return certificate;
    }

    private static void RequireIdentity(DataProtectionSettings settings)
    {
        if (
            string.IsNullOrWhiteSpace(settings.ApplicationName)
            || string.IsNullOrWhiteSpace(settings.PayloadMarker)
            || string.IsNullOrWhiteSpace(settings.TextMarker)
        )
            throw new InvalidOperationException(
                $"{DataProtectionSettings.SectionName}:{nameof(DataProtectionSettings.ApplicationName)}, {nameof(DataProtectionSettings.PayloadMarker)} and {nameof(DataProtectionSettings.TextMarker)} are required."
            );
    }
}
