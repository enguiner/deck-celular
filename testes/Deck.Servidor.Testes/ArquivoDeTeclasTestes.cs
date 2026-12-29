using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Deck.Dominio;

namespace Deck.Servidor.Testes;

public class ArquivoDeTeclasTestes : IAsyncLifetime
{
    private readonly AmbienteDeTeste _ambiente = new();
    private HttpClient _pc = null!;

    /// <summary>Um arquivo de outra versão do Deck pode ter um programa que esta ainda não sabe controlar.</summary>
    private void GuardarComProgramaDesconhecido()
    {
        var dados = ArquivosEmbutidos.LerDados<JsonObject>("perfis-iniciais.json");
        var perfis = dados["perfis"]!.AsArray();
        var desconhecido = JsonNode.Parse(perfis.First(perfil => (string?)perfil!["id"] == "obs")!.ToJsonString()
            .Replace("\"tipo\":\"obs\"", "\"tipo\":\"futuro\"").Replace("\"obs", "\"futuro").Replace("obs64.exe", "Futuro.exe"));
        perfis.Add(desconhecido);
        File.WriteAllText(Path.Combine(_ambiente.Pasta, "perfis.json"), dados.ToJsonString());
    }

    private string Arquivo => Path.Combine(_ambiente.Pasta, "teclas.json");
    private IReadOnlyList<Perfil> Perfis => _ambiente.Servidor.Painel.Perfis;

    public async Task InitializeAsync()
    {
        GuardarComProgramaDesconhecido();
        await _ambiente.InitializeAsync();
        _pc = _ambiente.CriarNavegador();
        _ambiente.Escolha.Caminho = Arquivo;
    }

    public async Task DisposeAsync()
    {
        _pc.Dispose();
        await _ambiente.DisposeAsync();
    }

    private Task<HttpResponseMessage> Pedir(string caminho, object? dados = null) => _pc.PostAsJsonAsync($"/pc/api/{caminho}", dados ?? new { });

    private Task<HttpResponseMessage> Renomear(string nome) =>
        Pedir("acao", new { id = "geral.imprimir", gesto = "toque", nome, tipo = Acao.Atalho, valor = "F5" });

    private string NomeDaTecla() => Perfis.SelectMany(perfil => perfil.TodosOsBotoes()).First(botao => botao.Id == "geral.imprimir").Nome;

    private string Conteudo() => JsonSerializer.Serialize(Perfis, Json.Opcoes);

    private static async Task<string> Mensagem(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString()!;
    }

    [Fact]
    public async Task Exportar_e_importar_traz_tudo_igual_e_da_para_desfazer()
    {
        await Pedir("programas", new { nome = "Chrome", processo = "chrome.exe" });
        await Pedir("pagina", new { id = "chrome" });
        await Renomear("Antes");
        var antes = Conteudo().Length;
        Assert.Equal(HttpStatusCode.OK, (await Pedir("exportar")).StatusCode);
        await Renomear("Depois");
        await Pedir("programas/remover", new { id = "chrome" });

        Assert.Equal(HttpStatusCode.OK, (await Pedir("importar")).StatusCode);
        Assert.Equal("Antes", NomeDaTecla());
        Assert.Equal(2, Perfis.Single(perfil => perfil.Id == "chrome").Paginas.Count);
        Assert.Equal(antes, Conteudo().Length);
        await Pedir("desfazer");
        Assert.Equal("Depois", NomeDaTecla());
    }

    [Fact]
    public async Task Arquivo_nao_leva_celulares_pastas_nem_endereco()
    {
        await _ambiente.ParearCelular();
        _ambiente.Servidor.Preferencias.Guardar("windows.pasta-criativos", @"D:\Segredo");
        _ambiente.Servidor.Preferencias.PreferirEndereco("192.168.0.9");
        await Pedir("exportar");
        var campos = JsonDocument.Parse(File.ReadAllText(Arquivo)).RootElement.EnumerateObject().Select(campo => campo.Name);
        Assert.Equal(["versao", "perfis"], campos);
        Assert.DoesNotContain("Segredo", File.ReadAllText(Arquivo));
        Assert.StartsWith("Teclas do Deck 20", _ambiente.Escolha.NomeSugerido);
    }

