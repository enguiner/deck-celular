using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Deck.Dominio;

namespace Deck.Servidor.Testes;

/// <summary>Servidor de verdade em uma porta livre, com teclado e computador de mentira.</summary>
public sealed class AmbienteDeTeste : IAsyncLifetime
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("deck-testes-").FullName;

    public TecladoFalso Teclado { get; } = new();
    public ComputadorFalso Computador { get; } = new();
    public CatalogoFalso Catalogo { get; } = new();
    public LogosFalsos Logos { get; } = new();
    public EscolhaFalsa Escolha { get; } = new();
    public RedeFalsa Rede { get; } = new();
    public string Pasta => _pasta;
    public string ConfiguracaoDoObs => Path.Combine(_pasta, "obs.json");
    public ServidorDoDeck Servidor { get; private set; } = null!;
    public string Base => $"http://127.0.0.1:{Servidor.Porta}";

    public async Task InitializeAsync() => Servidor = await ServidorDoDeck.Iniciar(
        new OpcoesDoServidor([0], SomenteNestePc: true, _pasta, ConfiguracaoDoObs),
        new RecursosDoComputador(
            _ => new ExecutorDeBotoes(new DigitadorDeAtalhos(Teclado, _ => { }), Computador), Catalogo, _ => Logos, Escolha, Rede));

    public async Task DisposeAsync()
    {
        await Servidor.DisposeAsync();
        Directory.Delete(_pasta, recursive: true);
    }

    public HttpClient CriarNavegador(CookieContainer? cookies = null, string? origem = null)
    {
        var navegador = new HttpClient(new HttpClientHandler { CookieContainer = cookies ?? new CookieContainer() })
        {
            BaseAddress = new Uri(Base),
        };
        navegador.DefaultRequestHeaders.Add("Origin", origem ?? Base);
        return navegador;
    }

    public async Task<string> CodigoNaTela()
    {
        using var pc = CriarNavegador();
        return (await pc.GetFromJsonAsync<JsonElement>("/pc/api/conexao")).GetProperty("codigo").GetString()!;
    }

    public async Task<CookieContainer> ParearCelular()
    {
        var cookies = new CookieContainer();
        using var celular = CriarNavegador(cookies);
        var resposta = await celular.PostAsJsonAsync("/api/parear", new { codigo = await CodigoNaTela() });
        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        return cookies;
    }

    public async Task<CelularDeTeste> ConectarCelular(CookieContainer? cookies, string? origem = null, string? versao = null)
    {
        var canal = new ClientWebSocket();
        canal.Options.Cookies = cookies;
        canal.Options.SetRequestHeader("Origin", origem ?? Base);
        await canal.ConnectAsync(new Uri($"ws://127.0.0.1:{Servidor.Porta}/ws?versao={versao ?? Paginas.Versao}"), new CancellationTokenSource(5000).Token);
        return new CelularDeTeste(canal);
    }
}

public sealed class CelularDeTeste(ClientWebSocket canal) : IDisposable
{
    private long _pulso;

    public WebSocketCloseStatus? MotivoDoFim => canal.CloseStatus;

    public Task Enviar(object mensagem) =>
        canal.SendAsync(JsonSerializer.SerializeToUtf8Bytes(mensagem), WebSocketMessageType.Text, true, default);

    public async Task Tocar(string id, long numero, long? pulso = null, string gesto = "toque") =>
        await Enviar(new { tipo = "tocar", id, gesto, numero, pulso = pulso ?? _pulso });

    /// <summary>Lê até chegar uma mensagem do tipo pedido. Nulo quando a conexão termina.</summary>
    public async Task<JsonElement?> Esperar(string tipo)
    {
        using var limite = new CancellationTokenSource(5000);
        while (await Ler(limite.Token) is { } mensagem)
        {
            var recebido = mensagem.GetProperty("tipo").GetString();
            if (recebido == "pulso") _pulso = mensagem.GetProperty("numero").GetInt64();
            if (recebido == tipo) return mensagem;
        }
        return null;
    }

    public void Dispose() => canal.Dispose();

    private async Task<JsonElement?> Ler(CancellationToken limite)
    {
        var texto = new StringBuilder();
        var espaco = new byte[16_384];
        WebSocketReceiveResult parte;
        do
        {
            parte = await canal.ReceiveAsync(espaco, limite);
            if (parte.MessageType == WebSocketMessageType.Close) return null;
            texto.Append(Encoding.UTF8.GetString(espaco, 0, parte.Count));
        } while (!parte.EndOfMessage);
        return JsonSerializer.Deserialize<JsonElement>(texto.ToString());
    }
}
