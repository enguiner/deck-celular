using Deck.Dominio;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Deck.Servidor;

public static class RotasDoCelular
{
    public const string Conexao = "/ws";
    public const string Aplicativo = "/aplicativo";
    private const string CookieDaChave = "deck_chave";

    public static void Mapear(IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/", () => Paginas.Pagina("celular/index.html"));
        rotas.MapGet(Aplicativo, () => Paginas.Pagina("celular/aplicativo.html"));
        rotas.MapGet($"{Aplicativo}/Deck.apk", BaixarAplicativo);
        rotas.MapGet($"{Aplicativo}/versao", VersaoDoAplicativo);
        rotas.MapGet("/celular/{**arquivo}", (string arquivo, HttpContext contexto) => Paginas.Arquivo($"celular/{arquivo}", contexto));
        rotas.MapGet("/comum/cores.css", Paginas.CoresEmCss);
        rotas.MapGet("/comum/{**arquivo}", (string arquivo, HttpContext contexto) => Paginas.Arquivo($"comum/{arquivo}", contexto));
        rotas.MapGet("/logo/{id}", (string id, HttpContext contexto, Preferencias preferencias, ILogosDosProgramas logos) =>
            Autorizado(contexto, preferencias) is not null ? Paginas.Logo(logos.Ler(id), contexto) : Results.StatusCode(StatusCodes.Status401Unauthorized));
        rotas.MapGet("/api/situacao", Situacao);
        rotas.MapGet("/api/prova", Provar);
        rotas.MapPost("/api/parear", Parear);
        rotas.MapGet(Conexao, Conectar);
    }

    private static IResult BaixarAplicativo() =>
        ArquivosEmbutidos.Ler("aplicativo/Deck.apk") is { } conteudo
            ? Results.File(conteudo, "application/vnd.android.package-archive", "Deck.apk")
            : Results.NotFound();

    /// <summary>O aplicativo instalado pergunta isto para saber se deve se atualizar.</summary>
    private static IResult VersaoDoAplicativo() =>
        ArquivosEmbutidos.Ler("aplicativo/versao.txt") is { } versao ? Results.Bytes(versao, "text/plain") : Results.NotFound();

    private static IResult Situacao(HttpContext contexto, Preferencias preferencias) =>
        Results.Json(new { Autorizado = Autorizado(contexto, preferencias) is not null, Paginas.Versao }, Json.Opcoes);

    /// <summary>O aplicativo só entrega a chave depois desta resposta. Ela não serve para controlar nada.</summary>
    private static IResult Provar(string? celular, string? desafio, HttpContext contexto, Preferencias preferencias)
    {
        var conhecido = preferencias.Celulares.FirstOrDefault(item => item.Id == celular);
        if (conhecido is null || !ProvaDoComputador.DesafioValido(desafio)) return Results.NotFound();
        var endereco = $"{contexto.Connection.LocalIpAddress!.MapToIPv4()}:{contexto.Connection.LocalPort}";
        return Results.Text(ProvaDoComputador.Responder(conhecido.Resumo, endereco, desafio!));
    }

    private static IResult Parear(PedidoDeConexao pedido, HttpContext contexto, CodigoDeConexao codigo, Preferencias preferencias)
    {
        switch (codigo.Tentar(pedido.Codigo ?? ""))
        {
            case RespostaDoCodigo.Bloqueado: return Results.StatusCode(StatusCodes.Status429TooManyRequests);
            case RespostaDoCodigo.Errado: return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }
        var chave = preferencias.AutorizarCelular(Nome(contexto), contexto.Request.Cookies[CookieDaChave]);
        contexto.Response.Cookies.Append(CookieDaChave, chave, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            MaxAge = TimeSpan.FromDays(400),
        });
        return Results.NoContent();
    }

    private static async Task Conectar(
        HttpContext contexto, Preferencias preferencias, CelularesConectados celulares, PainelDoDeck painel,
        MedidorDeResposta medidor, TimeProvider relogio, IHostApplicationLifetime vida)
    {
        if (Autorizado(contexto, preferencias) is not { } celular)
        {
            contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
        if (!contexto.WebSockets.IsWebSocketRequest)
        {
            contexto.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        using var canal = await contexto.WebSockets.AcceptWebSocketAsync();
        var conexao = new ConexaoDoCelular(canal, painel, medidor, relogio);
        if (contexto.Request.Query["versao"] != Paginas.Versao)
        {
            await conexao.RecusarTelaAntiga();
            return;
        }
        preferencias.AnotarUso(celular, Nome(contexto), DateOnly.FromDateTime(relogio.GetLocalNow().DateTime));
        await celulares.Atender(conexao, celular.Id, vida.ApplicationStopping);
    }

    private static CelularAutorizado? Autorizado(HttpContext contexto, Preferencias preferencias) =>
        preferencias.ProcurarCelular(contexto.Request.Cookies[CookieDaChave]);

    private static string Nome(HttpContext contexto) => CelularAutorizado.NomePeloNavegador(contexto.Request.Headers.UserAgent.ToString());

    private sealed record PedidoDeConexao(string? Codigo);
}
