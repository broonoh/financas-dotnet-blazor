using MediatR;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.Interfaces;

namespace MinhasFinancas.Application.Queries;

public class ObterDashboardQueryHandler : IRequestHandler<ObterDashboardQuery, DashboardDto>
{
    private readonly IReceitaRepository _receitaRepo;
    private readonly IParcelaRepository _parcelaRepo;
    private readonly IDespesaRepository _despesaRepo;

    public ObterDashboardQueryHandler(
        IReceitaRepository receitaRepo,
        IParcelaRepository parcelaRepo,
        IDespesaRepository despesaRepo)
    {
        _receitaRepo = receitaRepo;
        _parcelaRepo = parcelaRepo;
        _despesaRepo = despesaRepo;
    }

    public async Task<DashboardDto> Handle(ObterDashboardQuery request, CancellationToken cancellationToken)
    {
        var totalReceitas = (await _receitaRepo.ListarPorUsuarioMesAsync(request.UsuarioId, request.Ano, request.Mes, cancellationToken))
            .Sum(r => r.Valor);

        var totalParcelas = await _parcelaRepo.SomarParcelasMesAsync(request.UsuarioId, request.Ano, request.Mes, cancellationToken);
        var despesasExtra = await _despesaRepo.ListarExtrasDoMesAsync(request.UsuarioId, request.Ano, request.Mes, cancellationToken);
        var totalExtras = despesasExtra.Sum(d => d.ValorTotal);
        var totalDespesas = totalParcelas + totalExtras;

        var saldo = totalReceitas - totalDespesas;

        // Evolução 12 meses (últimos 12 meses). Antes eram 3 consultas por mês (36 ao todo) rodando
        // em sequência — agora cada fonte é agregada numa única consulta para toda a janela, e o
        // resultado é indexado em memória por (ano, mês). Isso é o que mais pesava na lentidão ao
        // abrir/reabrir o Dashboard, já que ele recarrega tudo a cada vez que a aba é exibida.
        var inicioJanela = new DateOnly(request.Ano, request.Mes, 1).AddMonths(-11);
        var fimJanela = new DateOnly(request.Ano, request.Mes, 1);

        var receitasPorMes = await _receitaRepo.ObterTotaisPorMesAsync(request.UsuarioId, inicioJanela, fimJanela, cancellationToken);
        var parcelasPorMes = await _parcelaRepo.ObterTotaisPorMesAsync(request.UsuarioId, inicioJanela, fimJanela, cancellationToken);
        var extrasPorMes = await _despesaRepo.ObterTotaisExtrasPorMesAsync(request.UsuarioId, inicioJanela, fimJanela, cancellationToken);

        var evolucao = new List<DadosMensaisDto>();
        for (int i = 11; i >= 0; i--)
        {
            var data = fimJanela.AddMonths(-i);
            var chave = (data.Year, data.Month);
            var receitasMes = receitasPorMes.GetValueOrDefault(chave);
            var despesasMes = parcelasPorMes.GetValueOrDefault(chave) + extrasPorMes.GetValueOrDefault(chave);

            evolucao.Add(new DadosMensaisDto(
                data.ToString("MMM/yy"),
                receitasMes,
                despesasMes,
                receitasMes - despesasMes));
        }

        // Distribuição por categoria do mês atual
        var parcelasMesAtual = await _parcelaRepo.ListarPorUsuarioMesAsync(request.UsuarioId, request.Ano, request.Mes, cancellationToken);
        var distribuicao = parcelasMesAtual
            .GroupBy(p => "Fixas")
            .Select(g => new CategoriaValorDto(g.Key, g.Sum(p => p.Valor), totalDespesas > 0 ? g.Sum(p => p.Valor) / totalDespesas * 100 : 0))
            .ToList();

        if (totalExtras > 0)
            distribuicao.Add(new CategoriaValorDto("Extras", totalExtras, totalDespesas > 0 ? totalExtras / totalDespesas * 100 : 0));

        // Comparativo 6 meses
        var comparativo = evolucao.TakeLast(6).ToList();

        // Projeção: média de despesas dos últimos 3 meses
        var projecao = evolucao.TakeLast(3).Average(e => e.Despesas);

        return new DashboardDto(saldo, totalReceitas, totalDespesas, projecao, evolucao, distribuicao, comparativo);
    }
}
