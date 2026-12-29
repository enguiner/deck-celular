namespace Deck.Dominio.Testes;

public class EditorDePerfisTestes
{
    private const string Toque = Gestos.NomeDoToque;

    private readonly EditorDePerfis _editor = new(new Dictionary<string, string> { ["Copiar"] = "dup", ["Salvar"] = "save" });
    private readonly IReadOnlyList<Perfil> _perfis =
    [
        Fabrica.Perfil("geral", "Geral", [], Fabrica.Botao("geral.copiar", "Copiar", "Ctrl + C", "dup"), Fabrica.Botao("geral.x", "Imprimir", "Ctrl + P", "print")),
        Fabrica.Perfil("premiere", "Premiere", ["Premiere.exe"], Fabrica.Botao("premiere.cortar", "Cortar", "Ctrl + K", "cut")),
    ];

    private static IEnumerable<string> Ids(Perfil perfil) => perfil.TodosOsBotoes().Select(botao => botao.Id);

    private Botao Mudar(string nome, string tipo, string valor, string gesto = Toque) =>
        _editor.MudarAcao(_perfis, "geral.x", gesto, nome, new Acao(tipo, valor))[0].Paginas[0][1];

    [Fact]
    public void Muda_nome_e_acao_sem_mexer_no_original()
    {
        Assert.Equal(Fabrica.Botao("geral.x", "Salvar", "Ctrl + S", "save"), Mudar(" Salvar ", Acao.Atalho, " Ctrl + S "));
        Assert.Equal("Imprimir", _perfis[0].Paginas[0][1].Nome);
    }

    [Fact]
    public void Segurar_guarda_o_proprio_nome_e_mantem_o_toque()
    {
        var botao = Mudar("Tudo", Acao.Atalho, "F5", Gestos.NomeDoSegurar);
        Assert.Equal(("Imprimir", "print"), (botao.Nome, botao.Icone));
        Assert.Equal(new Acao(Acao.Atalho, "F5", "Tudo"), botao.Gestos.Segurar);
        Assert.Equal("Ctrl + P", botao.Gestos.Toque!.Valor);
    }

    [Theory]
    [InlineData("Imprimir tudo", Acao.Atalho, "Ctrl + P", "print")]
    [InlineData("Imprimir tudo", Acao.Atalho, "F5", "key")]
    [InlineData("Criativos", Acao.Pasta, "Escolher pasta", "folder")]
    [InlineData("CapCut", Acao.Programa, "CapCut", "win")]
    [InlineData("YouTube", Acao.Site, "https://www.youtube.com", "globe")]
    public void Icone_acompanha_o_que_o_botao_faz(string nome, string tipo, string valor, string icone) =>
        Assert.Equal(icone, Mudar(nome, tipo, valor).Icone);

    [Theory]
    [InlineData("", Acao.Atalho, "F5")]
    [InlineData("1234567890123456789012345678901", Acao.Atalho, "F5")]
    [InlineData("A", Acao.Atalho, "Ctrl + ")]
    [InlineData("A", Acao.Atalho, "Ctrl + C, Ctrl + F")]
    [InlineData("A", Acao.Sequencia, "Ctrl + C,")]
    [InlineData("A", Acao.Programa, " ")]
    [InlineData("A", Acao.Pasta, "")]
    [InlineData("A", Acao.Texto, "")]
    [InlineData("A", Acao.Site, "www.youtube.com")]
    [InlineData("A", Acao.Site, "file:///C:/Windows/System32/calc.exe")]
    [InlineData("A", "obs", "Gravar")]
    public void Recusa_botao_que_nao_funcionaria(string nome, string tipo, string valor) =>
        Assert.Throws<EdicaoInvalida>(() => Mudar(nome, tipo, valor));

    [Fact]
    public void Recusa_gesto_que_nao_existe() => Assert.Throws<EdicaoInvalida>(() => Mudar("A", Acao.Atalho, "F5", "triplo"));

    [Fact]
    public void Limpar_o_toque_esvazia_a_tecla_e_limpar_outro_gesto_nao()
    {
        var comSegurar = _editor.MudarAcao(_perfis, "geral.x", Gestos.NomeDoSegurar, "Tudo", new Acao(Acao.Atalho, "F5"));
        Assert.Equal(_perfis[0].Paginas[0][1], _editor.Limpar(comSegurar, "geral.x", Gestos.NomeDoSegurar)[0].Paginas[0][1]);
        var vazio = _editor.Limpar(comSegurar, "geral.x", Toque);
        Assert.True(vazio[0].Paginas[0][1].EstaVazio());
        Assert.Throws<EdicaoInvalida>(() => _editor.MudarAcao(vazio, "geral.x", Gestos.NomeDoSegurar, "Tudo", new Acao(Acao.Atalho, "F5")));
    }

    [Fact]
    public void Copia_uma_acao_pronta_para_a_tecla()
    {
        var copiada = _editor.Copiar(_perfis, _perfis[1].Paginas[0][0], "geral.x")[0].Paginas[0][1];
        Assert.Equal(("geral.x", "Cortar", "cut"), (copiada.Id, copiada.Nome, copiada.Icone));
    }

