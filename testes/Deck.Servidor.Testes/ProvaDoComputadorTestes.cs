using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Deck.Servidor.Testes;

public class ProvaDoComputadorTestes : IAsyncLifetime
{
    /// <summary>Os mesmos valores estão em ProvaTestes.java: se um lado mudar a conta, o teste dele falha.</summary>
    private const string Desafio = "0123456789ABCDEF0123456789ABCDEF";
    private static readonly string ResumoFixo = Resumir(new string('A', 64));

    private readonly AmbienteDeTeste _ambiente = new();

    public Task InitializeAsync() => _ambiente.InitializeAsync();
    public Task DisposeAsync() => _ambiente.DisposeAsync();

    private static string Resumir(string chave) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(chave)));

    [Fact]
    public void Faz_a_mesma_conta_do_aplicativo()
    {
        Assert.Equal("76876A999C04A949", ProvaDoComputador.IdDoCelular(ResumoFixo));
        Assert.Equal("AA6E130F0A3D46AE66C6A8F1526E7383108A3D2D872CE6A0FEBE628B339BCDD6", ProvaDoComputador.Responder(ResumoFixo, "192.168.0.7:47470", Desafio));
    }

    [Fact]
    public async Task Prova_a_identidade_com_o_proprio_endereco_e_sem_mostrar_a_chave()
    {
        var chave = _ambiente.Servidor.Preferencias.AutorizarCelular();
        using var celular = _ambiente.CriarNavegador();
        var resposta = await celular.GetStringAsync($"/api/prova?celular={ProvaDoComputador.IdDoCelular(Resumir(chave))}&desafio={Desafio}");
        Assert.Equal(ProvaDoComputador.Responder(Resumir(chave), $"127.0.0.1:{_ambiente.Servidor.Porta}", Desafio), resposta);
        Assert.DoesNotContain(chave, resposta);
        Assert.DoesNotContain(Resumir(chave), resposta);
    }

    [Theory]
    [InlineData("FFFFFFFFFFFFFFFF", Desafio)]
    [InlineData("", Desafio)]
    [InlineData(null, "")]
    [InlineData(null, "curto")]
    [InlineData(null, "192.168.0.9:47470|0123456789ABCD")]
    public async Task Celular_desconhecido_ou_desafio_estranho_nao_recebe_prova(string? celular, string desafio)
    {
        var id = celular ?? ProvaDoComputador.IdDoCelular(Resumir(_ambiente.Servidor.Preferencias.AutorizarCelular()));
        using var navegador = _ambiente.CriarNavegador();
        var resposta = await navegador.GetAsync($"/api/prova?celular={id}&desafio={Uri.EscapeDataString(desafio)}");
        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
