using System.ComponentModel;
using System.Runtime.InteropServices;
using Deck.Dominio;

namespace Deck.Windows;

/// <summary>Aperta e solta teclas com SendInput.</summary>
public sealed class TecladoDoWindows : ITeclado
{
    private const uint TipoTeclado = 1;
    private const uint TeclaEstendida = 0x0001;
    private const uint TeclaSolta = 0x0002;
    private const uint LetraUnicode = 0x0004;
    private const uint LetraDaTecla = 2;
    private const ushort PrimeiroSinal = 0xBA;
    private const ushort UltimoSinal = 0xE2;

    private static readonly Dictionary<Tecla, ushort> Codigos = new()
    {
        [Tecla.Ctrl] = 0x11, [Tecla.Shift] = 0x10, [Tecla.Alt] = 0x12, [Tecla.Win] = 0x5B,
        [Tecla.Enter] = 0x0D, [Tecla.Espaco] = 0x20, [Tecla.Tab] = 0x09, [Tecla.Esc] = 0x1B,
        [Tecla.Backspace] = 0x08, [Tecla.Insert] = 0x2D, [Tecla.Delete] = 0x2E,
        [Tecla.Home] = 0x24, [Tecla.End] = 0x23, [Tecla.PageUp] = 0x21, [Tecla.PageDown] = 0x22,
        [Tecla.Esquerda] = 0x25, [Tecla.Cima] = 0x26, [Tecla.Direita] = 0x27, [Tecla.Baixo] = 0x28,
        [Tecla.MidiaMudo] = 0xAD, [Tecla.MidiaProxima] = 0xB0, [Tecla.MidiaAnterior] = 0xB1, [Tecla.MidiaTocar] = 0xB3,
        [Tecla.MidiaAumentar] = 0xAF, [Tecla.MidiaAbaixar] = 0xAE, [Tecla.PrtSc] = 0x2C,
        // Posição no teclado americano, para quando o teclado em uso não tiver o sinal em uma tecla só dele.
        [Tecla.Menos] = 0xBD, [Tecla.Igual] = 0xBB, [Tecla.AbreColchete] = 0xDB, [Tecla.FechaColchete] = 0xDD, [Tecla.Crase] = 0xC0,
        [Tecla.Virgula] = 0xBC, [Tecla.Ponto] = 0xBE, [Tecla.Barra] = 0xBF, [Tecla.BarraInvertida] = 0xDC,
        [Tecla.PontoEVirgula] = 0xBA, [Tecla.Apostrofo] = 0xDE,
    };

    private static readonly HashSet<Tecla> Estendidas =
    [
        Tecla.Win, Tecla.Insert, Tecla.Delete, Tecla.Home, Tecla.End, Tecla.PageUp, Tecla.PageDown,
        Tecla.Esquerda, Tecla.Cima, Tecla.Direita, Tecla.Baixo,
        Tecla.MidiaMudo, Tecla.MidiaProxima, Tecla.MidiaAnterior, Tecla.MidiaTocar,
        Tecla.MidiaAumentar, Tecla.MidiaAbaixar, Tecla.PrtSc,
    ];

    public void Pressionar(Tecla tecla) => Enviar(tecla, 0);

    public void Soltar(Tecla tecla) => Enviar(tecla, TeclaSolta);

    public void SoltarModificadores()
    {
        foreach (var tecla in Teclas.Modificadores.Where(EstaApertada)) Soltar(tecla);
    }

    public void Escrever(string texto)
    {
        foreach (var letra in texto)
        {
            Enviar(new Entrada { Tipo = TipoTeclado, CodigoFisico = letra, Opcoes = LetraUnicode }, letra);
            Enviar(new Entrada { Tipo = TipoTeclado, CodigoFisico = letra, Opcoes = LetraUnicode | TeclaSolta }, letra);
        }
    }

    private static bool EstaApertada(Tecla tecla) => (GetAsyncKeyState(CodigoDe(tecla)) & 0x8000) != 0;

    private static ushort CodigoDe(Tecla tecla) => tecla switch
    {
        >= Tecla.A and <= Tecla.Z => (ushort)('A' + (tecla - Tecla.A)),
        >= Tecla.N0 and <= Tecla.N9 => (ushort)('0' + (tecla - Tecla.N0)),
        >= Tecla.F1 and <= Tecla.F12 => (ushort)(0x70 + (tecla - Tecla.F1)),
        _ => Teclas.Sinais.TryGetValue(tecla, out var sinal) && CodigoDoSinal(sinal) is { } codigo ? codigo : Codigos[tecla],
    };

    /// <summary>Tecla que escreve o sinal, sem Shift, no idioma de teclado do programa que está na frente.</summary>
    private static ushort? CodigoDoSinal(char sinal)
    {
        var teclado = GetKeyboardLayout(GetWindowThreadProcessId(GetForegroundWindow(), 0));
        for (ushort codigo = PrimeiroSinal; codigo <= UltimoSinal; codigo++)
            if (MapVirtualKeyEx(codigo, LetraDaTecla, teclado) == sinal) return codigo;
        return null;
    }

    private static void Enviar(Tecla tecla, uint estado)
    {
        var codigo = CodigoDe(tecla);
        Enviar(new Entrada
        {
            Tipo = TipoTeclado,
            Codigo = codigo,
            CodigoFisico = (ushort)MapVirtualKey(codigo, 0),
            Opcoes = estado | (Estendidas.Contains(tecla) ? TeclaEstendida : 0),
        }, tecla);
    }

    private static void Enviar(Entrada entrada, object tecla)
    {
        if (SendInput(1, [entrada], Marshal.SizeOf<Entrada>()) != 1)
            throw new Win32Exception(Marshal.GetLastPInvokeError(), $"O Windows recusou a tecla {tecla}");
    }

    /// <summary>INPUT do Windows em 64 bits, só com os campos do teclado.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct Entrada
    {
        [FieldOffset(0)] public uint Tipo;
        [FieldOffset(8)] public ushort Codigo;
        [FieldOffset(10)] public ushort CodigoFisico;
        [FieldOffset(12)] public uint Opcoes;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint quantidade, Entrada[] entradas, int tamanho);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int codigo);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint janela, nint processo);

    [DllImport("user32.dll")]
    private static extern nint GetKeyboardLayout(uint thread);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint MapVirtualKeyEx(uint codigo, uint conversao, nint teclado);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint codigo, uint tipo);
}
