using System.Net;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Deck.Servidor.Testes;

/// <summary>Um OBS de mentira que fala o protocolo obs-websocket 5 e confere a senha.</summary>
public sealed class ObsFalso : IDisposable
{
    private const string Senha = "senha-de-teste", Sal = "sal", Desafio = "desafio";

    private readonly HttpListener _escuta = new();
    private readonly SemaphoreSlim _vez = new(1);
    private WebSocket? _canal;

    public ObsFalso(int porta)
    {
        Porta = porta;
        _escuta.Prefixes.Add($"http://127.0.0.1:{porta}/");
        _escuta.Start();
        _ = Aceitar();
    }

    public int Porta { get; }
    public string Cena { get; private set; } = "Câmera";
    public string[] Cenas { get; init; } = ["Câmera", "Tela do PC", "Intervalo"];
    public bool Gravando { get; private set; }
    public bool AoVivo { get; private set; }
    public bool LegendaVisivel { get; private set; }
    public Dictionary<string, (bool Mudo, double Volume)> Sons { get; } = new() { ["Mic/Aux"] = (false, 0.216), ["Áudio do PC"] = (false, 1) };
    public List<string> Pedidos { get; } = [];
    public JsonNode? UltimosDados { get; private set; }

    public static int PortaLivre()
    {
        var porta = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        porta.Start();
        try { return ((IPEndPoint)porta.LocalEndpoint).Port; }
        finally { porta.Stop(); }
    }

    public void GravarConfiguracao(string caminho, bool ligado = true, string senha = Senha) => File.WriteAllText(caminho, JsonSerializer.Serialize(
        new { alerts_enabled = false, auth_required = true, first_load = false, server_enabled = ligado, server_password = senha, server_port = Porta }));

    /// <summary>Muda a cena pelo próprio OBS, sem o Deck pedir.</summary>
    public Task TrocarCena(string cena)
    {
        Cena = cena;
        return Avisar("CurrentProgramSceneChanged");
    }

    public void Dispose()
    {
        _canal?.Abort();
        _escuta.Close();
    }

    private async Task Aceitar()
    {
        try
        {
            while (true)
            {
                var contexto = await _escuta.GetContextAsync();
                _ = Atender((await contexto.AcceptWebSocketAsync(null)).WebSocket);
            }
        }
        catch (Exception erro) when (erro is HttpListenerException or ObjectDisposedException) { }
    }

    private async Task Atender(WebSocket canal)
    {
        try
        {
            await Enviar(canal, 0, new { obsWebSocketVersion = "5.6.0", rpcVersion = 1, authentication = new { challenge = Desafio, salt = Sal } });
            if ((string?)(await Ler(canal))["authentication"] != Resumir(Resumir(Senha + Sal) + Desafio))
            {
                await canal.CloseAsync((WebSocketCloseStatus)4009, "senha", default);
                return;
            }
            await Enviar(canal, 2, new { negotiatedRpcVersion = 1 });
            _canal = canal;
            while (true) await Responder(canal, await Ler(canal));
        }
        catch (Exception erro) when (erro is WebSocketException or ObjectDisposedException or InvalidOperationException or JsonException) { }
    }

    private async Task Responder(WebSocket canal, JsonNode pedido)
    {
        var tipo = (string)pedido["requestType"]!;
        var dados = pedido["requestData"];
        if (!tipo.StartsWith("Get", StringComparison.Ordinal)) lock (Pedidos) { Pedidos.Add(tipo); UltimosDados = dados; }
        var (codigo, resposta, evento) = Fazer(tipo, dados);
        await Enviar(canal, 7, new { requestType = tipo, requestId = (string)pedido["requestId"]!, requestStatus = new { result = codigo == 100, code = codigo }, responseData = resposta });
        if (evento is not null) await Avisar(evento);
    }

    private (int Codigo, object? Resposta, string? Evento) Fazer(string tipo, JsonNode? dados)
    {
        var som = (string?)dados?["inputName"];
        if (som is not null && !Sons.ContainsKey(som)) return (600, null, null);
        switch (tipo)
        {
            case "GetSceneList": return (100, new { currentProgramSceneName = Cena, scenes = Cenas.Select(nome => new { sceneName = nome }) }, null);
            case "GetRecordStatus": return (100, new { outputActive = Gravando }, null);
            case "GetStreamStatus": return (100, new { outputActive = AoVivo }, null);
            case "GetSceneItemList": return (100, new { sceneItems = new[] { new { sourceName = "Legenda", sceneItemId = 7, sceneItemEnabled = LegendaVisivel } } }, null);
            case "GetSpecialInputs": return (100, new { desktop1 = "Áudio do PC", desktop2 = (string?)null, mic1 = "Mic/Aux" }, null);
            case "GetInputMute": return (100, new { inputMuted = Sons[som!].Mudo }, null);
            case "GetInputVolume": return (100, new { inputVolumeMul = Sons[som!].Volume, inputVolumeDb = 0 }, null);
            case "GetRecordDirectory": return (100, new { recordDirectory = @"D:\Gravacoes" }, null);
            case "SetCurrentProgramScene" when !Cenas.Contains((string?)dados!["sceneName"]): return (600, null, null);
            case "SetCurrentProgramScene": Cena = (string)dados!["sceneName"]!; return (100, null, "CurrentProgramSceneChanged");
            case "SetSceneItemEnabled": LegendaVisivel = (bool)dados!["sceneItemEnabled"]!; return (100, null, "SceneItemEnableStateChanged");
            case "ToggleInputMute": Sons[som!] = (!Sons[som!].Mudo, Sons[som!].Volume); return (100, new { inputMuted = Sons[som!].Mudo }, "InputMuteStateChanged");
            case "SetInputVolume": Sons[som!] = (Sons[som!].Mudo, (double)dados!["inputVolumeMul"]!); return (100, null, "InputVolumeChanged");
            case "ToggleRecord": Gravando = !Gravando; return (100, new { outputActive = Gravando }, "RecordStateChanged");
            case "StartStream": AoVivo = true; return (100, null, "StreamStateChanged");
            case "StopStream": AoVivo = false; return (100, null, "StreamStateChanged");
            case "SaveSourceScreenshot": return (100, null, null);
            case "CreateRecordChapter": return (Gravando ? 100 : 501, null, null);
            case "TriggerStudioModeTransition": return (506, null, null);
            default: return (204, null, null);
        }
    }

    private Task Avisar(string evento) => _canal is { } canal ? Enviar(canal, 5, new { eventType = evento, eventIntent = 1, eventData = new { } }) : Task.CompletedTask;

    private async Task Enviar(WebSocket canal, int codigo, object dados)
    {
        await _vez.WaitAsync();
        try { await canal.SendAsync(JsonSerializer.SerializeToUtf8Bytes(new { op = codigo, d = dados }), WebSocketMessageType.Text, true, default); }
        finally { _vez.Release(); }
    }

    private static async Task<JsonNode> Ler(WebSocket canal)
    {
        var espaco = new byte[8192];
        var parte = await canal.ReceiveAsync(espaco, default);
        if (parte.MessageType == WebSocketMessageType.Close) throw new WebSocketException("fechou");
        return JsonNode.Parse(espaco.AsSpan(0, parte.Count))!["d"]!;
    }

    private static string Resumir(string texto) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
}
