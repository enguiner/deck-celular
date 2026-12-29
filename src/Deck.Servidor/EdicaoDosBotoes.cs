using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>O que a tela do computador pode mudar nos botões. Guarda as versões anteriores para desfazer.</summary>
public sealed class EdicaoDosBotoes(PainelDoDeck painel, Preferencias preferencias, ICatalogoDeProgramas catalogo, ArquivoDeTeclas arquivo)
{
    private const int MaximoParaDesfazer = 50;
    private const int MaximoDoNome = 30;

    private static readonly PerfisProntos Prontos = ArquivosEmbutidos.LerDados<PerfisProntos>("perfis-iniciais.json");
    private static readonly EditorDePerfis Editor = new(LerIcones());

    private readonly Lock _trava = new();
    private readonly LinkedList<IReadOnlyList<Perfil>> _anteriores = [];

    public bool PodeDesfazer { get { lock (_trava) return _anteriores.Count > 0; } }

    /// <summary>Ações prontas para arrastar, agrupadas por programa.</summary>
    public static IReadOnlyList<TeclaDePrograma> Acoes { get; } =
        TeclaDePrograma.Montar([.. Prontos.Perfis.Where(perfil => perfil.Disponivel() && perfil.Id != Perfil.IdAplicativos), .. Prontos.Modelos]);

    public void MudarAcao(string id, string gesto, string nome, Acao acao)
    {
        var antes = Encontrar(id)?.Gestos.Obter(gesto)?.Valor;
        Mudar(perfis => Editor.MudarAcao(perfis, id, gesto, nome, acao));
        if (antes != acao.Valor) preferencias.Esquecer(id); // A pasta escolhida valia para o que o botão fazia antes.
    }

    public void Limpar(string id, string gesto) => Mudar(perfis => Editor.Limpar(perfis, id, gesto));

    public void Copiar(string idDaAcao, string destino)
    {
        var pronto = Acoes.SelectMany(tecla => tecla.Paginas).SelectMany(pagina => pagina.Botoes).FirstOrDefault(botao => botao.Id == idDaAcao)
            ?? throw new EdicaoInvalida("Esta ação não existe mais.");
        Mudar(perfis => Editor.Copiar(perfis, pronto, destino));
        preferencias.Esquecer(destino);
    }

    /// <param name="processo">Nulo quando a pessoa vai mostrar o programa em uma janela.</param>
    public void PorAplicativo(string id, string gesto, string nome, string? processo)
    {
        if (processo is null)
        {
            var caminho = catalogo.Escolher("") ?? throw new EdicaoInvalida("Nenhum programa foi escolhido.");
            (nome, processo) = (Path.GetFileNameWithoutExtension(caminho), Path.GetFileName(caminho));
            if (!Aplicativo.Valido(processo)) throw new EdicaoInvalida("Escolha um programa (.exe).");
            preferencias.Guardar(Aplicativo.ChaveDoLocal(processo), caminho);
        }
        nome = EditorDePerfis.Encurtar(nome);
        if (nome.Length > MaximoDoNome) nome = nome[..MaximoDoNome];
        if (gesto == Gestos.NomeDoToque) Mudar(perfis => Editor.PorAplicativo(perfis, id, nome, processo));
        else Mudar(perfis => Editor.MudarAcao(perfis, id, gesto, nome, new Acao(Acao.Aplicativo, processo)));
        preferencias.Esquecer(id);
    }

    public void TrocarDeLugar(string id, string outro) => Mudar(perfis => Editor.TrocarDeLugar(perfis, id, outro));

    public void AdicionarPagina(string idDoPerfil) => Mudar(perfis => Editor.AdicionarPagina(perfis, idDoPerfil));

    public void RemoverPagina(string idDoPerfil, int indice) => Mudar(perfis => Editor.RemoverPagina(perfis, idDoPerfil, indice));

    public void MudarGiratorio(string idDoPerfil, int indice, FuncaoDoGiratorio funcao) =>
        Mudar(perfis => Editor.MudarGiratorio(perfis, idDoPerfil, indice, funcao));

    public void MudarTroca(string idDoPerfil, bool trocaSozinho) =>
        Mudar(perfis => Editor.MudarTroca(perfis, idDoPerfil, trocaSozinho));

    public void Remover(string idDoPerfil) => Mudar(perfis => Editor.Remover(perfis, idDoPerfil));

