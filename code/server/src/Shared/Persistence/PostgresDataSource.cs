using Npgsql;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Server.Shared.Persistence;

public static class PostgresDataSource
{
    public static NpgsqlDataSource Create(string? connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.MapEnum<EstadoPrestamo>(PostgresEnumNames.EstadoPrestamo);
        builder.MapEnum<TipoUsuario>(PostgresEnumNames.TipoUsuario);
        builder.MapEnum<EstadoEquipo>(PostgresEnumNames.EstadoEquipo);
        return builder.Build();
    }
}
