using Deck.Dominio;
using Deck.Servidor;

namespace Deck.Windows;

internal static class Programa
{
    /// <summary>Fixas, para o endereço no celular não mudar. As outras são reserva.</summary>
    private static readonly int[] Portas = [47470, 47471, 47472, 47473, 47474];

    /// <summary>
    /// O Windows usa --com-o-windows ao entrar. Opções de instalação: --instalar e --desinstalar (com --sem-perguntar). Só para desenvolvimento, e sem
    /// oferecer a instalação: --so-neste-pc e --dados PASTA.
    /// </summary>
    [STAThread]
    private static void Main(string[] argumentos)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            if (argumentos.Contains(Instalacao.Desinstalar)) Instalacao.Remover(perguntar: !argumentos.Contains("--sem-perguntar"));
            else if (argumentos.Contains(Instalacao.Instalar)) Instalacao.InstalarAgora(argumentos.Where(opcao => opcao != Instalacao.Instalar));
            else if (Instalacao.EstaRodandoInstalado || EmDesenvolvimento(argumentos) || Instalacao.Oferecer()) Abrir(argumentos);
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"O Deck não conseguiu continuar.\n\n{erro.Message}", "Deck", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void Abrir(string[] argumentos)
    {
        using var pedidoDeAbrir = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Deck.Abrir", out var primeiro);
        var comWindows = argumentos.Contains(InicioComWindows.Opcao);
        if (!primeiro)
        {
            if (!comWindows) pedidoDeAbrir.Set(); // O Deck já está aberto: ele mesmo mostra a janela.
            return;
        }
        using var pedidoDeSair = new EventWaitHandle(false, EventResetMode.AutoReset, Instalacao.PedidoDeSair);
        var contexto = new WindowsFormsSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(contexto);

        var opcoes = LerOpcoes(argumentos);
        var recursos = new RecursosDoComputador(
            locais => CriarExecutor(locais, contexto), new CatalogoDeProgramas(contexto),
            pasta => new LogosDoWindows(pasta, contexto), new EscolhaDeArquivo(contexto), new RedeDoWindows());
        var servidor = Task.Run(() => ServidorDoDeck.Iniciar(opcoes, recursos)).GetAwaiter().GetResult();
        using (var primeiroPlano = new ProgramaEmPrimeiroPlano(servidor.Painel.ProgramaMudou))
        using (var bandeja = new Bandeja(servidor, recursos.Rede, semJanela: comWindows))
        {
            var abrir = AoReceber(pedidoDeAbrir, () => contexto.Post(_ => bandeja.Abrir(), null));
            var sair = AoReceber(pedidoDeSair, () => contexto.Post(_ => bandeja.ExitThread(), null));
            Application.Run(bandeja);
            abrir.Unregister(null);
            sair.Unregister(null);
        }
        Task.Run(async () => await servidor.DisposeAsync()).Wait(TimeSpan.FromSeconds(5));
    }

    private static RegisteredWaitHandle AoReceber(WaitHandle pedido, Action acao) =>
        ThreadPool.RegisterWaitForSingleObject(pedido, (_, _) => acao(), null, Timeout.Infinite, executeOnlyOnce: false);

    private static ExecutorDeBotoes CriarExecutor(ILocaisEscolhidos locais, SynchronizationContext contexto) =>
        new(new DigitadorDeAtalhos(new TecladoDoWindows(), Thread.Sleep), new ComputadorWindows(locais, contexto));

    private static bool EmDesenvolvimento(string[] argumentos) =>
        argumentos.Contains("--so-neste-pc") || argumentos.Contains("--dados");

    private static OpcoesDoServidor LerOpcoes(string[] argumentos)
    {
        var posicao = Array.IndexOf(argumentos, "--dados");
        var pasta = posicao >= 0 && posicao + 1 < argumentos.Length
            ? argumentos[posicao + 1]
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Deck");
        var obs = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "obs-studio", "plugin_config", "obs-websocket", "config.json");
        return new OpcoesDoServidor(Portas, argumentos.Contains("--so-neste-pc"), pasta, obs);
    }
}
