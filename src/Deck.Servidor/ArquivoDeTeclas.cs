using System.Text.Json;
using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>
/// Teclas em um arquivo, para guardar ou levar a outro computador. Só saem as teclas: nada dos celulares autorizados,
/// do endereço nem das pastas escolhidas. O formato é o de perfis.json, e por isso uma cópia de segurança também entra.
/// </summary>
public sealed class ArquivoDeTeclas(IEscolhaDeArquivo escolha, TimeProvider relogio)
{
    private const int TamanhoMaximo = 2 * 1024 * 1024;

    private static readonly Configuracao Inicial = ArquivosEmbutidos.LerDados<Configuracao>("perfis-iniciais.json");

    public void Guardar(IReadOnlyList<Perfil> perfis)
    {
        var caminho = escolha.ParaGuardar($"Teclas do Deck {relogio.GetLocalNow():yyyy-MM-dd}.json") ?? throw new EdicaoInvalida("Nada foi exportado.");
        var teclas = new { Inicial.Versao, Perfis = perfis.Where(perfil => perfil.Disponivel()) };
        Tentar(() => File.WriteAllText(caminho, JsonSerializer.Serialize(teclas, Json.Opcoes)), "Não consegui gravar nesta pasta. Escolha outra.");
    }

    public IReadOnlyList<Perfil> Abrir()
    {
        var caminho = escolha.ParaAbrir() ?? throw new EdicaoInvalida("Nada foi importado.");
        var texto = "";
        Tentar(() =>
        {
            if (new FileInfo(caminho).Length > TamanhoMaximo) throw new EdicaoInvalida("Este arquivo é grande demais para ser do Deck.");
            texto = File.ReadAllText(caminho);
        }, "Não consegui ler este arquivo.");
        var lida = new LeitorDeConfiguracao(Inicial).Ler(texto) ?? throw new EdicaoInvalida("Este arquivo não é do Deck ou está estragado. Nada mudou.");
        return lida.Versao <= Inicial.Versao ? lida.Perfis : throw new EdicaoInvalida("Este arquivo é de um Deck mais novo. Atualize o Deck primeiro.");
    }

    private static void Tentar(Action acao, string mensagem)
    {
        try { acao(); }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException) { throw new EdicaoInvalida(mensagem); }
    }
}
