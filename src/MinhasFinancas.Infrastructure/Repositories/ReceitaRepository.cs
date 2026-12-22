using Microsoft.EntityFrameworkCore;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Infrastructure.Data;

namespace MinhasFinancas.Infrastructure.Repositories;

public class ReceitaRepository : IReceitaRepository
{
    private readonly AppDbContext _context;

    public ReceitaRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Receita?> ObterPorIdAsync(Guid id, Guid usuarioId, CancellationToken ct = default)
        => _context.Receitas.FirstOrDefaultAsync(r => r.Id == id && r.UsuarioId == usuarioId, ct);

    public async Task<IEnumerable<Receita>> ListarPorUsuarioMesAsync(Guid usuarioId, int ano, int mes, CancellationToken ct = default)
        => await _context.Receitas
            .AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.MesReferencia.Year == ano && r.MesReferencia.Month == mes)
            .OrderBy(r => r.DataRecebimento)
            .ToListAsync(ct);

    public async Task<IEnumerable<Receita>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await _context.Receitas
            .AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId)
            .OrderByDescending(r => r.DataRecebimento)
            .ToListAsync(ct);

    public async Task<Dictionary<(int Ano, int Mes), decimal>> ObterTotaisPorMesAsync(Guid usuarioId, DateOnly inicio, DateOnly fim, CancellationToken ct = default)
    {
        var grupos = await _context.Receitas
            .AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.MesReferencia >= inicio && r.MesReferencia <= fim)
            .GroupBy(r => new { r.MesReferencia.Year, r.MesReferencia.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(r => r.Valor) })
            .ToListAsync(ct);
        return grupos.ToDictionary(g => (g.Year, g.Month), g => g.Total);
    }

    public Task AdicionarAsync(Receita receita, CancellationToken ct = default)
        => _context.Receitas.AddAsync(receita, ct).AsTask();

    public void Atualizar(Receita receita)
        => _context.Receitas.Update(receita);

    public void Remover(Receita receita)
        => _context.Receitas.Remove(receita);
}
