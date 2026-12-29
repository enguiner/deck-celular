namespace Deck.Dominio;

/// <summary>Uma das três funções do botão giratório: o que fazer em cada passo para a esquerda e para a direita.</summary>
/// <param name="Sensibilidade">De 1, uma volta grande por passo, a 5, passos bem curtos.</param>
public sealed record FuncaoDoGiratorio(string Nome, string Medida, string Esquerda, string Direita, int Sensibilidade = 3)
{
    /// <summary>Tempo da agulha. Só o plugin do Premiere sabe este valor; sem ele, o celular mostra os passos.</summary>
    public const string Tempo = "tempo";
    public const string Porcentagem = "porcentagem";
    public const string Passos = "passos";
    /// <summary>Porcentagem de um som do OBS, que informa o valor verdadeiro.</summary>
    public const string Obs = "obs";

    private const string RodaParaCima = "Roda do mouse: para cima";
    private const string RodaParaBaixo = "Roda do mouse: para baixo";
    private const string AumentarVolume = "Tecla de mídia: aumentar";
    private const string AbaixarVolume = "Tecla de mídia: abaixar";

    /// <summary>1 quando o lado desce a página, −1 quando sobe e 0 quando ele não é a roda do mouse.</summary>
    public static int SentidoDaRoda(string lado) => Sentido(lado, RodaParaBaixo, RodaParaCima);

    /// <summary>1 quando o lado aumenta o volume, −1 quando abaixa e 0 quando ele não mexe no volume.</summary>
    public static int SentidoDoVolume(string lado) => Sentido(lado, AumentarVolume, AbaixarVolume);

    /// <summary>1 quando o lado avança um quadro no Premiere, −1 quando volta e 0 quando faz outra coisa.</summary>
    public static int SentidoDaAgulha(string lado) => Sentido(lado, "Direita", "Esquerda");

    /// <summary>Vale só no perfil do Premiere: em outros programas, as setas fazem outra coisa.</summary>
    public bool MoveAgulha() => SentidoDaAgulha(Esquerda) != 0 && SentidoDaAgulha(Direita) != 0;

    /// <exception cref="FormatException">O lado não é a roda, o volume nem um atalho.</exception>
    public static void Conferir(string lado)
    {
        if (SentidoDaRoda(lado) == 0 && SentidoDoVolume(lado) == 0 && VolumeDoObs.Ler(lado) is null) Sequencia.Ler(lado);
    }

    public string Lado(int passos) => passos > 0 ? Direita : Esquerda;

    /// <summary>Som do OBS que esta função controla. Nulo quando os lados fazem outra coisa ou mexem em sons diferentes.</summary>
    public CanalDoObs? SomDoObs() =>
        VolumeDoObs.Ler(Esquerda) is { } esquerda && VolumeDoObs.Ler(Direita) is { } direita && esquerda.Canal == direita.Canal ? direita.Canal : null;

    /// <summary>A porcentagem precisa ser verdadeira: só o volume do Windows e os sons do OBS informam o valor.</summary>
    public string MedidaReal()
    {
        if (SomDoObs() is not null) return Obs;
        return SentidoDoVolume(Esquerda) != 0 && SentidoDoVolume(Direita) != 0 ? Porcentagem : Passos;
    }

    private static int Sentido(string lado, string positivo, string negativo)
    {
        lado = lado.Trim();
        if (lado.Equals(positivo, StringComparison.OrdinalIgnoreCase)) return 1;
        return lado.Equals(negativo, StringComparison.OrdinalIgnoreCase) ? -1 : 0;
    }
}
