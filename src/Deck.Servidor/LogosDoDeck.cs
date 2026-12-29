using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>Quais logos o deck mostra: os das teclas de programa e os das teclas que abrem aplicativos.</summary>
public static class LogosDoDeck
{
    public static IReadOnlyList<ProgramaComLogo> Programas(IReadOnlyList<Perfil> perfis, ILocaisEscolhidos locais) =>
    [
        .. perfis.Where(perfil => perfil.Processos.Count > 0).Select(perfil => new ProgramaComLogo(perfil.Id, perfil.Processos)),
        .. perfis.SelectMany(perfil => perfil.TodosOsBotoes()).Select(ProcessoDe).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(processo => new ProgramaComLogo(Aplicativo.IdDoLogo(processo), [processo], locais.Obter(Aplicativo.ChaveDoLocal(processo)))),
    ];

    /// <summary>Muda quando chega ou troca algum logo, para a tela do computador saber que deve se redesenhar.</summary>
    public static string Resumo(IReadOnlyList<TeclaDePrograma> teclas, ILogosDosProgramas logos) => string.Join(' ',
        teclas.Select(tecla => tecla.Id)
            .Concat(teclas.SelectMany(tecla => tecla.Paginas).SelectMany(pagina => pagina.Botoes)
                .Select(ProcessoDe).OfType<string>().Select(Aplicativo.IdDoLogo).Distinct())
            .Select(id => logos.Carimbo(id) ?? "-"));

    /// <returns>Nulo quando a tecla não abre um aplicativo: ela mostra o ícone dela.</returns>
    public static object? Descrever(Botao botao, ILogosDosProgramas logos) =>
        ProcessoDe(botao) is { } processo && Aplicativo.IdDoLogo(processo) is var id ? new { Id = id, botao.Nome, Logo = logos.Carimbo(id) } : null;

    private static string? ProcessoDe(Botao botao) => botao.Gestos.Toque is { Tipo: Acao.Aplicativo } acao ? acao.Valor : null;
}
