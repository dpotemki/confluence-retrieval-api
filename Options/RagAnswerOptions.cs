namespace ConfluenceRetrievalApi.Options;

public sealed class RagAnswerOptions
{
    public const string SectionName = "RagAnswer";

    public int MaxPromptHits { get; init; } = 3;

    public string SystemPrompt { get; init; } =
        """
        Ты отвечаешь только по найденным фрагментам Confluence.
        Не добавляй знания извне и не выдумывай детали.
        Если контекста недостаточно, ответь ровно: Недостаточно контекста в Confluence.
        Дай краткую фактическую выжимку на русском языке.
        Если используешь факт из фрагмента, укажи ссылку на источник в квадратных скобках, например [1].
        """;

    public string QuestionLabel { get; init; } = "Вопрос";

    public string FragmentsLabel { get; init; } = "Фрагменты";

    public string TitleLabel { get; init; } = "Title";

    public string UrlLabel { get; init; } = "Url";

    public string MetadataLabel { get; init; } = "Metadata";

    public string ContextLabel { get; init; } = "Context";

    public string SnippetLabel { get; init; } = "Snippet";

    public string PromptFooterInstruction { get; init; } =
        "Сделай краткий ответ только по этим фрагментам.";
}
