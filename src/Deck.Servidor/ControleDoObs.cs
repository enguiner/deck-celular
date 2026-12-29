using System.Net.WebSockets;
using System.Text.Json;
using Deck.Dominio;
using Microsoft.Extensions.Hosting;

namespace Deck.Servidor;

/// <summary>Procura o OBS, acompanha o que está ligado nele e faz o que as teclas pedem.</summary>
public sealed class ControleDoObs(string? caminhoDaConfiguracao, TimeProvider relogio) : BackgroundService
{
    public const string FaltaAbrir = "Abra o OBS no computador";
    public const string FaltaServidor = "Ligue o servidor WebSocket no OBS";
    public const string FaltaConfirmar = "Toque de novo para confirmar";

    private const int PontosPorPasso = 5;
    private const int MaximoDePassos = 24;
    private static readonly TimeSpan EntreTentativas = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan EntreLeituras = TimeSpan.FromMilliseconds(80);
    private static readonly TimeSpan TempoParaConfirmar = TimeSpan.FromSeconds(3);

    private readonly SemaphoreSlim _vez = new(1);
    private readonly SemaphoreSlim _novidade = new(0, 1);
    private volatile LigacaoComObs? _ligacao;
    private volatile bool _servidorDesligado;
    private long _confirmarAte;

    /// <summary>Verdadeiro depois que o OBS foi aberto alguma vez neste computador.</summary>
    public bool Instalado { get; private set; } = File.Exists(caminhoDaConfiguracao);

    /// <summary>Nulo sem ligação com o OBS.</summary>
    public EstadoDoObs? Estado { get; private set; }

    public bool EsperandoConfirmar => relogio.GetTimestamp() < Interlocked.Read(ref _confirmarAte);

    public event Action? InstalacaoMudou;
    public event Action? EstadoMudou;

    /// <param name="nome">Nome da tecla, para a mensagem do celular.</param>
    public async Task<ResultadoDoToque> Executar(ComandoDoObs comando, string nome)
    {
        if (_ligacao is not { } obs || Estado is not { } estado) return Falhou(MotivoSemLigacao());
        await _vez.WaitAsync();
        try { return await Fazer(obs, estado, comando, nome); }
        catch (PedidoRecusado recusa) { return Falhou(Explicar(comando, recusa.Codigo)); }
        catch (Exception erro) when (EhQueda(erro)) { return Falhou("O OBS não respondeu"); }
        finally { _vez.Release(); }
    }

    /// <returns>O motivo, quando não deu para mudar. Nulo quando deu certo.</returns>
    public async Task<string?> MudarVolume(VolumeDoObs lado, int passos)
    {
        if (_ligacao is not { } obs) return MotivoSemLigacao();
        await _vez.WaitAsync();
        try
        {
            if (Som(lado.Canal) is not { } som) return SemSom(lado.Canal);
            var pontos = lado.Sentido * Math.Min(Math.Abs(passos), MaximoDePassos) * PontosPorPasso;
            var volume = Math.Clamp(som.Volume + pontos, 0, 100);
            await obs.Pedir("SetInputVolume", new { inputName = som.Nome, inputVolumeMul = EstadoDoObs.ParaMultiplicador(volume) });
            // O próximo passo soma sobre este valor, sem esperar o aviso do OBS.
            Estado = Estado! with { Sons = new Dictionary<CanalDoObs, SomDoObs>(Estado.Sons) { [lado.Canal] = som with { Volume = volume } } };
        }
        catch (Exception erro) when (erro is PedidoRecusado || EhQueda(erro)) { return "O OBS não respondeu"; }
        finally { _vez.Release(); }
        EstadoMudou?.Invoke();
        return null;
    }

