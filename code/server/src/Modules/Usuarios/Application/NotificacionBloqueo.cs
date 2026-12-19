using UCB_Hold.Server.Modules.Notificaciones.Application;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed record NotificacionBloqueo(TipoNotificacion Tipo, string Titulo, string Contenido, string Motivo)
{
    private const string Contacto = "Contacta con un administrador para revisar tu caso.";

    private static readonly NotificacionBloqueo Desbloqueo = new(
        TipoNotificacion.UsuarioDesbloqueado,
        "Cuenta desbloqueada para reservas",
        "Tu cuenta fue desbloqueada. Ya puedes realizar nuevas reservas.",
        "Desbloqueo administrativo de la cuenta."
    );

    public static NotificacionBloqueo Para(bool bloqueado, string? motivo) =>
        bloqueado ? Bloqueo(motivo) : Desbloqueo;

    private static NotificacionBloqueo Bloqueo(string? motivo) =>
        new(
            TipoNotificacion.UsuarioBloqueado,
            "Cuenta bloqueada para reservas",
            string.IsNullOrWhiteSpace(motivo)
                ? $"Tu cuenta fue bloqueada para nuevas reservas. {Contacto}"
                : $"{motivo}. {Contacto}",
            motivo ?? "Bloqueo administrativo para nuevas reservas."
        );
}
