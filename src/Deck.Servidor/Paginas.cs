using System.Text;
using Deck.Dominio;
using Microsoft.AspNetCore.Http;

namespace Deck.Servidor;

/// <summary>Entrega os arquivos das telas.</summary>
public static class Paginas
{
    /// <summary>Muda a cada compilação. Assim o celular sabe que deve recarregar as telas depois de uma atualização.</summary>
    public static readonly string Versao = typeof(Paginas).Module.ModuleVersionId.ToString("N");

    private static readonly string Cores = MontarCores();

    public static IResult Pagina(string caminho) =>
        Results.Text(ArquivosEmbutidos.LerTexto($"web/{caminho}").Replace("{{versao}}", Versao), "text/html; charset=utf-8");

    public static IResult Arquivo(string caminho, HttpContext contexto)
    {
        var tipo = ArquivosEmbutidos.TipoDe(caminho);
        if (tipo is null || ArquivosEmbutidos.Ler($"web/{caminho}") is not { } conteudo) return Results.NotFound();
        if (caminho.EndsWith(".ttf", StringComparison.Ordinal)) contexto.Response.Headers.CacheControl = "max-age=31536000";
        return Results.Bytes(conteudo, tipo);
    }

    /// <summary>O endereço leva o carimbo da imagem, então ela pode ficar guardada no navegador.</summary>
    public static IResult Logo(Imagem? logo, HttpContext contexto)
    {
        if (logo is null) return Results.NotFound();
        contexto.Response.Headers.CacheControl = "private, max-age=31536000";
        // Uma imagem SVG escolhida pela pessoa pode ter código dentro: aqui ele nunca roda.
        contexto.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";
        return Results.Bytes(logo.Conteudo, logo.Tipo);
    }

    public static IResult CoresEmCss() => Results.Text(Cores, "text/css; charset=utf-8");

    private static string MontarCores()
    {
        var css = new StringBuilder(":root{color-scheme:dark;");
        foreach (var (nome, valor) in ArquivosEmbutidos.LerDados<Dictionary<string, string>>("cores-estilo-novo.json"))
            if (nome != "_leia") css.Append($"--{nome.Replace('_', '-')}:{valor};");
        return css.Append('}').ToString();
    }
}
