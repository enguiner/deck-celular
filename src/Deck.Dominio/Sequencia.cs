using System.Globalization;
using System.Text.RegularExpressions;

namespace Deck.Dominio;

/// <summary>Um atalho ou, sem ele, uma espera.</summary>
public sealed record Passo(Atalho? Atalho, TimeSpan Pausa);

/// <summary>Lê textos como "Ctrl + S, Pausa 0,3 s, Ctrl + M". O separador é vírgula com espaço.</summary>
public static partial class Sequencia
{
    private const double MaximoDaPausa = 10;

    public static IReadOnlyList<Passo> Ler(string texto) => Separador().Split(texto.Trim()).Select(LerPasso).ToList();

    private static Passo LerPasso(string texto)
    {
        var pausa = Pausa().Match(texto);
        if (!pausa.Success) return new Passo(Dominio.Atalho.Ler(texto), TimeSpan.Zero);
        var segundos = double.Parse(pausa.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        if (segundos > MaximoDaPausa) throw new FormatException($"Pausa longa demais: \"{texto}\"");
        return new Passo(null, TimeSpan.FromSeconds(segundos));
    }

    [GeneratedRegex(@",\s+")]
    private static partial Regex Separador();

    [GeneratedRegex(@"^\s*Pausa\s+(\d{1,3}(?:[.,]\d{1,3})?)\s*s\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Pausa();
}