    protected override async Task ExecuteAsync(CancellationToken parar)
    {
        while (!parar.IsCancellationRequested)
        {
            var configuracao = ConfiguracaoDoObs.Ler(caminhoDaConfiguracao);
            _servidorDesligado = configuracao is { Ligado: false };
            NotarInstalacao();
            try
            {
                if (configuracao is { Ligado: true }) await Acompanhar(configuracao, parar);
            }
            catch (Exception erro) when (EhQueda(erro) || erro is PedidoRecusado)
            {
                // OBS fechado, senha trocada ou queda: tenta de novo daqui a pouco.
            }
            try { await Task.Delay(EntreTentativas, relogio, parar); }
            catch (OperationCanceledException) { return; }
        }
    }

    private static bool EhQueda(Exception erro) => erro is WebSocketException or OperationCanceledException or TimeoutException
        or JsonException or InvalidOperationException or KeyNotFoundException or FormatException;

    private static ResultadoDoToque Falhou(string motivo) => new(false, motivo);

    private void NotarInstalacao()
    {
        var existe = File.Exists(caminhoDaConfiguracao);
        if (existe == Instalado) return;
        Instalado = existe;
        InstalacaoMudou?.Invoke();
    }

    private async Task Acompanhar(ConfiguracaoDoObs configuracao, CancellationToken parar)
    {
        using var obs = await LigacaoComObs.Abrir(configuracao, parar);
        using var fim = CancellationTokenSource.CreateLinkedTokenSource(parar);
        obs.Aconteceu += _ => PedirLeitura();
        var escuta = obs.Escutar(fim.Token);
        try
        {
            Estado = await EstadoDoObs.Ler(obs);
            _ligacao = obs;
            EstadoMudou?.Invoke();
            var leitura = LerNovidades(obs, fim.Token);
            await await Task.WhenAny(escuta, leitura);
        }
        finally
        {
            (_ligacao, Estado) = (null, null);
            Interlocked.Exchange(ref _confirmarAte, 0);
            await fim.CancelAsync();
            EstadoMudou?.Invoke();
        }
    }

    private void PedirLeitura()
    {
        try { _novidade.Release(); }
        catch (SemaphoreFullException) { } // Já há uma leitura pedida, e ela verá esta mudança também.
    }

    /// <summary>Arrastar um volume gera muitos avisos: uma leitura por vez, com um respiro, mostra o valor final.</summary>
    private async Task LerNovidades(LigacaoComObs obs, CancellationToken parar)
    {
        while (true)
        {
            await _novidade.WaitAsync(parar);
            await _vez.WaitAsync(parar);
            try { Estado = await EstadoDoObs.Ler(obs); }
            catch (PedidoRecusado) { continue; } // A cena mudou no meio da leitura; o aviso dela já está a caminho.
            finally { _vez.Release(); }
            EstadoMudou?.Invoke();
            await Task.Delay(EntreLeituras, relogio, parar);
        }
    }

    private Task<ResultadoDoToque> Fazer(LigacaoComObs obs, EstadoDoObs estado, ComandoDoObs comando, string nome) => comando.Ordem switch
    {
        OrdemAoObs.Cena => Pedir(obs, nome, "SetCurrentProgramScene", new { sceneName = comando.Alvo }),
        OrdemAoObs.Transicao => Pedir(obs, nome, "TriggerStudioModeTransition"),
        OrdemAoObs.Capitulo => Pedir(obs, nome, "CreateRecordChapter"),
        OrdemAoObs.Gravacao => Alternar(obs, nome, "ToggleRecord", "outputActive"),
        OrdemAoObs.Mudo when Som(comando.Canal) is { } som => Alternar(obs, nome, "ToggleInputMute", "inputMuted", new { inputName = som.Nome }),
        OrdemAoObs.Mudo => Task.FromResult(Falhou(SemSom(comando.Canal))),
        OrdemAoObs.Fonte => MostrarFonte(obs, estado, comando.Alvo, nome),
        OrdemAoObs.Captura => Capturar(obs, estado, nome),
        _ => EntrarOuSairDoAr(obs, estado),
    };

    private static async Task<ResultadoDoToque> Pedir(LigacaoComObs obs, string nome, string pedido, object? dados = null)
    {
        await obs.Pedir(pedido, dados);
        return new ResultadoDoToque(true, $"{nome}: enviado");
    }

