using DeviceChannel.Abstractions;

namespace DeviceChannel.Mqtt;

/// <summary>
/// Dato de una fuente MQTT. <see cref="PayloadType"/> determina cómo se
/// interpreta el contenido publicado en el tema.
/// </summary>
public sealed record MqttDeviceData : DeviceData
{
    public required string Topic { get; init; }

    public required MqttPayloadType PayloadType { get; init; }

    public override string ToString() => $"{Name} ({Topic} {PayloadType})";
}

public enum MqttPayloadType
{
    Number,
    Boolean,
    Text,
}
