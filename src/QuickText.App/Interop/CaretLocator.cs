using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Interop;
using QuickText.App.Ui;

namespace QuickText.App.Interop;

/// <summary>
/// Resolve a screen position near the text caret of a foreign window, with explicit degradations.
/// Callers must not treat a mouse/window fallback as a precise caret hit — see <see cref="CaretAnchor.Kind"/>.
/// </summary>
internal static class CaretLocator
{
    public enum AnchorKind
    {
        /// <summary>Win32 GUITHREADINFO caret rect (most Win32 / many Office hosts).</summary>
        GuiThreadCaret,
        /// <summary>UI Automation TextPattern caret/selection (Chromium / some modern hosts).</summary>
        UiaCaret,
        /// <summary>Mouse cursor — not the insertion point.</summary>
        MouseCursor,
        /// <summary>Target window client area (top-left + margin) — last resort.</summary>
        TargetWindow,
    }

    /// <param name="BottomPx">Caret bottom-left in physical screen pixels.</param>
    /// <param name="TopPx">Caret top-left in physical screen pixels.</param>
    /// <param name="BottomDip">Same point in <c>host</c>'s current DIP space (may be stale until DPI sync).</param>
    /// <param name="TopDip">Caret top in DIP space.</param>
    public readonly record struct CaretAnchor(
        Point BottomPx, Point TopPx, Point BottomDip, Point TopDip, AnchorKind Kind);

    // SearchPanel / ClipboardHistoryPanel put a Margin around the card for the drop shadow.
    // Placement aims the VISIBLE card at the caret; Window.Left/Top must pull back by this inset.
    public const double DefaultChromeInset = 18;
    private const double Gap = 6;
    private const uint SwpParkFlags =
        NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE;

    /// <summary>Best available anchor for <paramref name="targetHwnd"/>.</summary>
    public static bool TryLocate(Window host, IntPtr targetHwnd, out CaretAnchor anchor)
    {
        anchor = default;
        if (host == null) return false;

        if (targetHwnd != IntPtr.Zero && NativeMethods.IsWindow(targetHwnd))
        {
            if (TryGuiThreadCaret(host, targetHwnd, out anchor)) return true;
            if (TryUiaCaret(host, targetHwnd, out anchor)) return true;
        }

        if (TryMouseCursor(host, out anchor)) return true;

        if (targetHwnd != IntPtr.Zero && NativeMethods.IsWindow(targetHwnd)
            && TryTargetWindow(host, targetHwnd, out anchor))
            return true;

        return false;
    }

    /// <summary>
    /// Place <paramref name="panel"/> fully on the caret's monitor, preferring below → above →
    /// right → left of the caret. Never leaves the window straddling two monitors.
    /// </summary>
    /// <param name="chromeInset">Transparent margin around the visible card (SearchPanel = 18).</param>
    public static void PlaceNear(Window panel, IntPtr targetHwnd, CaretAnchor anchor,
        double width, double estHeight, double chromeInset = DefaultChromeInset)
    {
        // Monitor under the CARET (not the target HWND) — a maximized window on one screen with
        // the caret near a shared edge still belongs on the caret's monitor.
        var mon = NativeMethods.MonitorFromPoint(
            new NativeMethods.POINT
            {
                X = (int)Math.Round(anchor.BottomPx.X),
                Y = (int)Math.Round(anchor.BottomPx.Y)
            },
            NativeMethods.MONITOR_DEFAULTTONEAREST);
        if (mon == IntPtr.Zero && targetHwnd != IntPtr.Zero)
            mon = NativeMethods.MonitorFromWindow(targetHwnd, NativeMethods.MONITOR_DEFAULTTONEAREST);

        // Park the HWND on that monitor BEFORE reading TransformFromDevice / writing Left/Top.
        // A process-lifetime SearchPanel may still carry the previous monitor's DPI; converting
        // secondary caret px with a primary 200% transform and then showing on 100% lands the
        // window at ~½ the intended physical X — often half on each screen.
        SyncDpiToMonitor(panel, mon);

        var wa = mon != IntPtr.Zero
            ? WindowTheming.MonitorWorkAreaFor(panel, mon)
            : WindowTheming.CursorWorkArea(panel);

        // Re-convert caret with the (now destination-matched) transform.
        if (!WindowTheming.TryDeviceToDip(panel, anchor.BottomPx.X, anchor.BottomPx.Y, out var bottomDip)
            || !WindowTheming.TryDeviceToDip(panel, anchor.TopPx.X, anchor.TopPx.Y, out var topDip))
        {
            bottomDip = anchor.BottomDip;
            topDip = anchor.TopDip;
        }

        PlaceInWorkArea(panel, wa, bottomDip, topDip, width, estHeight, chromeInset);
    }

