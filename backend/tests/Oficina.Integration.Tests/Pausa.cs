namespace Oficina.Integration.Tests;

/// <summary>Ponto de parada controlado por um teste de concorrência.</summary>
internal sealed class Pausa : IDisposable
{
    /// <summary>Sinalizado quando a execução chega ao ponto de parada.</summary>
    public ManualResetEventSlim Alcancada { get; } = new();
    /// <summary>Sinalizado pelo teste para liberar a execução pausada.</summary>
    public ManualResetEventSlim Liberar { get; } = new();

    /// <summary>Libera a execução pausada e descarta o evento de alcance.</summary>
    public void Dispose()
    {
        Liberar.Set();
        Alcancada.Dispose();
    }
}
