namespace Deck.Dominio;

/// <summary>Teclas apertadas juntas, na ordem em que são apertadas.</summary>
public sealed class Atalho
{
    private Atalho(IReadOnlyList<Tecla> teclas) => Teclas = teclas;

    public IReadOnlyList<Tecla> Teclas { get; }

    /// <summary>O Windows não aceita Win + L enviado por programa, então este atalho tem tratamento próprio.</summary>
    public bool BloqueiaOComputador => Teclas.SequenceEqual([Tecla.Win, Tecla.L]);

    /// <summary>Lê um texto como "Ctrl + Shift + S".</summary>
    public static Atalho Ler(string texto)
    {
        var teclas = texto.Split('+').Select(Dominio.Teclas.Ler).ToList();
        var antesDaUltima = teclas.Take(teclas.Count - 1);
        if (!antesDaUltima.All(tecla => tecla.EhModificador()) || teclas.Distinct().Count() != teclas.Count)
            throw new FormatException($"Atalho inválido: \"{texto}\"");
        return new Atalho(teclas);
    }
}
