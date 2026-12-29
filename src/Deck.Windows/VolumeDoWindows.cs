using System.Runtime.InteropServices;

namespace Deck.Windows;

/// <summary>Volume geral do Windows (Core Audio), na saída de som em uso.</summary>
public static class VolumeDoWindows
{
    private const int SaidaDeSom = 0;
    private const int UsoComum = 1;
    private const int DentroDoProcesso = 1;

    /// <returns>De 0 a 100. Nulo quando o computador não tem saída de som.</returns>
    public static int? Ler() => Usar<int?>(volume => Porcentagem(volume), null);

    /// <summary>Aumentar também tira do mudo, como as teclas de volume do teclado.</summary>
    public static void Mudar(int pontos) => Usar<object?>(volume =>
    {
        volume.SetMasterVolumeLevelScalar(Math.Clamp(Porcentagem(volume) + pontos, 0, 100) / 100f, Guid.Empty);
        if (pontos > 0) volume.SetMute(false, Guid.Empty);
        return null;
    }, null);

    private static int Porcentagem(IVolume volume) => (int)Math.Round(volume.GetMasterVolumeLevelScalar() * 100);

    /// <summary>A saída é procurada a cada uso: um fone ligado no meio do trabalho passa a valer na hora.</summary>
    private static T Usar<T>(Func<IVolume, T> usar, T semSom)
    {
        var aparelhos = (IAparelhos)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))!)!;
        try
        {
            if (aparelhos.GetDefaultAudioEndpoint(SaidaDeSom, UsoComum, out var aparelho) != 0) return semSom;
            aparelho.Activate(typeof(IVolume).GUID, DentroDoProcesso, 0, out var volume);
            return usar((IVolume)volume);
        }
        finally { Marshal.ReleaseComObject(aparelhos); }
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAparelhos
    {
        void EnumAudioEndpoints(int tipo, int estado, out nint lista);
        [PreserveSig] int GetDefaultAudioEndpoint(int tipo, int uso, out IAparelho aparelho);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAparelho
    {
        void Activate([MarshalAs(UnmanagedType.LPStruct)] Guid tipo, int contexto, nint opcoes, [MarshalAs(UnmanagedType.IUnknown)] out object objeto);
    }

    /// <summary>IAudioEndpointVolume. A ordem dos métodos é a do Windows, e os que não usamos só guardam o lugar.</summary>
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IVolume
    {
        void RegisterControlChangeNotify(nint aviso);
        void UnregisterControlChangeNotify(nint aviso);
        int GetChannelCount();
        void SetMasterVolumeLevel(float decibeis, [MarshalAs(UnmanagedType.LPStruct)] Guid origem);
        void SetMasterVolumeLevelScalar(float nivel, [MarshalAs(UnmanagedType.LPStruct)] Guid origem);
        float GetMasterVolumeLevel();
        float GetMasterVolumeLevelScalar();
        void SetChannelVolumeLevel(uint canal, float decibeis, [MarshalAs(UnmanagedType.LPStruct)] Guid origem);
        void SetChannelVolumeLevelScalar(uint canal, float nivel, [MarshalAs(UnmanagedType.LPStruct)] Guid origem);
        float GetChannelVolumeLevel(uint canal);
        float GetChannelVolumeLevelScalar(uint canal);
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool mudo, [MarshalAs(UnmanagedType.LPStruct)] Guid origem);
    }
}
