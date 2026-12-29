using System.Text.Json;
using System.Text.Json.Serialization;

namespace Deck.Servidor;

/// <summary>
/// Endereço e senha do servidor WebSocket, lidos do arquivo que o próprio OBS mantém neste computador. Assim ninguém
/// precisa digitar a senha, e o Deck não a guarda nem a anota.
/// </summary>
public sealed record ConfiguracaoDoObs(
    [property: JsonPropertyName("server_enabled")] bool Ligado,
    [property: JsonPropertyName("server_port")] int Porta,
    [property: JsonPropertyName("server_password")] string? Senha)
{
    /// <returns>Nulo quando o OBS nunca foi aberto neste computador ou o arquivo não pode ser lido.</returns>
    public static ConfiguracaoDoObs? Ler(string? caminho)
    {
        try
        {
            return File.Exists(caminho) ? JsonSerializer.Deserialize<ConfiguracaoDoObs>(File.ReadAllBytes(caminho)) : null;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException or JsonException)
        {
            return null; // O OBS pode estar gravando o arquivo: na próxima tentativa ele já estará inteiro.
        }
    }
}
