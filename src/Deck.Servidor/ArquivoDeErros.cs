using Microsoft.Extensions.Logging;

namespace Deck.Servidor;

/// <summary>Anota somente erros em um arquivo local. Nada sai do computador.</summary>
public sealed class ArquivoDeErros(string caminho) : ILoggerProvider, ILogger
{
    private const long TamanhoMaximo = 1_000_000;
    private readonly Lock _trava = new();

    public ILogger CreateLogger(string categoryName) => this;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;
    public void Dispose() { }

    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (IsEnabled(logLevel)) Anotar($"{formatter(state, exception)} {exception}");
    }

    private void Anotar(string texto)
    {
        try
        {
            lock (_trava)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
                if (new FileInfo(caminho) is { Exists: true, Length: > TamanhoMaximo }) File.Delete(caminho);
                File.AppendAllText(caminho, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {texto}{Environment.NewLine}");
            }
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            // Não conseguir anotar um erro não pode derrubar o programa.
        }
    }
}