    [Fact]
    public async Task Importar_mantem_celulares_e_a_pasta_da_tecla_que_nao_mudou()
    {
        var cookies = await _ambiente.ParearCelular();
        _ambiente.Servidor.Preferencias.Guardar("windows.pasta-criativos", @"D:\Criativos");
        await Pedir("exportar");
        await Pedir("importar");
        Assert.Equal(@"D:\Criativos", _ambiente.Servidor.Preferencias.Obter("windows.pasta-criativos"));
        using var celular = await _ambiente.ConectarCelular(cookies);
        Assert.NotNull(await celular.Esperar("estado"));
    }

    [Fact]
    public async Task Programas_escondidos_nao_saem_no_arquivo_e_nao_se_perdem()
    {
        await Pedir("exportar");
        Assert.DoesNotContain("Futuro.exe", File.ReadAllText(Arquivo));
        await Pedir("importar");
        Assert.Contains(_ambiente.Servidor.Preferencias.Perfis, perfil => perfil.Id == "futuro");
    }

    [Fact]
    public async Task Copia_de_seguranca_tambem_pode_ser_importada()
    {
        await Renomear("Antes");
        File.Copy(Path.Combine(_ambiente.Pasta, "perfis.json"), Arquivo);
        await Renomear("Depois");
        // A cópia inteira traz também o programa desconhecido.
        Assert.Equal(HttpStatusCode.OK, (await Pedir("importar")).StatusCode);
        Assert.Equal("Antes", NomeDaTecla());
    }

    [Fact]
    public async Task Desistir_da_janela_nao_muda_nada()
    {
        _ambiente.Escolha.Caminho = null;
        Assert.Equal("Nada foi exportado.", await Mensagem(await Pedir("exportar")));
        Assert.Equal("Nada foi importado.", await Mensagem(await Pedir("importar")));
    }

    [Fact]
    public async Task Pasta_ou_arquivo_que_nao_existe_explica()
    {
        _ambiente.Escolha.Caminho = Path.Combine(_ambiente.Pasta, "nao-existe", "teclas.json");
        Assert.Contains("Não consegui gravar", await Mensagem(await Pedir("exportar")));
        Assert.Contains("Não consegui ler", await Mensagem(await Pedir("importar")));
    }

    [Theory]
    [InlineData("isto não é json", "não é do Deck")]
    [InlineData("""{"receita":"bolo"}""", "não é do Deck")]
    [InlineData("""{"versao":2,"perfis":[null]}""", "não é do Deck")]
    [InlineData("""{"versao":2,"perfis":[]}""", "não é do Deck")]
    public async Task Arquivo_estragado_e_recusado(string conteudo, string esperado)
    {
        File.WriteAllText(Arquivo, conteudo);
        Assert.Contains(esperado, await Mensagem(await Pedir("importar")));
    }

    [Theory]
    [InlineData("\"versao\": 3", "\"versao\": 9", "Deck mais novo")]
    [InlineData("Ctrl \\u002B K", "Ctrl \\u002B Banana", "Premiere, tecla Cortar")]
    [InlineData("\"id\": \"premiere\"", "\"id\": \"../premiere\"", "identificação inválida")]
    [InlineData("\"id\": \"premiere.cortar\"", "\"id\": \"geral.copiar\"", "repetidas")]
    [InlineData("\"id\": \"windows\"", "\"id\": \"outro\"", "Falta a tecla Windows")]
    [InlineData("\"Photo.exe\"", "null", "não foi reconhecido")]
    [InlineData("\"sensibilidade\": 3", "\"sensibilidade\": 0", "sensibilidade vai de 1 a 5")]
    [InlineData("\"tipo\": \"programa\"", "\"tipo\": \"comando\"", "ainda não está disponível")]
    public async Task Arquivo_mudado_a_mao_e_recusado_e_nada_muda(string certo, string errado, string esperado)
    {
        await Pedir("exportar");
        var texto = File.ReadAllText(Arquivo);
        Assert.Contains(certo, texto);
        File.WriteAllText(Arquivo, texto.Replace(certo, errado));
        var antes = Conteudo();
        Assert.Contains(esperado, await Mensagem(await Pedir("importar")));
        Assert.Equal(antes, Conteudo());
    }

    [Fact]
    public async Task Arquivo_enorme_e_recusado()
    {
        File.WriteAllText(Arquivo, new string(' ', 2 * 1024 * 1024 + 1));
        Assert.Contains("grande demais", await Mensagem(await Pedir("importar")));
    }
}
