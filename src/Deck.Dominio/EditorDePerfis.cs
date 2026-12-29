using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Deck.Dominio;

/// <summary>A mudança não pode ser feita. A mensagem é mostrada na tela do computador.</summary>
public sealed class EdicaoInvalida(string mensagem) : Exception(mensagem);

/// <summary>Muda perfis e botões. Recebe a lista atual e devolve uma nova, sem alterar a original.</summary>
/// <param name="iconesPorNome">Desenho dos botões prontos, para "Copiar" ter o mesmo ícone em todo perfil.</param>
public sealed class EditorDePerfis(IReadOnlyDictionary<string, string> iconesPorNome)
{
    internal const int MaximoDePaginas = 8;

    public IReadOnlyList<Perfil> MudarAcao(IReadOnlyList<Perfil> perfis, string id, string gesto, string nome, Acao acao)
    {
        nome = nome.Trim();
        acao = acao with { Valor = acao.Valor.Trim(), Nome = gesto == Gestos.NomeDoToque ? null : nome };
        ConferenciaDaEdicao.Botao(nome, acao);
        return TrocarBotao(perfis, id, antigo =>
        {
            if (gesto != Gestos.NomeDoToque && antigo.Gestos.Toque is null) throw new EdicaoInvalida("Primeiro escolha o que a tecla faz ao tocar.");
            var gestos = antigo.Gestos.Com(gesto, acao);
            return gesto == Gestos.NomeDoToque
                ? antigo with { Nome = nome, Icone = EscolherIcone(antigo, nome, acao), Gestos = gestos }
                : antigo with { Gestos = gestos };
        });
    }

    /// <summary>Tira a ação de um gesto. Sem o toque, a tecla inteira fica vazia.</summary>
    public IReadOnlyList<Perfil> Limpar(IReadOnlyList<Perfil> perfis, string id, string gesto) =>
        TrocarBotao(perfis, id, antigo => gesto == Gestos.NomeDoToque
            ? Botao.CriarVazio(id)
            : antigo with { Gestos = antigo.Gestos.Com(gesto, null) });

    /// <summary>Põe na tecla a mesma coisa que um botão pronto faz, com os três gestos.</summary>
    public IReadOnlyList<Perfil> Copiar(IReadOnlyList<Perfil> perfis, Botao pronto, string destino) =>
        TrocarBotao(perfis, destino, _ => pronto with { Id = destino });

    /// <summary>A tecla passa a só abrir o aplicativo: o que ela fazia antes ao segurar não teria mais sentido.</summary>
    public IReadOnlyList<Perfil> PorAplicativo(IReadOnlyList<Perfil> perfis, string id, string nome, string processo) =>
        MudarAcao(TrocarBotao(perfis, id, _ => Botao.CriarVazio(id)), id, Gestos.NomeDoToque, nome, new Acao(Acao.Aplicativo, processo));

    /// <summary>Troca duas teclas de lugar, dentro do mesmo programa.</summary>
    public IReadOnlyList<Perfil> TrocarDeLugar(IReadOnlyList<Perfil> perfis, string id, string outro)
    {
        var (primeiro, segundo) = (Dono(perfis, id), Dono(perfis, outro));
        var botao = primeiro.TodosOsBotoes().First(item => item.Id == id);
        var destino = segundo.TodosOsBotoes().First(item => item.Id == outro);
        // O id fica no lugar: é ele que diz de qual programa a tecla é.
        return primeiro.Id != segundo.Id
            ? TrocarBotao(TrocarBotao(perfis, id, _ => destino with { Id = id }), outro, _ => botao with { Id = outro })
            : TrocarPerfil(perfis, MudarBotoes(primeiro, item => item == botao ? destino : item == destino ? botao : item));
    }

    public IReadOnlyList<Perfil> AdicionarPagina(IReadOnlyList<Perfil> perfis, string idDoPerfil)
    {
        var perfil = Encontrar(perfis, idDoPerfil);
        if (perfil.Paginas.Count >= MaximoDePaginas) throw new EdicaoInvalida($"São no máximo {MaximoDePaginas} páginas por programa.");
        return TrocarPerfil(perfis, perfil with { Paginas = [.. perfil.Paginas, CriarPaginaVazia(perfil)] });
    }

