using Microsoft.EntityFrameworkCore;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Infrastructure.Data;

namespace MinhasFinancas.Infrastructure.Repositories;

public class ParcelaRepository : IParcelaRepository
{
    private readonly AppDbContext _context;

    public ParcelaRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Parcela?> ObterPorIdAsync(Guid id, CancellationToken ct = default)
        => _context.Parcelas.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IEnumerable<Parcela>> ListarPorDespesaAsync(Guid despesaId, CancellationToken ct = default)
        => await _context.Parcelas
            .AsNoTracking()
            .Where(p => p.DespesaId == despesaId)
            .OrderBy(p => p.Numero)
            .ToListAsync(ct);

    public async Task<IEnumerable<Parcela>> ListarPorUsuarioMesAsync(Guid usuarioId, int ano, int mes, CancellationToken ct = default)
        => await _context.Parcelas
            .AsNoTracking()
            .Where(p => p.DataVencimento.Year == ano
                     && p.DataVencimento.Month == mes
                     && _context.Despesas.Any(d => d.Id == p.DespesaId && d.UsuarioId == usuarioId))
            .OrderBy(p => p.DataVencimento)
            .ToListAsync(ct);

    public Task<decimal> SomarParcelasMesAsync(Guid usuarioId, int ano, int mes, CancellationToken ct = default)
        => _context.Parcelas
            .Where(p => p.DataVencimento.Year == ano
                     && p.DataVencimento.Month == mes
                     && _context.Despesas.Any(d => d.Id == p.DespesaId && d.UsuarioId == usuarioId))
            .SumAsync(p => p.Valor, ct);

    public async Task<Dictionary<(int Ano, int Mes), decimal>> ObterTotaisPorMesAsync(Guid usuarioId, DateOnly inicio, DateOnly fim, CancellationToken ct = default)
    {
        var chaveInicio = inicio.Year * 100 + inicio.Month;
        var chaveFim = fim.Year * 100 + fim.Month;

        var grupos = await _context.Parcelas
            .AsNoTracking()
            .Where(p => p.DataVencimento.Year * 100 + p.DataVencimento.Month >= chaveInicio
                     && p.DataVencimento.Year * 100 + p.DataVencimento.Month <= chaveFim
                     && _context.Despesas.Any(d => d.Id == p.DespesaId && d.UsuarioId == usuarioId))
            .GroupBy(p => new { p.DataVencimento.Year, p.DataVencimento.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(p => p.Valor) })
            .ToListAsync(ct);
        return grupos.ToDictionary(g => (g.Year, g.Month), g => g.Total);
    }

    public void Atualizar(Parcela parcela)
        => _context.Parcelas.Update(parcela);
}
