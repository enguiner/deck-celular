namespace Deck.Dominio;

/// <summary>Programa com logo no deck: um perfil ou uma tecla que abre um aplicativo.</summary>
/// <param name="Caminho">Onde está o executável, quando a pessoa o mostrou no computador.</param>
public sealed record ProgramaComLogo(string Id, IReadOnlyList<string> Processos, string? Caminho = null);

/// <summary>Regras da ação "aplicativo", que guarda o nome do executável, como "chrome.exe".</summary>
public static class Aplicativo
{
    public const string Explorador = "explorer.exe";

    /// <summary>Só o nome do arquivo: um caminho ou comando aqui abriria qualquer coisa no computador.</summary>
    public static bool Valido(string processo) =>
        processo.Length > ".exe".Length && processo.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
        && processo.IndexOfAny(['\\', '/', ':', '*', '?', '"', '<', '>', '|']) < 0;

    /// <summary>"Adobe Premiere Pro.exe" vira "app-adobe-premiere-pro-exe", que serve de nome de arquivo.</summary>
    public static string IdDoLogo(string processo) =>
        "app-" + string.Concat(processo.ToLowerInvariant().Select(letra => char.IsAsciiLetterOrDigit(letra) ? letra : '-'));

    /// <summary>Onde fica guardado o caminho que a pessoa mostrou no computador.</summary>
    public static string ChaveDoLocal(string processo) => $"aplicativo.{processo.ToLowerInvariant()}";
}
