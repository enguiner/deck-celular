using Deck.Dominio;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Deck.Servidor;

/// <summary>Pedidos do editor de botões. Como tudo em /pc, só o próprio computador chega aqui.</summary>
public static class RotasDoEditor
{
    public static void Mapear(IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/pc/api/deck", (PainelDoDeck painel, EdicaoDosBotoes edicao, ILogosDosProgramas logos) =>
            Results.Json(Descrever(painel, edicao, logos), Json.Opcoes));
        rotas.MapGet("/pc/api/acoes", () => Results.Json(EdicaoDosBotoes.Acoes.Select(DescreverAcoes), Json.Opcoes));
        rotas.MapGet("/pc/api/programas", (EdicaoDosBotoes edicao) => Results.Json(new { Programas = edicao.Programas() }, Json.Opcoes));
        rotas.MapGet("/pc/api/aplicativos", (EdicaoDosBotoes edicao) => Results.Json(edicao.Aplicativos(), Json.Opcoes));
        rotas.MapPost("/pc/api/testar", (Pedido pedido, PainelDoDeck painel) =>
            Results.Json(painel.Testar(pedido.Id ?? "", pedido.Gesto ?? ""), Json.Opcoes));

        MapearEdicao(rotas, "acao", (edicao, pedido) =>
            edicao.MudarAcao(pedido.Id ?? "", pedido.Gesto ?? "", pedido.Nome ?? "", new Acao(pedido.Tipo ?? "", pedido.Valor ?? "")));
        MapearEdicao(rotas, "limpar", (edicao, pedido) => edicao.Limpar(pedido.Id ?? "", pedido.Gesto ?? ""));
        MapearEdicao(rotas, "copiar", (edicao, pedido) => edicao.Copiar(pedido.Outro ?? "", pedido.Id ?? ""));
        MapearEdicao(rotas, "aplicativo", (edicao, pedido) =>
            edicao.PorAplicativo(pedido.Id ?? "", pedido.Gesto ?? "", pedido.Nome ?? "", pedido.Processo));
        MapearEdicao(rotas, "lugar", (edicao, pedido) => edicao.TrocarDeLugar(pedido.Id ?? "", pedido.Outro ?? ""));
        MapearEdicao(rotas, "pagina", (edicao, pedido) => edicao.AdicionarPagina(pedido.Id ?? ""));
        MapearEdicao(rotas, "pagina/remover", (edicao, pedido) => edicao.RemoverPagina(pedido.Id ?? "", pedido.Indice));
        MapearEdicao(rotas, "giratorio", (edicao, pedido) => edicao.MudarGiratorio(pedido.Id ?? "", pedido.Indice,
            new FuncaoDoGiratorio(pedido.Nome ?? "", FuncaoDoGiratorio.Passos, pedido.Esquerda ?? "", pedido.Direita ?? "", pedido.Sensibilidade)));
        MapearEdicao(rotas, "troca", (edicao, pedido) => edicao.MudarTroca(pedido.Id ?? "", pedido.TrocaSozinho));
        MapearEdicao(rotas, "programas/remover", (edicao, pedido) => edicao.Remover(pedido.Id ?? ""));
        MapearEdicao(rotas, "desfazer", (edicao, _) => edicao.Desfazer());
        MapearEdicao(rotas, "exportar", (edicao, _) => edicao.Exportar());
        MapearEdicao(rotas, "importar", (edicao, _) => edicao.Importar());

        rotas.MapPost("/pc/api/programas", (Pedido pedido, EdicaoDosBotoes edicao, PainelDoDeck painel, ILogosDosProgramas logos) =>
        {
            string? novo = null;
            return Responder(() => novo = edicao.Adicionar(pedido.Nome ?? "", pedido.Processo), () => new { Deck = Descrever(painel, edicao, logos), Novo = novo });
        });
        rotas.MapPost("/pc/api/logo", (Pedido pedido, EdicaoDosBotoes edicao, PainelDoDeck painel, ILogosDosProgramas logos) =>
            Responder(() => { if (!logos.Trocar(pedido.Id ?? "")) throw new EdicaoInvalida("Nenhuma imagem foi escolhida."); },
                () => new { Deck = Descrever(painel, edicao, logos) }));
    }

    private static void MapearEdicao(IEndpointRouteBuilder rotas, string caminho, Action<EdicaoDosBotoes, Pedido> mudar) =>
        rotas.MapPost($"/pc/api/{caminho}", (Pedido pedido, EdicaoDosBotoes edicao, PainelDoDeck painel, ILogosDosProgramas logos) =>
            Responder(() => mudar(edicao, pedido), () => new { Deck = Descrever(painel, edicao, logos) }));

    private static IResult Responder(Action mudanca, Func<object> resposta)
    {
        try
        {
            mudanca();
            return Results.Json(resposta(), Json.Opcoes);
        }
        catch (EdicaoInvalida erro)
        {
            return Results.Json(new { Mensagem = erro.Message }, Json.Opcoes, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static object Descrever(PainelDoDeck painel, EdicaoDosBotoes edicao, ILogosDosProgramas logos) => new
    {
        edicao.PodeDesfazer,
        Logos = LogosDoDeck.Resumo(painel.Teclas, logos),
        Teclas = painel.Teclas.Select(tecla => new
        {
            tecla.Id,
            tecla.Nome,
            Logo = logos.Carimbo(tecla.Id),
            Desenho = Desenhos.DaTecla(tecla),
            Perfil = tecla.Principal.Id,
            tecla.Principal.TrocaSozinho,
            tecla.Principal.Giratorio,
            Paginas = tecla.Paginas.Select(pagina => new { Perfil = pagina.Perfil.Id, pagina.Indice, Botoes = pagina.Botoes.Select(botao => DescreverBotao(botao, LogosDoDeck.Descrever(botao, logos))) }),
        }),
    };

    private static object DescreverAcoes(TeclaDePrograma tecla) => new
    {
        tecla.Id,
        tecla.Nome,
        Botoes = tecla.Paginas.SelectMany(pagina => pagina.Botoes).Select(botao => DescreverBotao(botao)),
    };

    private static object DescreverBotao(Botao botao, object? aplicativo = null) =>
        new { botao.Id, botao.Nome, Desenho = Desenhos.De(botao.Icone), Aplicativo = aplicativo, botao.Gestos };

    /// <summary>Cada rota usa só os campos de que precisa.</summary>
    private sealed record Pedido(
        string? Id, string? Outro, string? Gesto, string? Nome, string? Tipo, string? Valor, string? Processo,
        int Indice, string? Esquerda, string? Direita, int Sensibilidade, bool TrocaSozinho);
}
