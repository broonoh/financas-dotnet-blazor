using Microsoft.EntityFrameworkCore;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Infrastructure.Data;

namespace MinhasFinancas.Infrastructure.Repositories;

public class DespesaRepository : IDespesaRepository
{
    private readonly AppDbContext _context;

    public DespesaRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<DespesaFixa?> ObterDespesaFixaPorIdAsync(Guid id, Guid usuarioId, CancellationToken ct = default)
        => _context.DespesasFixas
            .Include(d => d.Parcelas)
            .FirstOrDefaultAsync(d => d.Id == id && d.UsuarioId == usuarioId, ct);

    public Task<DespesaExtra?> ObterDespesaExtraPorIdAsync(Guid id, Guid usuarioId, CancellationToken ct = default)
        => _context.DespesasExtras.FirstOrDefaultAsync(d => d.Id == id && d.UsuarioId == usuarioId, ct);

    public async Task<IEnumerable<DespesaFixa>> ListarFixasPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await _context.DespesasFixas
            .AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId)
            .OrderByDescending(d => d.DataCriacao)
            .ToListAsync(ct);

    public async Task<IEnumerable<DespesaFixa>> ListarFixasComParcelasAsync(Guid usuarioId, CancellationToken ct = default)
        => await _context.DespesasFixas
            .AsNoTracking()
            .Include(d => d.Parcelas)
            .Where(d => d.UsuarioId == usuarioId)
            .OrderByDescending(d => d.DataCriacao)
            .ToListAsync(ct);

    public async Task<IEnumerable<DespesaExtra>> ListarExtrasPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
        => await _context.DespesasExtras
            .AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId)
            .OrderByDescending(d => d.DataDespesa)
            .ToListAsync(ct);

    public async Task<IEnumerable<DespesaExtra>> ListarExtrasDoMesAsync(Guid usuarioId, int ano, int mes, CancellationToken ct = default)
        => await _context.DespesasExtras
            .AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId &&
                (d.PagaEm != null
                    ? d.PagaEm.Value.Year == ano && d.PagaEm.Value.Month == mes
                    : d.DataDespesa.Year == ano && d.DataDespesa.Month == mes))
            .ToListAsync(ct);

    public async Task<Dictionary<(int Ano, int Mes), decimal>> ObterTotaisExtrasPorMesAsync(Guid usuarioId, DateOnly inicio, DateOnly fim, CancellationToken ct = default)
    {
        // Mesma regra de "mês de competência" usada em ListarExtrasDoMesAsync: uma despesa paga
        // conta no mês em que foi paga (PagaEm); se ainda não foi paga, conta no mês da compra.
        // Comparação via "Ano*100+Mes" (em vez de reconstruir um DateOnly) para garantir que o
        // provider SQL (SQLite no app, Npgsql na API) traduza a consulta sem cair em memória.
        var chaveInicio = inicio.Year * 100 + inicio.Month;
        var chaveFim = fim.Year * 100 + fim.Month;

        var grupos = await _context.DespesasExtras
            .AsNoTracking()
            .Where(d => d.UsuarioId == usuarioId)
            .Select(d => new
            {
                Ano = d.PagaEm != null ? d.PagaEm.Value.Year : d.DataDespesa.Year,
                Mes = d.PagaEm != null ? d.PagaEm.Value.Month : d.DataDespesa.Month,
                d.ValorTotal
            })
            .Where(d => d.Ano * 100 + d.Mes >= chaveInicio && d.Ano * 100 + d.Mes <= chaveFim)
            .GroupBy(d => new { d.Ano, d.Mes })
            .Select(g => new { g.Key.Ano, g.Key.Mes, Total = g.Sum(d => d.ValorTotal) })
            .ToListAsync(ct);
        return grupos.ToDictionary(g => (g.Ano, g.Mes), g => g.Total);
    }

    public Task AdicionarFixaAsync(DespesaFixa despesa, CancellationToken ct = default)
        => _context.DespesasFixas.AddAsync(despesa, ct).AsTask();

    public Task AdicionarExtraAsync(DespesaExtra despesa, CancellationToken ct = default)
        => _context.DespesasExtras.AddAsync(despesa, ct).AsTask();

    public async Task AtualizarFixaAsync(DespesaFixa despesa, CancellationToken ct = default)
    {
        // Carrega as parcelas antigas direto do banco (evita conflitos com o
        // cache .Local após GerarParcelas() ter feito _parcelas.Clear())
        var antigas = await _context.Parcelas
            .Where(p => p.DespesaId == despesa.Id)
            .ToListAsync(ct);
        _context.Parcelas.RemoveRange(antigas);

        // Novas parcelas geradas por GerarParcelas() — todas Detached
        foreach (var p in despesa.Parcelas)
            _context.Parcelas.Add(p);

        // Marca a despesa como modificada para gerar o UPDATE
        _context.Entry(despesa).State = EntityState.Modified;
    }

    public void AtualizarExtra(DespesaExtra despesa)
        => _context.DespesasExtras.Update(despesa);

    public void Remover(Despesa despesa)
        => _context.Despesas.Remove(despesa);

    public Task<bool> ExisteDespesaParaCredorAsync(Guid credorId, CancellationToken ct = default)
        => _context.Despesas.AnyAsync(d => d.CredorId == credorId, ct);
}
