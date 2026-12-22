namespace MinhasFinancas.Web.Services;

/// <summary>
/// DelegatingHandler que injeta o Bearer token JWT em cada requisição HTTP autenticada.
/// Faz logout automático quando a API retorna 401.
/// </summary>
/// <remarks>
/// Não depende de NavigationManager: o IHttpClientFactory resolve este handler num escopo de DI
/// próprio, isolado do escopo da árvore de componentes — nesse escopo o NavigationManager não é
/// o mesmo (nem está inicializado) que o do WebView/app real. O redirecionamento para /login já
/// acontece sozinho via AuthorizeRouteView/RedirectToLogin, assim que MarcarComoDesautenticado
/// notifica a mudança de estado de autenticação.
/// </remarks>
public class AuthenticatedHttpHandler : DelegatingHandler
{
    private readonly AuthStateProvider _authState;

    public AuthenticatedHttpHandler(AuthStateProvider authState)
    {
        _authState = authState;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _authState.ObterTokenAsync();
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            await _authState.MarcarComoDesautenticado();

        return response;
    }
}
