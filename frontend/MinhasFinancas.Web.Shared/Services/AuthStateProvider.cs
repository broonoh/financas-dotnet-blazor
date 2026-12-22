using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace MinhasFinancas.Web.Services;

public class AuthStateProvider : AuthenticationStateProvider
{
    private readonly IJSRuntime _js;
    private ClaimsPrincipal _anonymous = new(new ClaimsIdentity());

    // Cache em memória: em hosts Hybrid (Desktop/MAUI), chamar o JS a cada requisição HTTP
    // pode cair fora do ciclo de vida do WebView (durante uma navegação, por exemplo) e lançar
    // "Cannot invoke JavaScript outside of a WebView context.", derrubando a página inteira.
    private string? _tokenCache;
    private string? _nomeCache;

    public AuthStateProvider(IJSRuntime js)
    {
        _js = js;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await SafeGetItemAsync("accessToken");
        if (!string.IsNullOrWhiteSpace(token))
            _tokenCache = token;
        else if (!string.IsNullOrWhiteSpace(_tokenCache))
            // A leitura de JS falhou/raçou (comum logo após login, em hosts Hybrid) — mantém o
            // último token válido conhecido em vez de deslogar o usuário por engano.
            token = _tokenCache;

        if (string.IsNullOrWhiteSpace(token))
            return new AuthenticationState(_anonymous);

        if (TokenExpirado(token))
        {
            await MarcarComoDesautenticado();
            return new AuthenticationState(_anonymous);
        }

        var claims = ParseClaimsFromJwt(token);
        var identity = new ClaimsIdentity(claims, "jwt");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    // Em hosts Hybrid (Desktop/MAUI) a primeira chamada de JS de uma navegação pode cair numa
    // janela curta em que o WebView ainda não está pronto para receber interop, lançando
    // "Cannot invoke JavaScript outside of a WebView context.". Uma única tentativa extra, logo
    // após uma pequena espera, é suficiente nesses casos — e nunca propaga a exceção.
    private async Task<string?> SafeGetItemAsync(string key)
    {
        for (var tentativa = 0; tentativa < 2; tentativa++)
        {
            try { return await _js.InvokeAsync<string?>("localStorage.getItem", key); }
            catch when (tentativa == 0) { await Task.Delay(50); }
            catch { return null; }
        }
        return null;
    }

    private async Task SafeSetItemAsync(string key, string value)
    {
        for (var tentativa = 0; tentativa < 2; tentativa++)
        {
            try { await _js.InvokeVoidAsync("localStorage.setItem", key, value); return; }
            catch when (tentativa == 0) { await Task.Delay(50); }
            catch { return; }
        }
    }

    private async Task SafeRemoveItemAsync(string key)
    {
        for (var tentativa = 0; tentativa < 2; tentativa++)
        {
            try { await _js.InvokeVoidAsync("localStorage.removeItem", key); return; }
            catch when (tentativa == 0) { await Task.Delay(50); }
            catch { return; }
        }
    }

    private static bool TokenExpirado(string token)
    {
        try
        {
            var claims = ParseClaimsFromJwt(token);
            var exp = claims.FirstOrDefault(c => c.Type == "exp")?.Value;
            if (exp == null) return false;
            var expDate = DateTimeOffset.FromUnixTimeSeconds(long.Parse(exp));
            return expDate.UtcDateTime < DateTime.UtcNow;
        }
        catch { return false; }
    }

    public async Task MarcarComoAutenticado(string token, string nome, Guid id)
    {
        _tokenCache = token;
        _nomeCache = nome;

        await SafeSetItemAsync("accessToken", token);
        await SafeSetItemAsync("nomeUsuario", nome);
        await SafeSetItemAsync("usuarioId", id.ToString());

        var claims = ParseClaimsFromJwt(token);
        var identity = new ClaimsIdentity(claims, "jwt");
        var user = new ClaimsPrincipal(identity);
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
    }

    public async Task MarcarComoDesautenticado()
    {
        _tokenCache = null;
        _nomeCache = null;

        await SafeRemoveItemAsync("accessToken");
        await SafeRemoveItemAsync("nomeUsuario");
        await SafeRemoveItemAsync("usuarioId");
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_anonymous)));
    }

    public async Task<string?> ObterTokenAsync()
    {
        if (_tokenCache != null) return _tokenCache;
        _tokenCache = await SafeGetItemAsync("accessToken");
        return _tokenCache;
    }

    public async Task<string?> ObterNomeAsync()
    {
        if (_nomeCache != null) return _nomeCache;
        _nomeCache = await SafeGetItemAsync("nomeUsuario");
        return _nomeCache;
    }

    private static IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        var payload = jwt.Split('.')[1];
        var jsonBytes = ParseBase64WithoutPadding(payload);
        var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonBytes);
        return keyValuePairs?.Select(kvp => new Claim(kvp.Key, kvp.Value.ToString())) ?? [];
    }

    private static byte[] ParseBase64WithoutPadding(string base64)
    {
        switch (base64.Length % 4)
        {
            case 2: base64 += "=="; break;
            case 3: base64 += "="; break;
        }
        return Convert.FromBase64String(base64);
    }
}
