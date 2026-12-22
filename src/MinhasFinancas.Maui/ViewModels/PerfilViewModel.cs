using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using MinhasFinancas.Application.Commands.Auth;
using MinhasFinancas.Application.Commands.Backup;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Application.Queries;
using MinhasFinancas.Maui.Services;

namespace MinhasFinancas.Maui.ViewModels;

public partial class PerfilViewModel(IMediator mediator, UsuarioContexto usuario) : ObservableObject
{
    [ObservableProperty]
    private string nome = string.Empty;

    [ObservableProperty]
    private string email = string.Empty;

    [ObservableProperty]
    private DateTime dataNascimento = new(2000, 1, 1);

    [ObservableProperty]
    private string? telefone;

    [ObservableProperty]
    private string dataCadastro = string.Empty;

    [ObservableProperty]
    private bool carregando;

    [ObservableProperty]
    private bool salvando;

    [RelayCommand]
    private async Task CarregarAsync()
    {
        Carregando = true;
        try
        {
            var perfil = await mediator.Send(new ObterPerfilQuery(usuario.UsuarioId));
            Nome = perfil.Nome;
            Email = perfil.Email;
            DataNascimento = perfil.DataNascimento.ToDateTime(TimeOnly.MinValue);
            Telefone = perfil.Telefone;
            DataCadastro = perfil.DataCadastro.ToLocalTime().ToString("dd/MM/yyyy");
            AtualizarUltimoBackupTexto();
        }
        finally { Carregando = false; }
    }

    [RelayCommand]
    private async Task SalvarAsync()
    {
        if (string.IsNullOrWhiteSpace(Nome))
        {
            await Shell.Current.DisplayAlert("Erro", "Informe seu nome.", "OK");
            return;
        }

        Salvando = true;
        try
        {
            await mediator.Send(new AtualizarPerfilCommand(usuario.UsuarioId, Nome.Trim(), Telefone,
                Email.Trim(), DateOnly.FromDateTime(DataNascimento)));
            await Shell.Current.DisplayAlert("Pronto", "Perfil atualizado.", "OK");
        }
        catch (ArgumentException ex)
        {
            await Shell.Current.DisplayAlert("Erro", ex.Message, "OK");
        }
        finally { Salvando = false; }
    }

    [RelayCommand]
    private async Task SairDoAppAsync() => await AppExitService.SairComConfirmacaoAsync();

    [ObservableProperty]
    private bool fazendoBackup;

    [ObservableProperty]
    private bool restaurando;

    [ObservableProperty]
    private string ultimoBackupTexto = string.Empty;

    private void AtualizarUltimoBackupTexto()
    {
        var ultimoBackup = BackupReminderService.ObterUltimoBackupUtc();
        UltimoBackupTexto = ultimoBackup is null
            ? "Você ainda não fez nenhum backup."
            : $"Último backup: {ultimoBackup.Value.ToLocalTime():dd/MM/yyyy HH:mm}";
    }

    /// <summary>
    /// Gera uma cópia do banco local usando a API nativa de backup do SQLite (segura mesmo
    /// com o banco em uso pelo restante do app) e entrega para o usuário compartilhar com
    /// qualquer app — Google Drive, e-mail, WhatsApp etc. — pela folha de compartilhamento
    /// nativa do Android.
    /// </summary>
    /// <remarks>
    /// Antes isso usava CommunityToolkit.Maui.Storage.FileSaver ("Salvar como"), mas esse
    /// plugin tem um bug conhecido ao gravar em provedores só-nuvem como o Google Drive: o
    /// arquivo era criado com 0 bytes, e mesmo assim ainda falhava ao tentar resolver um
    /// caminho absoluto para devolver no resultado. Compartilhar o arquivo evita isso por
    /// completo — o app de destino (o próprio Drive) recebe os bytes e faz o upload com o
    /// código dele, testado e mantido pelo Google, em vez de depender de um write genérico
    /// via Storage Access Framework.
    /// </remarks>
    [RelayCommand]
    private async Task FazerBackupAsync()
    {
        FazendoBackup = true;

        // Limpa backups temporários de tentativas anteriores. Não apagamos o arquivo desta
        // tentativa logo após compartilhar porque o app de destino (ex.: Drive) pode lê-lo
        // de forma assíncrona depois que RequestAsync retorna — apagar cedo demais é o que
        // causava o backup de 0 bytes.
        try
        {
            foreach (var antigo in Directory.EnumerateFiles(FileSystem.CacheDirectory, "minhas_financas_backup_*.db3"))
                File.Delete(antigo);
        }
        catch { /* limpeza é best-effort */ }

        var tempPath = Path.Combine(FileSystem.CacheDirectory, $"minhas_financas_backup_{DateTime.Now:yyyyMMdd_HHmmss}.db3");
        try
        {
            using (var origem = new SqliteConnection($"Data Source={LocalBootstrap.CaminhoBanco}"))
            using (var destino = new SqliteConnection($"Data Source={tempPath}"))
            {
                origem.Open();
                destino.Open();
                origem.BackupDatabase(destino);
            }

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Salvar backup do Finanças",
                File = new ShareFile(tempPath)
            });

