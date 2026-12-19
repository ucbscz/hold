using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace UCB_Hold.Server.Shared.Persistence;

internal static class CamposEditables
{
    public static void Copiar(EntityEntry destino, object origen)
    {
        foreach (var propiedad in destino.Properties.Where(propiedad => EsEditable(propiedad.Metadata)))
            propiedad.CurrentValue = propiedad.Metadata.PropertyInfo!.GetValue(origen);
    }

    private static bool EsEditable(IProperty propiedad) =>
        propiedad.PropertyInfo?.SetMethod is { IsPublic: true } setter && !EsInit(setter);

    private static bool EsInit(MethodInfo setter) =>
        setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));
}
