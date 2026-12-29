namespace Deck.Dominio.Testes;

public class BuscaDeProgramaTestes
{
    private static readonly string[] Instalados =
    [
        "Adobe Premiere Pro (Beta)", "Adobe Premiere Pro 2026", "Adobe Premiere Pro 2027",
        "Google Chrome", "Chromebook Recovery", "Affinity", "Affinity Ajuda",
    ];

    [Theory]
    [InlineData("Premiere Pro", "Adobe Premiere Pro 2027")]
    [InlineData("chrome", "Google Chrome")]
    [InlineData("Affinity", "Affinity")]
    [InlineData("Inexistente", null)]
    public void Acha_o_mais_parecido(string procurado, string? esperado) =>
        Assert.Equal(esperado, BuscaDePrograma.MaisParecido(Instalados, procurado));
}
