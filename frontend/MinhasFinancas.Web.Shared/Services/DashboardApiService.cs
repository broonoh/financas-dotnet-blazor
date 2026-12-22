using System.Net.Http.Json;
using MinhasFinancas.Web.Models;

namespace MinhasFinancas.Web.Services;

public class DashboardApiService
{
    private readonly HttpClient _http;

    public DashboardApiService(HttpClient http)
    {
        _http = http;
    }

    public Task<DashboardDto?> ObterDashboardAsync(int ano, int mes)
        => SafeGetAsync<DashboardDto>($"api/dashboard?ano={ano}&mes={mes}");

    public Task<List<ParcelaDto>?> ListarParcelasAsync(int ano, int mes)
        => SafeGetAsync<List<ParcelaDto>>($"api/dashboard/parcelas?ano={ano}&mes={mes}");

    public Task<(bool Sucesso, string? Erro)> MarcarParcelaPagaAsync(Guid parcelaId, bool paga)
        => SafeSendAsync(
            () => _http.PatchAsJsonAsync($"api/despesas/parcelas/{parcelaId}/pagar",
                new { Paga = paga, DataPagamento = (DateOnly?)null }),
            "Não foi possível atualizar o pagamento da parcela.");

    public Task<List<ReceitaDto>?> ListarReceitasAsync(int? ano = null, int? mes = null)
        => SafeGetAsync<List<ReceitaDto>>(
            ano.HasValue && mes.HasValue ? $"api/receitas?ano={ano}&mes={mes}" : "api/receitas");

    public Task<(bool Sucesso, string? Erro)> CriarReceitaAsync(object payload)
        => SafeSendAsync(() => _http.PostAsJsonAsync("api/receitas", payload), "Erro ao salvar receita.");

    public Task<(bool Sucesso, string? Erro)> CriarDespesaFixaAsync(object payload)
        => SafeSendAsync(() => _http.PostAsJsonAsync("api/despesas/fixas", payload), "Erro ao salvar despesa.");

    public Task<(bool Sucesso, string? Erro)> CriarDespesaExtraAsync(object payload)
        => SafeSendAsync(() => _http.PostAsJsonAsync("api/despesas/extras", payload), "Erro ao salvar despesa.");

    public Task<(bool Sucesso, string? Erro)> AtualizarReceitaAsync(Guid id, object payload)
        => SafeSendAsync(() => _http.PutAsJsonAsync($"api/receitas/{id}", payload), "Erro ao atualizar receita.");

    public Task<(bool Sucesso, string? Erro)> ExcluirReceitaAsync(Guid id)
        => SafeSendAsync(() => _http.DeleteAsync($"api/receitas/{id}"), "Erro ao excluir receita.");

    public Task<List<DespesaFixaListDto>?> ListarDespesasFixasAsync()
        => SafeGetAsync<List<DespesaFixaListDto>>("api/despesas/fixas");

    public Task<List<DespesaExtraListDto>?> ListarDespesasExtrasAsync()
        => SafeGetAsync<List<DespesaExtraListDto>>("api/despesas/extras");

    public Task<(bool Sucesso, string? Erro)> AtualizarDespesaFixaAsync(Guid id, object payload)
        => SafeSendAsync(() => _http.PutAsJsonAsync($"api/despesas/fixas/{id}", payload), "Erro ao atualizar despesa.");

    public Task<(bool Sucesso, string? Erro)> AtualizarDespesaExtraAsync(Guid id, object payload)
        => SafeSendAsync(() => _http.PutAsJsonAsync($"api/despesas/extras/{id}", payload), "Erro ao atualizar despesa.");

    public Task<(bool Sucesso, string? Erro)> ExcluirDespesaFixaAsync(Guid id)
        => SafeSendAsync(() => _http.DeleteAsync($"api/despesas/fixas/{id}"), "Erro ao excluir despesa.");

    public Task<(bool Sucesso, string? Erro)> ExcluirDespesaExtraAsync(Guid id)
        => SafeSendAsync(() => _http.DeleteAsync($"api/despesas/extras/{id}"), "Erro ao excluir despesa.");

    public Task<(bool Sucesso, string? Erro)> MarcarDespesaExtraPagaAsync(Guid id, bool paga)
        => SafeSendAsync(
            () => _http.PatchAsJsonAsync($"api/despesas/extras/{id}/pagar", new { Paga = paga }),
            "Não foi possível atualizar o pagamento da despesa.");

    public Task<List<DividaDto>?> ListarDividasAsync()
        => SafeGetAsync<List<DividaDto>>("api/dividas");

