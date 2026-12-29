using System.Text.RegularExpressions;

namespace Deck.Servidor;

/// <param name="Resumo">SHA-256 da chave: o arquivo não serve para se passar por um celular.</param>
/// <param name="UltimoUso">Nulo até o celular conectar pela primeira vez com um Deck que anota isto.</param>
public sealed partial record CelularAutorizado(string Resumo, string Nome, DateOnly? UltimoUso = null)
{
    public const string SemNome = "Celular";
    private const int TamanhoDoNome = 40;

    /// <summary>Identifica o celular nas telas e na rede sem mostrar nada da chave.</summary>
    public string Id => ProvaDoComputador.IdDoCelular(Resumo);

    /// <summary>Tira o modelo do que o navegador conta. O Chrome esconde o modelo atrás da letra K.</summary>
    public static string NomePeloNavegador(string navegador)
    {
        if (navegador.Contains("iPhone")) return "iPhone";
        if (!navegador.Contains("Android")) return SemNome;
        var modelo = ModeloDoAndroid().Match(navegador).Groups[1].Value.Trim();
        return modelo is "" or "K" ? "Celular Android" : modelo[..Math.Min(modelo.Length, TamanhoDoNome)];
    }

    [GeneratedRegex(@"Android [^;)]+; ([^;]+?)(?: Build/|; wv|\) AppleWebKit)")]
    private static partial Regex ModeloDoAndroid();
}
