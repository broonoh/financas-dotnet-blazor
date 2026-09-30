using MinhasFinancas.Domain.Interfaces;

namespace MinhasFinancas.Infrastructure.Data;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// No app MAUI local, o AppDbContext é resolvido como Scoped a partir do provedor raiz
    /// (não há um escopo por operação como em um pipeline HTTP), então na prática uma única
    /// instância vive pela sessão inteira do app, acumulando entidades rastreadas a cada
    /// consulta feita nas várias telas. Isso pode levar o ChangeTracker a reenviar, num
    /// SaveChanges posterior, alterações de entidades que não têm relação com a operação
    /// atual — inclusive falhas de escrita (DbUpdateException) sem relação aparente com o que
    /// o usuário estava fazendo. Limpar o tracker após cada commit bem-sucedido evita esse
    /// acúmulo, já que cada repositório recarrega o que precisa a cada operação.
    /// </summary>
    public async Task<int> CommitAsync(CancellationToken ct = default)
    {
        var linhasAfetadas = await _context.SaveChangesAsync(ct);
        _context.ChangeTracker.Clear();
        return linhasAfetadas;
    }
}