    public Task<(bool Sucesso, string? Erro)> CriarDividaAsync(object payload)
        => SafeSendAsync(() => _http.PostAsJsonAsync("api/dividas", payload), "Erro ao salvar dívida.");

    public Task<(bool Sucesso, string? Erro)> AtualizarDividaAsync(Guid id, object payload)
        => SafeSendAsync(() => _http.PutAsJsonAsync($"api/dividas/{id}", payload), "Erro ao atualizar dívida.");

    public Task<(bool Sucesso, string? Erro)> ExcluirDividaAsync(Guid id)
        => SafeSendAsync(() => _http.DeleteAsync($"api/dividas/{id}"), "Erro ao excluir dívida.");

    public Task<(bool Sucesso, string? Erro)> MarcarParcelaDividaPagaAsync(Guid parcelaId, bool paga)
        => SafeSendAsync(
            () => _http.PatchAsJsonAsync($"api/dividas/parcelas/{parcelaId}/pagar",
                new { Paga = paga, DataPagamento = (DateOnly?)null }),
            "Não foi possível atualizar o pagamento da parcela.");

    public async Task<int> MarcarTodasDividasPagasDoMesAsync(int mes, int ano)
    {
        try
        {
            var response = await _http.PatchAsync($"api/dividas/parcelas/pagar-mes?mes={mes}&ano={ano}", null);
            if (!response.IsSuccessStatusCode) return 0;
            var resultado = await response.Content.ReadFromJsonAsync<QuantidadeResultado>();
            return resultado?.Quantidade ?? 0;
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return 0;
        }
    }

    public async Task<int> MarcarTodasFixasPagasDoMesAsync(int mes, int ano)
    {
        try
        {
            var response = await _http.PatchAsync($"api/despesas/fixas/parcelas/pagar-mes?mes={mes}&ano={ano}", null);
            if (!response.IsSuccessStatusCode) return 0;
            var resultado = await response.Content.ReadFromJsonAsync<QuantidadeResultado>();
            return resultado?.Quantidade ?? 0;
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return 0;
        }
    }

    public async Task<int> MarcarTodasExtrasPagasDoMesAsync(int mes, int ano)
    {
        try
        {
            var response = await _http.PatchAsync($"api/despesas/extras/pagar-mes?mes={mes}&ano={ano}", null);
            if (!response.IsSuccessStatusCode) return 0;
            var resultado = await response.Content.ReadFromJsonAsync<QuantidadeResultado>();
            return resultado?.Quantidade ?? 0;
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return 0;
        }
    }

    private record QuantidadeResultado(int Quantidade);

    public Task<List<DevedorDto>?> ListarDevedoresAsync()
        => SafeGetAsync<List<DevedorDto>>("api/devedores");

    public Task<(bool Sucesso, string? Erro)> CriarDevedorAsync(string nome)
        => SafeSendAsync(() => _http.PostAsJsonAsync("api/devedores", new { Nome = nome }), "Erro ao salvar devedor.");

    public Task<(bool Sucesso, string? Erro)> AtualizarDevedorAsync(Guid id, string nome)
        => SafeSendAsync(() => _http.PutAsJsonAsync($"api/devedores/{id}", new { Nome = nome }), "Erro ao atualizar devedor.");

    public Task<(bool Sucesso, string? Erro)> ExcluirDevedorAsync(Guid id)
        => SafeSendAsync(() => _http.DeleteAsync($"api/devedores/{id}"), "Erro ao excluir devedor.");

    public Task<List<CredorDto>?> ListarCredoresAsync()
        => SafeGetAsync<List<CredorDto>>("api/credores");

    public Task<(bool Sucesso, string? Erro)> CriarCredorAsync(string nome)
        => SafeSendAsync(() => _http.PostAsJsonAsync("api/credores", new { Nome = nome }), "Erro ao salvar credor.");

    public Task<(bool Sucesso, string? Erro)> AtualizarCredorAsync(Guid id, string nome)
        => SafeSendAsync(() => _http.PutAsJsonAsync($"api/credores/{id}", new { Nome = nome }), "Erro ao atualizar credor.");

    public Task<(bool Sucesso, string? Erro)> ExcluirCredorAsync(Guid id)
        => SafeSendAsync(() => _http.DeleteAsync($"api/credores/{id}"), "Erro ao excluir credor.");

    public Task<List<FormaPagamentoDto>?> ListarFormasPagamentoAsync()
        => SafeGetAsync<List<FormaPagamentoDto>>("api/formaspagamento");

    public Task<(bool Sucesso, string? Erro)> CriarFormaPagamentoAsync(string nome)
        => SafeSendAsync(() => _http.PostAsJsonAsync("api/formaspagamento", new { Nome = nome }), "Erro ao salvar forma de pagamento.");

