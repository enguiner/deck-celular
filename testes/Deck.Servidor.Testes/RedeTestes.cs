using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Deck.Servidor.Testes;

public class RedeTestes : IAsyncLifetime
{
    private readonly AmbienteDeTeste _ambiente = new();

    public Task InitializeAsync() => _ambiente.InitializeAsync();
    public Task DisposeAsync() => _ambiente.DisposeAsync();

    private async Task<bool> Avisa()
    {
        using var pc = _ambiente.CriarNavegador();
        return (await pc.GetFromJsonAsync<JsonElement>("/pc/api/situacao")).GetProperty("redePublica").GetBoolean();
    }

    [Fact]
    public async Task Avisa_da_rede_publica_enquanto_nenhum_celular_conecta()
    {
        Assert.False(await Avisa());
        _ambiente.Rede.Publica = true;
        Assert.True(await Avisa());
        using var celular = await _ambiente.ConectarCelular(await _ambiente.ParearCelular());
        await celular.Esperar("estado");
        Assert.False(await Avisa());
    }

    [Fact]
    public async Task So_o_proprio_computador_abre_a_configuracao()
    {
        using var pc = _ambiente.CriarNavegador();
        Assert.Equal(HttpStatusCode.NoContent, (await pc.PostAsync("/pc/api/rede", null)).StatusCode);
        using var outro = _ambiente.CriarNavegador(origem: "http://site-estranho.com");
        Assert.False((await outro.PostAsync("/pc/api/rede", null)).IsSuccessStatusCode);
        Assert.Equal(1, _ambiente.Rede.Aberturas);
    }

    [Fact]
    public async Task Queda_contada_pelo_celular_aparece_no_resumo()
    {
        using var celular = await _ambiente.ConectarCelular(await _ambiente.ParearCelular());
        await celular.Esperar("pulso");
        await celular.Enviar(new { tipo = "queda", tempo = 4200.5 });
        await celular.Tocar("geral.copiar", 1);
        await celular.Esperar("resultado");
        Assert.StartsWith("Quedas da conexão: 1 hoje", _ambiente.Servidor.Medidor.ResumoDasQuedas());
    }
}
