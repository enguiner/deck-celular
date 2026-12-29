using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Deck.Dominio;

namespace Deck.Servidor;

public static class Json
{
    public static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };
}

/// <summary>Conteúdo de perfis.json.</summary>
public sealed record Configuracao
{
    /// <summary>Versão dos perfis prontos que deram origem a este arquivo.</summary>
    public int Versao { get; init; }
    public string? EnderecoPreferido { get; init; }

    public IReadOnlyList<CelularAutorizado> Celulares { get; init; } = [];
    public IReadOnlyDictionary<string, string> Locais { get; init; } = new Dictionary<string, string>();
    public IReadOnlyList<Perfil> Perfis { get; init; } = [];

    /// <summary>Depois da primeira edição, uma atualização do Deck não pode mais trocar os perfis.</summary>
    public bool PerfisEditados { get; init; }

    public bool EhValida =>
        Celulares is not null && Locais is not null && Perfis is not null
        && Celulares.All(celular => celular is { Resumo: not null, Nome: not null })
        && Perfis.Any(perfil => perfil?.Id == Perfil.IdGeral)
        && Perfis.All(perfil => perfil is { Id: not null, Nome: not null, Processos: not null, Giratorio: not null, Paginas.Count: > 0 }
            && perfil.Giratorio.All(funcao => funcao is { Nome: not null, Medida: not null, Esquerda: not null, Direita: not null })
            && perfil.Paginas.All(pagina => pagina is not null && pagina.All(BotaoValido)));

    private static bool BotaoValido(Botao? botao) =>
        botao is { Id: not null, Nome: not null, Cor: not null, Gestos: not null }
        && botao.Gestos.Todos().All(acao => acao is { Tipo: not null, Valor: not null });
}