    public void Exportar() => arquivo.Guardar(painel.Perfis);

    /// <summary>Troca todas as teclas pelas do arquivo. Dá para desfazer.</summary>
    public void Importar()
    {
        var novos = arquivo.Abrir();
        var antes = AcoesDeTocar();
        Mudar(perfis => Editor.Importar(perfis, novos));
        // A pasta escolhida só continua valendo para a tecla que ainda faz a mesma coisa.
        var depois = AcoesDeTocar();
        foreach (var (id, acao) in antes)
            if (depois.GetValueOrDefault(id) != acao) preferencias.Esquecer(id);
    }

    public void Desfazer()
    {
        lock (_trava)
        {
            if (_anteriores.Last is not { } anterior) throw new EdicaoInvalida("Não há nada para desfazer.");
            painel.MudarPerfis(_ => anterior.Value);
            _anteriores.RemoveLast();
        }
    }

    /// <summary>Tudo o que uma tecla pode abrir. O Explorador não está na lista de programas, por ser parte do Windows.</summary>
    public IReadOnlyList<ProgramaInstalado> Aplicativos() =>
        [new("Explorador de Arquivos", Aplicativo.Explorador), .. catalogo.Listar().OrderBy(programa => programa.Nome, StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>Programas do computador que ainda não têm botões próprios. Os que têm botões prontos vêm primeiro.</summary>
    public IReadOnlyList<ProgramaParaAdicionar> Programas() => catalogo.Listar()
        .Where(programa => !painel.Perfis.Any(perfil => perfil.Atende(programa.Processo)))
        .Select(programa => (programa, modelo: ModeloDe(programa.Processo)))
        .Select(item => new ProgramaParaAdicionar(item.modelo?.Nome ?? item.programa.Nome, item.programa.Processo, item.modelo is not null))
        .OrderByDescending(programa => programa.Pronto).ThenBy(programa => programa.Nome, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    /// <param name="processo">Nulo quando a pessoa digitou o nome: ela mostra o programa em uma janela.</param>
    /// <returns>O id do perfil novo.</returns>
    public string Adicionar(string nome, string? processo)
    {
        var executavel = processo ?? Path.GetFileName(catalogo.Escolher(nome)) ?? throw new EdicaoInvalida("Nenhum programa foi escolhido.");
        Mudar(perfis => Editor.Adicionar(perfis, nome, executavel, ModeloDe(executavel)));
        return painel.Perfis.First(perfil => perfil.Atende(executavel)).Id;
    }

    private void Mudar(Func<IReadOnlyList<Perfil>, IReadOnlyList<Perfil>> mudanca)
    {
        lock (_trava)
        {
            var antes = preferencias.Perfis;
            painel.MudarPerfis(mudanca);
            _anteriores.AddLast(antes);
            if (_anteriores.Count > MaximoParaDesfazer) _anteriores.RemoveFirst();
        }
    }

    private Dictionary<string, Acao?> AcoesDeTocar() =>
        painel.Perfis.SelectMany(perfil => perfil.TodosOsBotoes()).ToDictionary(botao => botao.Id, botao => botao.Gestos.Toque);

    private Botao? Encontrar(string id) => painel.Perfis.SelectMany(perfil => perfil.TodosOsBotoes()).FirstOrDefault(botao => botao.Id == id);

    /// <summary>Um programa removido volta com os botões que vieram com o Deck.</summary>
    private static Perfil? ModeloDe(string processo) => Prontos.Modelos.Concat(Prontos.Perfis)
        .FirstOrDefault(modelo => modelo.Id != Perfil.IdWindows && modelo.Disponivel() && modelo.Atende(processo));

    private static Dictionary<string, string> LerIcones() =>
        Prontos.Perfis.SelectMany(perfil => perfil.TodosOsBotoes())
            .Where(botao => botao.Icone is not null)
            .GroupBy(botao => botao.Nome, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.First().Icone!, StringComparer.OrdinalIgnoreCase);

    private sealed record PerfisProntos(IReadOnlyList<Perfil> Perfis, IReadOnlyList<Perfil> Modelos);
}

/// <param name="Pronto">Já vem com botões feitos para este programa.</param>
public sealed record ProgramaParaAdicionar(string Nome, string Processo, bool Pronto);
