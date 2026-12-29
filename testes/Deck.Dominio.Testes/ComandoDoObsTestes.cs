namespace Deck.Dominio.Testes;

public class ComandoDoObsTestes
{
    [Theory]
    [InlineData("Cena: Câmera", OrdemAoObs.Cena, "Câmera")]
    [InlineData(" cena:  Tela do PC ", OrdemAoObs.Cena, "Tela do PC")]
    [InlineData("Mostrar fonte: Legenda", OrdemAoObs.Fonte, "Legenda")]
    [InlineData("Iniciar ou parar transmissão", OrdemAoObs.Transmissao, "")]
    public void Le_o_pedido_e_o_alvo(string valor, OrdemAoObs ordem, string alvo) =>
        Assert.Equal((ordem, alvo), (ComandoDoObs.Ler(valor).Ordem, ComandoDoObs.Ler(valor).Alvo));

    [Fact]
    public void Le_qual_som_fica_mudo() => Assert.Equal(CanalDoObs.SomDoPc, ComandoDoObs.Ler("Mudo: som do PC").Canal);

    [Theory]
    [InlineData("")]
    [InlineData("Cena: ")]
    [InlineData("Mudo: banana")]
    [InlineData("Ctrl + S")]
    public void Recusa_pedido_desconhecido(string valor) => Assert.Throws<FormatException>(() => ComandoDoObs.Ler(valor));

    [Fact]
    public void Funcao_do_giratorio_sabe_qual_som_controla()
    {
        var mic = new FuncaoDoGiratorio("Mic", "", "Baixar o microfone", "Aumentar o microfone");
        Assert.Equal((CanalDoObs.Microfone, FuncaoDoGiratorio.Obs), (mic.SomDoObs(), mic.MedidaReal()));
        Assert.Null((mic with { Direita = "Aumentar a música" }).SomDoObs());
        Assert.Equal(-1, VolumeDoObs.Ler(mic.Lado(-2))!.Sentido);
        FuncaoDoGiratorio.Conferir(mic.Esquerda);
    }
}
