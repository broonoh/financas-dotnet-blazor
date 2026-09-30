using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MinhasFinancas.Maui.Services;

namespace MinhasFinancas.Maui.ViewModels;

public partial class SobreAppViewModel(ManualPdfService manualPdfService) : ObservableObject
{
    public IReadOnlyList<ManualBloco> Blocos => ManualConteudo.Blocos;

    [ObservableProperty]
    private bool gerandoManual;

    [RelayCommand]
    private async Task BaixarManualAsync()
    {
        GerandoManual = true;
        try
        {
            await manualPdfService.GerarESalvarAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Erro", $"Não foi possível gerar o manual: {ex.Message}", "OK");
        }
        finally
        {
            GerandoManual = false;
        }
    }
}
