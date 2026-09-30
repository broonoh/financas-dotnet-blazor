using MinhasFinancas.Maui.ViewModels;

namespace MinhasFinancas.Maui.Views;

public partial class SobreAppPage : ContentPage
{
    public SobreAppPage(SobreAppViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
