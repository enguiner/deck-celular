using System.Net.WebSockets;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Deck.Servidor;

/// <summary>
/// Ligação com o plugin do Premiere, que conta o tempo da agulha e a move. O plugin não aceita conexões: é ele que
/// procura o Deck. Dele só se usa um tempo no formato certo; nada do que ele manda vira tecla ou comando.
/// </summary>
public sealed partial class AgulhaDoPremiere(TimeProvider relogio)
{
    public const string Processo = "Adobe Premiere Pro.exe";

    private const int TamanhoMaximo = 256;
    private const int MaximoDeQuadros = 24;
    private static readonly TimeSpan EsperaPorEnvio = TimeSpan.FromSeconds(1);

    private readonly Lock _trava = new();
    private readonly SemaphoreSlim _vezDeEnviar = new(1);
    private WebSocket? _plugin;
    private string? _tempo;

    public event Action? Mudou;

    /// <summary>Tempo escrito como na linha do tempo. Nulo sem o plugin ou sem uma sequência aberta.</summary>
    public string? Tempo { get { lock (_trava) return _tempo; } }

    /// <returns>Falso quando não há plugin ou sequência: quem chamou usa as teclas.</returns>
    public bool Mover(int quadros)
    {
        WebSocket plugin;
        lock (_trava)
        {
            if (_plugin is not { State: WebSocketState.Open } || _tempo is null) return false;
            plugin = _plugin;
        }
        _ = Enviar(plugin, Math.Clamp(quadros, -MaximoDeQuadros, MaximoDeQuadros));
        return true;
    }

    /// <summary>O último plugin a chegar é o que vale: o Premiere pode ter sido reaberto.</summary>
    public async Task Atender(WebSocket plugin, CancellationToken parar)
    {
        bool tinhaTempo;
        lock (_trava)
        {
            tinhaTempo = _tempo is not null;
            (_plugin, _tempo) = (plugin, null);
        }
        if (tinhaTempo) Mudou?.Invoke();
        try { await Receber(plugin, parar); }
        catch (Exception erro) when (erro is WebSocketException or OperationCanceledException or JsonException or InvalidOperationException)
        {
            // O Premiere fechou ou a mensagem não serve: o plugin tenta de novo sozinho.
        }
        finally
        {
            Anotar(plugin, null, saiu: true);
            plugin.Abort();
        }
    }

    private async Task Receber(WebSocket plugin, CancellationToken parar)
    {
        var espaco = new byte[TamanhoMaximo];
        while (plugin.State == WebSocketState.Open)
        {
            var recebido = await plugin.ReceiveAsync(espaco, parar);
            if (recebido.MessageType != WebSocketMessageType.Text || !recebido.EndOfMessage) return;
            var tempo = JsonSerializer.Deserialize<Aviso>(espaco.AsSpan(0, recebido.Count), Json.Opcoes)?.Tempo;
            Anotar(plugin, tempo is not null && FormatoDoTempo().IsMatch(tempo) ? tempo : null);
        }
    }

    private void Anotar(WebSocket plugin, string? tempo, bool saiu = false)
    {
        lock (_trava)
        {
            if (_plugin != plugin) return;
            if (saiu) _plugin = null;
            if (_tempo == tempo) return;
            _tempo = tempo;
        }
        Mudou?.Invoke();
    }

    /// <summary>O horário vai junto: se o Premiere estava travado, o plugin descarta o pedido velho.</summary>
    private async Task Enviar(WebSocket plugin, int quadros)
    {
        var pedido = JsonSerializer.SerializeToUtf8Bytes(new { Mover = quadros, Em = relogio.GetUtcNow().ToUnixTimeMilliseconds() }, Json.Opcoes);
        await _vezDeEnviar.WaitAsync();
        try
        {
            using var limite = new CancellationTokenSource(EsperaPorEnvio);
            await plugin.SendAsync(pedido, WebSocketMessageType.Text, true, limite.Token);
        }
        catch (Exception erro) when (erro is WebSocketException or OperationCanceledException or InvalidOperationException)
        {
            plugin.Abort();
        }
        finally { _vezDeEnviar.Release(); }
    }

    /// <summary>Horas, minutos, segundos e quadros; ou só quadros, ou pés e quadros, conforme o ajuste da sequência.</summary>
    [GeneratedRegex(@"\A-?[0-9]{1,8}([:;+.][0-9]{1,6}){0,3}\z")]
    private static partial Regex FormatoDoTempo();

    private sealed record Aviso(string? Tempo);
}
