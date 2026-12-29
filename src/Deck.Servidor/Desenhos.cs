using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>Desenho de cada ícone, no formato do atributo "d" de um SVG de 24 × 24.</summary>
public static class Desenhos
{
    private static readonly Dictionary<string, string> PorNome = ArquivosEmbutidos.LerDados<Dictionary<string, string>>("icones.json");

    /// <summary>Só a área de aplicativos tem ícone: as outras teclas de programa mostram o logo oficial.</summary>
    public static string? DaTecla(TeclaDePrograma tecla) => tecla.Id == Perfil.IdAplicativos ? De("aplicativos") : null;

    public static string? De(string? icone) => icone is null ? null : PorNome.GetValueOrDefault(icone);
}
