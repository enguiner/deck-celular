using System.Net.WebSockets;
using System.Text.Json;
using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>Um celular ligado por WebSocket. Dele só chegam ids de tecla, o gesto, os passos do giratório e as medidas de tempo e de queda.</summary>
public sealed class ConexaoDoCelular(WebSocket canal, PainelDoDeck painel, MedidorDeResposta medidor, TimeProvider relogio)
{
    /// <summary>Avisa a página que a chave não vale mais e que ela deve pedir o código.</summary>
    public const int Desautorizado = 4001;

    private const int TamanhoMaximo = 512;
    private static readonly TimeSpan IntervaloDosPulsos = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan EsperaPorEnvio = TimeSpan.FromSeconds(3);

    private readonly FiltroDeToques _filtro = new(relogio);
    private readonly SemaphoreSlim _vezDeEnviar = new(1);

    public async Task Atender(CancellationToken parar)
    {
        using var fim = CancellationTokenSource.CreateLinkedTokenSource(parar);
        var pulsos = MandarPulsos(fim.Token);
        try
        {
            await EnviarEstado();
            await EnviarAgulha();
            await EnviarLuzes();
            await Receber(fim.Token);
        }
        catch (Exception erro) when (erro is WebSocketException or OperationCanceledException or JsonException or InvalidOperationException)
        {
            // Queda de rede ou mensagem inválida: a conexão termina e o celular tenta de novo.
        }
        finally
        {
            await fim.CancelAsync();
            await pulsos;
            canal.Abort();
        }
    }

    public Task EnviarEstado() => Enviar(painel.EstadoParaCelular);

    public Task EnviarAgulha() => Enviar(() => new { Tipo = "agulha", Tempo = painel.TempoDaAgulha });

    public Task EnviarLuzes() => Enviar(painel.Luzes);

    /// <summary>
    /// Uma tela de antes da atualização não conhece os controles novos. O estado leva a versão atual, que faz a
    /// tela se recarregar; as mais antigas mostram "O computador não respondeu", e "Tentar de novo" as renova.
    /// </summary>
    public async Task RecusarTelaAntiga()
    {
        await EnviarEstado();
        await Fechar(WebSocketCloseStatus.PolicyViolation);
    }

    public Task Desautorizar() => Fechar((WebSocketCloseStatus)Desautorizado);

    private async Task Fechar(WebSocketCloseStatus motivo)
    {
        try
        {
            using var limite = new CancellationTokenSource(EsperaPorEnvio);
            await canal.CloseOutputAsync(motivo, null, limite.Token);
        }
        catch (Exception erro) when (erro is WebSocketException or OperationCanceledException or InvalidOperationException)
        {
            canal.Abort();
        }
    }

    private async Task MandarPulsos(CancellationToken parar)
    {
        try
        {
            using var ritmo = new PeriodicTimer(IntervaloDosPulsos);
            do await Enviar(() => new { Tipo = "pulso", Numero = _filtro.NovoPulso(), Volume = painel.Volume() });
            while (await ritmo.WaitForNextTickAsync(parar));
        }
        catch (OperationCanceledException) { }
    }

    private async Task Receber(CancellationToken parar)
    {
        var espaco = new byte[TamanhoMaximo];
        while (canal.State == WebSocketState.Open)
        {
            var recebido = await canal.ReceiveAsync(espaco, parar);
            if (recebido.MessageType != WebSocketMessageType.Text || !recebido.EndOfMessage) return;
            // Desconectar os celulares muda o estado do canal: o que já estava na fila não é executado.
            if (canal.State != WebSocketState.Open) return;
            await Tratar(JsonSerializer.Deserialize<Mensagem>(espaco.AsSpan(0, recebido.Count), Json.Opcoes)!);
        }
    }

    private async Task Tratar(Mensagem mensagem)
    {
        switch (mensagem.Tipo)
        {
            case "tocar": await Tocar(mensagem); break;
            case "girar": await Girar(mensagem); break;
            case "fixar": painel.FixarPrograma(mensagem.Id ?? ""); break;
            case "medida": medidor.Anotar(mensagem.Tempo); break;
            case "queda": medidor.AnotarQueda(mensagem.Tempo); break;
        }
    }

    private async Task Tocar(Mensagem mensagem)
    {
        var avaliacao = _filtro.Avaliar(mensagem.Numero, mensagem.Pulso);
        if (avaliacao == Toque.Repetido) return;
        var resultado = avaliacao == Toque.Aceito
            ? await Task.Run(() => painel.Tocar(mensagem.Id ?? "", mensagem.Gesto ?? ""))
            : new ResultadoDoToque(false, "Rede lenta: toque de novo");
        await Enviar(() => new { Tipo = "resultado", mensagem.Numero, resultado.Enviado, resultado.Mensagem });
    }

    /// <summary>Giro atrasado é descartado em silêncio: a página já se mexeu ou o dedo já saiu.</summary>
    private async Task Girar(Mensagem mensagem)
    {
        if (_filtro.Avaliar(mensagem.Numero, mensagem.Pulso) != Toque.Aceito) return;
        var giro = await Task.Run(() => painel.Girar(mensagem.Id ?? "", mensagem.Funcao, mensagem.Passos));
        await Enviar(() => new { Tipo = "giro", giro.Mensagem, giro.Volume });
    }

    /// <summary>O conteúdo é montado só na vez de enviar, para um estado antigo nunca chegar depois do novo.</summary>
    private async Task Enviar(Func<object> montar)
    {
        await _vezDeEnviar.WaitAsync();
        try
        {
            if (canal.State != WebSocketState.Open) return;
            using var limite = new CancellationTokenSource(EsperaPorEnvio);
            var dados = JsonSerializer.SerializeToUtf8Bytes(montar(), Json.Opcoes);
            await canal.SendAsync(dados, WebSocketMessageType.Text, true, limite.Token);
        }
        catch (Exception erro) when (erro is WebSocketException or OperationCanceledException or InvalidOperationException)
        {
            canal.Abort();
        }
        finally
        {
            _vezDeEnviar.Release();
        }
    }

    private sealed record Mensagem(string? Tipo, string? Id, long Numero, long Pulso, string? Gesto, int Funcao, int Passos, double Tempo);
}
