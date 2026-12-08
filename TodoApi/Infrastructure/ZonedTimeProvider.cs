namespace TodoApi.Infrastructure;

public sealed class ZonedTimeProvider : TimeProvider
{
    private readonly TimeProvider _inner;

    public ZonedTimeProvider(TimeProvider inner, TimeZoneInfo timeZone)
    {
        _inner = inner;
        LocalTimeZone = timeZone;
    }

    public override TimeZoneInfo LocalTimeZone { get; }

    public override DateTimeOffset GetUtcNow() =>
        _inner.GetUtcNow();

    public override long TimestampFrequency =>
        _inner.TimestampFrequency;

    public override long GetTimestamp() =>
        _inner.GetTimestamp();

    public override ITimer CreateTimer(
        TimerCallback callback,
        object? state,
        TimeSpan dueTime,
        TimeSpan period) =>
        _inner.CreateTimer(callback, state, dueTime, period);
}
