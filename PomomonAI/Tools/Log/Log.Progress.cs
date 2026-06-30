namespace PomomonAI.Tools;

public static partial class Log
{
    private static DateTime _progressStartTime;
    private static int _lastCursorTop = -1;

    /// <summary>
    /// Gets or sets the overall total progress items completed.
    /// </summary>
    public static int TotalProgress { get; set; } = 0;

    /// <summary>
    /// Gets or sets the maximum number of items in the overall progress.
    /// </summary>
    public static int TotalMax { get; set; } = 1;

    /// <summary>
    /// Gets or sets the prefix label for the overall progress bar.
    /// </summary>
    public static string TotalPrefix { get; set; } = "Overall Progress";

    /// <summary>
    /// Initializes and starts tracking a new overall progress bar.
    /// </summary>
    /// <param name="totalMax">The maximum number of overall items.</param>
    /// <param name="prefix">The prefix label for the overall progress bar.</param>
    public static void StartProgress(int totalMax, string prefix = "Overall Progress")
    {
        _progressStartTime = DateTime.UtcNow;
        _lastCursorTop = -1;
        TotalProgress = 0;
        TotalMax = totalMax;
        TotalPrefix = prefix;
    }

    /// <summary>
    /// Renders a double progress bar in the console, indicating both overall progress and current round progress.
    /// </summary>
    /// <param name="roundProgress">The current round progress.</param>
    /// <param name="roundMax">The maximum round progress.</param>
    public static void RenderDoubleProgressBar(int roundProgress, int roundMax)
    {
        if (Console.IsOutputRedirected)
            return;

        if (_lastCursorTop == -1)
        {
            _lastCursorTop = Console.CursorTop;
        }

        var elapsed = DateTime.UtcNow - _progressStartTime;
        TimeSpan eta = TimeSpan.Zero;

        double currentTotalProgress =
            TotalProgress + (roundMax > 0 ? (double)roundProgress / roundMax : 0);

        if (currentTotalProgress > 0)
        {
            double msPerItem = elapsed.TotalMilliseconds / currentTotalProgress;
            eta = TimeSpan.FromMilliseconds(msPerItem * TotalMax);
        }

        // Keep cursor safe to prevent layout breakage
        int safeTop = Math.Min(_lastCursorTop, Console.BufferHeight - 1);
        Console.SetCursorPosition(0, safeTop);

        // Render Bar 1
        string bar1 = GetBarString(TotalProgress, TotalMax, 40);
        string time1 =
            $"Elapsed: {(int)elapsed.TotalMinutes:D2}:{elapsed.Seconds:D2} | ETA: {(int)eta.TotalMinutes:D2}:{eta.Seconds:D2}";
        string line1 = $"{TotalPrefix.PadRight(18)} {bar1} {TotalProgress}/{TotalMax}  {time1}";

        // Render Bar 2
        string bar2 = GetBarString(roundProgress, roundMax, 40);
        string line2 = $"Current Match".PadRight(18) + $" {bar2} {roundProgress}/{roundMax}";

        Console.WriteLine(line1.PadRight(Console.WindowWidth - 1));
        Console.WriteLine(line2.PadRight(Console.WindowWidth - 1));
    }

    private static string GetBarString(int current, int max, int width)
    {
        if (max <= 0)
            return new string('░', width);
        double ratio = Math.Clamp((double)current / max, 0, 1);
        int filled = (int)Math.Round(ratio * width);
        int empty = width - filled;
        return new string('█', filled) + new string('░', empty);
    }

    /// <summary>
    /// Clears the progress bars from the console output.
    /// </summary>
    public static void ClearProgress()
    {
        if (Console.IsOutputRedirected || _lastCursorTop == -1)
            return;

        int safeTop = Math.Min(_lastCursorTop, Console.BufferHeight - 1);
        Console.SetCursorPosition(0, safeTop);
        Console.WriteLine(new string(' ', Console.WindowWidth - 1));
        Console.WriteLine(new string(' ', Console.WindowWidth - 1));
        Console.SetCursorPosition(0, safeTop);
        _lastCursorTop = -1;
    }
}
