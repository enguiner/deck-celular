using System.Reflection;
using System.Text;
using System.Text.Json;

namespace Deck.Servidor;

/// <summary>Páginas, fontes e dados que vão dentro do Deck.exe.</summary>
public static class ArquivosEmbutidos
{
    private static readonly Assembly Programa = typeof(ArquivosEmbutidos).Assembly;

    private static readonly Dictionary<string, string> Nomes = Programa.GetManifestResourceNames()
        .ToDictionary(nome => nome.Replace('\\', '/'));

    private static readonly Dictionary<string, string> Tipos = new()
    {
        [".html"] = "text/html; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".ttf"] = "font/ttf",
        [".png"] = "image/png",
    };

    public static byte[]? Ler(string caminho)
    {
        if (!Nomes.TryGetValue(caminho, out var nome)) return null;
        using var origem = Programa.GetManifestResourceStream(nome)!;
        using var copia = new MemoryStream();
        origem.CopyTo(copia);
        return copia.ToArray();
    }

    public static string LerTexto(string caminho) =>
        Encoding.UTF8.GetString(Ler(caminho) ?? throw new FileNotFoundException(caminho));

    public static T LerDados<T>(string nome) =>
        JsonSerializer.Deserialize<T>(LerTexto($"dados/{nome}"), Json.Opcoes)!;

    /// <summary>Nulo quando o arquivo não é um dos tipos que o servidor entrega.</summary>
    public static string? TipoDe(string caminho) => Tipos.GetValueOrDefault(Path.GetExtension(caminho));
}
