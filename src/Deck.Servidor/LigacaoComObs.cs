using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Deck.Servidor;

/// <summary>O OBS respondeu que não pode fazer o que foi pedido.</summary>
public sealed class PedidoRecusado(int codigo) : Exception($"O OBS recusou o pedido: {codigo}")
{
    public const int GravacaoParada = 501;
    public const int ModoEstudioDesligado = 506;
    public const int NaoEncontrado = 600;

    public int Codigo => codigo;
}

/// <summary>Uma conexão com o OBS pelo protocolo obs-websocket 5, que já vem com ele.</summary>
public sealed class LigacaoComObs : IDisposable
{
    private const int TamanhoMaximo = 4_000_000;
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(2);

    // Números do protocolo.
    private const int Ola = 0, Identificar = 1, Identificado = 2, Evento = 5, Pedido = 6, Resposta = 7;

    private readonly ClientWebSocket _canal = new();
    private readonly SemaphoreSlim _vezDeEnviar = new(1);
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> _esperando = new();
    private long _numero;

    /// <summary>Chega com o tipo do evento, como "RecordStateChanged".</summary>
    public event Action<string>? Aconteceu;

    /// <exception cref="WebSocketException">O OBS está fechado ou recusou a senha.</exception>
    public static async Task<LigacaoComObs> Abrir(ConfiguracaoDoObs configuracao, CancellationToken parar)
    {
        var ligacao = new LigacaoComObs();
        try
        {
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(parar);
            limite.CancelAfter(Espera * 3);
            await ligacao._canal.ConnectAsync(new Uri($"ws://127.0.0.1:{configuracao.Porta}"), limite.Token);
            var ola = await ligacao.Ler(Ola, limite.Token);
            await ligacao.Enviar(Identificar, new { rpcVersion = 1, authentication = Autenticar(ola, configuracao.Senha ?? "") });
            await ligacao.Ler(Identificado, limite.Token);
            return ligacao;
        }
        catch
        {
            ligacao.Dispose();
            throw;
        }
    }

    /// <summary>Recebe respostas e eventos até a conexão cair.</summary>
    public async Task Escutar(CancellationToken parar)
    {
        try
        {
            while (true) Tratar(await Ler(parar));
        }
        finally
        {
            foreach (var espera in _esperando.Values) espera.TrySetException(new WebSocketException("O OBS fechou"));
        }
    }

    /// <exception cref="PedidoRecusado">O OBS entendeu, mas não pode fazer.</exception>
    /// <exception cref="TimeoutException">O OBS não respondeu a tempo.</exception>
    public async Task<JsonElement> Pedir(string tipo, object? dados = null)
    {
        var id = Interlocked.Increment(ref _numero).ToString();
        var espera = _esperando[id] = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            await Enviar(Pedido, new { requestType = tipo, requestId = id, requestData = dados });
            var resposta = await espera.Task.WaitAsync(Espera);
            var situacao = resposta.GetProperty("requestStatus");
            if (!situacao.GetProperty("result").GetBoolean()) throw new PedidoRecusado(situacao.GetProperty("code").GetInt32());
            return resposta.TryGetProperty("responseData", out var conteudo) ? conteudo : default;
        }
        finally { _esperando.TryRemove(id, out _); }
    }

    public void Dispose() => _canal.Dispose();

    /// <summary>A senha nunca é enviada: vai só uma prova de que o Deck a conhece.</summary>
    private static string? Autenticar(JsonElement ola, string senha)
    {
        if (!ola.TryGetProperty("authentication", out var pedido)) return null;
        var segredo = Resumir(senha + pedido.GetProperty("salt").GetString());
        return Resumir(segredo + pedido.GetProperty("challenge").GetString());
    }

    private static string Resumir(string texto) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));

    private void Tratar((int Codigo, JsonElement Dados) mensagem)
    {
        switch (mensagem.Codigo)
        {
            case Evento: Aconteceu?.Invoke(mensagem.Dados.GetProperty("eventType").GetString()!); break;
            case Resposta when _esperando.TryGetValue(mensagem.Dados.GetProperty("requestId").GetString()!, out var espera):
                espera.TrySetResult(mensagem.Dados);
                break;
        }
    }

    private async Task Enviar(int codigo, object dados)
    {
        var texto = JsonSerializer.SerializeToUtf8Bytes(new { op = codigo, d = dados });
        using var limite = new CancellationTokenSource(Espera);
        await _vezDeEnviar.WaitAsync(limite.Token);
        try { await _canal.SendAsync(texto, WebSocketMessageType.Text, true, limite.Token); }
        finally { _vezDeEnviar.Release(); }
    }

    private async Task<JsonElement> Ler(int esperado, CancellationToken parar)
    {
        var (codigo, dados) = await Ler(parar);
        return codigo == esperado ? dados : throw new WebSocketException($"O OBS respondeu {codigo} no lugar de {esperado}");
    }

    private async Task<(int Codigo, JsonElement Dados)> Ler(CancellationToken parar)
    {
        using var texto = new MemoryStream();
        var espaco = new byte[16_384];
        WebSocketReceiveResult parte;
        do
        {
            parte = await _canal.ReceiveAsync(espaco, parar);
            if (parte.MessageType == WebSocketMessageType.Close || texto.Length > TamanhoMaximo) throw new WebSocketException("O OBS encerrou a conexão");
            texto.Write(espaco, 0, parte.Count);
        } while (!parte.EndOfMessage);
        var mensagem = JsonSerializer.Deserialize<JsonElement>(texto.GetBuffer().AsSpan(0, (int)texto.Length));
        return (mensagem.GetProperty("op").GetInt32(), mensagem.GetProperty("d"));
    }
}
