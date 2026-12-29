using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;

namespace Deck.Servidor.Testes;

public class CelularesAutorizadosTestes : IAsyncLifetime
{
    private readonly AmbienteDeTeste _ambiente = new();

    public Task InitializeAsync() => _ambiente.InitializeAsync();
    public Task DisposeAsync() => _ambiente.DisposeAsync();

    private async Task<List<JsonElement>> Listar()
    {
        using var pc = _ambiente.CriarNavegador();
        return [.. (await pc.GetFromJsonAsync<JsonElement>("/pc/api/celulares")).GetProperty("celulares").EnumerateArray()];
    }

    [Fact]
    public async Task Remover_um_celular_derruba_so_ele()
    {
        var (sai, fica) = (await _ambiente.ParearCelular(), await _ambiente.ParearCelular());
        using var primeiro = await _ambiente.ConectarCelular(sai);
        using var segundo = await _ambiente.ConectarCelular(fica);
        await primeiro.Esperar("estado");
        await segundo.Esperar("estado");
        var id = (await Listar())[0].GetProperty("id").GetString();

        using var pc = _ambiente.CriarNavegador();
        Assert.Equal(HttpStatusCode.OK, (await pc.PostAsJsonAsync("/pc/api/celulares/remover", new { id })).StatusCode);

        Assert.Null(await primeiro.Esperar("nada"));
        Assert.Equal(ConexaoDoCelular.Desautorizado, (int)primeiro.MotivoDoFim!);
        await Assert.ThrowsAsync<WebSocketException>(() => _ambiente.ConectarCelular(sai));
        Assert.NotNull(await segundo.Esperar("pulso"));
        Assert.True(Assert.Single(await Listar()).GetProperty("conectado").GetBoolean());
    }

    [Fact]
    public async Task Lista_mostra_o_dia_do_ultimo_uso_e_nada_da_chave()
    {
        using var celular = await _ambiente.ConectarCelular(await _ambiente.ParearCelular());
        await celular.Esperar("estado");
        var item = Assert.Single(await Listar());
        Assert.Matches(@"^\d\d/\d\d/\d{4}$", item.GetProperty("ultimoUso").GetString());
        Assert.DoesNotContain(_ambiente.Servidor.Preferencias.Celulares[0].Resumo, item.ToString());
    }

    [Fact]
    public async Task Parear_de_novo_nao_repete_o_celular_na_lista()
    {
        var cookies = await _ambiente.ParearCelular();
        using var celular = _ambiente.CriarNavegador(cookies);
        Assert.Equal(HttpStatusCode.NoContent, (await celular.PostAsJsonAsync("/api/parear", new { codigo = await _ambiente.CodigoNaTela() })).StatusCode);
        Assert.Single(await Listar());
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Linux; Android 14; SM-A155M Build/UP1A.231005.007; wv) AppleWebKit/537.36 DeckApp/1", "SM-A155M")]
    [InlineData("Mozilla/5.0 (Linux; Android 13; moto g(60)) AppleWebKit/537.36", "moto g(60)")]
    [InlineData("Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36", "Celular Android")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X)", "iPhone")]
    [InlineData("", "Celular")]
    public void Nome_vem_do_modelo_do_aparelho(string navegador, string nome) =>
        Assert.Equal(nome, CelularAutorizado.NomePeloNavegador(navegador));
}
