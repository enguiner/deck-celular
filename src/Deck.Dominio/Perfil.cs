namespace Deck.Dominio;

/// <param name="Nome">Só nas ações de tocar duas vezes e segurar: é o nome mostrado enquanto a tecla está segurada.</param>
public sealed record Acao(string Tipo, string Valor, string? Nome = null)
{
    public const string Atalho = "atalho";
    public const string Sequencia = "sequencia";
    public const string Programa = "programa";
    public const string Aplicativo = "aplicativo";
    public const string Pasta = "pasta";
    public const string Site = "site";
    public const string Texto = "texto";
    public const string Obs = "obs";

    /// <summary>Um arquivo pode trazer tipos que esta versão do Deck ainda não conhece.</summary>
    public bool Disponivel() => Tipo is Atalho or Sequencia or Programa or Aplicativo or Pasta or Site or Texto or Obs;
}

/// <summary>O que cada jeito de tocar faz. Nulo quer dizer que o gesto não faz nada.</summary>
public sealed record Gestos(Acao? Toque, Acao? Duplo = null, Acao? Segurar = null)
{
    public const string NomeDoToque = "toque";
    public const string NomeDoDuplo = "duplo";
    public const string NomeDoSegurar = "segurar";

    public static readonly Gestos Nenhum = new(Toque: null);

    public Acao? Obter(string? gesto) => gesto switch
    {
        NomeDoToque => Toque,
        NomeDoDuplo => Duplo,
        NomeDoSegurar => Segurar,
        _ => null,
    };

    public Gestos Com(string gesto, Acao? acao) => gesto switch
    {
        NomeDoToque => this with { Toque = acao },
        NomeDoDuplo => this with { Duplo = acao },
        NomeDoSegurar => this with { Segurar = acao },
        _ => throw new EdicaoInvalida("Este jeito de tocar não existe."),
    };

    public IEnumerable<Acao> Todos() => new[] { Toque, Duplo, Segurar }.OfType<Acao>();
}

public sealed record Botao(string Id, string Nome, string? Icone, string Cor, Gestos Gestos)
{
    public const string CorPadrao = "neutro";

    public static Botao CriarVazio(string id) => new(id, "", null, CorPadrao, Gestos.Nenhum);

    public bool EstaVazio() => !Gestos.Todos().Any();
}

public sealed record Perfil(
    string Id,
    string Nome,
    IReadOnlyList<string> Processos,
    IReadOnlyList<FuncaoDoGiratorio> Giratorio,
    IReadOnlyList<IReadOnlyList<Botao>> Paginas,
    bool TrocaSozinho = true)
{
    public const string IdGeral = "geral";
    public const string IdWindows = "windows";
    /// <summary>Área só para abrir aplicativos. Não é de nenhum programa e, como a tecla Windows, não sai do deck.</summary>
    public const string IdAplicativos = "aplicativos";
    public const string IdObs = "obs";
    public const int BotoesPorPagina = 12;
    public const int FuncoesDoGiratorio = 3;

    public IEnumerable<Botao> TodosOsBotoes() => Paginas.SelectMany(pagina => pagina);

    public bool Disponivel() => TodosOsBotoes().SelectMany(botao => botao.Gestos.Todos()).All(acao => acao.Disponivel());

    /// <summary>Os atalhos do Geral servem para qualquer programa, e os do Windows funcionam em qualquer lugar.</summary>
    public bool PrecisaDoPrograma() => Processos.Count > 0 && Id != IdWindows;

    public bool Atende(string processo) => Processos.Contains(processo, StringComparer.OrdinalIgnoreCase);
}
