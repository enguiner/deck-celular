using System.Net.Http.Json;
using System.Text.Json;

namespace Deck.Servidor.Testes;

public class ObsTestes : IAsyncLifetime
{
    private readonly AmbienteDeTeste _ambiente = new();
    private readonly ObsFalso _obs = new(ObsFalso.PortaLivre());
    private CelularDeTeste _celular = null!;
    private long _numero;

    public async Task InitializeAsync()
    {
        _obs.GravarConfiguracao(_ambiente.ConfiguracaoDoObs);
        await _ambiente.InitializeAsync();
        _celular = await _ambiente.ConectarCelular(await _ambiente.ParearCelular());
        await EsperarLuzes(luzes => Luz(luzes, "obs.camera") == "ligada");
    }

    public async Task DisposeAsync()
    {
        _celular.Dispose();
        await _ambiente.DisposeAsync();
        _obs.Dispose();
    }

    private static string? Luz(JsonElement luzes, string id) =>
        luzes.GetProperty("teclas").TryGetProperty(id, out var luz) ? luz.GetString() : null;

    private static int? Volume(JsonElement luzes, int funcao) =>
        luzes.GetProperty("volumes").TryGetProperty($"obs/{funcao}", out var volume) ? volume.GetInt32() : null;

    private async Task<JsonElement> EsperarLuzes(Func<JsonElement, bool> certo)
    {
        while (true)
        {
            var luzes = await _celular.Esperar("luzes") ?? throw new InvalidOperationException("A conexão terminou");
            if (certo(luzes)) return luzes;
        }
    }

    private async Task<string?> Tocar(string id)
    {
        await _celular.Tocar(id, ++_numero, pulso: 1);
        return (await _celular.Esperar("resultado"))!.Value.GetProperty("mensagem").GetString();
    }

    [Fact]
    public async Task Cena_tocada_acende_e_apaga_a_anterior()
    {
        Assert.Equal("Tela do PC: enviado", await Tocar("obs.tela-do-pc"));
        var luzes = await EsperarLuzes(luzes => Luz(luzes, "obs.tela-do-pc") == "ligada");
        Assert.Null(Luz(luzes, "obs.camera"));
        Assert.Empty(_ambiente.Teclado.Eventos);
        Assert.Empty(_ambiente.Computador.Feitos);
    }

    [Fact]
    public async Task Cena_trocada_no_OBS_tambem_muda_a_luz()
    {
        await _obs.TrocarCena("Intervalo");
        await EsperarLuzes(luzes => Luz(luzes, "obs.intervalo") == "ligada");
    }

    [Fact]
    public async Task Gravar_mudo_e_legenda_ligam_e_desligam()
    {
        Assert.Equal("Gravar: ligado", await Tocar("obs.gravar"));
        await EsperarLuzes(luzes => Luz(luzes, "obs.gravar") == "gravando");
        Assert.Equal("Microfone mudo: ligado", await Tocar("obs.microfone-mudo"));
        await EsperarLuzes(luzes => Luz(luzes, "obs.microfone-mudo") == "ligada");
        Assert.Equal("Legenda: ligado", await Tocar("obs.legenda"));
        await EsperarLuzes(luzes => Luz(luzes, "obs.legenda") == "ligada");
        Assert.Equal("Gravar: desligado", await Tocar("obs.gravar"));
        await EsperarLuzes(luzes => Luz(luzes, "obs.gravar") is null);
    }

    [Fact]
    public async Task Entrar_ao_vivo_pede_confirmacao_e_sair_nao()
    {
        Assert.Equal(ControleDoObs.FaltaConfirmar, await Tocar("obs.entrar-ao-vivo"));
        Assert.False(_obs.AoVivo);
        await _celular.Tocar("obs.entrar-ao-vivo", ++_numero, pulso: 1);
        await EsperarLuzes(luzes => Luz(luzes, "obs.entrar-ao-vivo") == "ao-vivo");
        Assert.Equal("Transmissão encerrada", await Tocar("obs.entrar-ao-vivo"));
        Assert.False(_obs.AoVivo);
    }

    [Fact]
    public async Task Confirmacao_vence_sozinha()
    {
        await _celular.Tocar("obs.entrar-ao-vivo", ++_numero, pulso: 1);
        await EsperarLuzes(luzes => Luz(luzes, "obs.entrar-ao-vivo") == "confirmar");
        await EsperarLuzes(luzes => Luz(luzes, "obs.entrar-ao-vivo") is null);
        Assert.False(_obs.AoVivo);
    }

    [Fact]
    public async Task Giratorio_mostra_e_muda_o_volume_verdadeiro()
    {
        await _celular.Enviar(new { tipo = "girar", id = "obs", funcao = 0, passos = 2, numero = ++_numero, pulso = 1 });
        var luzes = await EsperarLuzes(luzes => Volume(luzes, 0) == 70);
        Assert.Equal(100, Volume(luzes, 1));
        Assert.Null(Volume(luzes, 2)); // Este OBS não tem um som chamado Música.
        Assert.Equal(0.343, _obs.Sons["Mic/Aux"].Volume, 3);
    }

