using QuickText.Core.Clipboard;

namespace QuickText.Core.Tests;

public class RelativeTimeTests
{
    private static readonly Func<string, string> Loc = key => key switch
    {
        "Clipboard.Time.JustNow" => "just now",
        "Clipboard.Time.MinutesAgo" => "{0}m ago",
        "Clipboard.Time.HoursAgo" => "{0}h ago",
        "Clipboard.Time.DaysAgo" => "{0}d ago",
        _ => key
    };

    // Fixed UTC zone so "today" / clock strings do not depend on the machine timezone.
    private static readonly TimeZoneInfo Tz = TimeZoneInfo.Utc;

    private static readonly DateTime Now =
        new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Format_today_clock_and_just_now()
    {
        Assert.Equal("11:59 · just now", RelativeTime.Format(Now.AddSeconds(-10), Now, Loc, Tz));
    }

    [Fact]
    public void Format_today_clock_and_minutes()
    {
        Assert.Equal("11:57 · 3m ago", RelativeTime.Format(Now.AddMinutes(-3), Now, Loc, Tz));
    }

    [Fact]
    public void Format_today_clock_and_hours()
    {
        Assert.Equal("06:00 · 6h ago", RelativeTime.Format(Now.AddHours(-6), Now, Loc, Tz));
    }

    [Fact]
    public void Format_other_day_full_date_and_days()
    {
        Assert.Equal("2026/12/07 12:00 · 2d ago",
            RelativeTime.Format(Now.AddDays(-2), Now, Loc, Tz));
    }

    [Fact]
    public void Format_old_entry_clock_only()
    {
        Assert.Equal("2026/11/01 12:00",
            RelativeTime.Format(Now.AddDays(-38), Now, Loc, Tz));
    }
}