            BackupReminderService.RegistrarBackupRealizado();
            AtualizarUltimoBackupTexto();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Erro", $"Não foi possível gerar o backup: {ex.Message}", "OK");
        }
        finally
        {
            FazendoBackup = false;
        }
    }

    /// <summary>
    /// Restaura os dados a partir de um arquivo de backup escolhido pelo usuário, aceitando
    /// os dois formatos: <c>.db3</c> (cópia do banco local, gerada por este app) e
    /// <c>.json</c> (gerado por este app ou pela versão Web — mesmo formato nos dois).
    /// </summary>
    [RelayCommand]
    private async Task RestaurarBackupAsync()
    {
        FileResult? arquivo;
        try
        {
            arquivo = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Selecione o arquivo de backup (.db3 ou .json)" });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Erro", $"Não foi possível abrir o seletor de arquivos: {ex.Message}", "OK");
            return;
        }
        if (arquivo is null) return;

        var ehJson = Path.GetExtension(arquivo.FileName).Equals(".json", StringComparison.OrdinalIgnoreCase);

        var confirmar = await Shell.Current.DisplayAlert(
            "Restaurar backup",
            "Isso vai substituir TODOS os dados atuais do aplicativo pelos dados do arquivo selecionado. Esta ação não pode ser desfeita. Deseja continuar?",
            "Sim, restaurar", "Cancelar");
        if (!confirmar) return;

        Restaurando = true;
        try
        {
            if (ehJson)
                await RestaurarDeJsonAsync(arquivo);
            else
                await RestaurarDeDb3Async(arquivo);

            await Shell.Current.DisplayAlert("Backup restaurado",
                "Os dados foram restaurados. Feche e abra o aplicativo novamente para ver as informações atualizadas.", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Erro", $"Não foi possível restaurar o backup: {ex.Message}", "OK");
        }
        finally
        {
            Restaurando = false;
        }
    }

    private async Task RestaurarDeJsonAsync(FileResult arquivo)
    {
        await using var origemStream = await arquivo.OpenReadAsync();
        using var leitor = new StreamReader(origemStream);
        var json = await leitor.ReadToEndAsync();

        var backup = System.Text.Json.JsonSerializer.Deserialize<BackupDto>(json)
            ?? throw new InvalidOperationException("Arquivo de backup inválido ou vazio.");

        await mediator.Send(new RestaurarBackupCommand(usuario.UsuarioId, backup));
    }

    private async Task RestaurarDeDb3Async(FileResult arquivo)
    {
        var tempPath = Path.Combine(FileSystem.CacheDirectory, $"restore_temp_{Guid.NewGuid():N}.db3");
        try
        {
            await using (var origemStream = await arquivo.OpenReadAsync())
            await using (var tempFile = File.Create(tempPath))
                await origemStream.CopyToAsync(tempFile);

            using var origem = new SqliteConnection($"Data Source={tempPath}");
            using var destino = new SqliteConnection($"Data Source={LocalBootstrap.CaminhoBanco}");
            origem.Open();
            destino.Open();
            origem.BackupDatabase(destino);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }
}
