namespace DeviceChannel.Abstractions;

/// <summary>
/// Contrato de comunicación con un dispositivo, independiente del protocolo
/// utilizado por la implementación.
/// </summary>
public interface IDeviceChannel : IAsyncDisposable
{
    Guid DeviceId { get; }

    bool IsConnected { get; }

    Task<Result> ConnectAsync(CancellationToken ct = default);

    Task<Result> DisconnectAsync(CancellationToken ct = default);

    Task<Result<Reading>> ReadAsync(DeviceData data, CancellationToken ct = default);

    Task<Result> WriteAsync(DeviceData data, object value, CancellationToken ct = default);

    /// <summary>
    /// Sigue un dato hasta que se cancela. Los fallos llegan como un resultado
    /// más y no terminan la secuencia: si el canal se vuelve a conectar, los
    /// valores continúan.
    /// </summary>
    /// <param name="data">Dato del dispositivo que se quiere seguir.</param>
    /// <param name="period">
    /// Cada cuánto se comprueba el dato. Modbus consulta con esa cadencia y
    /// solo emite cuando el valor cambia o el enlace falla. MQTT emite cada
    /// publicación y, si pasa ese tiempo sin ninguna, repite el último valor.
    /// </param>
    /// <param name="ct">Cancela la suscripción y termina la secuencia.</param>
    IAsyncEnumerable<Result<Reading>> SubscribeAsync(
        DeviceData data,
        TimeSpan period,
        CancellationToken ct = default);
}