    /// <summary>Move the HWND onto <paramref name="monitor"/> so PerMonitorV2 updates its DPI
    /// before WPF Left/Top assignments. NOZORDER — must not touch Topmost z-order.</summary>
    private static void SyncDpiToMonitor(Window panel, IntPtr monitor)
    {
        if (monitor == IntPtr.Zero) return;
        if (!WindowTheming.TryMonitorWorkAreaPx(monitor, out var rc)) return;
        try
        {
            var hwnd = new WindowInteropHelper(panel).EnsureHandle();
            if (hwnd == IntPtr.Zero) return;
            // +1,+1 inside the work area — enough for MonitorFromWindow / DPI to flip.
            NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, rc.Left + 1, rc.Top + 1, 0, 0, SwpParkFlags);
        }
        catch { /* placement still attempted with whatever transform we have */ }
    }

    private static void PlaceInWorkArea(Window panel, Rect wa, Point caretBottom, Point caretTop,
        double width, double estHeight, double chrome)
    {
        // Keep a few DIP clear of the work-area edges so the shadow doesn't clip / look cut off.
        const double edgePad = 4;
        double maxW = Math.Max(280, wa.Width - edgePad * 2);
        double maxH = Math.Max(160, wa.Height - edgePad * 2);
        width = Math.Min(width, maxW);
        estHeight = Math.Min(estHeight, Math.Min(580, maxH));
        panel.MaxHeight = Math.Min(580, maxH);
        panel.Width = width;
        // Manual-sized panels (quick mode) must shrink with the work area or they overflow
        // onto the next monitor even when Left/Top are clamped.
        if (panel.SizeToContent == SizeToContent.Manual)
            panel.Height = estHeight;

        chrome = Math.Clamp(chrome, 0, Math.Min(width, estHeight) / 4);
        // Visual card origin relative to the window:
        //   visualLeft = Left + chrome, visualTop = Top + chrome
        // Aim the visual card near the caret, then derive window Left/Top.

        var candidates = new (double Left, double Top, int Rank)[]
        {
            // Below caret (preferred): visual top just under caret bottom, left-aligned to caret.
            (caretBottom.X - chrome,
                caretBottom.Y + Gap - chrome, 0),
            // Above caret: visual bottom just over caret top.
            (caretTop.X - chrome,
                caretTop.Y - Gap - (estHeight - chrome), 1),
            // Right of caret: visual left just right of caret, top-aligned to caret top.
            (caretBottom.X + Gap - chrome,
                caretTop.Y - chrome, 2),
            // Left of caret.
            (caretBottom.X - Gap - (width - chrome),
                caretTop.Y - chrome, 3),
            // Below but right-align panel to caret (when caret is near the right edge).
            (caretBottom.X - (width - chrome),
                caretBottom.Y + Gap - chrome, 4),
            // Above, right-aligned.
            (caretTop.X - (width - chrome),
                caretTop.Y - Gap - (estHeight - chrome), 5),
        };

        double bestScore = double.MaxValue;
        double bestL = wa.Left + edgePad, bestT = wa.Top + edgePad;

        foreach (var (left0, top0, rank) in candidates)
        {
            double l = left0, t = top0;
            // Soft-clamp into the work area (whole WINDOW must stay on this monitor).
            l = Math.Max(wa.Left + edgePad, Math.Min(l, wa.Right - edgePad - width));
            t = Math.Max(wa.Top + edgePad, Math.Min(t, wa.Bottom - edgePad - estHeight));

            var win = new Rect(l, t, width, estHeight);
            bool fits = win.Left >= wa.Left - 0.5 && win.Top >= wa.Top - 0.5
                        && win.Right <= wa.Right + 0.5 && win.Bottom <= wa.Bottom + 0.5;
            // Distance from caret to the visual card (inset by chrome).
            var visual = new Rect(l + chrome, t + chrome,
                Math.Max(1, width - chrome * 2), Math.Max(1, estHeight - chrome * 2));
            double dist = DistPointToRect(caretBottom, visual);
            // Prefer a fully-fitting candidate; among those, nearer + lower rank.
            double score = (fits ? 0 : 1_000_000) + dist + rank * 10;
            if (score < bestScore)
            {
                bestScore = score;
                bestL = l;
                bestT = t;
            }
        }

        panel.Left = bestL;
        panel.Top = bestT;
    }

    private static double DistPointToRect(Point p, Rect r)
    {
        double dx = p.X < r.Left ? r.Left - p.X : p.X > r.Right ? p.X - r.Right : 0;
        double dy = p.Y < r.Top ? r.Top - p.Y : p.Y > r.Bottom ? p.Y - r.Bottom : 0;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static bool TryGuiThreadCaret(Window host, IntPtr target, out CaretAnchor anchor)
    {
        anchor = default;
        uint tid = NativeMethods.GetWindowThreadProcessId(target, out _);
        var gti = new NativeMethods.GUITHREADINFO
        {
            cbSize = Marshal.SizeOf<NativeMethods.GUITHREADINFO>()
        };
        if (!NativeMethods.GetGUIThreadInfo(tid, ref gti) || gti.hwndCaret == IntPtr.Zero) return false;

        var pt = new NativeMethods.POINT { X = gti.rcCaret.Left, Y = gti.rcCaret.Bottom };
        if (!NativeMethods.ClientToScreen(gti.hwndCaret, ref pt)) return false;
        int topPxY = pt.Y - (gti.rcCaret.Bottom - gti.rcCaret.Top);
        var bottomPx = new Point(pt.X, pt.Y);
        var topPx = new Point(pt.X, topPxY);
        if (!WindowTheming.TryDeviceToDip(host, bottomPx.X, bottomPx.Y, out var bottomDip)) return false;
        if (!WindowTheming.TryDeviceToDip(host, topPx.X, topPx.Y, out var topDip)) return false;

        anchor = new CaretAnchor(bottomPx, topPx, bottomDip, topDip, AnchorKind.GuiThreadCaret);
        return true;
    }

    private static bool TryUiaCaret(Window host, IntPtr target, out CaretAnchor anchor)
    {
        anchor = default;
        try
        {
            var root = AutomationElement.FromHandle(target);
            if (root == null) return false;

            AutomationElement element = root;
            try
            {
                var focused = AutomationElement.FocusedElement;
                if (focused != null)
                {
                    NativeMethods.GetWindowThreadProcessId(target, out uint targetPid);
                    object? pidObj = focused.GetCurrentPropertyValue(AutomationElement.ProcessIdProperty, true);
                    if (pidObj is int pid && (uint)pid == targetPid)
                        element = focused;
                }
            }
            catch { /* keep top-level */ }

            if (TryTextPattern2Caret(host, element, out anchor)) return true;

            if (element.TryGetCurrentPattern(TextPattern.Pattern, out object? pattern)
                && pattern is TextPattern tp)
            {
                var sel = tp.GetSelection();
                // Only the caret/selection — never DocumentRange (that is the whole editor and
                // puts the panel at the document origin, far from the insertion point).
                if (sel is { Length: > 0 } && TryRectFromRange(host, sel[0], out anchor))
                    return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryTextPattern2Caret(Window host, AutomationElement element, out CaretAnchor anchor)
    {
        anchor = default;
        try
        {
            var pattern = element.GetCurrentPattern(TextPattern2PatternId);
            if (pattern == null) return false;
            var mi = pattern.GetType().GetMethod("GetCaretRange");
            if (mi == null) return false;
            object?[] args = { false, null };
            mi.Invoke(pattern, args);
            if (args[1] is TextPatternRange range && TryRectFromRange(host, range, out anchor))
                return true;
        }
        catch { }
        return false;
    }

    private static readonly AutomationPattern TextPattern2PatternId =
        AutomationPattern.LookupById(10024);

    private static bool TryRectFromRange(Window host, TextPatternRange range, out CaretAnchor anchor)
    {
        anchor = default;
        try
        {
            var rects = range.GetBoundingRectangles();
            if (rects == null || rects.Length == 0) return false;
            var r = rects[0];
            // Degenerate / empty rects (some hosts report 0×0 at origin) are not a caret.
            if (r.IsEmpty || r.Width < 0 || r.Height < 0) return false;
            if (r.Width == 0 && r.Height == 0) return false;
            var bottomPx = new Point(r.Left, r.Bottom);
            var topPx = new Point(r.Left, r.Top);
            if (!WindowTheming.TryDeviceToDip(host, bottomPx.X, bottomPx.Y, out var bottom)) return false;
            if (!WindowTheming.TryDeviceToDip(host, topPx.X, topPx.Y, out var top)) return false;
            anchor = new CaretAnchor(bottomPx, topPx, bottom, top, AnchorKind.UiaCaret);
            return true;
        }
        catch { return false; }
    }

    private static bool TryMouseCursor(Window host, out CaretAnchor anchor)
    {
        anchor = default;
        if (!NativeMethods.GetCursorPos(out var pt)) return false;
        var px = new Point(pt.X, pt.Y);
        if (!WindowTheming.TryDeviceToDip(host, px.X, px.Y, out var dip)) return false;
        anchor = new CaretAnchor(px, px, dip, dip, AnchorKind.MouseCursor);
        return true;
    }

    private static bool TryTargetWindow(Window host, IntPtr target, out CaretAnchor anchor)
    {
        anchor = default;
        if (!NativeMethods.GetWindowRect(target, out var rc)) return false;
        var px = new Point(rc.Left + 24, rc.Top + 48);
        if (!WindowTheming.TryDeviceToDip(host, px.X, px.Y, out var dip)) return false;
        anchor = new CaretAnchor(px, px, dip, dip, AnchorKind.TargetWindow);
        return true;
    }
}
