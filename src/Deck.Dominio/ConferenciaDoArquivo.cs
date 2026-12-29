namespace Deck.Dominio;

/// <summary>Um arquivo pode vir de outra pessoa ou ter sido mudado à mão: tudo passa pelas mesmas regras do editor.</summary>
internal static class ConferenciaDoArquivo
{
    private const int MaximoDeProgramas = 100;
    private const int MaximoDoId = 100;
    private const int MaximoDoNome = 60;

    public static void Perfis(IReadOnlyList<Perfil> perfis)
    {
        var ids = perfis.Select(perfil => perfil.Id).ToList();
        Exigir(perfis.Count <= MaximoDeProgramas, "O arquivo tem programas demais.");
        Exigir(ids.Contains(Perfil.IdGeral) && ids.Contains(Perfil.IdWindows), "Falta a tecla Windows neste arquivo.");
        Exigir(SemRepetir(ids) && SemRepetir(perfis.SelectMany(perfil => perfil.TodosOsBotoes()).Select(botao => botao.Id)),
            "Há teclas repetidas neste arquivo.");
        foreach (var perfil in perfis) Conferir(perfil);
    }

    private static void Conferir(Perfil perfil)
    {
        // O id vira nome de arquivo do logo.
        Exigir(IdValido(perfil.Id) && perfil.Id.All(letra => letra != '.'), "Há um programa com identificação inválida neste arquivo.");
        Exigir(perfil.Nome.Length is > 0 and <= MaximoDoNome, "Há um programa sem nome, ou com nome comprido demais, neste arquivo.");
        Exigir(perfil.Processos.All(processo => processo?.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) == true)
            && (perfil.Processos.Count > 0 || perfil.Id is Perfil.IdGeral or Perfil.IdAplicativos), $"{perfil.Nome}: o programa não foi reconhecido.");
        Exigir(perfil.Giratorio.Count == Perfil.FuncoesDoGiratorio, $"{perfil.Nome}: o botão giratório precisa de três funções.");
        Exigir(perfil.Paginas.Count <= EditorDePerfis.MaximoDePaginas && perfil.Paginas.All(pagina => pagina.Count is > 0 and <= Perfil.BotoesPorPagina),
            $"{perfil.Nome}: há páginas ou teclas demais.");
        foreach (var funcao in perfil.Giratorio) DizerOnde(perfil.Nome, () => ConferenciaDaEdicao.Funcao(funcao));
        foreach (var botao in perfil.TodosOsBotoes()) Conferir(perfil, botao);
    }

    private static void Conferir(Perfil perfil, Botao botao)
    {
        Exigir(IdValido(botao.Id), $"{perfil.Nome}: há uma tecla com identificação inválida.");
        foreach (var acao in botao.Gestos.Todos())
            DizerOnde($"{perfil.Nome}, tecla {botao.Nome}", () => ConferenciaDaEdicao.Botao(acao.Nome ?? botao.Nome, acao));
    }

    private static bool IdValido(string id) =>
        id.Length is > 0 and <= MaximoDoId && id.All(letra => char.IsAsciiLetterOrDigit(letra) || letra is '-' or '.');

    private static bool SemRepetir(IEnumerable<string> ids) => ids.GroupBy(id => id, StringComparer.OrdinalIgnoreCase).All(grupo => grupo.Count() == 1);

    private static void DizerOnde(string lugar, Action conferir)
    {
        try { conferir(); }
        catch (EdicaoInvalida erro) { throw new EdicaoInvalida($"{lugar}: {erro.Message}"); }
    }

    private static void Exigir(bool certo, string mensagem)
    {
        if (!certo) throw new EdicaoInvalida(mensagem);
    }
}
