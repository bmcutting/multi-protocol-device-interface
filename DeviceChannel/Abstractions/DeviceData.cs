namespace DeviceChannel.Abstractions;

/// <summary>
/// Identifica un dato de un dispositivo. Determina qué dato se solicita, no su
/// valor. El consumidor opera sobre <see cref="DeviceData"/>; cada canal
/// define la subclase con los campos que su protocolo requiere.
/// </summary>
public abstract record DeviceData
{
    public required string Name { get; init; }

    public DataAccess Access { get; init; } = DataAccess.ReadWrite;
}

/// <summary>
/// Acceso permitido sobre un dato. Recoge la restricción que el protocolo no
/// transporta: un registro que la instalación no permite modificar es de solo
/// lectura aunque la función de escritura exista.
/// </summary>
public enum DataAccess
{
    ReadOnly,
    ReadWrite,
}
