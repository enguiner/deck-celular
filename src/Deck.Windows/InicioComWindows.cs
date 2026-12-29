using Microsoft.Win32;

namespace Deck.Windows;

/// <summary>Abre o Deck quando o usuário entra no Windows, só com o ícone. É a mesma lista de Configurações > Aplicativos > Inicialização.</summary>
public static class InicioComWindows
{
    /// <summary>Avisa ao Deck que ninguém pediu para abrir: nenhuma janela deve aparecer.</summary>
    public const string Opcao = "--com-o-windows";

    private const string Nome = "Deck";
    private const string Lista = @"Software\Microsoft\Windows\CurrentVersion\Run";
    /// <summary>Onde o Windows anota o que a pessoa desligou pelas Configurações ou pelo Gerenciador de Tarefas.</summary>
    private const string Desligados = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public static bool Ligado
    {
        get
        {
            using var lista = Registry.CurrentUser.OpenSubKey(Lista);
            return lista?.GetValue(Nome) is not null && !DesligadoPeloWindows();
        }
    }

    public static void Ligar(string executavel)
    {
        using var lista = Registry.CurrentUser.CreateSubKey(Lista);
        lista.SetValue(Nome, $"\"{executavel}\" {Opcao}");
        using var desligados = Registry.CurrentUser.OpenSubKey(Desligados, writable: true);
        desligados?.DeleteValue(Nome, throwOnMissingValue: false);
    }

    public static void Desligar()
    {
        using var lista = Registry.CurrentUser.OpenSubKey(Lista, writable: true);
        lista?.DeleteValue(Nome, throwOnMissingValue: false);
    }

    /// <summary>No registro do Windows, o primeiro número ímpar quer dizer desligado.</summary>
    private static bool DesligadoPeloWindows()
    {
        using var desligados = Registry.CurrentUser.OpenSubKey(Desligados);
        return desligados?.GetValue(Nome) is byte[] { Length: > 0 } anotado && anotado[0] % 2 == 1;
    }
}
