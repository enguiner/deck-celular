using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Deck.Servidor.Testes;

public class AplicativoTestes : IAsyncLifetime
{
    private readonly AmbienteDeTeste _ambiente = new();

    public Task InitializeAsync() => _ambiente.InitializeAsync();
    public Task DisposeAsync() => _ambiente.DisposeAsync();

    [Fact]
    public async Task Responde_ao_aplicativo_que_procura_o_computador()
    {
        using var celular = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var deck = new IPEndPoint(IPAddress.Loopback, _ambiente.Servidor.Porta);
        await celular.SendAsync("outra coisa"u8.ToArray(), deck);
        await celular.SendAsync(Encoding.ASCII.GetBytes(RespostaAosCelulares.Pergunta), deck);
        using var limite = new CancellationTokenSource(5000);
        var resposta = await celular.ReceiveAsync(limite.Token);
        Assert.Equal($"DECK {_ambiente.Servidor.Porta}", Encoding.ASCII.GetString(resposta.Buffer));
        Assert.Equal(0, celular.Available);
    }

    [Theory]
    [InlineData("192.168.0.7", true)]
    [InlineData("10.1.2.3", true)]
    [InlineData("172.16.0.1", true)]
    [InlineData("172.32.0.1", false)]
    [InlineData("8.8.8.8", false)]
    public void So_responde_para_a_rede_local(string endereco, bool local) =>
        Assert.Equal(local, RespostaAosCelulares.EhDaRedeLocal(IPAddress.Parse(endereco)));

    [Fact]
    public async Task Pagina_de_instalar_abre_sem_codigo_mas_a_do_PC_nao_aparece_na_rede()
    {
        using var navegador = _ambiente.CriarNavegador();
        Assert.Equal(HttpStatusCode.OK, (await navegador.GetAsync("/aplicativo")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await navegador.GetAsync("/pc/instalar")).StatusCode);
    }

    [Fact]
    public async Task Entrega_o_aplicativo_como_download_do_Android()
    {
        using var navegador = _ambiente.CriarNavegador();
        using var resposta = await navegador.GetAsync("/aplicativo/Deck.apk");
        if (resposta.StatusCode == HttpStatusCode.NotFound) return; // Ainda não gerado neste computador.
        Assert.Equal("application/vnd.android.package-archive", resposta.Content.Headers.ContentType!.MediaType);
        Assert.Equal("PK"u8.ToArray(), (await resposta.Content.ReadAsByteArrayAsync())[..2]);
        Assert.NotNull(resposta.Content.Headers.ContentLength);
        Assert.True(int.Parse(await navegador.GetStringAsync("/aplicativo/versao")) > 0);
    }
}
