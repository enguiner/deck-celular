using Deck.Dominio.Testes;

namespace Deck.Servidor.Testes;

public sealed class MedidorDeRespostaTestes : IDisposable
{
    private readonly string _pasta = Directory.CreateTempSubdirectory("deck-medidor-").FullName;
    private readonly RelogioFalso _relogio = new();

    private string Caminho => Path.Combine(_pasta, "resposta.json");

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    private MedidorDeResposta Abrir() => new(Caminho, _relogio);

    [Fact]
    public void Medidas_e_quedas_continuam_depois_de_fechar()
    {
        using (var medidor = Abrir())
        {
            foreach (var tempo in new double[] { 20, 30, 40, 150 }) medidor.Anotar(tempo);
            medidor.AnotarQueda(4000);
        }
        using var outro = Abrir();
        Assert.Equal("Tempo de resposta: 40 ms (75% abaixo de 100 ms, últimos 4 toques)", outro.Resumo());
        Assert.Equal("Quedas da conexão: 1 hoje, 1 em 30 dias", outro.ResumoDasQuedas());
    }

    [Fact]
    public void Grava_sozinho_depois_de_um_minuto()
    {
        using var medidor = Abrir();
        medidor.Anotar(20);
        Assert.False(File.Exists(Caminho));
        _relogio.Avancar(TimeSpan.FromMinutes(1));
        medidor.Anotar(20);
        Assert.True(File.Exists(Caminho));
    }

    [Fact]
    public void Quedas_de_outros_dias_somam_ate_trinta_dias()
    {
        using var medidor = Abrir();
        medidor.AnotarQueda(4000);
        _relogio.Avancar(TimeSpan.FromDays(29));
        medidor.AnotarQueda(4000);
        Assert.Equal("Quedas da conexão: 1 hoje, 2 em 30 dias", medidor.ResumoDasQuedas());
        _relogio.Avancar(TimeSpan.FromDays(1));
        Assert.Equal("Quedas da conexão: 0 hoje, 1 em 30 dias", medidor.ResumoDasQuedas());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(double.NaN)]
    [InlineData(300_000)]
    public void Ausencia_longa_ou_valor_estranho_nao_conta_como_queda(double tempo)
    {
        using var medidor = Abrir();
        medidor.AnotarQueda(tempo);
        Assert.StartsWith("Quedas da conexão: 0 hoje", medidor.ResumoDasQuedas());
    }

    [Theory]
    [InlineData("estragado")]
    [InlineData("null")]
    [InlineData("{}")]
    public void Arquivo_estragado_comeca_de_novo(string conteudo)
    {
        File.WriteAllText(Caminho, conteudo);
        using var medidor = Abrir();
        medidor.Anotar(10);
        Assert.Contains("10 ms", medidor.Resumo());
    }

    [Fact]
    public void Sem_poder_gravar_o_toque_continua()
    {
        using var medidor = new MedidorDeResposta(Path.Combine(_pasta, "nao-existe", "resposta.json"), _relogio);
        _relogio.Avancar(TimeSpan.FromMinutes(2));
        medidor.Anotar(10);
        Assert.Contains("10 ms", medidor.Resumo());
    }
}
