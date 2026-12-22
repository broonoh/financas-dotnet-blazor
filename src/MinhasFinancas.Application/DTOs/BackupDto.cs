namespace MinhasFinancas.Application.DTOs;

public record BackupDto(
    DateTime GeradoEmUtc,
    IEnumerable<ReceitaDto> Receitas,
    IEnumerable<DespesaFixaDto> DespesasFixas,
    IEnumerable<DespesaExtraDto> DespesasExtras,
    IEnumerable<DividaDto> Dividas,
    IEnumerable<DevedorDto> Devedores,
    IEnumerable<CredorDto> Credores,
    IEnumerable<CategoriaDto> CategoriasReceita,
    IEnumerable<CategoriaDto> CategoriasDespesa,
    IEnumerable<FormaPagamentoDto> FormasPagamento);

public record RestaurarBackupResultadoDto(int TotalRegistros);
