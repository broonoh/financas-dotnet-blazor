using SkiaSharp;

namespace MinhasFinancas.Maui.Services;

/// <summary>
/// Gera o manual do usuário (conteúdo em <see cref="ManualConteudo"/>) como um PDF A4
/// seguindo as convenções da ABNT para documentos técnicos: margens (3 cm superior/esquerda,
/// 2 cm inferior/direita), espaçamento 1,5 entre linhas, texto justificado, capítulos e
/// subcapítulos numerados, capa e sumário com número de página real de cada capítulo.
/// </summary>
public class ManualPdfService
{
    private const float PageW = 595.28f;
    private const float PageH = 841.89f;
    private const float MarginTop = 85.04f;
    private const float MarginLeft = 85.04f;
    private const float MarginRight = 56.69f;
    private const float MarginBottom = 56.69f;
    private const float ContentWidth = PageW - MarginLeft - MarginRight;
    private const float ContentBottom = PageH - MarginBottom;

    private const float TamanhoCorpo = 12f;
    private const float EspacamentoLinha = 1.5f;
    private static readonly SKColor CorDestaque = SKColor.Parse("#4F46E5");
    private static readonly SKColor CorTexto = SKColor.Parse("#1A1A2E");

    private sealed record Paints(
        SKPaint Corpo, SKPaint Capitulo, SKPaint Subcapitulo, SKPaint Item, SKPaint Rodape) : IDisposable
    {
        public void Dispose()
        {
            Corpo.Dispose(); Capitulo.Dispose(); Subcapitulo.Dispose(); Item.Dispose(); Rodape.Dispose();
        }
    }

