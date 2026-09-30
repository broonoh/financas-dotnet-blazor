namespace MinhasFinancas.Maui.Services;

/// <summary>
/// O backup automático do Android (Google) já está configurado no app, mas roda em
/// segundo plano de forma oportunista (aparelho ocioso/carregando/Wi-Fi) e fica guardado
/// numa pasta oculta da conta Google — o usuário não vê nem sente que aconteceu. Este
/// serviço guarda quando o usuário fez o backup manual (o que gera um arquivo .db3 visível,
/// que ele pode conferir/mover no Google Drive) e sugere repetir quando fizer tempo.
/// </summary>
public static class BackupReminderService
{
    private const string ChaveUltimoBackup = "UltimoBackupUtc";
    private static readonly TimeSpan IntervaloLembrete = TimeSpan.FromDays(14);
    private static bool _lembradoNestaSessao;

    public static void RegistrarBackupRealizado() =>
        Preferences.Default.Set(ChaveUltimoBackup, DateTime.UtcNow.ToString("o"));

    public static DateTime? ObterUltimoBackupUtc()
    {
        var valor = Preferences.Default.Get(ChaveUltimoBackup, string.Empty);
        return DateTime.TryParse(valor, out var data) ? data : null;
    }

    /// <summary>Mostra o convite para backup no máximo uma vez por sessão do app.</summary>
    public static async Task LembrarSeNecessarioAsync()
    {
        if (_lembradoNestaSessao) return;

        var ultimoBackup = ObterUltimoBackupUtc();
        if (ultimoBackup is not null && DateTime.UtcNow - ultimoBackup.Value < IntervaloLembrete) return;

        _lembradoNestaSessao = true;

        var mensagem = ultimoBackup is null
            ? "Você ainda não fez nenhum backup dos seus dados. Que tal salvar uma cópia no Google Drive agora?"
            : $"Seu último backup foi em {ultimoBackup.Value.ToLocalTime():dd/MM/yyyy}. Que tal salvar uma cópia atualizada no Google Drive?";

        var irAgora = await Shell.Current.DisplayAlert("Backup dos dados", mensagem, "Ir para Backup", "Agora não");
        if (irAgora)
            await Shell.Current.GoToAsync("//perfil");
    }
}
