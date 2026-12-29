using System.Net.WebSockets;

namespace Deck.Servidor.Testes;

public class AgulhaDoPremiereTestes : IAsyncLifetime
{
    /// <summary>Lida em 29/12/2026 no registro do Deck, com o Premiere 27.0.1.</summary>
    private const string OrigemDoPremiere = "file://";

    private readonly AmbienteDeTeste _ambiente = new();
    private CelularDeTeste _celular = null!;

    public async Task InitializeAsync()
    {
        await _ambiente.InitializeAsync();
        _celular = await _ambiente.ConectarCelular(await _ambiente.ParearCelular());
        Assert.Null(await LerTempo());
    }

    public async Task DisposeAsync()
    {
        _celular.Dispose();
        await _ambiente.DisposeAsync();
    }

    private async Task<string?> LerTempo() => (await _celular.Esperar("agulha"))!.Value.GetProperty("tempo").GetString();

    private async Task<ClientWebSocket> LigarPlugin(string? origem = null)
    {
        var canal = new ClientWebSocket();
        if (origem is not null) canal.Options.SetRequestHeader("Origin", origem);
        await canal.ConnectAsync(new Uri($"ws://127.0.0.1:{_ambiente.Servidor.Porta}{RotaDoPremiere.Caminho}"), new CancellationTokenSource(5000).Token);
        return canal;
    }

    private static Task Contar(ClientWebSocket plugin, string mensagem) =>
        plugin.SendAsync(System.Text.Encoding.UTF8.GetBytes(mensagem), WebSocketMessageType.Text, true, default);

    private Task Girar(int funcao, int passos, int numero = 1) =>
        _celular.Enviar(new { tipo = "girar", id = "premiere", funcao, passos, numero, pulso = 1 });

    [Fact]
    public async Task Tempo_do_plugin_chega_ao_celular_e_some_quando_o_Premiere_fecha()
    {
        using (var plugin = await LigarPlugin(OrigemDoPremiere))
        {
            await Contar(plugin, """{"tempo":"00:00:12:08"}""");
            Assert.Equal("00:00:12:08", await LerTempo());
        }
        Assert.Null(await LerTempo());
    }

    [Fact]
    public async Task Giro_da_agulha_vai_para_o_plugin_sem_apertar_teclas()
    {
        using var plugin = await LigarPlugin();
        await Contar(plugin, """{"tempo":"00:00:12:08"}""");
        await LerTempo();
        await Girar(funcao: 0, passos: -3);
        var espaco = new byte[256];
        var recebido = await plugin.ReceiveAsync(espaco, new CancellationTokenSource(5000).Token);
        Assert.Contains("\"mover\": -3", System.Text.Encoding.UTF8.GetString(espaco, 0, recebido.Count).Replace("\":-", "\": -"));
        await _celular.Esperar("giro");
        Assert.Empty(_ambiente.Teclado.Eventos);
    }

    [Fact]
    public async Task Sem_plugin_ou_sem_sequencia_a_agulha_usa_as_setas()
    {
        await Girar(funcao: 0, passos: 1);
        await _celular.Esperar("giro");
        using var plugin = await LigarPlugin();
        await Girar(funcao: 0, passos: 1, numero: 2);
        await _celular.Esperar("giro");
        Assert.Equal(2, _ambiente.Teclado.Eventos.Count(evento => evento == "+Direita"));
    }

    [Fact]
    public async Task Zoom_continua_nas_teclas_com_o_plugin_ligado()
    {
        using var plugin = await LigarPlugin();
        await Contar(plugin, """{"tempo":"00:00:12:08"}""");
        await LerTempo();
        await Girar(funcao: 1, passos: 1);
        await _celular.Esperar("giro");
        Assert.NotEmpty(_ambiente.Teclado.Eventos);
    }

    [Theory]
    [InlineData("Ctrl + W")]
    [InlineData("<b>1</b>")]
    [InlineData("")]
    public async Task Texto_que_nao_e_tempo_nao_chega_ao_celular(string texto)
    {
        using var plugin = await LigarPlugin();
        await Contar(plugin, """{"tempo":"00:00:12:08"}""");
        await LerTempo();
        await Contar(plugin, System.Text.Json.JsonSerializer.Serialize(new { tempo = texto }));
        Assert.Null(await LerTempo());
    }

    [Theory]
    [InlineData("http://site-malicioso.com")]
    [InlineData("null")]
    [InlineData("file://site-malicioso.com")]
    public async Task Outras_origens_nao_se_passam_pelo_plugin(string origem) =>
        await Assert.ThrowsAsync<WebSocketException>(() => LigarPlugin(origem));

    [Fact]
    public async Task Origem_do_plugin_so_serve_na_entrada_dele()
    {
        using var canal = new ClientWebSocket();
        canal.Options.SetRequestHeader("Origin", OrigemDoPremiere);
        var endereco = new Uri($"ws://127.0.0.1:{_ambiente.Servidor.Porta}{RotasDoCelular.Conexao}");
        await Assert.ThrowsAsync<WebSocketException>(() => canal.ConnectAsync(endereco, new CancellationTokenSource(5000).Token));
    }
}
