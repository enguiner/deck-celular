using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Deck.Servidor;

/// <summary>
/// Antes de entregar a chave, o aplicativo sorteia um desafio, e só o computador que autorizou o celular sabe
/// responder. A resposta inclui o endereço de quem responde: um aparelho no meio do caminho não consegue repassar
/// a pergunta ao computador verdadeiro, porque a resposta viria com outro endereço.
/// O aplicativo faz a mesma conta em Prova.java.
/// </summary>
public static partial class ProvaDoComputador
{
    private const int TamanhoDoId = 16;

    public static string IdDoCelular(string resumo) => Assinar(resumo, "deck-celular")[..TamanhoDoId];

    public static bool DesafioValido(string? desafio) => desafio is not null && FormatoDoDesafio().IsMatch(desafio);

    public static string Responder(string resumo, string endereco, string desafio) => Assinar(resumo, $"deck-computador|{endereco}|{desafio}");

    private static string Assinar(string resumo, string texto) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(resumo), Encoding.UTF8.GetBytes(texto)));

    [GeneratedRegex(@"\A[0-9A-F]{32}\z")]
    private static partial Regex FormatoDoDesafio();
}
