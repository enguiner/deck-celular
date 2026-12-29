using System.Runtime.InteropServices;
using System.Text;

namespace Deck.Windows;

/// <summary>
/// Traz um programa aberto para a frente. O Windows entrega as teclas a quem está na frente, então, sem isto,
/// um botão do Premiere tocado com outra janela aberta agiria no programa errado.
/// </summary>
public static class JanelaDoPrograma
{
    private const int Restaurar = 9;
    private const uint Dona = 4;
    private const int Escondida = 14;
    private const string AreaDeTrabalho = "Progman";
    /// <summary>São do explorer.exe, mas não são janelas de pastas.</summary>
    private static readonly string[] PartesDoWindows = [AreaDeTrabalho, "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];
    private static readonly TimeSpan EsperaMaxima = TimeSpan.FromMilliseconds(700);
    private static readonly TimeSpan TempoParaReceberTeclas = TimeSpan.FromMilliseconds(80);

    /// <returns>Falso quando nenhum dos programas está aberto ou o Windows não deixou trocar de janela.</returns>
    public static bool TrazerParaFrente(IReadOnlyList<string> processos)
    {
        if (EstaNaFrente(processos)) return true;
        return Procurar(janela => Pertence(janela, processos)) is { } janela && Mostrar(janela, () => EstaNaFrente(processos));
    }

    /// <summary>Volta à janela que estava em uso antes da atual.</summary>
    /// <returns>Falso quando não há outra janela aberta.</returns>
    public static bool VoltarAAnterior()
    {
        var atual = GetForegroundWindow();
        return Procurar(janela => janela != atual && !IsIconic(janela) && !EstaEscondida(janela) && ClasseDe(janela) != AreaDeTrabalho) is { } janela
            && Mostrar(janela, () => GetForegroundWindow() == GetLastActivePopup(janela));
    }

    private static bool Mostrar(nint janela, Func<bool> chegou)
    {
        if (IsIconic(janela)) ShowWindowAsync(janela, Restaurar);
        // O Windows só deixa trocar a janela da frente quem acabou de mandar uma entrada: esta não faz nada.
        RodaDoMouse.EntradaVazia();
        SetForegroundWindow(GetLastActivePopup(janela)); // Com uma caixa de diálogo aberta, é ela que recebe as teclas.

        var limite = Environment.TickCount64 + (long)EsperaMaxima.TotalMilliseconds;
        while (!chegou())
        {
            if (Environment.TickCount64 > limite) return false;
            Thread.Sleep(10);
        }
        Thread.Sleep(TempoParaReceberTeclas);
        return true;
    }

    private static bool EstaNaFrente(IReadOnlyList<string> processos) => Pertence(GetForegroundWindow(), processos);

    /// <summary>As janelas vêm da mais recente para a mais antiga; vale a primeira que for principal e visível.</summary>
    private static nint? Procurar(Func<nint, bool> serve)
    {
        nint? achada = null;
        EnumWindows((janela, _) =>
        {
            if (!IsWindowVisible(janela) || GetWindow(janela, Dona) != 0 || GetWindowTextLength(janela) == 0) return true;
            if (!serve(janela)) return true;
            achada = janela;
            return false;
        }, 0);
        return achada;
    }

    private static bool Pertence(nint janela, IReadOnlyList<string> processos)
    {
        GetWindowThreadProcessId(janela, out var id);
        return id != 0 && processos.Contains(ProgramaEmPrimeiroPlano.NomeDoPrograma(id), StringComparer.OrdinalIgnoreCase)
            && !PartesDoWindows.Contains(ClasseDe(janela));
    }

    /// <summary>Aplicativos da Microsoft Store suspensos continuam "visíveis" para o Windows sem aparecer na tela.</summary>
    private static bool EstaEscondida(nint janela) => DwmGetWindowAttribute(janela, Escondida, out var valor, sizeof(int)) == 0 && valor != 0;

    private static string ClasseDe(nint janela)
    {
        var classe = new StringBuilder(256);
        GetClassName(janela, classe, classe.Capacity);
        return classe.ToString();
    }

    private delegate bool AoEncontrar(nint janela, nint dado);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(AoEncontrar tratador, nint dado);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(nint janela, int atributo, out int valor, int tamanho);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint janela, StringBuilder nome, int tamanho);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(nint janela);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint janela);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint janela, uint relacao);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(nint janela);

    [DllImport("user32.dll")]
    private static extern nint GetLastActivePopup(nint janela);

    [DllImport("user32.dll")]
    private static extern bool ShowWindowAsync(nint janela, int modo);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint janela);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint janela, out uint processo);
}
