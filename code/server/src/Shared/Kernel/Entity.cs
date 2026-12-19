namespace UCB_Hold.Server.Shared.Kernel;

public abstract class Entity
{
    private bool _estadoEliminado;

    public int Id { get; set; }

    public bool EstadoEliminado
    {
        get => _estadoEliminado;
        init => _estadoEliminado = value;
    }

    public void Eliminar() => _estadoEliminado = true;

    public void Restaurar() => _estadoEliminado = false;
}