    [Fact]
    public void Troca_duas_teclas_de_lugar_no_mesmo_programa_e_entre_dois()
    {
        Assert.Equal(["geral.x", "geral.copiar"], Ids(_editor.TrocarDeLugar(_perfis, "geral.copiar", "geral.x")[0]));
        var entreDois = _editor.TrocarDeLugar(_perfis, "geral.copiar", "premiere.cortar");
        Assert.Equal(("geral.copiar", "Cortar"), (entreDois[0].Paginas[0][0].Id, entreDois[0].Paginas[0][0].Nome));
        Assert.Equal(("premiere.cortar", "Copiar"), (entreDois[1].Paginas[0][0].Id, entreDois[1].Paginas[0][0].Nome));
    }

    [Fact]
    public void Pagina_nova_tem_doze_teclas_vazias_com_ids_unicos()
    {
        var perfis = _editor.AdicionarPagina(_editor.AdicionarPagina(_perfis, "premiere"), "premiere");
        Assert.Equal([1, 12, 12], perfis[1].Paginas.Select(pagina => pagina.Count));
        Assert.Equal(25, Ids(perfis[1]).Distinct().Count());
        Assert.True(perfis[1].Disponivel());
        Assert.Equal([1, 12], _editor.RemoverPagina(perfis, "premiere", 1)[1].Paginas.Select(pagina => pagina.Count));
        Assert.Throws<EdicaoInvalida>(() => _editor.RemoverPagina(_perfis, "premiere", 0));
    }

    [Fact]
    public void Giratorio_mudado_usa_a_medida_verdadeira()
    {
        var funcao = new FuncaoDoGiratorio(" Som ", "", "Tecla de mídia: abaixar", "Tecla de mídia: aumentar", 5);
        Assert.Equal(new FuncaoDoGiratorio("Som", FuncaoDoGiratorio.Porcentagem, funcao.Esquerda, funcao.Direita, 5),
            _editor.MudarGiratorio(_perfis, "geral", 0, funcao)[0].Giratorio[0]);
    }

    [Theory]
    [InlineData("", "Esquerda", 3)]
    [InlineData("Um nome comprido", "Esquerda", 3)]
    [InlineData("Zoom", "Ctrl + Banana", 3)]
    [InlineData("Zoom", "Esquerda", 6)]
    public void Recusa_funcao_que_nao_funcionaria(string nome, string esquerda, int sensibilidade) =>
        Assert.Throws<EdicaoInvalida>(() => _editor.MudarGiratorio(_perfis, "geral", 0, new FuncaoDoGiratorio(nome, "", esquerda, "Direita", sensibilidade)));

    [Fact]
    public void Programa_sem_modelo_comeca_com_os_botoes_gerais()
    {
        var novo = _editor.Adicionar(_perfis, "Edição Fácil", "facil.exe", null)[2];
        Assert.Equal("edicao-facil", novo.Id);
        Assert.Equal(["edicao-facil.copiar", "edicao-facil.x"], Ids(novo));
        Assert.True(novo.PrecisaDoPrograma());
    }

    [Fact]
    public void Programa_com_modelo_usa_os_botoes_prontos_e_completa_o_icone()
    {
        var modelo = Fabrica.Perfil("word", "Word", ["WINWORD.EXE"], Fabrica.Botao("word.salvar", "Salvar", "Ctrl + B"));
        var novo = _editor.Adicionar(_perfis, "Microsoft Word", "WINWORD.EXE", modelo)[2];
        Assert.Equal(("Word", "word.salvar", "save"), (novo.Nome, novo.Paginas[0][0].Id, novo.Paginas[0][0].Icone));
    }

    [Theory]
    [InlineData("Adobe Media Encoder 2027", "Media Encoder")]
    [InlineData("Microsoft Edge", "Edge")]
    [InlineData("Adobe", "Adobe")]
    public void Nome_do_programa_fica_curto(string nome, string curto) =>
        Assert.Equal(curto, _editor.Adicionar(_perfis, nome, "novo.exe", null)[2].Nome);

    [Fact]
    public void Nome_repetido_ganha_outro_id() => Assert.Equal("premiere-2", _editor.Adicionar(_perfis, "Premiere", "outro.exe", null)[2].Id);

    [Theory]
    [InlineData("Premiere", "PREMIERE.EXE")]
    [InlineData("", "a.exe")]
    [InlineData("Texto", "a.txt")]
    public void Recusa_programa_repetido_ou_invalido(string nome, string processo) =>
        Assert.Throws<EdicaoInvalida>(() => _editor.Adicionar(_perfis, nome, processo, null));

    [Fact]
    public void Remove_programa_mas_nunca_o_Geral()
    {
        Assert.Equal(["geral"], _editor.Remover(_perfis, "premiere").Select(perfil => perfil.Id));
        Assert.Throws<EdicaoInvalida>(() => _editor.Remover(_perfis, "geral"));
    }
}