    public Task<(bool Sucesso, string? Erro)> AtualizarFormaPagamentoAsync(Guid id, string nome)
        => SafeSendAsync(() => _http.PutAsJsonAsync($"api/formaspagamento/{id}", new { Nome = nome }), "Erro ao atualizar forma de pagamento.");

    public Task<(bool Sucesso, string? Erro)> ExcluirFormaPagamentoAsync(Guid id)
        => SafeSendAsync(() => _http.DeleteAsync($"api/formaspagamento/{id}"), "Erro ao excluir forma de pagamento.");

    public Task<ResumoMensalDto?> ObterResumoMensalAsync(int ano, int mes)
        => SafeGetAsync<ResumoMensalDto>($"api/resumo/mensal?ano={ano}&mes={mes}");

    public Task<PerfilDto?> ObterPerfilAsync()
        => SafeGetAsync<PerfilDto>("api/perfil");

    public Task<(bool Sucesso, string? Erro)> AtualizarPerfilAsync(object payload)
        => SafeSendAsync(() => _http.PutAsJsonAsync("api/perfil", payload), "Erro ao atualizar perfil.");

    public Task<(bool Sucesso, string? Erro)> AlterarSenhaAsync(string senhaAtual, string novaSenha)
        => SafeSendAsync(
            () => _http.PutAsJsonAsync("api/perfil/senha", new { SenhaAtual = senhaAtual, NovaSenha = novaSenha }),
            "Erro ao alterar senha.");

    public Task<List<CategoriaDto>?> ListarCategoriasReceitaAsync()
        => SafeGetAsync<List<CategoriaDto>>("api/categorias/receita");

    public Task<(bool Sucesso, string? Erro)> CriarCategoriaReceitaAsync(string nome)
        => SafeSendAsync(() => _http.PostAsJsonAsync("api/categorias/receita", new { Nome = nome }), "Erro ao salvar categoria.");

    public Task<(bool Sucesso, string? Erro)> AtualizarCategoriaReceitaAsync(Guid id, string nome)
        => SafeSendAsync(() => _http.PutAsJsonAsync($"api/categorias/receita/{id}", new { Nome = nome }), "Erro ao atualizar categoria.");

    public Task<(bool Sucesso, string? Erro)> ExcluirCategoriaReceitaAsync(Guid id)
        => SafeSendAsync(() => _http.DeleteAsync($"api/categorias/receita/{id}"), "Erro ao excluir categoria.");

    public Task<List<CategoriaDto>?> ListarCategoriasDespesaAsync()
        => SafeGetAsync<List<CategoriaDto>>("api/categorias/despesa");

    public Task<(bool Sucesso, string? Erro)> CriarCategoriaDespesaAsync(string nome)
        => SafeSendAsync(() => _http.PostAsJsonAsync("api/categorias/despesa", new { Nome = nome }), "Erro ao salvar categoria.");

    public Task<(bool Sucesso, string? Erro)> AtualizarCategoriaDespesaAsync(Guid id, string nome)
        => SafeSendAsync(() => _http.PutAsJsonAsync($"api/categorias/despesa/{id}", new { Nome = nome }), "Erro ao atualizar categoria.");

    public Task<(bool Sucesso, string? Erro)> ExcluirCategoriaDespesaAsync(Guid id)
        => SafeSendAsync(() => _http.DeleteAsync($"api/categorias/despesa/{id}"), "Erro ao excluir categoria.");

    public async Task<byte[]?> DownloadBackupAsync()
    {
        try
        {
            var response = await _http.GetAsync("api/backup");
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadAsByteArrayAsync();
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return null;
        }
    }

    public Task<(bool Sucesso, string? Erro)> RestaurarBackupAsync(string jsonBackup)
        => SafeSendAsync(
            () => _http.PostAsync("api/backup/restaurar", new StringContent(jsonBackup, System.Text.Encoding.UTF8, "application/json")),
            "Erro ao restaurar backup. Verifique se o arquivo é um backup válido.");

    public async Task<byte[]?> DownloadReceitasPdfAsync(int? ano = null, int? mes = null)
    {
        var url = ano.HasValue && mes.HasValue
            ? $"api/receitas/export/pdf?ano={ano}&mes={mes}"
            : "api/receitas/export/pdf";
        try
        {
            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadAsByteArrayAsync();
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return null;
        }
    }

