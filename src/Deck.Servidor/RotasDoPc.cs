using System.Globalization;
using System.Text;
using Deck.Dominio;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using QRCoder;

namespace Deck.Servidor;

/// <summary>Telas do computador. A portaria só deixa chegar aqui quem está no próprio computador.</summary>
public static class RotasDoPc
{
    public const string Botoes = "/pc/";
    public const string ConectarCelular = "/pc/conectar";
    public const string InstalarNoCelular = "/pc/instalar";

    public static void Mapear(IEndpointRouteBuilder rotas)
    {
        rotas.MapGet(InstalarNoCelular, () => Paginas.Pagina("pc/instalar.html"));
        rotas.MapGet(Botoes, () => Paginas.Pagina("pc/index.html"));
        rotas.MapGet(ConectarCelular, () => Paginas.Pagina("pc/conectar.html"));
        rotas.MapGet("/pc/arquivos/{**arquivo}", (string arquivo, HttpContext contexto) => Paginas.Arquivo($"pc/{arquivo}", contexto));
        rotas.MapGet("/pc/logo/{id}", (string id, HttpContext contexto, ILogosDosProgramas logos) => Paginas.Logo(logos.Ler(id), contexto));
        rotas.MapGet("/pc/api/situacao", Situacao);
        rotas.MapPost("/pc/api/rede", (IRedeDoComputador rede) =>
        {
            rede.AbrirConfiguracao();
            return Results.NoContent();
        });
        rotas.MapGet("/pc/api/celulares", (Preferencias preferencias, CelularesConectados conectados) => Results.Json(Listar(preferencias, conectados), Json.Opcoes));
        rotas.MapPost("/pc/api/celulares/remover", async (PedidoDeRemocao pedido, Preferencias preferencias, CelularesConectados conectados) =>
        {
            await conectados.Remover(pedido.Id ?? "");
            return Results.Json(Listar(preferencias, conectados), Json.Opcoes);
        });
        rotas.MapGet("/pc/api/conexao", Conexao);
        rotas.MapGet("/pc/api/qr.svg", (HttpContext contexto, EnderecosDaRede enderecos) =>
            QrCode($"http://{Endereco(contexto, enderecos)}/"));
        rotas.MapGet("/pc/api/instalacao", Instalacao);
        rotas.MapGet("/pc/api/qr-instalar.svg", (HttpContext contexto, EnderecosDaRede enderecos) =>
            QrCode($"http://{Endereco(contexto, enderecos)}{RotasDoCelular.Aplicativo}"));
    }

    private static object Listar(Preferencias preferencias, CelularesConectados conectados) => new
    {
        Celulares = preferencias.Celulares.Select(celular => new
        {
            celular.Id, celular.Nome, UltimoUso = celular.UltimoUso?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            Conectado = conectados.EstaConectado(celular.Id),
        }),
    };

    private sealed record PedidoDeRemocao(string? Id);

    /// <summary>Com um celular conectado, a rede pública não está atrapalhando, e o aviso só incomodaria.</summary>
    private static IResult Situacao(
        CelularesConectados celulares, PainelDoDeck painel, ILogosDosProgramas logos, IRedeDoComputador rede, EnderecosDaRede enderecos) =>
        Results.Json(new
        {
            Celulares = celulares.Quantidade,
            Logos = LogosDoDeck.Resumo(painel.Teclas, logos),
            RedePublica = celulares.Quantidade == 0 && rede.EstaComoPublica(enderecos.Principal()),
        }, Json.Opcoes);

    /// <summary>Pedir o código também o mantém vivo: sem esta tela aberta, nenhum código funciona.</summary>
    private static IResult Conexao(HttpContext contexto, CodigoDeConexao codigo, EnderecosDaRede enderecos) =>
        Results.Json(new { Codigo = codigo.Atual(), Endereco = Endereco(contexto, enderecos) }, Json.Opcoes);

    /// <summary>Não pede código, para nenhum ficar valendo enquanto a pessoa só instala o aplicativo.</summary>
    private static IResult Instalacao(HttpContext contexto, EnderecosDaRede enderecos) =>
        Results.Json(new { Endereco = Endereco(contexto, enderecos) }, Json.Opcoes);

    private static string? Endereco(HttpContext contexto, EnderecosDaRede enderecos) =>
        enderecos.Principal() is { } endereco ? $"{endereco}:{contexto.Connection.LocalPort}" : null;

    private static IResult QrCode(string texto) => Results.Text(DesenharQrCode(texto), "image/svg+xml");

    /// <summary>Sempre escuro sobre claro: muitas câmeras não leem um QR Code invertido.</summary>
    private static string DesenharQrCode(string texto)
    {
        using var gerador = new QRCodeGenerator();
        using var codigo = gerador.CreateQrCode(texto, QRCodeGenerator.ECCLevel.M);
        var linhas = codigo.ModuleMatrix;
        var quadrados = new StringBuilder();
        for (var y = 0; y < linhas.Count; y++)
            for (var x = 0; x < linhas[y].Length; x++)
                if (linhas[y][x]) quadrados.Append($"M{x} {y}h1v1h-1z");
        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {linhas.Count} {linhas.Count}" shape-rendering="crispEdges"><path fill="#F5F5EE" d="M0 0h{linhas.Count}v{linhas.Count}H0z"/><path fill="#1F262B" d="{quadrados}"/></svg>
            """;
    }
}
