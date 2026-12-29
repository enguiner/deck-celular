using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;

namespace Deck.Servidor.Testes;

public class SegurancaTestes : IAsyncLifetime
{
    private readonly AmbienteDeTeste _ambiente = new();

    public Task InitializeAsync() => _ambiente.InitializeAsync();
    public Task DisposeAsync() => _ambiente.DisposeAsync();

    [Fact]
    public async Task Recusa_conexao_sem_chave() =>
        await Assert.ThrowsAsync<WebSocketException>(() => _ambiente.ConectarCelular(null));

    [Fact]
    public async Task Recusa_chave_inventada()
    {
        var cookies = new CookieContainer();
        cookies.Add(new Uri(_ambiente.Base), new Cookie("deck_chave", new string('A', 64)));
        await Assert.ThrowsAsync<WebSocketException>(() => _ambiente.ConectarCelular(cookies));
    }

    [Fact]
    public async Task Recusa_WebSocket_aberto_por_outro_site()
    {
        var cookies = await _ambiente.ParearCelular();
        await Assert.ThrowsAsync<WebSocketException>(() => _ambiente.ConectarCelular(cookies, "http://site-malicioso.com"));
    }

    [Fact]
    public async Task Recusa_pedido_de_outro_site()
    {
        using var site = _ambiente.CriarNavegador(origem: "http://site-malicioso.com");
        var resposta = await site.PostAsJsonAsync("/pc/api/desfazer", new { });
        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Recusa_nome_de_computador_falso()
    {
        using var navegador = new HttpClient();
        var pedido = new HttpRequestMessage(HttpMethod.Get, $"{_ambiente.Base}/pc/api/conexao");
        pedido.Headers.Host = $"site-malicioso.com:{_ambiente.Servidor.Porta}";
        Assert.Equal(HttpStatusCode.Forbidden, (await navegador.SendAsync(pedido)).StatusCode);
    }

    /// <summary>Quem chega pelo endereço da rede, e não por localhost, não vê as telas do PC.</summary>
    [Fact]
    public async Task Telas_do_PC_nao_abrem_pelo_endereco_da_rede()
    {
        var endereco = _ambiente.Servidor.Enderecos.Principal();
        if (endereco is null) return; // Sem rede não há por onde entrar.
        using var navegador = new HttpClient();
        var telaDoPc = new HttpRequestMessage(HttpMethod.Get, $"{_ambiente.Base}/pc/api/conexao");
        telaDoPc.Headers.Host = $"{endereco}:{_ambiente.Servidor.Porta}";
        var telaDoCelular = new HttpRequestMessage(HttpMethod.Get, $"{_ambiente.Base}/api/situacao");
        telaDoCelular.Headers.Host = telaDoPc.Headers.Host;
        Assert.Equal(HttpStatusCode.Forbidden, (await navegador.SendAsync(telaDoPc)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await navegador.SendAsync(telaDoCelular)).StatusCode);
    }

    [Fact]
    public async Task Cinco_codigos_errados_bloqueiam()
    {
        await _ambiente.CodigoNaTela();
        using var celular = _ambiente.CriarNavegador();
        var respostas = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
            respostas.Add((await celular.PostAsJsonAsync("/api/parear", new { codigo = "errado" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, respostas[3]);
        Assert.Equal(HttpStatusCode.TooManyRequests, respostas[4]);
    }

    [Fact]
    public async Task Desconectar_todos_derruba_e_invalida_a_chave()
    {
        var cookies = await _ambiente.ParearCelular();
        using var celular = await _ambiente.ConectarCelular(cookies);
        await celular.Esperar("estado");
        await _ambiente.Servidor.Celulares.DesconectarTodos();
        Assert.Null(await celular.Esperar("nada"));
        Assert.Equal(ConexaoDoCelular.Desautorizado, (int)celular.MotivoDoFim!);
        await Assert.ThrowsAsync<WebSocketException>(() => _ambiente.ConectarCelular(cookies));
    }
}