    private static async Task<ResultadoDoToque> Alternar(LigacaoComObs obs, string nome, string pedido, string campo, object? dados = null)
    {
        var ligado = (await obs.Pedir(pedido, dados)).GetProperty(campo).GetBoolean();
        return new ResultadoDoToque(true, $"{nome}: {(ligado ? "ligado" : "desligado")}");
    }

    private static async Task<ResultadoDoToque> MostrarFonte(LigacaoComObs obs, EstadoDoObs estado, string alvo, string nome)
    {
        if (estado.Fonte(alvo) is not { } fonte) return Falhou($"Esta cena não tem a fonte {alvo}");
        await obs.Pedir("SetSceneItemEnabled", new { sceneName = estado.Cena, sceneItemId = fonte.Id, sceneItemEnabled = !fonte.Visivel });
        return new ResultadoDoToque(true, $"{nome}: {(fonte.Visivel ? "desligado" : "ligado")}");
    }

    /// <summary>A imagem vai para a pasta onde o OBS guarda as gravações.</summary>
    private async Task<ResultadoDoToque> Capturar(LigacaoComObs obs, EstadoDoObs estado, string nome)
    {
        var pasta = (await obs.Pedir("GetRecordDirectory")).GetProperty("recordDirectory").GetString()!;
        var arquivo = Path.Combine(pasta, $"Deck {relogio.GetLocalNow():yyyy-MM-dd HH-mm-ss-fff}.png");
        return await Pedir(obs, nome, "SaveSourceScreenshot", new { sourceName = estado.Cena, imageFormat = "png", imageFilePath = arquivo });
    }

    /// <summary>Entrar no ar por engano seria grave: precisa de um segundo toque. Sair é imediato.</summary>
    private async Task<ResultadoDoToque> EntrarOuSairDoAr(LigacaoComObs obs, EstadoDoObs estado)
    {
        if (!estado.AoVivo && !EsperandoConfirmar)
        {
            Interlocked.Exchange(ref _confirmarAte, relogio.GetTimestamp() + (long)(TempoParaConfirmar.TotalSeconds * relogio.TimestampFrequency));
            EstadoMudou?.Invoke();
            _ = AvisarQuandoVencer();
            return Falhou(FaltaConfirmar);
        }
        Interlocked.Exchange(ref _confirmarAte, 0);
        // Pede o que a tecla mostrava: se o OBS mudou no meio, "alternar" faria o contrário.
        await obs.Pedir(estado.AoVivo ? "StopStream" : "StartStream");
        return new ResultadoDoToque(true, estado.AoVivo ? "Transmissão encerrada" : "Pedido para entrar ao vivo");
    }

    private async Task AvisarQuandoVencer()
    {
        await Task.Delay(TempoParaConfirmar + TimeSpan.FromMilliseconds(50), relogio);
        EstadoMudou?.Invoke();
    }

    private SomDoObs? Som(CanalDoObs canal) => Estado?.Sons.GetValueOrDefault(canal);

    private string MotivoSemLigacao() => _servidorDesligado ? FaltaServidor : FaltaAbrir;

    private static string SemSom(CanalDoObs canal) => canal switch
    {
        CanalDoObs.Microfone => "O OBS não tem microfone em Áudio global",
        CanalDoObs.SomDoPc => "O OBS não tem o som do PC em Áudio global",
        _ => "Crie um som chamado Música no OBS",
    };

    private static string Explicar(ComandoDoObs comando, int codigo) => (comando.Ordem, codigo) switch
    {
        (OrdemAoObs.Cena, PedidoRecusado.NaoEncontrado) => $"Crie a cena {comando.Alvo} no OBS",
        (OrdemAoObs.Transicao, PedidoRecusado.ModoEstudioDesligado) => "Ligue o modo estúdio no OBS",
        (OrdemAoObs.Capitulo, PedidoRecusado.GravacaoParada) => "Comece a gravar primeiro",
        (OrdemAoObs.Capitulo, _) => "Para marcar, grave em MP4 híbrido no OBS",
        _ => "O OBS não conseguiu. Veja a tela dele.",
    };
}