    public async Task GerarESalvarAsync()
    {
        var caminho = Path.Combine(FileSystem.CacheDirectory, $"manual_minhas_financas_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");

        using var paints = CriarPaints();
        var sumario = CalcularSumario(paints);

        using (var stream = new SKFileWStream(caminho))
        using (var document = SKDocument.CreatePdf(stream))
        {
            DesenharCapa(document);
            DesenharSumario(document, paints, sumario);
            DesenharCorpo(document, paints);
            document.Close();
        }

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Manual do Usuário — Minhas Finanças",
            File = new ShareFile(caminho)
        });
    }

    private static Paints CriarPaints() => new(
        Corpo: new SKPaint { Color = CorTexto, TextSize = TamanhoCorpo, IsAntialias = true, Typeface = Fonte() },
        Capitulo: new SKPaint { Color = CorDestaque, TextSize = 16f, IsAntialias = true, Typeface = Fonte(bold: true) },
        Subcapitulo: new SKPaint { Color = SKColor.Parse("#312E81"), TextSize = 13f, IsAntialias = true, Typeface = Fonte(bold: true) },
        Item: new SKPaint { Color = CorTexto, TextSize = TamanhoCorpo, IsAntialias = true, Typeface = Fonte() },
        Rodape: new SKPaint { Color = SKColor.Parse("#64748B"), TextSize = 9f, IsAntialias = true, Typeface = Fonte() });

    private static SKTypeface Fonte(bool bold = false) =>
        SKTypeface.FromFamilyName("Arial", bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal,
            SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);

    // ---------- Passo 1 (sem desenhar): descobre em qual página cada capítulo cai ----------
    // As contas de altura aqui têm que ficar idênticas às de DesenharCorpo — qualquer bloco
    // cuja altura seja subestimada aqui faz o sumário apontar a página errada a partir dali.
    private static List<(string titulo, int pagina)> CalcularSumario(Paints paints)
    {
        var sumario = new List<(string, int)>();
        var pagina = 1;
        var y = MarginTop;
        var numeroCapitulo = 0;
        var numeroSubcapitulo = 0;

        void QuebrarPagina() { pagina++; y = MarginTop; }

        foreach (var bloco in ManualConteudo.Blocos)
        {
            switch (bloco.Tipo)
            {
                case ManualBlocoTipo.Capitulo:
                    numeroCapitulo++; numeroSubcapitulo = 0;
                    if (y + 40 > ContentBottom) QuebrarPagina();
                    else if (y > MarginTop) y += 26;
                    sumario.Add(($"{numeroCapitulo}. {bloco.Texto.ToUpperInvariant()}", pagina));
                    y += 24;
                    break;

                case ManualBlocoTipo.Subcapitulo:
                    numeroSubcapitulo++;
                    if (y + 30 > ContentBottom) QuebrarPagina();
                    y += AlturaSubcapitulo;
                    break;

                case ManualBlocoTipo.Paragrafo:
                    AvancarComQuebra(paints.Corpo, bloco.Texto, ContentWidth, ref y, QuebrarPagina);
                    y += 8;
                    break;

                case ManualBlocoTipo.Item:
                    if (y + AlturaLinha() > ContentBottom) QuebrarPagina();
                    AvancarComQuebra(paints.Item, bloco.Texto, ContentWidth - 14, ref y, QuebrarPagina);
                    y += 6;
                    break;

                case ManualBlocoTipo.Dica:
                case ManualBlocoTipo.Aviso:
                case ManualBlocoTipo.Sucesso:
                    var alturaCaixa = AlturaCaixa(paints.Corpo, bloco.Texto);
                    if (y + alturaCaixa > ContentBottom) QuebrarPagina();
                    y += alturaCaixa + 10;
                    break;
            }
        }

        return sumario;
    }

    /// <summary>Avança "y" linha a linha (quebrando de página quando preciso) sem desenhar nada —
    /// usado só para medir. <paramref name="y"/> é a mesma variável usada pelo chamador, então a
    /// quebra de página aplicada por <paramref name="quebrarPagina"/> já fica refletida nela.</summary>
    private static void AvancarComQuebra(SKPaint paint, string texto, float largura, ref float y, Action quebrarPagina)
    {
        var linhas = QuebrarLinhas(paint, texto, largura);
        foreach (var _ in linhas)
        {
            if (y + AlturaLinha() > ContentBottom) quebrarPagina();
            y += AlturaLinha();
        }
    }

    private const float AlturaSubcapitulo = 36f;

    private static float AlturaCaixa(SKPaint paintBase, string texto)
    {
        const float paddingY = 8f, paddingX = 12f, larguraBarra = 4f;
        var larguraTexto = ContentWidth - paddingX * 2 - larguraBarra - 6;
        var linhas = QuebrarLinhas(paintBase, texto, larguraTexto);
        return paddingY * 2 + 16 + linhas.Count * AlturaLinha();
    }

    // ---------- Passo 2: desenha capa, sumário e corpo de verdade ----------
    private static void DesenharCapa(SKDocument document)
    {
        using var canvas = new SKCanvasHolder(document, PageW, PageH);
        using var fillFundo = new SKPaint { Color = CorDestaque, Style = SKPaintStyle.Fill };
        using var paintTituloBranco = new SKPaint { Color = SKColors.White, TextSize = 30, IsAntialias = true, Typeface = Fonte(bold: true), TextAlign = SKTextAlign.Center };
        using var paintSubtitulo = new SKPaint { Color = SKColors.White, TextSize = 16, IsAntialias = true, Typeface = Fonte(), TextAlign = SKTextAlign.Center };
        using var paintRodapeCapa = new SKPaint { Color = SKColors.White, TextSize = 11, IsAntialias = true, Typeface = Fonte(), TextAlign = SKTextAlign.Center };

        canvas.Canvas.DrawRect(0, 0, PageW, PageH, fillFundo);
        canvas.Canvas.DrawText("MANUAL DO USUÁRIO", PageW / 2, PageH * 0.44f, paintTituloBranco);
        canvas.Canvas.DrawText("Aplicativo Minhas Finanças", PageW / 2, PageH * 0.44f + 34, paintSubtitulo);
        canvas.Canvas.DrawText("Versão Mobile (Android)", PageW / 2, PageH * 0.44f + 58, paintSubtitulo);
        canvas.Canvas.DrawText($"Documento gerado em {DateTime.Now:dd/MM/yyyy}", PageW / 2, PageH * 0.9f, paintRodapeCapa);
    }

    private static void DesenharSumario(SKDocument document, Paints paints, List<(string titulo, int pagina)> sumario)
    {
        using var canvas = new SKCanvasHolder(document, PageW, PageH);
        using var paintTitulo = new SKPaint { Color = CorDestaque, TextSize = 20, IsAntialias = true, Typeface = Fonte(bold: true) };
        using var paintItem = new SKPaint { Color = CorTexto, TextSize = 12.5f, IsAntialias = true, Typeface = Fonte() };
        using var paintPagina = new SKPaint { Color = CorTexto, TextSize = 12.5f, IsAntialias = true, Typeface = Fonte(bold: true), TextAlign = SKTextAlign.Right };

        var y = MarginTop;
        canvas.Canvas.DrawText("SUMÁRIO", MarginLeft, y, paintTitulo);
        y += 34;

        // Deslocamento: a numeração de página impressa no rodapé conta capa (1) + sumário (2),
        // então cada capítulo do corpo aparece a partir da página 3.
        const int deslocamento = 2;
        foreach (var (titulo, paginaCorpo) in sumario)
        {
            if (y > ContentBottom) { canvas.NovaPagina(); y = MarginTop; }
            canvas.Canvas.DrawText(titulo, MarginLeft, y, paintItem);
            canvas.Canvas.DrawText((paginaCorpo + deslocamento).ToString(), PageW - MarginRight, y, paintPagina);
            y += 22;
        }
    }

    private static void DesenharCorpo(SKDocument document, Paints paints)
    {
        using var canvas = new SKCanvasHolder(document, PageW, PageH);
        var y = MarginTop;
        var numeroPagina = 3; // 1 = capa, 2 = sumário
        var numeroCapitulo = 0;
        var numeroSubcapitulo = 0;
        DesenharRodape(canvas.Canvas, paints.Rodape, numeroPagina);

        void QuebrarPagina()
        {
            canvas.NovaPagina();
            numeroPagina++;
            DesenharRodape(canvas.Canvas, paints.Rodape, numeroPagina);
            y = MarginTop;
        }

        foreach (var bloco in ManualConteudo.Blocos)
        {
            switch (bloco.Tipo)
            {
                case ManualBlocoTipo.Capitulo:
                    numeroCapitulo++; numeroSubcapitulo = 0;
                    if (y + 40 > ContentBottom) QuebrarPagina();
                    else if (y > MarginTop) y += 26;
                    canvas.Canvas.DrawText($"{numeroCapitulo}. {bloco.Texto.ToUpperInvariant()}", MarginLeft, y, paints.Capitulo);
                    canvas.Canvas.DrawLine(MarginLeft, y + 8, PageW - MarginRight, y + 8,
                        new SKPaint { Color = CorDestaque, StrokeWidth = 1.2f, IsAntialias = true });
                    y += 24;
                    break;

                case ManualBlocoTipo.Subcapitulo:
                    numeroSubcapitulo++;
                    if (y + 30 > ContentBottom) QuebrarPagina();
                    y += 20;
                    canvas.Canvas.DrawText($"{numeroCapitulo}.{numeroSubcapitulo} {bloco.Texto}", MarginLeft, y, paints.Subcapitulo);
                    y += AlturaSubcapitulo - 20;
                    break;

                case ManualBlocoTipo.Paragrafo:
                    y = DesenharParagrafoJustificado(canvas, bloco.Texto, paints.Corpo, MarginLeft, ContentWidth, y, () => QuebrarPagina());
                    y += 8;
                    break;

                case ManualBlocoTipo.Item:
                    // Confere ANTES de desenhar o marcador: se nem a primeira linha do texto
                    // couber, quebra a página primeiro — senão o marcador ficava "solto" no fim
                    // de uma página e o texto inteiro pulava para a próxima.
                    if (y + AlturaLinha() > ContentBottom) QuebrarPagina();
                    canvas.Canvas.DrawCircle(MarginLeft + 3, y - 4, 2, new SKPaint { Color = CorDestaque, IsAntialias = true });
                    y = DesenharParagrafoJustificado(canvas, bloco.Texto, paints.Item, MarginLeft + 14, ContentWidth - 14, y, () => QuebrarPagina());
                    y += 6;
                    break;

                case ManualBlocoTipo.Dica:
                case ManualBlocoTipo.Aviso:
                case ManualBlocoTipo.Sucesso:
                    y = DesenharCaixaDestaque(canvas, bloco, paints.Corpo, y, () => QuebrarPagina());
                    y += 10;
                    break;
            }
        }
    }

    private static void DesenharRodape(SKCanvas canvas, SKPaint paint, int numeroPagina) =>
        canvas.DrawText(numeroPagina.ToString(), PageW - MarginRight, PageH - MarginBottom + 30,
            new SKPaint { Color = paint.Color, TextSize = paint.TextSize, IsAntialias = true, Typeface = paint.Typeface, TextAlign = SKTextAlign.Right });

    private static float DesenharCaixaDestaque(SKCanvasHolder canvas, ManualBloco bloco, SKPaint paintBase, float y, Action quebrarPagina)
    {
        var (corBarra, corFundo, rotulo) = bloco.Tipo switch
        {
            ManualBlocoTipo.Aviso => (SKColor.Parse("#E65100"), SKColor.Parse("#FFF3E0"), "ATENÇÃO"),
            ManualBlocoTipo.Sucesso => (SKColor.Parse("#2E7D32"), SKColor.Parse("#E8F5E9"), "PRONTO"),
            _ => (CorDestaque, SKColor.Parse("#EEF2FF"), "DICA"),
        };

        const float paddingX = 12f, paddingY = 8f, larguraBarra = 4f;
        var larguraTexto = ContentWidth - paddingX * 2 - larguraBarra - 6;
        var linhas = QuebrarLinhas(paintBase, bloco.Texto, larguraTexto);
        var alturaCaixa = AlturaCaixa(paintBase, bloco.Texto);

        if (y + alturaCaixa > ContentBottom) { quebrarPagina(); y = MarginTop; }

        using var fillFundo = new SKPaint { Color = corFundo, IsAntialias = true, Style = SKPaintStyle.Fill };
        using var fillBarra = new SKPaint { Color = corBarra, IsAntialias = true, Style = SKPaintStyle.Fill };
        using var paintRotulo = new SKPaint { Color = corBarra, TextSize = 10, IsAntialias = true, Typeface = Fonte(bold: true) };

        canvas.Canvas.DrawRect(MarginLeft, y, ContentWidth, alturaCaixa, fillFundo);
        canvas.Canvas.DrawRect(MarginLeft, y, larguraBarra, alturaCaixa, fillBarra);
        canvas.Canvas.DrawText(rotulo, MarginLeft + larguraBarra + 6, y + paddingY + 10, paintRotulo);

        var yTexto = y + paddingY + 26;
        foreach (var linha in linhas)
        {
            canvas.Canvas.DrawText(linha, MarginLeft + larguraBarra + 6, yTexto, paintBase);
            yTexto += AlturaLinha();
        }

        return y + alturaCaixa;
    }

    /// <summary>Desenha um parágrafo com quebra de linha e justificação (linhas cheias esticadas
    /// nos espaços entre palavras; a última linha do parágrafo fica alinhada à esquerda).</summary>
    private static float DesenharParagrafoJustificado(SKCanvasHolder canvas, string texto, SKPaint paint, float x, float largura, float y, Action quebrarPagina)
    {
        var linhas = QuebrarLinhas(paint, texto, largura);
        for (var i = 0; i < linhas.Count; i++)
        {
            if (y + AlturaLinha() > ContentBottom) { quebrarPagina(); y = MarginTop; }

            var ehUltima = i == linhas.Count - 1;
            var palavras = linhas[i].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (ehUltima || palavras.Length == 1)
            {
                canvas.Canvas.DrawText(linhas[i], x, y, paint);
            }
            else
            {
                var larguraPalavras = palavras.Sum(p => paint.MeasureText(p));
                var espacoTotal = largura - larguraPalavras;
                var espacoEntrePalavras = espacoTotal / (palavras.Length - 1);
                var cursorX = x;
                foreach (var palavra in palavras)
                {
                    canvas.Canvas.DrawText(palavra, cursorX, y, paint);
                    cursorX += paint.MeasureText(palavra) + espacoEntrePalavras;
                }
            }
            y += AlturaLinha();
        }
        return y;
    }

    private static float AlturaLinha() => TamanhoCorpo * EspacamentoLinha;

    private static List<string> QuebrarLinhas(SKPaint paint, string texto, float larguraMax)
    {
        var linhas = new List<string>();
        var palavras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var linhaAtual = string.Empty;

        foreach (var palavra in palavras)
        {
            var tentativa = linhaAtual.Length == 0 ? palavra : $"{linhaAtual} {palavra}";
            if (paint.MeasureText(tentativa) > larguraMax && linhaAtual.Length > 0)
            {
                linhas.Add(linhaAtual);
                linhaAtual = palavra;
            }
            else
            {
                linhaAtual = tentativa;
            }
        }
        if (linhaAtual.Length > 0) linhas.Add(linhaAtual);
        return linhas;
    }

    /// <summary>Envolve o padrão BeginPage/EndPage do SKDocument para permitir trocar de página
    /// de dentro de métodos auxiliares sem espalhar essa API por todo o serviço.</summary>
    private sealed class SKCanvasHolder : IDisposable
    {
        private readonly SKDocument _document;
        public SKCanvas Canvas { get; private set; }

        public SKCanvasHolder(SKDocument document, float width, float height)
        {
            _document = document;
            Width = width; Height = height;
            Canvas = document.BeginPage(width, height);
        }

        private float Width { get; }
        private float Height { get; }

        public void NovaPagina()
        {
            _document.EndPage();
            Canvas = _document.BeginPage(Width, Height);
        }

        public void Dispose() => _document.EndPage();
    }
}
