using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Deck.Dominio;

namespace Deck.Servidor.Testes;

public class AreaDeAplicativosTestes : IAsyncLifetime
{
    private const string Tecla = "aplicativos.tecla-9";
    private readonly AmbienteDeTeste _ambiente = new();
    private HttpClient _pc = null!;

    public async Task InitializeAsync()
    {
        await _ambiente.InitializeAsync();
        _pc = _ambiente.CriarNavegador();
    }

    public async Task DisposeAsync()
    {
        _pc.Dispose();
        await _ambiente.DisposeAsync();
    }

    private Task<HttpResponseMessage> Escolher(string? nome, string? processo, string gesto = "toque") =>
        _pc.PostAsJsonAsync("/pc/api/aplicativo", new { id = Tecla, gesto, nome, processo });

    private Botao Botao(string id) => _ambiente.Servidor.Painel.Perfis.SelectMany(perfil => perfil.TodosOsBotoes()).First(botao => botao.Id == id);

    [Fact]
    public void Fica_logo_antes_da_tecla_Windows() =>
        Assert.Equal(["aplicativos", "windows"], _ambiente.Servidor.Painel.Teclas.Select(tecla => tecla.Id).TakeLast(2));

    [Fact]
    public async Task Tecla_escolhida_abre_o_aplicativo_e_leva_o_logo_ao_celular()
    {
        _ambiente.Logos.Imagens["app-capcut-exe"] = new Imagem([1], "image/png");
        using var celular = await _ambiente.ConectarCelular(await _ambiente.ParearCelular());
        await celular.Esperar("estado");
        Assert.Equal(HttpStatusCode.OK, (await Escolher("CapCut", "CapCut.exe")).StatusCode);
        Assert.Contains("app-capcut-exe", (await celular.Esperar("estado"))!.Value.ToString());
        Assert.Contains(_ambiente.Logos.Procurados, programa => programa.Id == "app-capcut-exe");
        await celular.Tocar(Tecla, 1);
        Assert.Contains("CapCut: enviado", (await celular.Esperar("resultado"))!.Value.ToString());
        Assert.Equal(["aplicativo CapCut.exe"], _ambiente.Computador.Feitos);
    }

    [Fact]
    public async Task Programa_mostrado_em_uma_janela_guarda_o_caminho()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Escolher(null, null)).StatusCode);
        _ambiente.Catalogo.Escolhido = @"C:\Jogos\Meu Jogo.exe";
        Assert.Equal(HttpStatusCode.OK, (await Escolher(null, null)).StatusCode);
        Assert.Equal(("Meu Jogo", "Meu Jogo.exe"), (Botao(Tecla).Nome, Botao(Tecla).Gestos.Toque!.Valor));
        Assert.Equal(@"C:\Jogos\Meu Jogo.exe", _ambiente.Servidor.Preferencias.Obter("aplicativo.meu jogo.exe"));
    }

    [Theory]
    [InlineData(@"C:\Windows\System32\cmd.exe")]
    [InlineData(@"..\cmd.exe")]
    [InlineData("cmd.exe /c del")]
    [InlineData(".exe")]
    public async Task Caminho_ou_comando_no_lugar_do_programa_e_recusado(string processo)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Escolher("Estranho", processo)).StatusCode);
        Assert.True(Botao(Tecla).EstaVazio());
    }

    [Fact]
    public async Task Tecla_que_passa_a_abrir_aplicativo_perde_a_segunda_acao()
    {
        await _pc.PostAsJsonAsync("/pc/api/copiar", new { id = Tecla, outro = "premiere.marcador" });
        await Escolher("Adobe Media Encoder 2027", "Adobe Media Encoder.exe");
        Assert.Equal("Media Encoder", Botao(Tecla).Nome);
        Assert.Null(Botao(Tecla).Gestos.Segurar);
        await Escolher("CapCut", "CapCut.exe", "segurar");
        Assert.Equal(("Media Encoder", "CapCut"), (Botao(Tecla).Nome, Botao(Tecla).Gestos.Segurar!.Nome));
    }

    [Fact]
    public async Task A_area_nao_sai_do_deck() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _pc.PostAsJsonAsync("/pc/api/programas/remover", new { id = "aplicativos" })).StatusCode);

    [Fact]
    public async Task Arquivo_antigo_importado_mantem_a_area()
    {
        await Escolher("CapCut", "CapCut.exe");
        _ambiente.Escolha.Caminho = Path.Combine(_ambiente.Pasta, "teclas.json");
        await _pc.PostAsJsonAsync("/pc/api/exportar", new { });
        File.WriteAllText(_ambiente.Escolha.Caminho, SemArea(_ambiente.Escolha.Caminho));
        Assert.Equal(HttpStatusCode.OK, (await _pc.PostAsJsonAsync("/pc/api/importar", new { })).StatusCode);
        Assert.Equal("CapCut", Botao(Tecla).Nome);
    }

    [Fact]
    public async Task Quem_ja_usava_o_Deck_ganha_a_area_sem_perder_o_que_mudou()
    {
        await _pc.PostAsJsonAsync("/pc/api/programas/remover", new { id = "premiere" });
        var caminho = Path.Combine(_ambiente.Pasta, "antigo.json");
        File.WriteAllText(caminho, SemArea(Path.Combine(_ambiente.Pasta, "perfis.json")));
        var inicial = ArquivosEmbutidos.LerDados<Configuracao>("perfis-iniciais.json");
        var perfis = new RepositorioDeConfiguracao(caminho, inicial, TimeProvider.System).Carregar().Perfis;
        Assert.Contains(perfis, perfil => perfil.Id == "aplicativos");
        Assert.DoesNotContain(perfis, perfil => perfil.Id == "premiere");
    }

    [Fact]
    public async Task Lista_os_aplicativos_do_computador_com_o_explorador()
    {
        var nomes = (await _pc.GetFromJsonAsync<JsonElement>("/pc/api/aplicativos")).EnumerateArray().Select(item => item.GetProperty("nome").GetString());
        Assert.Equal(["Explorador de Arquivos", "Adobe Premiere Pro 2027", "CapCut", "Google Chrome"], nomes);
    }

    private static string SemArea(string caminho)
    {
        var arquivo = JsonNode.Parse(File.ReadAllText(caminho))!;
        var perfis = arquivo["perfis"]!.AsArray();
        perfis.Remove(perfis.First(perfil => (string?)perfil!["id"] == "aplicativos"));
        return arquivo.ToJsonString();
    }
}