    public IReadOnlyList<Perfil> RemoverPagina(IReadOnlyList<Perfil> perfis, string idDoPerfil, int indice)
    {
        var perfil = Encontrar(perfis, idDoPerfil);
        if (indice < 0 || indice >= perfil.Paginas.Count) throw new EdicaoInvalida("Esta página não existe mais.");
        if (perfil.Paginas.Count == 1) throw new EdicaoInvalida("O programa precisa de pelo menos uma página.");
        return TrocarPerfil(perfis, perfil with { Paginas = perfil.Paginas.Where((_, posicao) => posicao != indice).ToList() });
    }

    public IReadOnlyList<Perfil> MudarGiratorio(IReadOnlyList<Perfil> perfis, string idDoPerfil, int indice, FuncaoDoGiratorio funcao)
    {
        var perfil = Encontrar(perfis, idDoPerfil);
        if (indice < 0 || indice >= perfil.Giratorio.Count) throw new EdicaoInvalida("Esta função não existe mais.");
        funcao = funcao with { Nome = funcao.Nome.Trim(), Esquerda = funcao.Esquerda.Trim(), Direita = funcao.Direita.Trim() };
        ConferenciaDaEdicao.Funcao(funcao);
        var antiga = perfil.Giratorio[indice];
        var mesmaAcao = funcao.Esquerda == antiga.Esquerda && funcao.Direita == antiga.Direita;
        funcao = funcao with { Medida = mesmaAcao ? antiga.Medida : funcao.MedidaReal() };
        return TrocarPerfil(perfis, perfil with { Giratorio = perfil.Giratorio.Select((item, posicao) => posicao == indice ? funcao : item).ToList() });
    }

    public IReadOnlyList<Perfil> MudarTroca(IReadOnlyList<Perfil> perfis, string idDoPerfil, bool trocaSozinho) =>
        TrocarPerfil(perfis, Encontrar(perfis, idDoPerfil) with { TrocaSozinho = trocaSozinho });

    /// <param name="modelo">Botões prontos para este programa. Sem eles, começa com uma cópia dos gerais.</param>
    public IReadOnlyList<Perfil> Adicionar(IReadOnlyList<Perfil> perfis, string nome, string processo, Perfil? modelo)
    {
        nome = modelo?.Nome ?? Encurtar(nome.Trim());
        if (nome.Length is 0 or > 60) throw new EdicaoInvalida("Digite o nome do programa.");
        if (!processo.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) throw new EdicaoInvalida("Escolha um programa (.exe).");
        if (perfis.FirstOrDefault(perfil => perfil.Disponivel() && perfil.Atende(processo)) is { } existente)
            throw new EdicaoInvalida($"Este programa já está em {existente.Nome}.");

        var origem = modelo ?? perfis.First(perfil => perfil.Id == Perfil.IdGeral);
        var id = IdLivre(perfis, nome);
        var novo = MudarBotoes(origem, botao => botao with
        {
            Id = $"{id}.{botao.Id[(botao.Id.IndexOf('.') + 1)..]}",
            Icone = botao.Icone ?? iconesPorNome.GetValueOrDefault(botao.Nome),
        });
        return [.. perfis, novo with { Id = id, Nome = nome, Processos = [processo], TrocaSozinho = true }];
    }

    public IReadOnlyList<Perfil> Remover(IReadOnlyList<Perfil> perfis, string idDoPerfil)
    {
        var perfil = Encontrar(perfis, idDoPerfil);
        if (perfil.Id is Perfil.IdGeral or Perfil.IdWindows or Perfil.IdAplicativos) throw new EdicaoInvalida("Esta tecla não pode sair.");
        return perfis.Where(item => item != perfil).ToList();
    }

