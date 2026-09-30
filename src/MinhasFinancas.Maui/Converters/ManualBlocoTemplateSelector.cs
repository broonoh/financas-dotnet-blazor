using MinhasFinancas.Maui.Services;

namespace MinhasFinancas.Maui.Converters;

/// <summary>Escolhe o DataTemplate certo para cada bloco do manual (capítulo, parágrafo,
/// item de lista, caixa de destaque...), definidos como recursos na própria página.</summary>
public class ManualBlocoTemplateSelector : DataTemplateSelector
{
    public DataTemplate? CapituloTemplate { get; set; }
    public DataTemplate? SubcapituloTemplate { get; set; }
    public DataTemplate? ParagrafoTemplate { get; set; }
    public DataTemplate? ItemTemplate { get; set; }
    public DataTemplate? DicaTemplate { get; set; }
    public DataTemplate? AvisoTemplate { get; set; }
    public DataTemplate? SucessoTemplate { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container) =>
        ((ManualBloco)item).Tipo switch
        {
            ManualBlocoTipo.Capitulo => CapituloTemplate!,
            ManualBlocoTipo.Subcapitulo => SubcapituloTemplate!,
            ManualBlocoTipo.Item => ItemTemplate!,
            ManualBlocoTipo.Dica => DicaTemplate!,
            ManualBlocoTipo.Aviso => AvisoTemplate!,
            ManualBlocoTipo.Sucesso => SucessoTemplate!,
            _ => ParagrafoTemplate!,
        };
}
