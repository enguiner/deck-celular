using System.Runtime.InteropServices;
using System.Text;

namespace Deck.Windows;

/// <summary>Avisa quando o programa em primeiro plano muda. Precisa nascer na thread da bandeja.</summary>
public sealed class ProgramaEmPrimeiroPlano : IDisposable
{
    private const uint MudouPrimeiroPlano = 0x0003;
    private const uint ForaDoProcesso = 0x0000;

    /// <summary>Partes do Windows que aparecem por um instante e não são "o programa aberto".</summary>
    private static readonly HashSet<string> JanelasPassageiras =
    [
        "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "XamlExplorerHostIslandWindow", "MultitaskingViewFrame",
        "TaskSwitcherWnd", "ForegroundStaging", "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland",
    ];

    private static readonly HashSet<string> ProgramasPassageiros = new(StringComparer.OrdinalIgnoreCase)
    {
        "SearchHost.exe", "StartMenuExperienceHost.exe", "ShellExperienceHost.exe", "TextInputHost.exe", "ScreenClippingHost.exe",
    };

    private readonly Action<string> _mudou;
    private readonly AoMudar _tratador; // Guardado em campo para o coletor de lixo não apagar.
    private readonly nint _gancho;

    public ProgramaEmPrimeiroPlano(Action<string> mudou)
    {
        _mudou = mudou;
        _tratador = (_, _, janela, _, _, _, _) => Avisar(janela);
        _gancho = SetWinEventHook(MudouPrimeiroPlano, MudouPrimeiroPlano, 0, _tratador, 0, 0, ForaDoProcesso);
        Avisar(GetForegroundWindow());
    }

    /// <summary>
    /// Compara o nível de permissão do programa ativo com o nosso. Se o Windows nem deixa consultar, é maior.
    /// </summary>
    public static bool EhAdministrador()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var id);
        return id != 0 && (NivelDePermissao(id) ?? int.MaxValue) > NivelDePermissao((uint)Environment.ProcessId);
    }

    public void Dispose() => UnhookWinEvent(_gancho);

    private void Avisar(nint janela)
    {
        GetWindowThreadProcessId(janela, out var id);
        if (id == 0 || id == Environment.ProcessId || JanelasPassageiras.Contains(ClasseDe(janela))) return;
        var programa = NomeDoPrograma(id);
        if (!ProgramasPassageiros.Contains(programa)) _mudou(programa);
    }

    private static string ClasseDe(nint janela)
    {
        var classe = new StringBuilder(256);
        GetClassName(janela, classe, classe.Capacity);
        return classe.ToString();
    }

    internal static string NomeDoPrograma(uint id)
    {
        var processo = OpenProcess(ConsultaLimitada, false, id);
        if (processo == 0) return "";
        try
        {
            var caminho = new StringBuilder(1024);
            var tamanho = caminho.Capacity;
            return QueryFullProcessImageName(processo, 0, caminho, ref tamanho) ? Path.GetFileName(caminho.ToString()) : "";
        }
        finally { CloseHandle(processo); }
    }

    private static int? NivelDePermissao(uint id)
    {
        var processo = OpenProcess(ConsultaLimitada, false, id);
        if (processo == 0) return null;
        try
        {
            if (!OpenProcessToken(processo, ConsultarCredencial, out var credencial)) return null;
            try { return LerNivel(credencial); }
            finally { CloseHandle(credencial); }
        }
        finally { CloseHandle(processo); }
    }

    private static int? LerNivel(nint credencial)
    {
        var dados = Marshal.AllocHGlobal(256);
        try
        {
            if (!GetTokenInformation(credencial, NivelDeIntegridade, dados, 256, out _)) return null;
            var identificador = Marshal.ReadIntPtr(dados);
            var partes = Marshal.ReadByte(identificador, 1);
            return Marshal.ReadInt32(identificador, 8 + 4 * (partes - 1));
        }
        finally { Marshal.FreeHGlobal(dados); }
    }

    private const uint ConsultaLimitada = 0x1000;
    private const uint ConsultarCredencial = 0x0008;
    private const int NivelDeIntegridade = 25;

    private delegate void AoMudar(nint gancho, uint evento, nint janela, int objeto, int filho, uint thread, uint tempo);

    [DllImport("user32.dll")]
    private static extern nint SetWinEventHook(uint de, uint ate, nint modulo, AoMudar tratador, uint processo, uint thread, uint opcoes);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(nint gancho);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint janela, out uint processo);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint janela, StringBuilder nome, int tamanho);

    [DllImport("kernel32.dll")]
    private static extern nint OpenProcess(uint acesso, bool herdar, uint id);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(nint processo, uint opcoes, StringBuilder caminho, ref int tamanho);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint objeto);

    [DllImport("advapi32.dll")]
    private static extern bool OpenProcessToken(nint processo, uint acesso, out nint credencial);

    [DllImport("advapi32.dll")]
    private static extern bool GetTokenInformation(nint credencial, int tipo, nint dados, int tamanho, out int usado);
}
