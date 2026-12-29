using System.Runtime.InteropServices;

namespace Deck.Windows;

/// <summary>
/// O Windows rola a janela que está debaixo do ponteiro, e não a que está em uso. Com a mão no celular, o ponteiro
/// costuma ter ficado em outro lugar; aqui ele é levado ao programa ativo antes de rolar.
/// </summary>
public static class PonteiroDoMouse
{
    private const uint JanelaPrincipal = 2;
    private static readonly TimeSpan TempoParaPerceberOPonteiro = TimeSpan.FromMilliseconds(20);

    /// <summary>Onde tentar, em partes da largura e da altura: o meio e, se algo estiver por cima, os lados.</summary>
    private static readonly (double X, double Y)[] Lugares = [(.5, .5), (.5, .75), (.5, .25), (.25, .5), (.75, .5)];

    /// <summary>Se o ponteiro já está no programa ativo, fica onde está: a pessoa escolheu aquele painel.</summary>
    public static void LevarAoProgramaAtivo()
    {
        var ativa = GetForegroundWindow();
        if (ativa == 0 || !GetCursorPos(out var ponteiro) || EhDoPrograma(ponteiro, ativa)) return;
        if (!GetWindowRect(ativa, out var area)) return;
        foreach (var (x, y) in Lugares)
        {
            var lugar = new Ponto
            {
                X = area.Esquerda + (int)((area.Direita - area.Esquerda) * x),
                Y = area.Topo + (int)((area.Base - area.Topo) * y),
            };
            if (!EhDoPrograma(lugar, ativa)) continue;
            SetCursorPos(lugar.X, lugar.Y);
            Thread.Sleep(TempoParaPerceberOPonteiro);
            return;
        }
    }

    /// <summary>Menus e painéis soltos são outras janelas do mesmo programa.</summary>
    private static bool EhDoPrograma(Ponto lugar, nint ativa)
    {
        var janela = GetAncestor(WindowFromPoint(lugar), JanelaPrincipal);
        if (janela == ativa) return true;
        GetWindowThreadProcessId(janela, out var dona);
        GetWindowThreadProcessId(ativa, out var programa);
        return dona != 0 && dona == programa;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Ponto { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Area { public int Esquerda, Topo, Direita, Base; }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Ponto lugar);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(Ponto lugar);

    [DllImport("user32.dll")]
    private static extern nint GetAncestor(nint janela, uint tipo);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint janela, out Area area);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint janela, out uint processo);
}
