namespace Deck.Dominio.Testes;

public class AtalhoTestes
{
    [Theory]
    [InlineData("Ctrl + Shift + S", new[] { Tecla.Ctrl, Tecla.Shift, Tecla.S })]
    [InlineData("ctrl+c", new[] { Tecla.Ctrl, Tecla.C })]
    [InlineData("Ctrl + 0", new[] { Tecla.Ctrl, Tecla.N0 })]
    [InlineData("Alt + Esquerda", new[] { Tecla.Alt, Tecla.Esquerda })]
    [InlineData("Espaço", new[] { Tecla.Espaco })]
    [InlineData("F11", new[] { Tecla.F11 })]
    [InlineData("Tecla de mídia: próxima", new[] { Tecla.MidiaProxima })]
    [InlineData("Ctrl + -", new[] { Tecla.Ctrl, Tecla.Menos })]
    [InlineData("[", new[] { Tecla.AbreColchete })]
    [InlineData("Ctrl + ,", new[] { Tecla.Ctrl, Tecla.Virgula })]
    [InlineData("Win + PrtSc", new[] { Tecla.Win, Tecla.PrtSc })]
    public void Le_o_texto(string texto, Tecla[] esperadas) =>
        Assert.Equal(esperadas, Atalho.Ler(texto).Teclas);

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl +")]
    [InlineData("Ctrl + Banana")]
    [InlineData("C + Ctrl")]
    [InlineData("Ctrl + Ctrl")]
    [InlineData("N5")]
    public void Recusa_texto_invalido(string texto) =>
        Assert.Throws<FormatException>(() => Atalho.Ler(texto));

    [Fact]
    public void Le_sequencia_na_ordem_com_pausa()
    {
        var sequencia = Sequencia.Ler("Ctrl + S, Pausa 0,3 s, Ctrl + M");
        Assert.Equal([Tecla.Ctrl, Tecla.S], sequencia[0].Atalho!.Teclas);
        Assert.Equal((null, TimeSpan.FromMilliseconds(300)), (sequencia[1].Atalho, sequencia[1].Pausa));
        Assert.Equal([Tecla.Ctrl, Tecla.M], sequencia[2].Atalho!.Teclas);
    }

    [Theory]
    [InlineData("Ctrl + C,")]
    [InlineData("Pausa 11 s")]
    [InlineData("Pausa s")]
    [InlineData("Ctrl + S, , Ctrl + M")]
    public void Recusa_sequencia_invalida(string texto) => Assert.Throws<FormatException>(() => Sequencia.Ler(texto));
}
