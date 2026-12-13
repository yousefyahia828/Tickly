using Tickly.Api.Common.Extensions;

namespace Tickly.UnitTests.Extensions;

public sealed class DateTimeExtensionsTests
{
    [Fact]
    public void AsUtc_Should_ReturnTheSameValue_WhenAlreadyUtc()
    {
        var value = new DateTime(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);

        var result = value.AsUtc();

        result.ShouldBe(value);
        result.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void AsUtc_Should_KeepTheClockTimeAndMarkItUtc_WhenUnspecified()
    {
        var value = new DateTime(2026, 12, 13, 10, 0, 0, DateTimeKind.Unspecified);

        var result = value.AsUtc();

        result.Kind.ShouldBe(DateTimeKind.Utc);
        result.Ticks.ShouldBe(value.Ticks);
    }

    [Fact]
    public void AsUtc_Should_ConvertToUtc_WhenLocal()
    {
        var value = new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Local);

        var result = value.AsUtc();

        result.Kind.ShouldBe(DateTimeKind.Utc);
        result.ShouldBe(value.ToUniversalTime());
    }
}
