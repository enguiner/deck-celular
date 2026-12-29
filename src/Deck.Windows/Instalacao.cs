using System.Diagnostics;
using Microsoft.Win32;

namespace Deck.Windows;

/// <summary>
/// O próprio Deck.exe se instala, só para o usuário atual e sem pedir senha de administrador: copia o programa,
/// cria os atalhos e aparece em "Aplicativos instalados" do Windows para poder ser removido.
/// </summary>
public static class Instalacao
{
    public const string Instalar = "--instalar";
    public const string Desinstalar = "--desinstalar";
    public const string PedidoDeSair = @"Local\Deck.Sair";

    private const string Registro = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Deck";

    /// <summary>Marca que o início com o Windows já foi ligado uma vez: depois disso, vale a escolha da pessoa.</summary>
    private const string InicioJaOferecido = "InicioJaOferecido";

    private static readonly string Pasta = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Deck");
    private static readonly string Executavel = Path.Combine(Pasta, "Deck.exe");
    private static readonly string[] Atalhos =
    [
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Deck.lnk"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Deck.lnk"),
    ];

    public static bool EstaRodandoInstalado =>
        string.Equals(Environment.ProcessPath, Executavel, StringComparison.OrdinalIgnoreCase);

    /// <returns>Verdadeiro quando a pessoa escolheu só abrir, sem instalar.</returns>
    public static bool Oferecer()
    {
        var instalar = new TaskDialogButton(File.Exists(Executavel) ? "Atualizar" : "Instalar");
        var soAbrir = new TaskDialogButton("Só abrir");
        var escolha = TaskDialog.ShowDialog(new TaskDialogPage
        {
            Caption = "Deck",
            Heading = File.Exists(Executavel) ? "Atualizar o Deck neste computador?" : "Instalar o Deck neste computador?",
            Text = "O Deck vai aparecer no menu Iniciar e na área de trabalho, e abrir junto com o Windows. Para desligar isso, clique com o botão direito no ícone dele. Seus botões e celulares conectados são mantidos.",
            Buttons = { instalar, soAbrir, TaskDialogButton.Cancel },
            DefaultButton = instalar,
        });
        if (escolha == instalar) InstalarAgora([]);
        return escolha == soAbrir;
    }

    /// <param name="opcoes">Repassadas ao Deck instalado, que abre em seguida.</param>
    public static void InstalarAgora(IEnumerable<string> opcoes)
    {
        FecharOutros();
        Directory.CreateDirectory(Pasta);
        File.Copy(Environment.ProcessPath!, Executavel, overwrite: true);
        foreach (var atalho in Atalhos) CriarAtalho(atalho);
        Registrar();
        using var _ = Process.Start(new ProcessStartInfo(Executavel, opcoes) { WorkingDirectory = Pasta });
    }

    public static void Remover(bool perguntar)
    {
        if (perguntar && MessageBox.Show(
                "Remover o Deck deste computador?\n\nSeus botões e escolhas ficam guardados, caso instale de novo.",
                "Deck", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        FecharOutros();
        foreach (var atalho in Atalhos) File.Delete(atalho);
        InicioComWindows.Desligar();
        Registry.CurrentUser.DeleteSubKey(Registro, throwOnMissingSubKey: false);
        ApagarProgramaDepoisDeSair();
    }

    /// <summary>Pede para o Deck aberto sair normalmente e espera, senão o Windows não deixa trocar o arquivo.</summary>
    private static void FecharOutros()
    {
        if (EventWaitHandle.TryOpenExisting(PedidoDeSair, out var pedido))
            using (pedido) pedido.Set();
        foreach (var outro in Process.GetProcessesByName("Deck"))
            using (outro)
                if (outro.Id != Environment.ProcessId && !outro.WaitForExit(8000))
                    throw new IOException("O Deck ainda está aberto. Clique com o botão direito no ícone perto do relógio, escolha Sair e tente de novo.");
    }

    private static void CriarAtalho(string caminho)
    {
        dynamic janela = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        var atalho = janela.CreateShortcut(caminho);
        atalho.TargetPath = Executavel;
        atalho.WorkingDirectory = Pasta;
        atalho.Description = "Controle o computador pelo celular";
        atalho.Save();
    }

    private static void Registrar()
    {
        using var chave = Registry.CurrentUser.CreateSubKey(Registro);
        chave.SetValue("DisplayName", "Deck");
        chave.SetValue("DisplayVersion", Application.ProductVersion.Split('+')[0]);
        chave.SetValue("DisplayIcon", Executavel);
        chave.SetValue("InstallLocation", Pasta);
        chave.SetValue("UninstallString", $"\"{Executavel}\" {Desinstalar}");
        chave.SetValue("EstimatedSize", (int)(new FileInfo(Executavel).Length / 1024), RegistryValueKind.DWord);
        chave.SetValue("NoModify", 1, RegistryValueKind.DWord);
        chave.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        if (chave.GetValue(InicioJaOferecido) is not null) return;
        InicioComWindows.Ligar(Executavel);
        chave.SetValue(InicioJaOferecido, 1, RegistryValueKind.DWord);
    }

    /// <summary>
    /// Um programa não apaga a si mesmo enquanto roda, então o Windows apaga logo depois. O rmdir vai sem /s de
    /// propósito: se houver outro arquivo na pasta, ele fica.
    /// </summary>
    private static void ApagarProgramaDepoisDeSair()
    {
        if (!File.Exists(Executavel)) return;
        var comando = $"/d /c ping -n 4 127.0.0.1 >nul & del /q \"{Executavel}\" & rmdir \"{Pasta}\"";
        using var _ = Process.Start(new ProcessStartInfo("cmd.exe", comando)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = Path.GetTempPath(),
        });
    }
}
