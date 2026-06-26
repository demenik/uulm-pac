namespace PomomonAI.Tools;

/// <summary>
/// Provides a global, static logging interface tailored for the AI client.
/// Acts as a drop-in replacement for the Server's Log class without requiring external NuGet packages.
/// </summary>
public static partial class Log
{
    private static void WriteLine(string message, ConsoleColor? textColor = null)
    {
        if (message.Contains('┌') || message.Contains('│'))
        {
            foreach (char c in message)
            {
                if ("┌┬┐─├┼┤└┴┘│".Contains(c))
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write(c);
                }
                else
                {
                    if (textColor.HasValue) Console.ForegroundColor = textColor.Value;
                    else Console.ResetColor();
                    Console.Write(c);
                }
            }
            Console.ResetColor();
            Console.WriteLine();
        }
        else
        {
            if (textColor.HasValue) Console.ForegroundColor = textColor.Value;
            Console.WriteLine(message);
            Console.ResetColor();
        }
    }

    /// <summary>
    /// Logs an informational message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Info(string message) => WriteLine(message, null);

    /// <summary>
    /// Logs a success message in green.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Success(string message) => WriteLine(message, ConsoleColor.Green);

    /// <summary>
    /// Logs a warning message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Warning(string message) => WriteLine(message, ConsoleColor.Yellow);

    /// <summary>
    /// Logs an error message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Error(string message) => WriteLine(message, ConsoleColor.Red);

    /// <summary>
    /// Logs an error message with an associated exception.
    /// </summary>
    /// <param name="message">The message to log.</param>
    /// <param name="exception">The exception to include in the log.</param>
    public static void Error(string message, Exception exception) => WriteLine($"{message}\n{exception}", ConsoleColor.Red);

    /// <summary>
    /// Logs a debug message.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Debug(string message) => WriteLine(message, ConsoleColor.DarkGray);

    /// <summary>
    /// Truncates a JSON payload for logging purposes.
    /// </summary>
    /// <param name="json">The JSON string to truncate.</param>
    /// <param name="maxLength">The maximum length before truncation.</param>
    /// <returns>The truncated string.</returns>
    public static string TrimPayload(string? json, int maxLength = 250)
    {
        if (string.IsNullOrEmpty(json))
            return string.Empty;
        return json.Length <= maxLength ? json : json[..maxLength] + "... [TRUNCATED]";
    }

    /// <summary>
    /// Creates a dynamically sized table as a formatted string.
    /// </summary>
    public static string Table(string title, string[] headers, params string[][] rows)
    {
        if (headers == null || headers.Length == 0)
            return string.Empty;

        int[] colWidths = new int[headers.Length];
        for (int i = 0; i < headers.Length; i++)
        {
            colWidths[i] = headers[i].Length;
            if (rows != null)
            {
                foreach (var row in rows)
                {
                    if (
                        row != null
                        && i < row.Length
                        && row[i] != null
                        && row[i].Length > colWidths[i]
                    )
                    {
                        colWidths[i] = row[i].Length;
                    }
                }
            }
        }

        var sb = new System.Text.StringBuilder();

        if (!string.IsNullOrEmpty(title))
            sb.AppendLine($"[{title}]");

        string GetLine(char left, char mid, char right, char horizontal)
        {
            string s = left.ToString();
            for (int i = 0; i < headers.Length; i++)
            {
                s += new string(horizontal, colWidths[i] + 2);
                if (i < headers.Length - 1)
                    s += mid;
            }
            s += right;
            return s;
        }

        string GetRow(string[] items)
        {
            string s = "│";
            for (int i = 0; i < headers.Length; i++)
            {
                string val =
                    (items != null && i < items.Length && items[i] != null) ? items[i] : "";
                s += " " + val.PadRight(colWidths[i]) + " │";
            }
            return s;
        }

        string top = GetLine('┌', '┬', '┐', '─');
        string mid = GetLine('├', '┼', '┤', '─');
        string bot = GetLine('└', '┴', '┘', '─');

        sb.AppendLine(top);
        sb.AppendLine(GetRow(headers));
        sb.AppendLine(mid);
        if (rows != null)
        {
            foreach (var row in rows)
            {
                sb.AppendLine(GetRow(row));
            }
        }
        sb.Append(bot);

        return sb.ToString();
    }
}
