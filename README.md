# Confluence Retrieval API

Recommended repository name:

- `confluence-retrieval-api`

Локальный retrieval-first API для страниц Confluence.

Проект забирает страницы из Confluence, очищает HTML, режет текст на чанки, хранит их в SQLite, строит FTS5 + embeddings индекс и отдает:

- поиск по чанкам с `snippet`, `title`, `url`, `metadata`
- короткий grounded answer только по найденному контексту
- команды переиндексации и повторного ingestion

Проект не завязан на конкретную предметную область. Один и тот же код может использоваться для любой внутренней базы знаний, если источник данных и терминология у вас другие.

## Как это работает

1. `ConfluenceCrawler` обходит paged REST endpoint Confluence и собирает страницы.
2. `ContentCleaner` превращает Confluence storage HTML в обычный текст.
3. `ChunkingService` режет текст на перекрывающиеся чанки.
4. `DocumentStorageService` сохраняет страницы и чанки в SQLite.
5. `ChunkIndexingService` строит:
   - SQLite FTS5 индекс
   - embeddings через Ollama
6. `RetrievalService` ищет лучшие чанки.
7. `RagAnswerService` при необходимости строит краткий ответ только по найденным фрагментам.

## Что проект умеет

- работать локально без внешней vector DB
- использовать уже существующую SQLite базу с чанками
- выполнять hybrid retrieval: FTS shortlist + embeddings rerank
- учитывать пользовательскую терминологию через `terminology.json`
- работать без `terminology.json`, если словарь вам пока не нужен
- отдавать Swagger для ручной проверки API

## Что важно понимать

- Это retrieval-first сервис.
- Генерация ответа не заменяет retrieval и не должна использоваться без найденного контекста.
- `terminology.json` опционален.
  Если файла нет, он пустой или поврежден, приложение не падает.
  В логах будет предупреждение или ошибка, а поиск продолжит работать без терминологического расширения.

## Запуск

Требования:

- .NET 8 SDK
- локально поднятый Ollama
- доступная SQLite БД или возможность выполнить ingestion

Что нужно скачать и установить:

- Ollama: https://ollama.com/download
- embedding model `embeddinggemma:latest`: https://ollama.com/library/embeddinggemma:latest
- chat model `qwen2.5:7b`: https://ollama.com/library/qwen2.5:7b

После установки Ollama модели должны быть доступны локально под теми именами, которые указаны в секции `Ollama` в [appsettings.json](./appsettings.json).

Основные режимы:

- `dotnet run`
  Запускает API и Swagger.
- `dotnet run -- --ingest`
  Запускает crawl -> storage -> full reindex.
- `dotnet run -- --reindex`
  Перестраивает embeddings и FTS по уже сохраненным чанкам.

Swagger по умолчанию:

- `http://localhost:5057/swagger`

## Основные endpoints

- `GET /api/health`
  Возвращает состояние SQLite и число страниц/чанков/embeddings.
- `POST /api/retrieval/search`
  Возвращает лучшие найденные чанки.
- `POST /api/retrieval/answer`
  Возвращает краткий grounded answer и список использованных хитов.
- `POST /api/admin/reindex`
  Перестраивает FTS и embeddings по текущим чанкам.
- `POST /api/admin/ingest`
  Запускает полный ingestion pipeline.

## Конфигурация

Основные файлы:

- [appsettings.json](./appsettings.json)
  Базовая конфигурация приложения.
- [appsettings.example.json](./appsettings.example.json)
  Нейтральный шаблон конфигурации без host-specific значений.
- [appsettings.Development.json](./appsettings.Development.json)
  Средовые override-настройки.
- [terminology.json](./terminology.json)
  Опциональный runtime-словарь терминов.

Подробная документация:

- [docs/CONFIGURATION.md](./docs/CONFIGURATION.md)
- [docs/TERMINOLOGY.md](./docs/TERMINOLOGY.md)
- [docs/terminology.example.json](./docs/terminology.example.json)

## Что создается в runtime

- `confluence_rag.db`
  SQLite база страниц, чанков и embeddings.
- `docs2.txt`
  JSON snapshot последнего ingestion.

## Environment-specific заметки

- Текущая реализация crawler использует cookie-аутентификацию через `JSESSIONID`.
- Для абсолютных URL страниц проект опирается на Confluence metadata.
  Если в вашей среде ссылки формируются иначе, проверьте логику построения page URL отдельно.
