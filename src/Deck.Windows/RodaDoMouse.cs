using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Deck.Windows;

/// <summary>Gira a roda do mouse. Como em um mouse de verdade, rola o que está debaixo do ponteiro.</summary>
public static class RodaDoMouse
{
    private const uint TipoMouse = 0;
    private const uint Roda = 0x0800;
    private const int UmPasso = 120;

    /// <param name="passos">Positivo desce, negativo sobe.</param>
    public static void Girar(int passos)
    {
        if (!Enviar(new Entrada { Tipo = TipoMouse, Valor = -passos * UmPasso, Opcoes = Roda }))
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "O Windows recusou a roda do mouse");
    }

    /// <summary>Um movimento de zero ponto: não mexe em nada, só conta como a entrada mais recente.</summary>
    public static void EntradaVazia() => Enviar(new Entrada { Tipo = TipoMouse });

    private static bool Enviar(Entrada entrada) => SendInput(1, [entrada], Marshal.SizeOf<Entrada>()) == 1;

    /// <summary>INPUT do Windows em 64 bits, só com os campos da roda.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct Entrada
    {
        [FieldOffset(0)] public uint Tipo;
        [FieldOffset(16)] public int Valor;
        [FieldOffset(20)] public uint Opcoes;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint quantidade, Entrada[] entradas, int tamanho);
}
