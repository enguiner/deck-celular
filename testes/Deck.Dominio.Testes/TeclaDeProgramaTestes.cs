namespace Deck.Dominio.Testes;

public class TeclaDeProgramaTestes
{
    private static readonly Perfil Geral = Fabrica.Perfil("geral", "Geral", [], Fabrica.Botao("geral.a", "A", "F1"));
    private static readonly Perfil Windows = Fabrica.Perfil("windows", "Windows", ["explorer.exe"], Fabrica.Botao("windows.a", "A", "F2"));
    private static readonly Perfil Chrome = Fabrica.Perfil("chrome", "Chrome", ["chrome.exe"], Fabrica.Botao("chrome.a", "A", "F3"));

    [Fact]
    public void Windows_junta_o_Geral_e_fica_por_ultimo()
    {
        var teclas = TeclaDePrograma.Montar([Geral, Windows, Chrome]);
        Assert.Equal(["chrome", "windows"], teclas.Select(tecla => tecla.Id));
        Assert.Equal(["geral.a", "windows.a"], teclas[1].Paginas.Select(pagina => pagina.Botoes[0].Id));
        Assert.Equal(Geral, teclas[1].Principal);
    }

    [Fact]
    public void Abre_na_pagina_do_perfil_escolhido()
    {
        var tecla = TeclaDePrograma.Montar([Geral, Windows])[0];
        Assert.True(tecla.Mostra(Windows));
        Assert.Equal((0, 1), (tecla.PrimeiraPaginaDe(Geral), tecla.PrimeiraPaginaDe(Windows)));
    }
}
