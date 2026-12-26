using System.Globalization;
using System.Text;

namespace Fandro.Core;

/// <summary>
/// Makes a table of the results, for a CSV file or for a spreadsheet.
/// </summary>
public static class ResultExport {
    private static readonly string[] titles = new string[] {
        "Filename", "Folder", "Position", "Size", "Date Modified", "Date Created", "Date Accessed"
    };

    /// <summary>
    /// The separator that the spreadsheet of this user expects in a CSV file. That is a ; in
    /// countries that write numbers with a comma.
    /// </summary>
    public static string SystemSeparator {
        get { return CultureInfo.CurrentCulture.TextInfo.ListSeparator.Trim(); }
    }

    /// <summary>
    /// One line with the names of the columns, and then one line for every result.
    /// </summary>
    public static string ToText(IEnumerable<SearchResult> results, string separator) {
        StringBuilder text = new StringBuilder();
        ResultExport.appendLine(text, separator, ResultExport.titles);

        foreach (SearchResult result in results) {
            ResultExport.appendLine(text, separator,
                result.Name,
                result.Folder,
                result.Position?.ToString(CultureInfo.InvariantCulture) ?? String.Empty,
                result.Size.ToString(CultureInfo.InvariantCulture),
                ResultExport.formatDate(result.Modified),
                ResultExport.formatDate(result.Created),
                ResultExport.formatDate(result.Accessed));
        }

        return text.ToString();
    }

    private static string formatDate(DateTime date) {
        return date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private static void appendLine(StringBuilder text, string separator, params string[] values) {
        for (int i = 0; i < values.Length; i++) {
            if (i > 0) {
                text.Append(separator);
            }

            text.Append(ResultExport.quote(values[i], separator));
        }

        // CSV has the line endings of Windows, on every system
        text.Append("\r\n");
    }

    private static string quote(string value, string separator) {
        bool isNeeded = value.Contains(separator, StringComparison.Ordinal) || value.AsSpan().ContainsAny("\"\r\n");
        return isNeeded ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }
}
