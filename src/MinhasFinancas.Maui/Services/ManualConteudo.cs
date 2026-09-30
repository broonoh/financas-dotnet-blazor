namespace MinhasFinancas.Maui.Services;

public enum ManualBlocoTipo { Capitulo, Subcapitulo, Paragrafo, Item, Dica, Aviso, Sucesso }

public record ManualBloco(ManualBlocoTipo Tipo, string Texto);

/// <summary>
/// Conteúdo único do manual do usuário, usado tanto pela tela "Sobre o App" (exibição
/// colorida no próprio aplicativo) quanto pelo gerador de PDF em <see cref="ManualPdfService"/>.
/// Fica num só lugar para as duas versões nunca ficarem desatualizadas uma em relação à outra.
/// </summary>
public static class ManualConteudo
{
    public static IReadOnlyList<ManualBloco> Blocos { get; } = new List<ManualBloco>
    {
        new(ManualBlocoTipo.Capitulo, "Bem-vindo ao Minhas Finanças"),
        new(ManualBlocoTipo.Paragrafo,
            "O Minhas Finanças é um aplicativo para organizar sua vida financeira: quanto você recebe, " +
            "quanto gasta, o que ainda vai pagar e o que ainda vai receber. Este manual explica cada " +
            "tela do aplicativo e, principalmente, como elas se conectam — para que você cadastre tudo " +
            "na ordem certa e sem dúvidas, mesmo sem nenhuma experiência com aplicativos financeiros."),
        new(ManualBlocoTipo.Dica,
            "O aplicativo funciona totalmente offline: não precisa de internet nem de login. Na primeira " +
            "vez que você abre o app, um usuário é criado automaticamente só para este aparelho. Os " +
            "dados ficam guardados no próprio celular."),
        new(ManualBlocoTipo.Aviso,
            "Por guardar os dados só no aparelho, é essencial manter o backup em dia — veja o capítulo " +
            "\"Backup e segurança dos dados\". Se o celular for perdido, roubado ou quebrar sem um " +
            "backup salvo, as informações não podem ser recuperadas."),

        new(ManualBlocoTipo.Capitulo, "Como tudo se conecta"),
        new(ManualBlocoTipo.Paragrafo,
            "Antes de sair cadastrando receitas e despesas, é importante entender uma ideia simples: " +
            "existem cadastros de \"apoio\" — que servem só para organizar e classificar — e existem " +
            "os lançamentos do dia a dia, que usam esses cadastros de apoio."),
        new(ManualBlocoTipo.Subcapitulo, "Os quatro cadastros de apoio"),
        new(ManualBlocoTipo.Item,
            "Categorias — classificam receitas e despesas por assunto (ex.: Salário, Moradia, " +
            "Transporte, Saúde). Existem categorias de receita e categorias de despesa, cadastradas " +
            "separadamente na mesma tela."),
        new(ManualBlocoTipo.Item,
            "Forma de Pagamento — como uma despesa foi paga (ex.: Cartão de Crédito, Pix, Boleto, " +
            "Dinheiro)."),
        new(ManualBlocoTipo.Item,
            "Devedores — pessoas ou empresas que devem dinheiro a você. Usados na aba \"Contas a " +
            "Receber\", dentro de Despesas."),
        new(ManualBlocoTipo.Item,
            "Credores — pessoas, empresas ou instituições para quem você paga (ex.: o banco de um " +
            "financiamento, a loja de uma compra parcelada). É opcional informar um credor numa despesa."),
        new(ManualBlocoTipo.Subcapitulo, "Onde cada cadastro de apoio é usado"),
        new(ManualBlocoTipo.Item, "Uma Receita usa: Categoria (de receita)."),
        new(ManualBlocoTipo.Item,
            "Uma Despesa Fixa ou Extra usa: Categoria (de despesa), Forma de Pagamento e, se quiser, " +
            "um Credor."),
        new(ManualBlocoTipo.Item, "Uma Conta a Receber usa: um Devedor."),
        new(ManualBlocoTipo.Paragrafo,
            "Ou seja: se a lista de categorias, formas de pagamento, devedores ou credores estiver " +
            "vazia na hora de lançar algo, é porque falta cadastrá-los primeiro — o app não cria nada " +
            "disso sozinho."),
        new(ManualBlocoTipo.Subcapitulo, "Ordem recomendada para começar a usar o app"),
        new(ManualBlocoTipo.Item, "1º — Cadastre suas Categorias de receita e de despesa."),
        new(ManualBlocoTipo.Item, "2º — Cadastre as Formas de Pagamento que você costuma usar."),
        new(ManualBlocoTipo.Item,
            "3º — Se for controlar dinheiro emprestado a alguém, cadastre os Devedores. Se for " +
            "controlar financiamentos ou compras parceladas com uma origem específica, cadastre os " +
            "Credores."),
        new(ManualBlocoTipo.Item,
            "4º — A partir daí, lance suas Receitas e Despesas normalmente — os cadastros de apoio já " +
            "vão aparecer prontos para escolher nos formulários."),
        new(ManualBlocoTipo.Sucesso,
            "Seguindo essa ordem, você nunca precisa \"parar no meio\" de um lançamento para ir cadastrar " +
            "algo em outra tela."),

        new(ManualBlocoTipo.Capitulo, "Navegando pelo menu"),
        new(ManualBlocoTipo.Paragrafo,
            "Toque no ícone de menu (as três linhas horizontais), no canto superior esquerdo de qualquer tela, para abrir o menu " +
            "lateral com acesso a todas as telas do aplicativo, na mesma ordem descrita neste manual: " +
            "Dashboard, Parcelas, Resumo Mensal, Categorias, Devedores, Credores, Forma de Pagamento, " +
            "Receitas, Despesas, Gráficos, Sobre o App e Meu Perfil."),

        new(ManualBlocoTipo.Capitulo, "Dashboard"),
        new(ManualBlocoTipo.Paragrafo, "Tela inicial, com a visão geral das suas finanças do mês atual."),
        new(ManualBlocoTipo.Item, "Os cartões mostram Saldo do Mês, Receitas, Despesas e a Projeção dos próximos 30 dias."),
        new(ManualBlocoTipo.Item, "Role a tela para ver os gráficos de evolução dos últimos meses e a distribuição de despesas por categoria."),

        new(ManualBlocoTipo.Capitulo, "Parcelas"),
        new(ManualBlocoTipo.Paragrafo, "Lista todas as parcelas de despesas fixas com vencimento no mês escolhido."),
        new(ManualBlocoTipo.Item, "Escolha Mês e Ano nos seletores e toque em \"Atualizar\"."),
        new(ManualBlocoTipo.Item, "Os cartões no topo resumem: total do mês, pagas, pendentes e vencidas."),
        new(ManualBlocoTipo.Item, "Use os botões Todas / Vencidas / Pendentes / Pagas para filtrar a lista."),
        new(ManualBlocoTipo.Item, "Toque no botão de status em cada parcela para marcá-la como paga ou desfazer."),

        new(ManualBlocoTipo.Capitulo, "Resumo Mensal"),
        new(ManualBlocoTipo.Paragrafo,
            "Relatório consolidado do mês: despesas fixas, extras, receitas e contas a receber por " +
            "devedor, tudo num só lugar."),
        new(ManualBlocoTipo.Item, "Escolha o período com as setas do topo e visualize os totais de cada seção."),
        new(ManualBlocoTipo.Item, "Toque em \"Mostrar/ocultar\" em cada bloco para expandir e ver os itens detalhados."),

        new(ManualBlocoTipo.Capitulo, "Categorias"),
        new(ManualBlocoTipo.Paragrafo,
            "Cadastro das categorias usadas para classificar receitas e despesas. Escolha a aba " +
            "\"Receita\" ou \"Despesa\" no topo para cadastrar em cada lista separadamente."),
        new(ManualBlocoTipo.Item, "Digite o nome da categoria (ex.: Salário, Moradia, Transporte) e toque em \"Salvar\"."),
        new(ManualBlocoTipo.Item, "Toque em \"Editar\" ou \"Excluir\" em qualquer item da lista para alterá-lo."),
        new(ManualBlocoTipo.Aviso, "Não é possível cadastrar duas categorias com o mesmo nome (na mesma aba)."),

        new(ManualBlocoTipo.Capitulo, "Devedores"),
        new(ManualBlocoTipo.Paragrafo,
            "Cadastro das pessoas ou empresas que devem valores a você. É usado depois na aba " +
            "\"Contas a Receber\", dentro de Despesas."),
        new(ManualBlocoTipo.Item, "Digite o nome do devedor e toque em \"Salvar\". Edite ou exclua pela lista, do mesmo jeito."),

        new(ManualBlocoTipo.Capitulo, "Credores"),
        new(ManualBlocoTipo.Paragrafo,
            "Cadastro de pessoas, empresas ou instituições para quem você paga — usado, de forma " +
            "opcional, em Despesas Fixas e Extras (por exemplo, o banco de um financiamento). Mesmo " +
            "funcionamento da tela de Devedores."),

        new(ManualBlocoTipo.Capitulo, "Forma de Pagamento"),
        new(ManualBlocoTipo.Paragrafo,
            "Cadastro das formas de pagamento usadas nas despesas (ex.: Cartão de Crédito, Pix, " +
            "Boleto, Dinheiro). Mesmo funcionamento das telas de cadastro anteriores."),

        new(ManualBlocoTipo.Capitulo, "Receitas"),
        new(ManualBlocoTipo.Paragrafo, "Cadastro de todo dinheiro que entra: salário, freelas, vendas, etc."),
        new(ManualBlocoTipo.Item, "Use as setas de navegação do topo para escolher o mês exibido na lista."),
        new(ManualBlocoTipo.Item, "Preencha Descrição, Valor (R$), Data de Recebimento e Categoria, e toque em \"Salvar\"."),
        new(ManualBlocoTipo.Item,
            "\"Registrar para o próximo mês\" define em qual mês a receita conta no Resumo Mensal. Se a " +
            "data cair depois do dia 25, o app pergunta automaticamente se o valor deve contar no mês " +
            "atual ou no seguinte — por exemplo, um recebimento em 26/09 costuma fazer mais sentido como " +
            "receita de outubro."),
        new(ManualBlocoTipo.Item, "Toque em \"Editar\" ou \"Excluir\" em qualquer item da lista para alterá-lo."),
        new(ManualBlocoTipo.Item, "\"PDF\", no topo, gera um relatório das receitas do período selecionado."),

        new(ManualBlocoTipo.Capitulo, "Despesas"),
        new(ManualBlocoTipo.Paragrafo,
            "Tela com três abas, selecionadas pelos botões do topo: Fixas, Extras e A Receber."),
        new(ManualBlocoTipo.Subcapitulo, "Despesas Fixas"),
        new(ManualBlocoTipo.Paragrafo, "Gastos parcelados e recorrentes: financiamentos, assinaturas, compras parceladas, etc."),
        new(ManualBlocoTipo.Item,
            "Preencha Descrição, Valor da Parcela (o total é calculado automaticamente pela quantidade " +
            "de parcelas), Total de Parcelas, Data da Compra, Vencimento da 1ª Parcela, Categoria, " +
            "Forma de Pagamento e, se quiser, um Credor."),
        new(ManualBlocoTipo.Item, "Toque em \"Salvar\": as parcelas são geradas automaticamente, todas com o mesmo valor."),
        new(ManualBlocoTipo.Item, "\"Confirmação de Pagamento Massivo\" marca de uma vez todas as parcelas pendentes do período."),
        new(ManualBlocoTipo.Subcapitulo, "Despesas Extras"),
        new(ManualBlocoTipo.Paragrafo, "Gastos avulsos, não parcelados."),
        new(ManualBlocoTipo.Item,
            "Preencha Descrição, Valor, Data da Despesa, Categoria, Forma de Pagamento, Vencimento " +
            "(opcional) e Credor (opcional), e toque em \"Salvar\"."),
        new(ManualBlocoTipo.Subcapitulo, "Contas a Receber"),
        new(ManualBlocoTipo.Paragrafo, "Dinheiro que outras pessoas devem a você."),
        new(ManualBlocoTipo.Aviso, "Cadastre a pessoa em Devedores antes de registrar a dívida — a lista aparece vazia até isso ser feito."),
        new(ManualBlocoTipo.Item,
            "Selecione o Devedor, preencha Descrição, Valor da Parcela, Total de Parcelas, Data da " +
            "Compra e Vencimento da 1ª Parcela, e toque em \"Salvar\"."),
        new(ManualBlocoTipo.Item, "Na seção \"Exportar PDF por devedor\", escolha um devedor para exportar as parcelas dele no período."),

        new(ManualBlocoTipo.Capitulo, "Gráficos"),
        new(ManualBlocoTipo.Paragrafo, "Visão gráfica consolidada de receitas, despesas e contas a receber do período escolhido."),

        new(ManualBlocoTipo.Capitulo, "Backup e segurança dos dados"),
        new(ManualBlocoTipo.Paragrafo,
            "Como os dados ficam só neste aparelho, o backup é a única forma de não perdê-los se o " +
            "celular for perdido, roubado, trocado ou quebrar."),
        new(ManualBlocoTipo.Subcapitulo, "Backup automático"),
        new(ManualBlocoTipo.Sucesso,
            "O aplicativo já está configurado para que o Android inclua o banco de dados no backup " +
            "automático da sua conta Google — o mesmo backup que o sistema faz de tempos em tempos, " +
            "quando o aparelho está carregando e conectado ao Wi-Fi. Isso não exige nenhuma ação sua, " +
            "mas também não acontece na hora."),
        new(ManualBlocoTipo.Subcapitulo, "Backup manual"),
        new(ManualBlocoTipo.Paragrafo,
            "Para ter certeza de que existe uma cópia recente (por exemplo, antes de trocar de " +
            "aparelho), use o backup manual, na tela Meu Perfil:"),
        new(ManualBlocoTipo.Item, "Toque em \"Fazer Backup Agora\"."),
        new(ManualBlocoTipo.Item, "O Android abre a folha de compartilhamento, com os apps disponíveis para receber o arquivo."),
        new(ManualBlocoTipo.Item, "Escolha Google Drive (ou outro app de sua preferência, como e-mail) e confirme."),
        new(ManualBlocoTipo.Item, "Guarde esse arquivo em um local seguro — ele é uma cópia completa dos seus dados até aquele momento."),
        new(ManualBlocoTipo.Subcapitulo, "Restaurando um backup"),
        new(ManualBlocoTipo.Aviso,
            "Restaurar um backup substitui todos os dados atuais do aplicativo pelos dados do arquivo " +
            "escolhido. Essa ação não pode ser desfeita — use apenas ao configurar um aparelho novo ou " +
            "para reverter uma perda de dados, nunca só para conferir."),
        new(ManualBlocoTipo.Item, "Na tela Meu Perfil, toque em \"Restaurar Backup\"."),
        new(ManualBlocoTipo.Item, "Selecione o arquivo de backup salvo anteriormente (ex.: baixado do Google Drive)."),
        new(ManualBlocoTipo.Item, "Confirme a substituição dos dados quando o app perguntar."),
        new(ManualBlocoTipo.Item, "Feche e abra o aplicativo novamente para ver as informações restauradas."),

        new(ManualBlocoTipo.Capitulo, "Meu Perfil"),
        new(ManualBlocoTipo.Paragrafo,
            "Além dos recursos de backup, esta tela reúne seus dados pessoais (Nome, E-mail, Data de " +
            "Nascimento, Telefone)."),
        new(ManualBlocoTipo.Item, "Altere o que quiser e toque em \"Salvar Alterações\"."),
        new(ManualBlocoTipo.Item,
            "\"Sair do App\" encerra o aplicativo por completo (pede confirmação antes). Os dados " +
            "continuam salvos normalmente no aparelho — não é necessário usar esse botão para não " +
            "perder informações."),
    };
}