    /// <summary>Troca tudo pelas teclas de um arquivo. Os programas ainda escondidos continuam guardados.</summary>
    public IReadOnlyList<Perfil> Importar(IReadOnlyList<Perfil> perfis, IReadOnlyList<Perfil> novos)
    {
        var escondidos = perfis.Where(perfil => !perfil.Disponivel()).ToList();
        var visiveis = novos.Where(novo => escondidos.All(escondido => escondido.Id != novo.Id)).ToList();
        // Um arquivo guardado antes de existirem a área de aplicativos e o OBS não pode apagá-los.
        visiveis.AddRange(perfis.Where(perfil => perfil.Id is Perfil.IdAplicativos or Perfil.IdObs && visiveis.All(novo => novo.Id != perfil.Id)).ToList());
        ConferenciaDoArquivo.Perfis(visiveis);
        return [.. visiveis, .. escondidos];
    }

    /// <summary>"Adobe Media Encoder 2027" vira "Media Encoder", que cabe na tecla.</summary>
    public static string Encurtar(string nome) => Regex.Replace(nome, @"^(Adobe|Microsoft)\s+(?=\S)|\s+20\d\d$", "", RegexOptions.IgnoreCase);

    /// <summary>Um desenho antigo em um botão que passou a fazer outra coisa enganaria quem olha o celular.</summary>
    private string? EscolherIcone(Botao antigo, string nome, Acao acao)
    {
        var mesmaAcao = acao == antigo.Gestos.Toque;
        if (nome == antigo.Nome && mesmaAcao) return antigo.Icone;
        if (iconesPorNome.TryGetValue(nome, out var conhecido)) return conhecido;
        if (mesmaAcao) return antigo.Icone;
        return acao.Tipo switch
        {
            Acao.Pasta => "folder",
            Acao.Programa or Acao.Aplicativo => "win",
            Acao.Site => "globe",
            Acao.Obs => "cam",
            Acao.Texto => "text",
            Acao.Sequencia => "clip",
            _ => "key",
        };
    }

    private static IReadOnlyList<Botao> CriarPaginaVazia(Perfil perfil)
    {
        var usados = perfil.TodosOsBotoes().Select(botao => botao.Id).ToHashSet();
        return Enumerable.Range(1, int.MaxValue).Select(numero => $"{perfil.Id}.tecla-{numero}").Where(id => !usados.Contains(id))
            .Take(Perfil.BotoesPorPagina).Select(Botao.CriarVazio).ToList();
    }

    private static Perfil Encontrar(IReadOnlyList<Perfil> perfis, string id) =>
        perfis.FirstOrDefault(perfil => perfil.Id == id) ?? throw new EdicaoInvalida("Este programa não existe mais.");

    private static Perfil Dono(IReadOnlyList<Perfil> perfis, string idDoBotao) =>
        perfis.FirstOrDefault(perfil => perfil.Disponivel() && perfil.TodosOsBotoes().Any(botao => botao.Id == idDoBotao))
        ?? throw new EdicaoInvalida("Este botão não existe mais.");

    private static IReadOnlyList<Perfil> TrocarBotao(IReadOnlyList<Perfil> perfis, string id, Func<Botao, Botao> mudar) =>
        TrocarPerfil(perfis, MudarBotoes(Dono(perfis, id), botao => botao.Id == id ? mudar(botao) : botao));

    private static Perfil MudarBotoes(Perfil perfil, Func<Botao, Botao> mudar) =>
        perfil with { Paginas = perfil.Paginas.Select(IReadOnlyList<Botao> (pagina) => pagina.Select(mudar).ToList()).ToList() };

    private static List<Perfil> TrocarPerfil(IReadOnlyList<Perfil> perfis, Perfil novo) =>
        perfis.Select(perfil => perfil.Id == novo.Id ? novo : perfil).ToList();

    /// <summary>"Edição Fácil" vira "edicao-facil". Se já existir, "edicao-facil-2".</summary>
    private static string IdLivre(IReadOnlyList<Perfil> perfis, string nome)
    {
        var letras = nome.ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(letra => CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark)
            .Select(letra => char.IsAsciiLetterOrDigit(letra) ? letra : ' ');
        var raiz = string.Join('-', string.Concat(letras).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (raiz == "") raiz = "programa";
        var id = raiz;
        for (var numero = 2; perfis.Any(perfil => perfil.Id == id); numero++) id = $"{raiz}-{numero}";
        return id;
    }
}
