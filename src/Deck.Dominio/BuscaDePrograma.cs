namespace Deck.Dominio;

public static class BuscaDePrograma
{
    /// <summary>
    /// Acha "Adobe Premiere Pro 2027" a partir de "Premiere Pro". Entre os que servem, vence o nome mais curto
    /// (sem "Beta" ou "Ajuda") e, no empate, a versão mais nova.
    /// </summary>
    public static string? MaisParecido(IEnumerable<string> instalados, string procurado) =>
        instalados
            .Where(nome => $" {nome} ".Contains($" {procurado} ", StringComparison.OrdinalIgnoreCase))
            .OrderBy(nome => nome.Length)
            .ThenByDescending(nome => nome, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
}
