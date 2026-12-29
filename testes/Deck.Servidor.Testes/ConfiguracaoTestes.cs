using Deck.Dominio;

namespace Deck.Servidor.Testes;

public sealed class ConfiguracaoTestes : IDisposable
{
    private static readonly Configuracao Inicial = ArquivosEmbutidos.LerDados<Configuracao>("perfis-iniciais.json");
    private readonly string _pasta = Directory.CreateTempSubdirectory("deck-testes-").FullName;

    private string Caminho => Path.Combine(_pasta, "perfis.json");
    private Preferencias Abrir(Configuracao? inicial = null) => new(new RepositorioDeConfiguracao(Caminho, inicial ?? Inicial, TimeProvider.System));

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    [Fact]
    public void Primeira_vez_usa_os_perfis_prontos() => Assert.Equal(7, Abrir().Perfis.Count);

    [Fact]
    public void Lembra_as_escolhas_ao_abrir_de_novo()
    {
        var antes = Abrir();
        antes.PreferirEndereco("192.168.0.9");
        antes.Guardar("windows.pasta-criativos", @"D:\Criativos");
        var chave = antes.AutorizarCelular();

        var depois = Abrir();
        Assert.Equal("192.168.0.9", depois.EnderecoPreferido);
        Assert.Equal(@"D:\Criativos", depois.Obter("windows.pasta-criativos"));
        Assert.NotNull(depois.ProcurarCelular(chave));
        Assert.DoesNotContain(chave, File.ReadAllText(Caminho));
    }

    [Theory]
    [InlineData("{ isto não é json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"tema":"claro","perfis":[{"id":"geral"}]}""")]
    [InlineData("""{"versao":2,"perfis":[{"id":"geral"}]}""")]
    [InlineData("""{"versao":"dois","perfis":[]}""")]
    public void Arquivo_corrompido_vira_copia_e_volta_ao_inicial(string conteudo)
    {
        File.WriteAllText(Caminho, conteudo);
        Assert.Equal(7, Abrir().Perfis.Count);
        var copia = Assert.Single(Directory.GetFiles(_pasta, "*.corrompido-*"));
        Assert.Equal(conteudo, File.ReadAllText(copia));
    }

    [Fact]
    public void Perfis_prontos_mais_novos_substituem_os_antigos_e_mantem_as_escolhas()
    {
        Abrir().PreferirEndereco("192.168.0.9");
        var novos = Inicial with { Versao = Inicial.Versao + 1, Perfis = [.. Inicial.Perfis.Where(perfil => perfil.Id == Perfil.IdGeral)] };
        var preferencias = Abrir(novos);
        Assert.Single(preferencias.Perfis);
        Assert.Equal("192.168.0.9", preferencias.EnderecoPreferido);
    }

    [Fact]
    public void Atualizacao_mantem_os_botoes_editados_e_soma_os_perfis_novos()
    {
        Abrir().MudarPerfis(perfis => [perfis[0] with { Nome = "Meu" }]);
        var perfis = Abrir(Inicial with { Versao = Inicial.Versao + 1 }).Perfis;
        Assert.Equal("Meu", perfis[0].Nome);
        Assert.Equal(7, perfis.Count);
    }

    [Fact]
    public void Salvar_nao_deixa_arquivo_temporario()
    {
        Abrir().PreferirEndereco("192.168.0.9");
        Assert.Equal([Caminho], Directory.GetFiles(_pasta));
    }

    [Fact]
    public void Guarda_uma_copia_por_dia_de_como_estava_antes()
    {
        var preferencias = Abrir();
        preferencias.PreferirEndereco("192.168.0.1");
        preferencias.PreferirEndereco("192.168.0.2");
        preferencias.PreferirEndereco("192.168.0.3");
        Assert.Contains("192.168.0.1", File.ReadAllText(Assert.Single(Directory.GetFiles(Path.Combine(_pasta, "copias")))));
    }

    private const string Versao1 = """
        {"versao":1,"tema":"escuro","celulares":["ABC"],"perfisEditados":EDITADOS,"perfis":[
          {"id":"geral","nome":"Geral","processos":[],"giratorio":{"nome":"rolagem","esquerda":"","direita":""},"botoes":[
            {"id":"geral.copiar","nome":"Copiar","icone":"dup","cor":"principal","acao":{"tipo":"atalho","valor":"Ctrl + C"}},
            {"id":"geral.imprimir","nome":"Meu","icone":"print","cor":"principal","acao":{"tipo":"sequencia","valor":"Ctrl + P,Enter"}}]},
          {"id":"premiere","nome":"Premiere","processos":["Adobe Premiere Pro.exe"],"giratorio":{"nome":"","esquerda":"","direita":""},"trocaSozinho":false,"botoes":[
            {"id":"premiere.cortar","nome":"Cortar","icone":"cut","cor":"principal","acao":{"tipo":"atalho","valor":"Ctrl + K"}}]}]}
        """;

    [Fact]
    public void Arquivo_da_versao_1_mantem_os_botoes_editados_e_ganha_as_segundas_acoes()
    {
        File.WriteAllText(Caminho, Versao1.Replace("EDITADOS", "true"));
        var preferencias = Abrir();
        var geral = preferencias.Perfis.Single(perfil => perfil.Id == "geral");
        Assert.Equal(new Acao(Acao.Sequencia, "Ctrl + P, Enter"), geral.Paginas[0][1].Gestos.Toque);
        Assert.Equal(("Meu", "Copiar tudo"), (geral.Paginas[0][1].Nome, geral.Paginas[0][0].Gestos.Segurar!.Nome));
        var premiere = preferencias.Perfis.Single(perfil => perfil.Id == "premiere");
        Assert.Equal([1, 12], premiere.Paginas.Select(pagina => pagina.Count));
        Assert.Equal(("Agulha", false), (premiere.Giratorio[0].Nome, premiere.TrocaSozinho));
        Assert.Equal(new CelularAutorizado("ABC", "Celular"), Assert.Single(preferencias.Celulares)); // Autorizados antes da lista continuam valendo.
        Assert.True(File.Exists(Path.Combine(_pasta, "copias", "perfis-versao-1.json")));
        Assert.Empty(Directory.GetFiles(_pasta, "*.corrompido-*"));
    }

    [Fact]
    public void Arquivo_da_versao_1_sem_edicao_recebe_os_perfis_novos()
    {
        File.WriteAllText(Caminho, Versao1.Replace("EDITADOS", "false"));
        Assert.Equal(12, Abrir().Perfis.Single(perfil => perfil.Id == "geral").Paginas[0].Count);
    }
}
