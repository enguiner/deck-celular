using System.Text.Json;
using System.Text.Json.Nodes;
using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>Entende um perfis.json, também os de versões antigas.</summary>
public sealed class LeitorDeConfiguracao(Configuracao inicial)
{
    /// <returns>Nulo quando o texto não é um arquivo do Deck ou está incompleto.</returns>
    public Configuracao? Ler(string texto)
    {
        try
        {
            if (JsonNode.Parse(texto) is not JsonObject arquivo) return null;
            if ((int?)arquivo["versao"] is null or <= ConversorDaVersao1.Versao) new ConversorDaVersao1(inicial).Converter(arquivo);
            DarNomeAosCelulares(arquivo);
            var lida = arquivo.Deserialize<Configuracao>(Json.Opcoes);
            if (lida is not { EhValida: true }) return null;
            return lida.Versao <= CorretorDeAtalhos.UltimaVersaoComErros ? CorretorDeAtalhos.Corrigir(lida) : lida;
        }
        catch (Exception erro) when (erro is JsonException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    /// <summary>Até a 0.8.1, de cada celular só ficava guardado o resumo da chave.</summary>
    private static void DarNomeAosCelulares(JsonObject arquivo)
    {
        if (arquivo["celulares"] is not JsonArray celulares) return;
        for (var i = 0; i < celulares.Count; i++)
            if (celulares[i] is JsonValue antigo && antigo.TryGetValue<string>(out var resumo))
                celulares[i] = JsonSerializer.SerializeToNode(new CelularAutorizado(resumo, CelularAutorizado.SemNome), Json.Opcoes);
    }
}
