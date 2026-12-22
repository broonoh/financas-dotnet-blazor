using MediatR;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;

namespace MinhasFinancas.Application.Commands.Backup;

public class RestaurarBackupCommandHandler : IRequestHandler<RestaurarBackupCommand, RestaurarBackupResultadoDto>
{
    private readonly IReceitaRepository _receitaRepo;
    private readonly IDespesaRepository _despesaRepo;
    private readonly IDividaRepository _dividaRepo;
    private readonly IDevedorRepository _devedorRepo;
    private readonly ICredorRepository _credorRepo;
    private readonly ICategoriaReceitaRepository _categoriaReceitaRepo;
    private readonly ICategoriaDespesaRepository _categoriaDespesaRepo;
    private readonly IFormaPagamentoRepository _formaPagamentoRepo;
    private readonly IUnitOfWork _uow;

    public RestaurarBackupCommandHandler(
        IReceitaRepository receitaRepo,
        IDespesaRepository despesaRepo,
        IDividaRepository dividaRepo,
        IDevedorRepository devedorRepo,
        ICredorRepository credorRepo,
        ICategoriaReceitaRepository categoriaReceitaRepo,
        ICategoriaDespesaRepository categoriaDespesaRepo,
        IFormaPagamentoRepository formaPagamentoRepo,
        IUnitOfWork uow)
    {
        _receitaRepo = receitaRepo;
        _despesaRepo = despesaRepo;
        _dividaRepo = dividaRepo;
        _devedorRepo = devedorRepo;
        _credorRepo = credorRepo;
        _categoriaReceitaRepo = categoriaReceitaRepo;
        _categoriaDespesaRepo = categoriaDespesaRepo;
        _formaPagamentoRepo = formaPagamentoRepo;
        _uow = uow;
    }

