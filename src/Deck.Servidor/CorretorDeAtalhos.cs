using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>
/// Conserta os atalhos que saíram errados de fábrica até a versão 2, conferidos na lista oficial de cada programa.
/// Só troca o que ainda está como veio: um atalho que a pessoa mudou fica como está.
/// </summary>
public static class CorretorDeAtalhos
{
    public const int UltimaVersaoComErros = 2;

    private static readonly IReadOnlyList<Correcao> Correcoes =
    [
        // A crase não tem tecla própria no teclado brasileiro. O Premiere também aceita Ctrl + P.
        new("premiere.tela-cheia", Gestos.NomeDoToque, "Ctrl + `", "Ctrl + P"),
        new("affinity.formas", Gestos.NomeDoToque, "M", "U"),
        new("affinity.desfazer", Gestos.NomeDoSegurar, "Ctrl + Y", "Ctrl + Shift + Z"),
        new("affinity.bloquear", Gestos.NomeDoSegurar, "Ctrl + Shift + L", "Ctrl + Alt + Shift + L"),
    ];

    public static Configuracao Corrigir(Configuracao lida) => lida with { Perfis = [.. lida.Perfis.Select(Corrigir)] };

    private static Perfil Corrigir(Perfil perfil) => perfil with
    {
        Giratorio = [.. perfil.Giratorio.Select(funcao => perfil.Id == "premiere" ? CorrigirAudio(funcao) : funcao)],
        Paginas = [.. perfil.Paginas.Select(IReadOnlyList<Botao> (pagina) => [.. pagina.Select(Corrigir)])],
    };

    /// <summary>No Premiere em português, a tecla que aumenta o volume do clipe é outra.</summary>
    private static FuncaoDoGiratorio CorrigirAudio(FuncaoDoGiratorio funcao) =>
        funcao is { Esquerda: "[", Direita: "]" } ? funcao with { Direita = @"\" } : funcao;

    private static Botao Corrigir(Botao botao) =>
        Correcoes.Where(correcao => correcao.Botao == botao.Id).Aggregate(botao, (atual, correcao) => correcao.Aplicar(atual));

    private sealed record Correcao(string Botao, string Gesto, string Antes, string Depois)
    {
        public Botao Aplicar(Botao botao) =>
            botao.Gestos.Obter(Gesto) is { Tipo: Acao.Atalho } acao && acao.Valor == Antes
                ? botao with { Gestos = botao.Gestos.Com(Gesto, acao with { Valor = Depois }) }
                : botao;
    }
}