namespace QuickText.Core.Clipboard;

/// <summary>Human-readable age for clipboard rows (and similar timestamps).</summary>
public static class RelativeTime
{
    /// <summary>Clock + relative label, e.g. <c>14:32 · 3分钟前</c> or
    /// <c>2026/12/08 10:30 · 6小时前</c>. Today uses <c>HH:mm</c>; other days use
    /// <c>yyyy/MM/dd HH:mm</c>.</summary>
    public static string Format(
        DateTime createdUtc,
        DateTime utcNow,
        Func<string, string> localize,
        TimeZoneInfo? timeZone = null)
    {
        timeZone ??= TimeZoneInfo.Local;
        createdUtc = EnsureUtc(createdUtc);
        utcNow = EnsureUtc(utcNow);

        var local = TimeZoneInfo.ConvertTimeFromUtc(createdUtc, timeZone);
        var nowLocal = TimeZoneInfo.ConvertTimeFromUtc(utcNow, timeZone);
        string clock = local.Date == nowLocal.Date
            ? local.ToString("HH:mm")
            : local.ToString("yyyy/MM/dd HH:mm");

        var span = utcNow - createdUtc;
        if (span < TimeSpan.Zero) span = TimeSpan.Zero;

        string? relative = null;
        if (span.TotalSeconds < 45)
            relative = localize("Clipboard.Time.JustNow");
        else if (span.TotalMinutes < 60)
            relative = string.Format(localize("Clipboard.Time.MinutesAgo"), Math.Max(1, (int)span.TotalMinutes));
        else if (span.TotalHours < 24)
            relative = string.Format(localize("Clipboard.Time.HoursAgo"), Math.Max(1, (int)span.TotalHours));
        else if (span.TotalDays < 7)
            relative = string.Format(localize("Clipboard.Time.DaysAgo"), Math.Max(1, (int)span.TotalDays));

        return relative is null ? clock : $"{clock} · {relative}";
    }

    private static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
