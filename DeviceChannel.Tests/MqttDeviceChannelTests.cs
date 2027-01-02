using System.Net;
using DeviceChannel.Abstractions;
using DeviceChannel.Mqtt;
using MQTTnet.Server;

namespace DeviceChannel.Tests;

public sealed class MqttDeviceChannelTests : IAsyncLifetime
{
    private static readonly MqttDeviceData Humidity = new()
    {
        Name = "Humidity",
        Topic = "room/humidity",
        PayloadType = MqttPayloadType.Number,
    };

    private readonly int _port = Network.FreePort();
    private readonly CancellationTokenSource _timeout = new(TimeSpan.FromSeconds(10));
    private MqttServer _broker = null!;
    private MqttDeviceChannel _channel = null!;

    public async Task InitializeAsync()
    {
        _broker = new MqttServerFactory().CreateMqttServer(new MqttServerOptionsBuilder()
            .WithDefaultEndpoint()
            .WithDefaultEndpointBoundIPAddress(IPAddress.Loopback)
            .WithDefaultEndpointBoundIPV6Address(IPAddress.IPv6Loopback)
            .WithDefaultEndpointPort(_port)
            .Build());
        await _broker.StartAsync();

        _channel = new MqttDeviceChannel(
            Guid.NewGuid(), new MqttConnectionOptions { Host = "127.0.0.1", Port = _port });
    }

    public async Task DisposeAsync()
    {
        await _channel.DisposeAsync();
        _broker.Dispose();
    }

    [Fact]
    public async Task Subscription_reports_a_payload_it_cannot_decode_and_continues()
    {
        await _channel.ConnectAsync(_timeout.Token);
        await using IAsyncEnumerator<Result<Reading>> readings = Subscribe(TimeSpan.FromSeconds(5));

        ValueTask<bool> first = readings.MoveNextAsync();
        await _channel.WriteAsync(Humidity, "wet");
        Assert.True(await first);
        Assert.True(readings.Current.IsFailure);

        await _channel.WriteAsync(Humidity, 47.2);
        Assert.True(await readings.MoveNextAsync());
        Assert.Equal(47.2, readings.Current.Value.Value);
    }

    [Fact]
    public async Task Subscription_reports_that_the_broker_is_gone()
    {
        await _channel.ConnectAsync(_timeout.Token);
        await using IAsyncEnumerator<Result<Reading>> readings = Subscribe(TimeSpan.FromMilliseconds(100));

        Assert.True(await readings.MoveNextAsync());
        Assert.False(readings.Current.Value.HasValue);

        await _broker.StopAsync();

        while (readings.Current.IsSuccess)
            Assert.True(await readings.MoveNextAsync());
    }

    [Fact]
    public async Task Connecting_without_a_broker_fails()
    {
        await _broker.StopAsync();

        Assert.True((await _channel.ConnectAsync(_timeout.Token)).IsFailure);
    }

    [Fact]
    public async Task Cancelling_a_connection_throws()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _channel.ConnectAsync(new CancellationToken(canceled: true)));
    }

    private IAsyncEnumerator<Result<Reading>> Subscribe(TimeSpan period) =>
        _channel.SubscribeAsync(Humidity, period, _timeout.Token).GetAsyncEnumerator();
}
