namespace Deck.Dominio;

/// <param name="Perfil">De qual perfil a página veio.</param>
/// <param name="Indice">Posição da página dentro do perfil dela.</param>
public sealed record PaginaDaTecla(Perfil Perfil, int Indice, IReadOnlyList<Botao> Botoes);

/// <summary>
/// Uma tecla da área de programas. Quase sempre é um perfil; a tecla Windows junta dois: primeiro as páginas do
/// Geral, depois as do Windows.
/// </summary>
/// <param name="Principal">Perfil que manda no giratório e que é fixado ao tocar na tecla.</param>
public sealed record TeclaDePrograma(string Id, string Nome, Perfil Principal, IReadOnlyList<PaginaDaTecla> Paginas)
{
    /// <summary>A tecla Windows vem sempre por último, como no desenho, e a de aplicativos logo antes dela.</summary>
    public static IReadOnlyList<TeclaDePrograma> Montar(IReadOnlyList<Perfil> perfis)
    {
        var geral = perfis.First(perfil => perfil.Id == Perfil.IdGeral);
        var windows = perfis.FirstOrDefault(perfil => perfil.Id == Perfil.IdWindows);
        var programas = perfis.Where(perfil => perfil != geral && perfil != windows)
            .OrderBy(perfil => perfil.Id == Perfil.IdAplicativos)
            .Select(perfil => new TeclaDePrograma(perfil.Id, perfil.Nome, perfil, PaginasDe(perfil).ToList()));
        IEnumerable<PaginaDaTecla> juntas = windows is null ? PaginasDe(geral) : PaginasDe(geral).Concat(PaginasDe(windows));
        return [.. programas, new TeclaDePrograma(Perfil.IdWindows, windows?.Nome ?? geral.Nome, geral, juntas.ToList())];
    }

    public bool Mostra(Perfil perfil) => Paginas.Any(pagina => pagina.Perfil == perfil);

    /// <summary>Página que abre quando este perfil é o escolhido.</summary>
    public int PrimeiraPaginaDe(Perfil perfil) => Paginas.TakeWhile(pagina => pagina.Perfil != perfil).Count();

    private static IEnumerable<PaginaDaTecla> PaginasDe(Perfil perfil) =>
        perfil.Paginas.Select((botoes, indice) => new PaginaDaTecla(perfil, indice, botoes));
}
