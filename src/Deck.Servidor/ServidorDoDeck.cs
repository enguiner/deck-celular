using System.Net;
using System.Security.Cryptography;
using Deck.Dominio;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Deck.Servidor;

/// <param name="Portas">Tentadas em ordem, até achar uma livre.</param>
/// <param name="SomenteNestePc">Para desenvolvimento: não abre a porta para a rede nem aciona o firewall.</param>
/// <param name="ConfiguracaoDoObs">Arquivo em que o OBS guarda a porta e a senha do servidor WebSocket dele.</param>
public sealed record OpcoesDoServidor(IReadOnlyList<int> Portas, bool SomenteNestePc, string PastaDosDados, string? ConfiguracaoDoObs = null);

/// <summary>O que o servidor usa do computador. Nos testes, tudo é de mentira.</summary>
public sealed record RecursosDoComputador(
    Func<ILocaisEscolhidos, ExecutorDeBotoes> CriarExecutor, ICatalogoDeProgramas Catalogo,
    Func<string, ILogosDosProgramas> CriarLogos, IEscolhaDeArquivo Escolha, IRedeDoComputador Rede);

public sealed class ServidorDoDeck : IAsyncDisposable
{
    private readonly WebApplication _aplicacao;

    private readonly RespostaAosCelulares _resposta;

    private ServidorDoDeck(WebApplication aplicacao, IPAddress escuta)
    {
        _aplicacao = aplicacao;
        Porta = new Uri(aplicacao.Urls.First()).Port;
        _resposta = new RespostaAosCelulares(escuta, Porta);
    }

    public int Porta { get; }
    public PainelDoDeck Painel => Obter<PainelDoDeck>();
    public Preferencias Preferencias => Obter<Preferencias>();
    public CelularesConectados Celulares => Obter<CelularesConectados>();
    public MedidorDeResposta Medidor => Obter<MedidorDeResposta>();
    public EnderecosDaRede Enderecos => Obter<EnderecosDaRede>();

    public static async Task<ServidorDoDeck> Iniciar(OpcoesDoServidor opcoes, RecursosDoComputador recursos, TimeProvider? relogio = null)
    {
        var logos = recursos.CriarLogos(Path.Combine(opcoes.PastaDosDados, "icones"));
        foreach (var porta in opcoes.Portas)
        {
            var aplicacao = Montar(opcoes, porta, recursos, logos, relogio ?? TimeProvider.System);
            try
            {
                await aplicacao.StartAsync();
                return new ServidorDoDeck(aplicacao, Escuta(opcoes));
            }
            catch (IOException)
            {
                await aplicacao.DisposeAsync(); // Porta ocupada por outro programa.
            }
        }
        throw new IOException("Nenhuma porta livre para o Deck");
    }

    public async ValueTask DisposeAsync()
    {
        _resposta.Dispose();
        await _aplicacao.StopAsync();
        await _aplicacao.DisposeAsync();
    }

    private static IPAddress Escuta(OpcoesDoServidor opcoes) => opcoes.SomenteNestePc ? IPAddress.Loopback : IPAddress.Any;

    private T Obter<T>() where T : notnull => _aplicacao.Services.GetRequiredService<T>();

    private static WebApplication Montar(
        OpcoesDoServidor opcoes, int porta, RecursosDoComputador recursos, ILogosDosProgramas logos, TimeProvider relogio)
    {
        var construtor = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
        construtor.WebHost.UseKestrelCore().ConfigureKestrel(kestrel =>
        {
            kestrel.Listen(Escuta(opcoes), porta);
            kestrel.Limits.MaxRequestBodySize = 1024;
            kestrel.AddServerHeader = false;
        });
        construtor.Logging.AddProvider(new ArquivoDeErros(Path.Combine(opcoes.PastaDosDados, "erros.log")));
        RegistrarServicos(construtor.Services, opcoes, recursos.CriarExecutor, relogio);
        construtor.Services.AddSingleton(recursos.Catalogo);
        construtor.Services.AddSingleton(logos);
        construtor.Services.AddSingleton(recursos.Escolha);
        construtor.Services.AddSingleton(recursos.Rede);

        var aplicacao = construtor.Build();
        var portaria = aplicacao.Services.GetRequiredService<Portaria>();
        aplicacao.Use(seguir => contexto => portaria.Conferir(contexto, seguir));
        aplicacao.UseWebSockets();
        aplicacao.UseRouting();
        RotasDoCelular.Mapear(aplicacao);
        RotasDoPc.Mapear(aplicacao);
        RotasDoEditor.Mapear(aplicacao);
        RotaDoPremiere.Mapear(aplicacao);
        return aplicacao;
    }

    private static void RegistrarServicos(
        IServiceCollection servicos, OpcoesDoServidor opcoes, Func<ILocaisEscolhidos, ExecutorDeBotoes> criarExecutor, TimeProvider relogio)
    {
        var repositorio = new RepositorioDeConfiguracao(
            Path.Combine(opcoes.PastaDosDados, "perfis.json"),
            ArquivosEmbutidos.LerDados<Configuracao>("perfis-iniciais.json"), relogio);
        servicos.AddRoutingCore();
        servicos.Configure<HostOptions>(host => host.ShutdownTimeout = TimeSpan.FromMilliseconds(300));
        servicos.AddSingleton(relogio);
        servicos.AddSingleton(new Preferencias(repositorio));
        servicos.AddSingleton(provedor => criarExecutor(provedor.GetRequiredService<Preferencias>()));
        servicos.AddSingleton(new CodigoDeConexao(relogio, () => RandomNumberGenerator.GetInt32(10_000).ToString("0000")));
        servicos.AddSingleton<AgulhaDoPremiere>();
        servicos.AddSingleton(_ => new ControleDoObs(opcoes.ConfiguracaoDoObs, relogio));
        servicos.AddHostedService(provedor => provedor.GetRequiredService<ControleDoObs>());
        servicos.AddSingleton<PainelDoDeck>();
        servicos.AddSingleton<ArquivoDeTeclas>();
        servicos.AddSingleton<EdicaoDosBotoes>();
        servicos.AddSingleton<CelularesConectados>();
        servicos.AddSingleton(_ => new MedidorDeResposta(Path.Combine(opcoes.PastaDosDados, "resposta.json"), relogio));
        servicos.AddSingleton<EnderecosDaRede>();
        servicos.AddSingleton<Portaria>();
    }
}
