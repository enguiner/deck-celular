namespace Deck.Dominio;

/// <summary>Recusa, com uma explicação, o que não funcionaria ao tocar ou girar.</summary>
internal static class ConferenciaDaEdicao
{
    private const int MaximoDoNome = 30;
    private const int MaximoDoNomeDaFuncao = 12;
    private const int MaximoDoValor = 200;
    private const string AjudaDoAtalho = "Escreva as teclas assim: Ctrl + Shift + S";

    public static void Botao(string nome, Acao acao)
    {
        if (nome.Length == 0) throw new EdicaoInvalida("Dê um título à tecla.");
        if (nome.Length > MaximoDoNome) throw new EdicaoInvalida($"Use até {MaximoDoNome} letras no título.");
        if (acao.Valor.Length > MaximoDoValor) throw new EdicaoInvalida("O texto ficou comprido demais.");
        switch (acao.Tipo)
        {
            case Acao.Atalho: Teclas(() => Atalho.Ler(acao.Valor), AjudaDoAtalho); break;
            case Acao.Sequencia: Teclas(() => Sequencia.Ler(acao.Valor), "Separe os passos assim: Ctrl + S, Pausa 0,3 s, Ctrl + M"); break;
            case Acao.Obs: Teclas(() => ComandoDoObs.Ler(acao.Valor), "Escreva como na lista de ações do OBS, por exemplo: Cena: Câmera"); break;
            case Acao.Site: Site(acao.Valor); break;
            case Acao.Programa when acao.Valor.Length == 0: throw new EdicaoInvalida("Escreva o nome do programa, como Chrome.");
            case Acao.Aplicativo when !Aplicativo.Valido(acao.Valor): throw new EdicaoInvalida("Escolha o aplicativo na coluna Ações, em Aplicativos.");
            case Acao.Pasta when acao.Valor.Length == 0: throw new EdicaoInvalida("Escreva Downloads, o caminho da pasta ou Escolher pasta.");
            case Acao.Texto when acao.Valor.Length == 0: throw new EdicaoInvalida("Escreva o texto que a tecla vai digitar.");
            case Acao.Programa or Acao.Aplicativo or Acao.Pasta or Acao.Texto: break;
            default: throw new EdicaoInvalida("Este tipo de ação ainda não está disponível.");
        }
    }

    public static void Funcao(FuncaoDoGiratorio funcao)
    {
        if (funcao.Nome.Length is 0 or > MaximoDoNomeDaFuncao) throw new EdicaoInvalida($"Dê um nome à função, com até {MaximoDoNomeDaFuncao} letras.");
        if (funcao.Sensibilidade is < 1 or > 5) throw new EdicaoInvalida("A sensibilidade vai de 1 a 5.");
        foreach (var lado in new[] { funcao.Esquerda, funcao.Direita })
        {
            if (lado.Length > MaximoDoValor) throw new EdicaoInvalida("O texto ficou comprido demais.");
            Teclas(() => FuncaoDoGiratorio.Conferir(lado), AjudaDoAtalho);
        }
    }

    /// <summary>Só endereços da internet: um caminho ou comando aqui abriria qualquer coisa no computador.</summary>
    private static void Site(string endereco)
    {
        if (!Uri.TryCreate(endereco, UriKind.Absolute, out var lido) || lido.Scheme is not ("http" or "https"))
            throw new EdicaoInvalida("Escreva o endereço completo, como https://www.youtube.com");
    }

    private static void Teclas(Action ler, string ajuda)
    {
        try { ler(); }
        catch (FormatException) { throw new EdicaoInvalida(ajuda); }
    }
}
