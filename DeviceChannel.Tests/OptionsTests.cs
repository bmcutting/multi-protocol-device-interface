using DeviceChannel.Demo;

namespace DeviceChannel.Tests;

public sealed class OptionsTests
{
    [Fact]
    public void Known_options_are_read()
    {
        Options options = Options.Read(["--file", "plant.json", "--no-simulator"]).Value;

        Assert.Equal("plant.json", options.InstallationFile);
        Assert.False(options.Simulate);
    }

    [Theory]
    [InlineData("--modbus", "127.0.0.1:502")]
    [InlineData("--file")]
    [InlineData("--simulated-modbus-port", "abc")]
    public void Unknown_or_incomplete_options_are_rejected(params string[] args)
    {
        Assert.True(Options.Read(args).IsFailure);
    }
}