    public async Task<(byte[]? Data, string? Error)> DownloadDespesasFixasPdfAsync(int mes, int ano)
    {
        try
        {
            var response = await _http.GetAsync($"api/despesas/fixas/export/pdf?mes={mes}&ano={ano}");
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                return (null, body);
            }
            return (await response.Content.ReadAsByteArrayAsync(), null);
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return (null, "Não foi possível conectar ao servidor. Verifique sua internet e tente novamente.");
        }
    }

    public async Task<byte[]?> DownloadDespesasExtrasPdfAsync(int mes, int ano)
    {
        try
        {
            var response = await _http.GetAsync($"api/despesas/extras/export/pdf?mes={mes}&ano={ano}");
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadAsByteArrayAsync();
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return null;
        }
    }

    public async Task<byte[]?> DownloadDividasPdfAsync(string nomeDevedor, int mes, int ano)
    {
        var url = $"api/dividas/export/pdf?nomeDevedor={Uri.EscapeDataString(nomeDevedor)}&mes={mes}&ano={ano}";
        try
        {
            var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadAsByteArrayAsync();
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return null;
        }
    }

    public async Task<byte[]?> DownloadResumoMensalPdfAsync(int ano, int mes)
    {
        try
        {
            var response = await _http.GetAsync($"api/resumo/mensal/export/pdf?ano={ano}&mes={mes}");
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadAsByteArrayAsync();
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return null;
        }
    }

    /// <summary>
    /// GET resiliente: se o servidor estiver fora do ar, a conexão cair ou a resposta demorar
    /// demais, devolve null em vez de propagar a exceção para a página (que já trata null como
    /// "sem dados" em todas as telas).
    /// </summary>
    private async Task<T?> SafeGetAsync<T>(string url)
    {
        try
        {
            return await _http.GetFromJsonAsync<T>(url);
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return default;
        }
    }

    /// <summary>
    /// POST/PUT/PATCH/DELETE resiliente: se a chamada falhar por problema de rede (em vez de o
    /// servidor responder com um erro de validação), devolve uma mensagem amigável no mesmo
    /// formato (Sucesso, Erro) usado por toda a tela, em vez de deixar a exceção estourar.
    /// </summary>
    private async Task<(bool Sucesso, string? Erro)> SafeSendAsync(Func<Task<HttpResponseMessage>> enviar, string fallback)
    {
        HttpResponseMessage response;
        try
        {
            response = await enviar();
        }
        catch (Exception ex) when (EhFalhaDeConexao(ex))
        {
            return (false, "Não foi possível conectar ao servidor. Verifique sua internet e tente novamente.");
        }

        if (response.IsSuccessStatusCode) return (true, null);
        return (false, await ExtrairErro(response, fallback));
    }

    private static bool EhFalhaDeConexao(Exception ex)
        => ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException;

    private static async Task<string> ExtrairErro(HttpResponseMessage response, string fallback)
    {
        var statusCode = (int)response.StatusCode;
        try
        {
            var body = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(body)) return $"{fallback} (HTTP {statusCode})";

            using var doc = System.Text.Json.JsonDocument.Parse(body,
                new System.Text.Json.JsonDocumentOptions { });
            var root = doc.RootElement;

            // Try finding "errors" case-insensitively
            var errsEl = root.EnumerateObject()
                .FirstOrDefault(p => p.Name.Equals("errors", StringComparison.OrdinalIgnoreCase)).Value;

            if (errsEl.ValueKind == System.Text.Json.JsonValueKind.Array)
                // FluentValidation format: { "errors": ["msg1", "msg2"] }
                return string.Join(" | ", errsEl.EnumerateArray()
                    .Select(e => e.GetString()).Where(s => s != null)!);

            if (errsEl.ValueKind == System.Text.Json.JsonValueKind.Object)
                // ValidationProblemDetails format: { "errors": { "Field": ["msg1"] } }
                return string.Join(" | ", errsEl.EnumerateObject()
                    .SelectMany(p => p.Value.EnumerateArray().Select(e => e.GetString()))
                    .Where(s => s != null)!);

            var message = root.EnumerateObject()
                .FirstOrDefault(p => p.Name.Equals("message", StringComparison.OrdinalIgnoreCase)).Value;
            if (message.ValueKind == System.Text.Json.JsonValueKind.String)
                return message.GetString() ?? fallback;

            var title = root.EnumerateObject()
                .FirstOrDefault(p => p.Name.Equals("title", StringComparison.OrdinalIgnoreCase)).Value;
            if (title.ValueKind == System.Text.Json.JsonValueKind.String)
                return title.GetString() ?? fallback;

            return body.Length <= 300 ? $"HTTP {statusCode}: {body}" : $"{fallback} (HTTP {statusCode})";
        }
        catch
        {
            return $"{fallback} (HTTP {statusCode})";
        }
    }
}