    [Fact]
    public async Task Volume_para_em_cem_e_som_que_falta_e_explicado()
    {
        await _celular.Enviar(new { tipo = "girar", id = "obs", funcao = 0, passos = 500, numero = ++_numero, pulso = 1 });
        await EsperarLuzes(luzes => Volume(luzes, 0) == 100);
        await _celular.Enviar(new { tipo = "girar", id = "obs", funcao = 2, passos = 1, numero = ++_numero, pulso = 1 });
        string? mensagem;
        do mensagem = (await _celular.Esperar("giro"))!.Value.GetProperty("mensagem").GetString(); while (mensagem is null);
        Assert.Equal("Crie um som chamado Música no OBS", mensagem);
    }

    [Theory]
    [InlineData("obs.camera-e-tela", "Crie a cena Câmera e tela no OBS")]
    [InlineData("obs.marcador", "Comece a gravar primeiro")]
    [InlineData("obs.transicao", "Ligue o modo estúdio no OBS")]
    public async Task O_que_falta_no_OBS_e_explicado(string id, string esperado) => Assert.Equal(esperado, await Tocar(id));

    [Fact]
    public async Task Captura_vai_para_a_pasta_das_gravacoes()
    {
        Assert.Equal("Capturar tela: enviado", await Tocar("obs.capturar-tela"));
        Assert.StartsWith(@"D:\Gravacoes\Deck 20", (string)_obs.UltimosDados!["imageFilePath"]!);
    }

    [Fact]
    public async Task OBS_fechado_apaga_as_luzes_e_volta_sozinho()
    {
        _obs.Dispose();
        await EsperarLuzes(luzes => Luz(luzes, "obs.camera") is null);
        Assert.Equal(ControleDoObs.FaltaAbrir, await Tocar("obs.gravar"));
        using var reaberto = new ObsFalso(_obs.Porta);
        await EsperarLuzes(luzes => Luz(luzes, "obs.camera") == "ligada");
        Assert.Empty(reaberto.Pedidos); // O toque dado com o OBS fechado não é feito depois.
    }

    [Fact]
    public async Task Servidor_desligado_no_OBS_e_explicado()
    {
        _obs.GravarConfiguracao(_ambiente.ConfiguracaoDoObs, ligado: false);
        _obs.Dispose();
        await EsperarLuzes(luzes => Luz(luzes, "obs.camera") is null);
        string? mensagem;
        do
        {
            await Task.Delay(100); // O Deck relê a configuração do OBS a cada dois segundos.
            mensagem = await Tocar("obs.gravar");
        } while (mensagem == ControleDoObs.FaltaAbrir && _numero < 60);
        Assert.Equal(ControleDoObs.FaltaServidor, mensagem);
    }

    [Fact]
    public async Task Senha_errada_nao_liga()
    {
        await using var outro = new Descartavel(new AmbienteDeTeste());
        _obs.GravarConfiguracao(outro.Ambiente.ConfiguracaoDoObs, senha: "outra");
        await outro.Ambiente.InitializeAsync();
        using var celular = await outro.Ambiente.ConectarCelular(await outro.Ambiente.ParearCelular());
        await celular.Esperar("pulso");
        await celular.Tocar("obs.gravar", 1);
        Assert.False((await celular.Esperar("resultado"))!.Value.GetProperty("enviado").GetBoolean());
        Assert.False(_obs.Gravando);
    }

    [Fact]
    public async Task Tecla_do_OBS_aparece_so_onde_ele_existe()
    {
        await _celular.Enviar(new { tipo = "fixar", id = "obs" });
        var estado = (await _celular.Esperar("estado"))!.Value;
        Assert.Equal("obs", estado.GetProperty("atual").GetString());
        Assert.DoesNotContain("Cena:", estado.ToString());
    }

    [Fact]
    public async Task Editor_recusa_pedido_que_o_OBS_nao_entenderia()
    {
        using var pc = _ambiente.CriarNavegador();
        var certo = await pc.PostAsJsonAsync("/pc/api/acao", new { id = "obs.camera", gesto = "toque", nome = "Sofá", tipo = "obs", valor = "Cena: Intervalo" });
        Assert.True(certo.IsSuccessStatusCode);
        await _obs.TrocarCena("Intervalo");
        await EsperarLuzes(luzes => Luz(luzes, "obs.camera") == "ligada");
        var errado = await pc.PostAsJsonAsync("/pc/api/acao", new { id = "obs.camera", gesto = "toque", nome = "Sofá", tipo = "obs", valor = "Apagar tudo" });
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, errado.StatusCode);
    }

    private sealed class Descartavel(AmbienteDeTeste ambiente) : IAsyncDisposable
    {
        public AmbienteDeTeste Ambiente => ambiente;
        public async ValueTask DisposeAsync() => await ambiente.DisposeAsync();
    }
}
