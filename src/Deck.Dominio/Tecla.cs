namespace Deck.Dominio;

public enum Tecla
{
    Ctrl, Shift, Alt, Win,
    A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
    N0, N1, N2, N3, N4, N5, N6, N7, N8, N9,
    F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
    Enter, Espaco, Tab, Esc, Delete, Backspace, Insert, Home, End, PageUp, PageDown, PrtSc,
    Esquerda, Direita, Cima, Baixo,
    Menos, Igual, AbreColchete, FechaColchete, Crase, Virgula, Ponto, Barra, BarraInvertida, PontoEVirgula, Apostrofo,
    MidiaAnterior, MidiaTocar, MidiaProxima, MidiaMudo, MidiaAumentar, MidiaAbaixar,
}

public static class Teclas
{
    public static readonly IReadOnlyList<Tecla> Modificadores = [Tecla.Ctrl, Tecla.Shift, Tecla.Alt, Tecla.Win];

    /// <summary>A posição destas teclas muda com o idioma do teclado, então o Windows é quem diz qual apertar.</summary>
    public static readonly IReadOnlyDictionary<Tecla, char> Sinais = new Dictionary<Tecla, char>
    {
        [Tecla.Menos] = '-', [Tecla.Igual] = '=', [Tecla.AbreColchete] = '[', [Tecla.FechaColchete] = ']', [Tecla.Crase] = '`',
        [Tecla.Virgula] = ',', [Tecla.Ponto] = '.', [Tecla.Barra] = '/', [Tecla.BarraInvertida] = '\\',
        [Tecla.PontoEVirgula] = ';', [Tecla.Apostrofo] = '\'',
    };

    private static readonly Dictionary<string, Tecla> PorNome = CriarNomes();

    public static bool EhModificador(this Tecla tecla) => Modificadores.Contains(tecla);

    public static Tecla Ler(string nome) =>
        PorNome.TryGetValue(nome.Trim(), out var tecla)
            ? tecla
            : throw new FormatException($"Tecla desconhecida: \"{nome}\"");

    private static Dictionary<string, Tecla> CriarNomes()
    {
        var nomes = Enum.GetValues<Tecla>()
            .Where(tecla => !tecla.ToString().StartsWith("Midia", StringComparison.Ordinal) && !Sinais.ContainsKey(tecla))
            .ToDictionary(tecla => tecla.ToString(), StringComparer.OrdinalIgnoreCase);
        for (var numero = 0; numero <= 9; numero++)
        {
            nomes.Remove($"N{numero}");
            nomes[numero.ToString()] = Tecla.N0 + numero;
        }
        foreach (var (tecla, sinal) in Sinais) nomes[sinal.ToString()] = tecla;
        nomes["Espaço"] = Tecla.Espaco;
        nomes["Tecla de mídia: anterior"] = Tecla.MidiaAnterior;
        nomes["Tecla de mídia: tocar"] = Tecla.MidiaTocar;
        nomes["Tecla de mídia: próxima"] = Tecla.MidiaProxima;
        nomes["Tecla de mídia: mudo"] = Tecla.MidiaMudo;
        nomes["Tecla de mídia: aumentar"] = Tecla.MidiaAumentar;
        nomes["Tecla de mídia: abaixar"] = Tecla.MidiaAbaixar;
        return nomes;
    }
}
