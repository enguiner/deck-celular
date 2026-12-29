namespace Deck.Dominio;

public enum OrdemAoObs { Cena, Mudo, Transicao, Fonte, Captura, Capitulo, Gravacao, Transmissao }

public enum CanalDoObs { Microfone, SomDoPc, Musica }

/// <summary>O que uma tecla pede ao OBS, escrito em português, como "Cena: Câmera".</summary>
/// <param name="Alvo">Nome da cena ou da fonte, igual ao que está no OBS.</param>
public sealed record ComandoDoObs(OrdemAoObs Ordem, string Alvo = "", CanalDoObs Canal = default)
{
    private const string Cena = "Cena:";
    private const string Fonte = "Mostrar fonte:";

    private static readonly Dictionary<string, ComandoDoObs> Fixos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Mudo: microfone"] = new(OrdemAoObs.Mudo, Canal: CanalDoObs.Microfone),
        ["Mudo: som do PC"] = new(OrdemAoObs.Mudo, Canal: CanalDoObs.SomDoPc),
        ["Mudo: música"] = new(OrdemAoObs.Mudo, Canal: CanalDoObs.Musica),
        ["Fazer transição"] = new(OrdemAoObs.Transicao),
        ["Captura de tela"] = new(OrdemAoObs.Captura),
        ["Criar capítulo"] = new(OrdemAoObs.Capitulo),
        ["Iniciar ou parar gravação"] = new(OrdemAoObs.Gravacao),
        ["Iniciar ou parar transmissão"] = new(OrdemAoObs.Transmissao),
    };

    /// <exception cref="FormatException">O texto não é um pedido conhecido.</exception>
    public static ComandoDoObs Ler(string valor)
    {
        valor = valor.Trim();
        if (Fixos.TryGetValue(valor, out var fixo)) return fixo;
        return ComAlvo(valor, Cena, OrdemAoObs.Cena) ?? ComAlvo(valor, Fonte, OrdemAoObs.Fonte)
            ?? throw new FormatException($"Pedido desconhecido ao OBS: {valor}");
    }

    private static ComandoDoObs? ComAlvo(string valor, string inicio, OrdemAoObs ordem) =>
        valor.StartsWith(inicio, StringComparison.OrdinalIgnoreCase) && valor[inicio.Length..].Trim() is { Length: > 0 } alvo
            ? new ComandoDoObs(ordem, alvo)
            : null;
}

/// <summary>Um lado do giratório que mexe no volume de um som do OBS.</summary>
/// <param name="Sentido">1 aumenta, −1 baixa.</param>
public sealed record VolumeDoObs(CanalDoObs Canal, int Sentido)
{
    private static readonly Dictionary<string, VolumeDoObs> Lados = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Aumentar o microfone"] = new(CanalDoObs.Microfone, 1),
        ["Baixar o microfone"] = new(CanalDoObs.Microfone, -1),
        ["Aumentar o som do PC"] = new(CanalDoObs.SomDoPc, 1),
        ["Baixar o som do PC"] = new(CanalDoObs.SomDoPc, -1),
        ["Aumentar a música"] = new(CanalDoObs.Musica, 1),
        ["Baixar a música"] = new(CanalDoObs.Musica, -1),
    };

    /// <returns>Nulo quando o lado faz outra coisa.</returns>
    public static VolumeDoObs? Ler(string lado) => Lados.GetValueOrDefault(lado.Trim());
}