    public async Task<RestaurarBackupResultadoDto> Handle(RestaurarBackupCommand request, CancellationToken ct)
    {
        var usuarioId = request.UsuarioId;
        var backup = request.Backup;

        // Fase 1: apaga tudo que o usuário tem hoje. Despesas e dívidas primeiro (restringem
        // Credor/Devedor por FK), depois os cadastros. Parcelas/ParcelasDivida são removidas
        // em cascata pelo banco ao excluir a despesa/dívida pai.
        foreach (var d in await _despesaRepo.ListarFixasPorUsuarioAsync(usuarioId, ct))
            _despesaRepo.Remover(d);
        foreach (var d in await _despesaRepo.ListarExtrasPorUsuarioAsync(usuarioId, ct))
            _despesaRepo.Remover(d);
        foreach (var d in await _dividaRepo.ListarPorUsuarioAsync(usuarioId))
            _dividaRepo.Remover(d);
        foreach (var r in await _receitaRepo.ListarPorUsuarioAsync(usuarioId, ct))
            _receitaRepo.Remover(r);
        foreach (var d in await _devedorRepo.ListarPorUsuarioAsync(usuarioId, ct))
            _devedorRepo.Remover(d);
        foreach (var c in await _credorRepo.ListarPorUsuarioAsync(usuarioId, ct))
            _credorRepo.Remover(c);
        foreach (var c in await _categoriaReceitaRepo.ListarPorUsuarioAsync(usuarioId, ct))
            _categoriaReceitaRepo.Remover(c);
        foreach (var c in await _categoriaDespesaRepo.ListarPorUsuarioAsync(usuarioId, ct))
            _categoriaDespesaRepo.Remover(c);
        foreach (var f in await _formaPagamentoRepo.ListarPorUsuarioAsync(usuarioId, ct))
            _formaPagamentoRepo.Remover(f);

        await _uow.CommitAsync(ct);

        // Fase 2: recria tudo a partir do backup, com Ids NOVOS (os ids do arquivo são únicos
        // globalmente no banco, não por usuário — reaproveitá-los faria o restore colidir
        // sempre que o mesmo backup já tiver sido restaurado em qualquer outra conta).
        // Devedor/Credor precisam de um mapa id-antigo -> id-novo, pois são referenciados por
        // Dívida/Despesa; Despesa/Dívida geram o próprio novo id antes das parcelas aninhadas,
        // então não precisam de mapa (a referência nunca sai do laço).
        var total = 0;
        var devedorIdMap = new Dictionary<Guid, Guid>();
        var credorIdMap = new Dictionary<Guid, Guid>();

        foreach (var dto in backup.Devedores)
        {
            var novoId = Guid.NewGuid();
            devedorIdMap[dto.Id] = novoId;
            await _devedorRepo.AdicionarAsync(Devedor.Reconstruir(novoId, usuarioId, dto.Nome, dto.DataCriacao), ct);
            total++;
        }

        foreach (var dto in backup.Credores)
        {
            var novoId = Guid.NewGuid();
            credorIdMap[dto.Id] = novoId;
            await _credorRepo.AdicionarAsync(Credor.Reconstruir(novoId, usuarioId, dto.Nome, dto.DataCriacao), ct);
            total++;
        }

        foreach (var dto in backup.CategoriasReceita)
        {
            await _categoriaReceitaRepo.AdicionarAsync(CategoriaReceita.Reconstruir(Guid.NewGuid(), usuarioId, dto.Nome, dto.DataCriacao), ct);
            total++;
        }

        foreach (var dto in backup.CategoriasDespesa)
        {
            await _categoriaDespesaRepo.AdicionarAsync(CategoriaDespesa.Reconstruir(Guid.NewGuid(), usuarioId, dto.Nome, dto.DataCriacao), ct);
            total++;
        }

        foreach (var dto in backup.FormasPagamento)
        {
            await _formaPagamentoRepo.AdicionarAsync(FormaPagamento.Reconstruir(Guid.NewGuid(), usuarioId, dto.Nome, dto.DataCriacao), ct);
            total++;
        }

        foreach (var dto in backup.Receitas)
        {
            await _receitaRepo.AdicionarAsync(
                Receita.Reconstruir(Guid.NewGuid(), usuarioId, dto.Descricao, dto.Valor, dto.DataRecebimento, dto.Categoria, dto.MesReferencia, dto.DataCriacao),
                ct);
            total++;
        }

        foreach (var dto in backup.DespesasFixas)
        {
            var novoDespesaId = Guid.NewGuid();
            var credorId = dto.CredorId.HasValue && credorIdMap.TryGetValue(dto.CredorId.Value, out var mc) ? mc : (Guid?)null;
            var parcelas = dto.Parcelas.Select(p => Parcela.Reconstruir(Guid.NewGuid(), novoDespesaId, p.Numero, p.Valor, p.DataVencimento, p.Paga, p.DataPagamento));
            var despesa = DespesaFixa.Reconstruir(
                novoDespesaId, usuarioId, credorId, dto.Descricao, dto.ValorTotal, dto.QuantidadeParcelas,
                dto.DataCompra, dto.DataPrimeiraParcela, dto.Categoria, dto.FormaPagamento, dto.DataCriacao, parcelas);
            await _despesaRepo.AdicionarFixaAsync(despesa, ct);
            total++;
        }

        foreach (var dto in backup.DespesasExtras)
        {
            var credorId = dto.CredorId.HasValue && credorIdMap.TryGetValue(dto.CredorId.Value, out var mc) ? mc : (Guid?)null;
            var despesa = DespesaExtra.Reconstruir(
                Guid.NewGuid(), usuarioId, credorId, dto.Descricao, dto.Valor, dto.DataDespesa,
                dto.Categoria, dto.FormaPagamento, dto.PagaEm, dto.Paga, dto.DataCriacao);
            await _despesaRepo.AdicionarExtraAsync(despesa, ct);
            total++;
        }

        foreach (var dto in backup.Dividas)
        {
            var novoDividaId = Guid.NewGuid();
            var devedorId = devedorIdMap.TryGetValue(dto.DevedorId, out var md) ? md : dto.DevedorId;
            var parcelas = dto.Parcelas.Select(p => ParcelaDivida.Reconstruir(Guid.NewGuid(), novoDividaId, p.Numero, p.Valor, p.DataVencimento, p.Paga, p.DataPagamento));
            var divida = Divida.Reconstruir(
                novoDividaId, usuarioId, devedorId, dto.Descricao, dto.ValorTotal, dto.QuantidadeParcelas,
                dto.DataCompra, dto.DataPrimeiraParcela, dto.Ativa, dto.DataCriacao, parcelas);
            await _dividaRepo.AdicionarAsync(divida);
            total++;
        }

        await _uow.CommitAsync(ct);

        return new RestaurarBackupResultadoDto(total);
    }
}
