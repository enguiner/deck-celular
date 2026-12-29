namespace Deck.Dominio;

public sealed record ResultadoDoToque(bool Enviado, string Mensagem);

/// <summary>Faz no computador o que o botão manda e devolve a mensagem que aparece no celular.</summary>
public sealed class ExecutorDeBotoes(DigitadorDeAtalhos digitador, IComputador computador)
{
    public const string AvisoDeAdministrador = "Este programa está aberto como administrador";

    /// <summary>O dedo nunca gira mais que isto de uma vez; o resto seria erro ou abuso.</summary>
    private const int MaximoDePassos = 24;
    private const int PontosDeVolumePorPasso = 5;

    public int? Volume() => computador.Volume();

    /// <param name="passos">Passos do botão giratório. Horário é positivo.</param>
    /// <returns>O motivo, quando não deu para girar. Nulo quando deu certo.</returns>
    public string? Girar(FuncaoDoGiratorio funcao, Perfil dono, int passos)
    {
        if (passos == 0) return null;
        var lado = funcao.Lado(passos);
        var quantidade = (int)Math.Min(Math.Abs((long)passos), MaximoDePassos);
        if (FuncaoDoGiratorio.SentidoDoVolume(lado) is var volume and not 0)
        {
            computador.MudarVolume(volume * quantidade * PontosDeVolumePorPasso);
            return null;
        }
        if (Preparar(dono) is { } motivo) return motivo;
        if (FuncaoDoGiratorio.SentidoDaRoda(lado) is var roda and not 0) computador.Rolar(roda * quantidade);
        else Repetir(Sequencia.Ler(lado), quantidade);
        return null;
    }

    /// <param name="dono">Perfil do botão, para o atalho cair no programa dele.</param>
    public ResultadoDoToque Executar(Botao botao, string gesto, Perfil dono)
    {
        if (botao.Gestos.Obter(gesto) is not { } acao) return new ResultadoDoToque(false, "Esta tecla está vazia");
        var nome = acao.Nome ?? botao.Nome;
        var motivo = acao.Tipo switch
        {
            Acao.Atalho => Digitar(dono, [new Passo(Atalho.Ler(acao.Valor), TimeSpan.Zero)]),
            Acao.Sequencia => Digitar(dono, Sequencia.Ler(acao.Valor)),
            Acao.Texto => Escrever(dono, acao.Valor),
            Acao.Programa => Abrir(computador.AbrirPrograma(acao.Valor), "Escolha o programa no computador"),
            Acao.Aplicativo => Abrir(computador.AbrirAplicativo(acao.Valor), "Escolha o programa no computador"),
            Acao.Pasta => Abrir(computador.AbrirPasta(botao.Id, acao.Valor), "Escolha a pasta no computador"),
            Acao.Site => AbrirSite(acao.Valor),
            _ => "Em breve",
        };
        return motivo is null ? new ResultadoDoToque(true, $"{nome}: enviado") : new ResultadoDoToque(false, motivo);
    }

    /// <summary>
    /// Toque dado pela tela do computador. Um atalho geral cairia na própria tela do Deck, então primeiro volta ao
    /// programa que estava em uso.
    /// </summary>
    public ResultadoDoToque Testar(Botao botao, string gesto, Perfil dono)
    {
        var digita = botao.Gestos.Obter(gesto)?.Tipo is Acao.Atalho or Acao.Sequencia or Acao.Texto;
        return digita && dono.Id == Perfil.IdGeral && !computador.VoltarAoProgramaAnterior()
            ? new ResultadoDoToque(false, "Abra um programa para testar este botão")
            : Executar(botao, gesto, dono);
    }

    private string? Digitar(Perfil dono, IReadOnlyList<Passo> passos)
    {
        if (passos is [{ Atalho.BloqueiaOComputador: true }])
        {
            computador.Bloquear();
            return null;
        }
        if (Preparar(dono) is { } motivo) return motivo;
        digitador.Digitar(passos);
        return null;
    }

    private string? Escrever(Perfil dono, string texto)
    {
        if (Preparar(dono) is { } motivo) return motivo;
        digitador.Escrever(texto);
        return null;
    }

    private void Repetir(IReadOnlyList<Passo> passos, int vezes)
    {
        for (var vez = 0; vez < vezes; vez++) digitador.Digitar(passos);
    }

    /// <summary>Deixa o programa do perfil pronto para receber as teclas.</summary>
    /// <returns>O motivo, quando ele não pode receber.</returns>
    private string? Preparar(Perfil dono)
    {
        if (dono.PrecisaDoPrograma() && !computador.TrazerParaFrente(dono.Processos)) return $"Abra o {dono.Nome} no computador";
        return computador.ProgramaAtivoEhAdministrador() ? AvisoDeAdministrador : null;
    }

    private string? AbrirSite(string endereco)
    {
        computador.AbrirSite(endereco);
        return null;
    }

    private static string? Abrir(Abertura abertura, string pedido) => abertura == Abertura.Aberto ? null : pedido;
}
