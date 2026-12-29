using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Deck.Dominio;

namespace Deck.Servidor.Testes;

public class EditorTestes : IAsyncLifetime
{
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

    private Task<HttpResponseMessage> Mudar(string id, string nome, string tipo, string valor) =>
        _pc.PostAsJsonAsync("/pc/api/acao", new { id, gesto = "toque", nome, tipo, valor });

    private Botao Botao(string id) => _ambiente.Servidor.Preferencias.Perfis.SelectMany(perfil => perfil.TodosOsBotoes()).First(botao => botao.Id == id);

    [Fact]
    public async Task Botao_editado_aparece_no_celular_e_faz_a_acao_nova()
    {
        using var celular = await _ambiente.ConectarCelular(await _ambiente.ParearCelular());
        await celular.Esperar("estado");
        Assert.Equal(HttpStatusCode.OK, (await Mudar("geral.imprimir", "Recarregar", Acao.Atalho, "F5")).StatusCode);
        Assert.Contains("Recarregar", (await celular.Esperar("estado"))!.Value.ToString());
        await celular.Tocar("geral.imprimir", 1);
        await celular.Esperar("resultado");
        Assert.Equal(["+F5", "-F5", "modificadores soltos"], _ambiente.Teclado.Eventos);
    }

    [Fact]
    public async Task Edicao_invalida_explica_e_nao_grava()
    {
        var resposta = await Mudar("geral.imprimir", "Recarregar", Acao.Atalho, "Ctrl + ");
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("Ctrl + Shift + S", (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensagem").GetString());
        Assert.Equal("Imprimir", Botao("geral.imprimir").Nome);
    }

    [Fact]
    public async Task Mudar_a_acao_esquece_a_pasta_escolhida_antes()
    {
        _ambiente.Servidor.Preferencias.Guardar("windows.pasta-criativos", @"D:\Criativos");
        await Mudar("windows.pasta-criativos", "Criativos", Acao.Pasta, "Escolher pasta");
        Assert.NotNull(_ambiente.Servidor.Preferencias.Obter("windows.pasta-criativos"));
        await Mudar("windows.pasta-criativos", "Criativos", Acao.Pasta, "Outra");
        Assert.Null(_ambiente.Servidor.Preferencias.Obter("windows.pasta-criativos"));
    }

    [Fact]
    public async Task Lista_so_programas_sem_botoes_e_adiciona_o_modelo()
    {
        var programas = (await _pc.GetFromJsonAsync<JsonElement>("/pc/api/programas")).GetProperty("programas").EnumerateArray().ToList();
        Assert.Equal(["Chrome", "CapCut"], programas.Select(programa => programa.GetProperty("nome").GetString()));
        Assert.True(programas[0].GetProperty("pronto").GetBoolean());

        var resposta = await _pc.PostAsJsonAsync("/pc/api/programas", new { nome = "Chrome", processo = "chrome.exe" });
        Assert.Equal("chrome", (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("novo").GetString());
        Assert.Equal("Ctrl + T", Botao("chrome.nova-guia").Gestos.Toque!.Valor);
        _ambiente.Servidor.Painel.ProgramaMudou("chrome.exe");
        Assert.Contains("\"atual\":\"chrome\"", JsonSerializer.Serialize(_ambiente.Servidor.Painel.EstadoParaCelular(), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    [Fact]
    public async Task Desfazer_volta_uma_mudanca_por_vez()
    {
        await Mudar("geral.imprimir", "Um", Acao.Atalho, "F5");
        await Mudar("geral.imprimir", "Dois", Acao.Atalho, "F6");
        await _pc.PostAsJsonAsync("/pc/api/desfazer", new { });
        Assert.Equal("Um", Botao("geral.imprimir").Nome);
        await _pc.PostAsJsonAsync("/pc/api/desfazer", new { });
        Assert.Equal("Imprimir", Botao("geral.imprimir").Nome);
        Assert.Equal(HttpStatusCode.BadRequest, (await _pc.PostAsJsonAsync("/pc/api/desfazer", new { })).StatusCode);
    }

    [Fact]
    public async Task Acao_pronta_de_outro_programa_vai_para_a_tecla_com_a_segunda_acao()
    {
        await _pc.PostAsJsonAsync("/pc/api/copiar", new { id = "geral.imprimir", outro = "premiere.marcador" });
        Assert.Equal(("Marcador", "Ir ao próximo"), (Botao("geral.imprimir").Nome, Botao("geral.imprimir").Gestos.Segurar!.Nome));
    }

    [Fact]
    public async Task Todas_as_acoes_prontas_funcionam()
    {
        foreach (var acao in EdicaoDosBotoes.Acoes.SelectMany(tecla => tecla.Paginas).SelectMany(pagina => pagina.Botoes).SelectMany(botao => botao.Gestos.Todos()))
            if (acao.Tipo is Acao.Atalho or Acao.Sequencia) Assert.NotEmpty(Sequencia.Ler(acao.Valor));
        Assert.Equal(HttpStatusCode.OK, (await _pc.GetAsync("/pc/api/acoes")).StatusCode);
    }

    [Fact]
    public async Task Programa_pronto_removido_pode_voltar()
    {
        await _pc.PostAsJsonAsync("/pc/api/programas/remover", new { id = "premiere" });
        Assert.DoesNotContain(_ambiente.Servidor.Painel.Perfis, perfil => perfil.Id == "premiere");
        await _pc.PostAsJsonAsync("/pc/api/programas", new { nome = "Adobe Premiere Pro 2027", processo = "Adobe Premiere Pro.exe" });
        Assert.Equal("Ctrl + K", Botao("premiere.cortar").Gestos.Toque!.Valor);
    }

    [Fact]
    public async Task Logo_so_sai_para_celular_autorizado()
    {
        _ambiente.Logos.Imagens["premiere"] = new Imagem([1, 2, 3], "image/png");
        using var estranho = _ambiente.CriarNavegador();
        using var celular = _ambiente.CriarNavegador(await _ambiente.ParearCelular());
        Assert.Equal(HttpStatusCode.Unauthorized, (await estranho.GetAsync("/logo/premiere")).StatusCode);
        Assert.Equal([1, 2, 3], await celular.GetByteArrayAsync("/logo/premiere"));
        Assert.Equal(HttpStatusCode.NotFound, (await celular.GetAsync("/logo/affinity")).StatusCode);
    }

    [Fact]
    public async Task Nome_digitado_pede_o_programa_no_computador()
    {
        var desistiu = await _pc.PostAsJsonAsync("/pc/api/programas", new { nome = "Meu App" });
        Assert.Equal(HttpStatusCode.BadRequest, desistiu.StatusCode);
        _ambiente.Catalogo.Escolhido = "meuapp.exe";
        Assert.Equal(HttpStatusCode.OK, (await _pc.PostAsJsonAsync("/pc/api/programas", new { nome = "Meu App" })).StatusCode);
        Assert.Equal(["meuapp.exe"], _ambiente.Servidor.Preferencias.Perfis.Single(perfil => perfil.Id == "meu-app").Processos);
    }

    [Fact]
    public async Task Testar_atalho_geral_volta_ao_programa_anterior()
    {
        await _pc.PostAsJsonAsync("/pc/api/testar", new { id = "geral.copiar", gesto = "toque" });
        await _pc.PostAsJsonAsync("/pc/api/testar", new { id = "premiere.cortar", gesto = "toque" });
        Assert.Equal(["programa anterior", "frente Adobe Premiere Pro.exe"], _ambiente.Computador.Feitos);
    }

    [Fact]
    public async Task Celular_nao_edita_pela_rede()
    {
        if (_ambiente.Servidor.Enderecos.Principal() is not { } endereco) return; // Sem rede não há por onde entrar.
        var pedido = new HttpRequestMessage(HttpMethod.Post, "/pc/api/acao") { Content = JsonContent.Create(new { id = "geral.copiar" }) };
        pedido.Headers.Host = $"{endereco}:{_ambiente.Servidor.Porta}";
        pedido.Headers.Add("Origin", $"http://{pedido.Headers.Host}");
        using var celular = new HttpClient { BaseAddress = new Uri(_ambiente.Base) };
        Assert.Equal(HttpStatusCode.Forbidden, (await celular.SendAsync(pedido)).StatusCode);
    }
}
