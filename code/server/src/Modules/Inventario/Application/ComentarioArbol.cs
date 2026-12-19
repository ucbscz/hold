namespace UCB_Hold.Server.Modules.Inventario.Application;

public static class ComentarioArbol
{
    public static HashSet<int> Subarbol(IEnumerable<ComentarioRelacion> relaciones, int raizId)
    {
        var respuestas = relaciones
            .Where(relacion => relacion.IdComentarioPadre.HasValue)
            .ToLookup(relacion => relacion.IdComentarioPadre!.Value, relacion => relacion.Id);
        var ids = new HashSet<int> { raizId };
        var pendientes = new Queue<int>([raizId]);

        while (pendientes.TryDequeue(out var id))
            foreach (var respuesta in respuestas[id].Where(ids.Add))
                pendientes.Enqueue(respuesta);

        return ids;
    }
}
