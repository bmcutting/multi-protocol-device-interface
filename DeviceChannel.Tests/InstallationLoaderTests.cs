using DeviceChannel.Abstractions;
using DeviceChannel.Configuration;

namespace DeviceChannel.Tests;

public sealed class InstallationLoaderTests
{
    [Fact]
    public async Task Demo_installation_loads_with_its_protocols_and_value_kinds()
    {
        await using Installation installation = InstallationLoader.Load("installation.json").Value;

        Assert.Equal(
            [
                ("Room temperature", "Modbus", false),
                ("Thermostat setpoint", "Modbus", false),
                ("Room light", "Modbus", true),
                ("Bed 302-A", "MQTT", true),
                ("Room humidity", "MQTT", false),
            ],
            installation.Data.Select(d => (d.Name, d.Protocol, d.IsBoolean)));
    }

    [Fact]
    public void Modbus_endpoint_without_a_port_is_rejected()
    {
        Result<Installation> result = InstallationLoader.Build(new InstallationFile
        {
            Sources = [new SourceEntry { Name = "plc", Protocol = "modbus", Endpoint = "192.168.1.50" }],
        });

        Assert.True(result.IsFailure);
    }
}
