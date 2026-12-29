namespace Deck.Dominio.Testes;

public class SeletorDePerfilTestes
{
    private readonly SeletorDePerfil _seletor = new(
    [
        Criar("geral", Acao.Atalho),
        Criar("premiere", Acao.Atalho, "Adobe Premiere Pro.exe"),
        Criar("futuro", "futuro", "Futuro.exe"),
    ]);

    private static Perfil Criar(string id, string tipo, params string[] processos) =>
        Fabrica.Perfil(id, id, processos, Fabrica.Botao($"{id}.b", "B", "F1", tipo: tipo));

    [Theory]
    [InlineData("Adobe Premiere Pro.exe", "premiere")]
    [InlineData("ADOBE PREMIERE PRO.EXE", "premiere")]
    [InlineData("notepad.exe", "geral")]
    [InlineData("Futuro.exe", "geral")]
    public void Escolhe_pelo_programa_ativo(string processo, string esperado)
    {
        _seletor.ProgramaMudou(processo);
        Assert.Equal(esperado, _seletor.Atual.Id);
    }

    [Fact]
    public void Comeca_no_geral() => Assert.Equal("geral", _seletor.Atual.Id);

    [Fact]
    public void Perfil_fixado_fica_ate_o_programa_mudar()
    {
        _seletor.ProgramaMudou("notepad.exe");
        _seletor.Fixar("premiere");
        _seletor.ProgramaMudou("notepad.exe");
        Assert.Equal("premiere", _seletor.Atual.Id);
        _seletor.ProgramaMudou("calc.exe");
        Assert.Equal("geral", _seletor.Atual.Id);
    }

    [Fact]
    public void Perfil_com_a_troca_desligada_nao_aparece_sozinho()
    {
        _seletor.TrocarPerfis(_seletor.Perfis.Select(perfil => perfil with { TrocaSozinho = perfil.Id != "premiere" }));
        _seletor.ProgramaMudou("Adobe Premiere Pro.exe");
        Assert.Equal("geral", _seletor.Atual.Id);
        _seletor.Fixar("premiere");
        Assert.Equal("premiere", _seletor.Atual.Id);
    }

    [Fact]
    public void Com_a_troca_do_Geral_desligada_o_celular_fica_como_estava()
    {
        _seletor.TrocarPerfis(_seletor.Perfis.Select(perfil => perfil with { TrocaSozinho = perfil.Id != "geral" }));
        _seletor.ProgramaMudou("Adobe Premiere Pro.exe");
        _seletor.ProgramaMudou("notepad.exe");
        _seletor.ProgramaMudou("calc.exe");
        Assert.Equal("premiere", _seletor.Atual.Id);
    }

    [Fact]
    public void Editar_perfis_mantem_o_que_esta_na_tela()
    {
        _seletor.Fixar("premiere");
        _seletor.TrocarPerfis(_seletor.Perfis.Select(perfil => perfil with { Nome = "novo" }));
        Assert.Equal(("premiere", "novo"), (_seletor.Atual.Id, _seletor.Atual.Nome));
    }

    [Fact]
    public void Nao_fixa_perfil_escondido_nem_desconhecido()
    {
        _seletor.Fixar("futuro");
        _seletor.Fixar("nada");
        Assert.Equal("geral", _seletor.Atual.Id);
    }

    [Fact]
    public void Nao_encontra_botao_de_perfil_escondido()
    {
        Assert.NotNull(_seletor.EncontrarBotao("premiere.b"));
        Assert.Null(_seletor.EncontrarBotao("futuro.b"));
    }
}
