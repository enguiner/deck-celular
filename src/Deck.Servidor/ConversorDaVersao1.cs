using System.Text.Json;
using System.Text.Json.Nodes;
using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>
/// Passa um perfis.json da versão 1 (uma página e uma ação por botão) para a versão 2 (páginas e gestos).
/// Os botões que a pessoa mudou ficam iguais; os que ela não tocou ganham as segundas ações.
/// </summary>
public sealed class ConversorDaVersao1(Configuracao inicial)
{
    public const int Versao = 1;

    private readonly Dictionary<string, Botao> _prontos =
        inicial.Perfis.SelectMany(perfil => perfil.TodosOsBotoes()).ToDictionary(botao => botao.Id);

    /// <exception cref="JsonException">O arquivo não está no formato da versão 1.</exception>
    public void Converter(JsonObject configuracao)
    {
        var perfis = configuracao["perfis"].Deserialize<List<PerfilAntigo>>(Json.Opcoes) ?? throw new JsonException("Sem perfis");
        configuracao["perfis"] = JsonSerializer.SerializeToNode(perfis.Select(Converter).ToList(), Json.Opcoes);
    }

    private Perfil Converter(PerfilAntigo antigo)
    {
        if (antigo is not { Id: not null, Nome: not null, Processos: not null, Botoes.Count: > 0 }) throw new JsonException("Perfil incompleto");
        var pronto = inicial.Perfis.FirstOrDefault(perfil => perfil.Id == antigo.Id);
        var geral = inicial.Perfis.First(perfil => perfil.Id == Perfil.IdGeral);
        var paginas = antigo.Botoes.Select(Converter).Chunk(Perfil.BotoesPorPagina).Select(IReadOnlyList<Botao> (pagina) => pagina);
        return new Perfil(antigo.Id, antigo.Nome, antigo.Processos, (pronto ?? geral).Giratorio,
            [.. paginas, .. pronto?.Paginas.Skip(1) ?? []], antigo.TrocaSozinho);
    }

    private Botao Converter(BotaoAntigo antigo)
    {
        if (antigo is not { Id: not null, Nome: not null, Acao: { Tipo: not null, Valor: not null } acao }) throw new JsonException("Botão incompleto");
        if (acao.Tipo == Acao.Sequencia) acao = acao with { Valor = string.Join(", ", acao.Valor.Split(',', StringSplitOptions.TrimEntries)) };
        return _prontos.TryGetValue(antigo.Id, out var pronto) && pronto.Nome == antigo.Nome && pronto.Gestos.Toque == acao
            ? pronto
            : new Botao(antigo.Id, antigo.Nome, antigo.Icone, antigo.Cor ?? Botao.CorPadrao, new Gestos(acao));
    }

    private sealed record PerfilAntigo(string? Id, string? Nome, IReadOnlyList<string>? Processos, IReadOnlyList<BotaoAntigo>? Botoes, bool TrocaSozinho = true);

    private sealed record BotaoAntigo(string? Id, string? Nome, string? Icone, string? Cor, Acao? Acao);
}
