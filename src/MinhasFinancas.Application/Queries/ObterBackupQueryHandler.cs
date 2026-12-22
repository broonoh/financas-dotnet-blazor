using MediatR;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.Interfaces;

namespace MinhasFinancas.Application.Queries;

public class ObterBackupQueryHandler : IRequestHandler<ObterBackupQuery, BackupDto>
{
    private readonly IReceitaRepository _receitaRepo;
    private readonly IDespesaRepository _despesaRepo;
    private readonly IDividaRepository _dividaRepo;
    private readonly IDevedorRepository _devedorRepo;
    private readonly ICredorRepository _credorRepo;
    private readonly ICategoriaReceitaRepository _categoriaReceitaRepo;
    private readonly ICategoriaDespesaRepository _categoriaDespesaRepo;
    private readonly IFormaPagamentoRepository _formaPagamentoRepo;

    public ObterBackupQueryHandler(
        IReceitaRepository receitaRepo,
        IDespesaRepository despesaRepo,
        IDividaRepository dividaRepo,
        IDevedorRepository devedorRepo,
        ICredorRepository credorRepo,
        ICategoriaReceitaRepository categoriaReceitaRepo,
        ICategoriaDespesaRepository categoriaDespesaRepo,
        IFormaPagamentoRepository formaPagamentoRepo)
    {
        _receitaRepo = receitaRepo;
        _despesaRepo = despesaRepo;
        _dividaRepo = dividaRepo;
        _devedorRepo = devedorRepo;
        _credorRepo = credorRepo;
        _categoriaReceitaRepo = categoriaReceitaRepo;
        _categoriaDespesaRepo = categoriaDespesaRepo;
        _formaPagamentoRepo = formaPagamentoRepo;
    }

    public async Task<BackupDto> Handle(ObterBackupQuery request, CancellationToken ct)
    {
        var usuarioId = request.UsuarioId;

        var receitas = await _receitaRepo.ListarPorUsuarioAsync(usuarioId, ct);
        var despesasFixas = await _despesaRepo.ListarFixasComParcelasAsync(usuarioId, ct);
        var despesasExtras = await _despesaRepo.ListarExtrasPorUsuarioAsync(usuarioId, ct);
        var dividas = await _dividaRepo.ListarPorUsuarioAsync(usuarioId);
        var devedores = (await _devedorRepo.ListarPorUsuarioAsync(usuarioId, ct)).ToList();
        var credores = (await _credorRepo.ListarPorUsuarioAsync(usuarioId, ct)).ToList();
        var categoriasReceita = await _categoriaReceitaRepo.ListarPorUsuarioAsync(usuarioId, ct);
        var categoriasDespesa = await _categoriaDespesaRepo.ListarPorUsuarioAsync(usuarioId, ct);
        var formasPagamento = await _formaPagamentoRepo.ListarPorUsuarioAsync(usuarioId, ct);

        var nomesCredor = credores.ToDictionary(c => c.Id, c => c.Nome);
        var nomesDevedor = devedores.ToDictionary(d => d.Id, d => d.Nome);
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);

        var receitasDto = receitas.Select(r =>
            new ReceitaDto(r.Id, r.Descricao, r.Valor, r.DataRecebimento, r.Categoria, r.MesReferencia, r.DataCriacao));

        var despesasFixasDto = despesasFixas.Select(d =>
        {
            var parcelas = d.Parcelas.OrderBy(p => p.Numero).Select(p => new ParcelaDto(
                p.Id, p.DespesaId, d.Descricao, p.Numero, d.QuantidadeParcelas,
                p.Valor, p.DataVencimento, p.Paga, p.DataPagamento,
                !p.Paga && p.DataVencimento < hoje,
                !p.Paga && p.DataVencimento >= hoje && p.DataVencimento <= hoje.AddDays(7))).ToList();

            var nomeCredor = d.CredorId is Guid credorId ? nomesCredor.GetValueOrDefault(credorId) : null;

            return new DespesaFixaDto(d.Id, d.Descricao, d.ValorTotal, d.QuantidadeParcelas,
                d.DataCompra, d.DataPrimeiraParcela, d.Categoria, d.FormaPagamento, d.DataCriacao,
                parcelas, d.CredorId, nomeCredor);
        });

        var despesasExtrasDto = despesasExtras.Select(d => new DespesaExtraDto(
            d.Id, d.Descricao, d.ValorTotal, d.DataDespesa, d.Categoria, d.FormaPagamento, d.PagaEm, d.Paga, d.DataCriacao,
            d.CredorId, d.CredorId is Guid credorId ? nomesCredor.GetValueOrDefault(credorId) : null));

        var dividasDto = dividas.Select(d =>
        {
            var parcelas = d.Parcelas.OrderBy(p => p.Numero).Select(p => new ParcelaDividaDto(
                p.Id, p.DividaId, p.Numero, d.QuantidadeParcelas,
                p.Valor, p.DataVencimento, p.Paga, p.DataPagamento,
                !p.Paga && p.DataVencimento < hoje)).ToList();

            var saldoRestante = d.Parcelas.Where(p => !p.Paga).Sum(p => p.Valor);

            return new DividaDto(d.Id, d.DevedorId, nomesDevedor.GetValueOrDefault(d.DevedorId, "Desconhecido"),
                d.Descricao, d.ValorTotal, saldoRestante, d.QuantidadeParcelas,
                d.DataCompra, d.DataPrimeiraParcela, d.Ativa, d.DataCriacao, parcelas);
        });

        var devedoresDto = devedores.Select(d => new DevedorDto(d.Id, d.Nome, d.DataCriacao));
        var credoresDto = credores.Select(c => new CredorDto(c.Id, c.Nome, c.DataCriacao));
        var categoriasReceitaDto = categoriasReceita.Select(c => new CategoriaDto(c.Id, c.Nome, c.DataCriacao));
        var categoriasDespesaDto = categoriasDespesa.Select(c => new CategoriaDto(c.Id, c.Nome, c.DataCriacao));
        var formasPagamentoDto = formasPagamento.Select(f => new FormaPagamentoDto(f.Id, f.Nome, f.DataCriacao));

        return new BackupDto(DateTime.UtcNow, receitasDto, despesasFixasDto, despesasExtrasDto, dividasDto,
            devedoresDto, credoresDto, categoriasReceitaDto, categoriasDespesaDto, formasPagamentoDto);
    }
}
