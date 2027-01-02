using System.Net;
using System.Net.Sockets;
using DeviceChannel.Abstractions;
using DeviceChannel.Modbus;
using DeviceChannel.TestSlave;

namespace DeviceChannel.Tests;

public sealed class ModbusDeviceChannelTests : IAsyncLifetime
{
    private readonly int _port = Network.FreePort();
    private readonly CancellationTokenSource _timeout = new(TimeSpan.FromSeconds(10));
    private readonly CancellationTokenSource _slave = new();
    private ModbusDeviceChannel _channel = null!;

    public Task InitializeAsync()
    {
        _channel = new ModbusDeviceChannel(Guid.NewGuid(), Endpoint(_port));
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _slave.Cancel();
        await _channel.DisposeAsync();
    }

    [Fact]
    public async Task Written_setpoint_is_read_back()
    {
        StartSlave();
        await ConnectAsync();

        Result written = await _channel.WriteAsync(Setpoint(), 26.5);
        Result<Reading> read = await _channel.ReadAsync(Setpoint());

        Assert.True(written.IsSuccess, written.Error);
        Assert.Equal(26.5, read.Value.Value);
    }

    [Fact]
    public async Task Writing_something_that_is_not_a_number_fails()
    {
        StartSlave();
        await ConnectAsync();

        Result written = await _channel.WriteAsync(Setpoint(), "warm");

        Assert.True(written.IsFailure);
    }

    [Fact]
    public async Task Cancelling_a_connection_throws()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _channel.ConnectAsync(new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task Connecting_to_a_closed_port_fails()
    {
        Assert.True((await _channel.ConnectAsync(_timeout.Token)).IsFailure);
    }

    [Fact]
    public async Task Subscription_reports_a_failure_once_and_continues_after_connecting()
    {
        StartSlave();
        await using IAsyncEnumerator<Result<Reading>> readings = _channel
            .SubscribeAsync(Setpoint(), TimeSpan.FromMilliseconds(20), _timeout.Token)
            .GetAsyncEnumerator();

        Assert.True(await readings.MoveNextAsync());
        Assert.True(readings.Current.IsFailure);

        ValueTask<bool> next = readings.MoveNextAsync();
        await Task.Delay(200);
        Assert.False(next.IsCompleted);

        await ConnectAsync();

        Assert.True(await next);
        Assert.Equal(21.0, readings.Current.Value.Value);
    }

    [Fact]
    public async Task Disconnecting_fails_the_reads_in_progress_and_in_queue()
    {
        using var silent = new TcpListener(IPAddress.Loopback, _port);
        silent.Start();
        await ConnectAsync();

        Task<Result<Reading>> inProgress = _channel.ReadAsync(Setpoint());
        Task<Result<Reading>> queued = _channel.ReadAsync(Setpoint());
        await Task.Delay(200);
        await _channel.DisconnectAsync();

        Assert.True((await inProgress.WaitAsync(_timeout.Token)).IsFailure);
        Assert.Contains("no está conectado", (await queued.WaitAsync(_timeout.Token)).Error);
    }

    [Fact]
    public async Task A_read_fails_when_the_device_closes_the_connection()
    {
        using var device = new TcpListener(IPAddress.Loopback, _port);
        device.Start();
        await ConnectAsync();
        using TcpClient connection = await device.AcceptTcpClientAsync(_timeout.Token);

        Task<Result<Reading>> read = _channel.ReadAsync(Setpoint());
        connection.Close();

        Assert.True((await read.WaitAsync(_timeout.Token)).IsFailure);
    }

    private void StartSlave() => _ = new ModbusTestSlave(_port).RunAsync(_slave.Token);

    private async Task ConnectAsync()
    {
        Result connected = await _channel.ConnectAsync(_timeout.Token);
        Assert.True(connected.IsSuccess, connected.Error);
    }

    private ModbusDeviceData Setpoint() => new()
    {
        Name = "Setpoint",
        Endpoint = Endpoint(_port),
        UnitId = ModbusTestSlave.UnitId,
        RegisterType = ModbusRegisterType.HoldingRegister,
        StartAddress = ModbusTestSlave.SetpointAddress,
        DataType = ModbusDataType.Float32,
    };

    private static Uri Endpoint(int port) => new($"tcp://127.0.0.1:{port}");
}
