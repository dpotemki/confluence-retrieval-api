using System.Net;
using System.Text.RegularExpressions;

namespace ConfluenceRetrievalApi.Services.Cleaning;

public sealed partial class ContentCleanerService : IContentCleanerService
{
    public string Clean(string confluenceStorageHtml)
    {
        if (string.IsNullOrWhiteSpace(confluenceStorageHtml))
            return string.Empty;

        var text = confluenceStorageHtml;

        // 1. Remove image blocks entirely: <ac:image ...>...</ac:image>
        text = AcImageRegex().Replace(text, string.Empty);

        // 2. Remove standalone ri:attachment tags
        text = RiAttachmentRegex().Replace(text, string.Empty);

        // 3. Replace block-level closing tags with newlines
        text = BlockTagRegex().Replace(text, "\n");

        // 4. Replace <br /> and <br> with newlines
        text = BrTagRegex().Replace(text, "\n");

        // 5. Strip all remaining HTML tags
        text = AnyTagRegex().Replace(text, string.Empty);

        // 6. Decode HTML entities (&nbsp; &quot; &amp; etc.)
        text = WebUtility.HtmlDecode(text);

        // 7. Replace non-breaking spaces and tabs with regular spaces
        text = text.Replace('\u00A0', ' ').Replace('\t', ' ');

        // 8. Collapse multiple spaces into one
        text = MultipleSpacesRegex().Replace(text, " ");

        // 9. Collapse 3+ newlines into 2
        text = MultipleNewlinesRegex().Replace(text, "\n\n");

        // 10. Trim each line
        text = string.Join('\n', text.Split('\n').Select(line => line.Trim()));

        // 11. Remove empty lines that are just whitespace
        text = EmptyLinesRegex().Replace(text, "\n\n");

        return text.Trim();
    }

    [GeneratedRegex(@"<ac:image[^>]*>.*?</ac:image>", RegexOptions.Singleline)]
    private static partial Regex AcImageRegex();

    [GeneratedRegex(@"<ri:attachment[^/]*/\s*>", RegexOptions.Singleline)]
    private static partial Regex RiAttachmentRegex();

    [GeneratedRegex(@"</(?:p|div|li|tr|th|td|h[1-6]|ol|ul|table|tbody|thead|pre)>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockTagRegex();

    [GeneratedRegex(@"<br\s*/?\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex BrTagRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex AnyTagRegex();

    [GeneratedRegex(@"[ ]{2,}")]
    private static partial Regex MultipleSpacesRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex MultipleNewlinesRegex();

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex EmptyLinesRegex();
}
