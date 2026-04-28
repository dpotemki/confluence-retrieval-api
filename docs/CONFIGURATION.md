# Configuration

Этот документ описывает, что означает каждая секция конфигурации и как ее заполнять.

Ключевая идея:

- `appsettings.json` хранит базовую конфигурацию
- `appsettings.example.json` показывает нейтральный шаблон без привязки к конкретной среде
- `appsettings.Development.json` или другой environment-specific override может переопределять значения
- `terminology.json` живет отдельно, потому что это предметный словарь, а не инфраструктурный конфиг

Основные файлы:

- [appsettings.json](../appsettings.json)
- [appsettings.example.json](../appsettings.example.json)
- [appsettings.Development.json](../appsettings.Development.json)
- [terminology.json](../terminology.json)

## Быстрый ориентир

Что обязательно для первого запуска:

- `ConfluenceCrawler` если вы планируете ingestion из Confluence
- `Ollama`
- `ConnectionStrings`

Что влияет в основном на качество, а не на работоспособность:

- `Chunking`
- `Retrieval`
- `RagAnswer`
- `terminology.json`

## ConfluenceCrawler

Секция:

```json
"ConfluenceCrawler": {
  "InitialUrl": "https://<your-confluence-host>/rest/api/space/<SPACE_KEY>/content/page?depth=all&start=0&limit=50&expand=space,body.storage,version,history,ancestors",
  "JSessionId": "<your-session-id>"
}
```

Назначение:

- управляет загрузкой страниц из Confluence

Поля:

| Поле | Что делает | Как заполнять | Если значение неверное |
|---|---|---|---|
| `InitialUrl` | первая страница paged REST запроса | укажите endpoint, который возвращает список страниц и поддерживает пагинацию | ingestion не сможет стартовать или соберет не те страницы |
| `JSessionId` | cookie для доступа к Confluence | укажите актуальный session id для вашей среды | Confluence вернет ошибку авторизации |

Что должен уметь `InitialUrl`:

- возвращать paged JSON c `results`
- возвращать `_links.next` или абсолютный `next`, если страниц больше одной
- для каждой страницы отдавать как минимум:
  - `id`
  - `title`
  - `space.key`
  - `version.number`
  - `version.when`
  - `ancestors[].title`
  - `body.storage.value`
  - `_links.webui`

Практическая заметка:

- если вы используете другой Confluence endpoint, например CQL, это нормально, но контракт страницы все равно должен содержать поля, перечисленные выше

Что реально ломается:

- только ingestion
- уже сохраненная SQLite база и retrieval API при этом могут продолжать работать

## Chunking

Секция:

```json
"Chunking": {
  "MaxChunkSize": 2000,
  "Overlap": 300,
  "MinChunkSize": 200
}
```

Назначение:

- управляет тем, как очищенный текст режется на чанки перед индексацией

Поля:

| Поле | Что делает | Практический эффект |
|---|---|---|
| `MaxChunkSize` | максимальная длина одного чанка | слишком маленькое значение раздробит контекст, слишком большое усложнит retrieval и answer |
| `Overlap` | длина перекрытия между соседними чанками | помогает не терять смысл на границе чанков |
| `MinChunkSize` | если последний chunk слишком короткий, он будет слит с предыдущим | уменьшает количество шумовых коротких чанков |

Безопасные правила:

- `MaxChunkSize > 0`
- `Overlap >= 0`
- `MinChunkSize >= 0`
- `Overlap` обычно имеет смысл делать меньше `MaxChunkSize`
- `MinChunkSize` обычно имеет смысл делать меньше `MaxChunkSize`

Что произойдет при плохих значениях:

- проект, скорее всего, не упадет
- качество retrieval может сильно просесть

## Ollama

Секция:

```json
"Ollama": {
  "BaseUrl": "http://localhost:11434",
  "EmbeddingModel": "embedding-model-name",
  "ChatModel": "chat-model-name"
}
```

Назначение:

- задает локальный runtime моделей

Поля:

| Поле | Что делает | Как заполнять |
|---|---|---|
| `BaseUrl` | URL локального Ollama | обычно это локальный адрес вашего Ollama instance |
| `EmbeddingModel` | модель для embeddings | укажите модель, которая используется только для векторизации |
| `ChatModel` | модель для answer generation | укажите модель, которая будет отвечать по найденному контексту |

Что реально ломается:

- при неверном `BaseUrl` или названии модели indexing/answer не смогут обратиться к Ollama

## Retrieval

Секция:

```json
"Retrieval": {
  "DefaultTake": 8,
  "MaxTake": 20,
  "HybridCandidateCount": 30,
  "EmbeddingBatchSize": 16,
  "SnippetLength": 320,
  "MaxHitsPerPage": 2,
  "SemanticWeight": 0.55,
  "FtsWeight": 0.25,
  "TitleCoverageBoost": 0.14,
  "ContextCoverageBoost": 0.10,
  "ContentCoverageBoost": 0.06,
  "StrongTerminologyWeight": 0.18,
  "RelatedTerminologyWeight": 0.06,
  "ExactPhraseBoost": 0.08,
  "AllTermsMatchBoost": 0.05,
  "FtsPhraseMatchBoost": 0.05,
  "MinCombinedScore": 0.10,
  "AutoIndexOnStartup": true
}
```

Назначение:

- управляет качеством поиска и поведением индекса

Важный принцип:

- веса здесь относительные
- им не обязательно суммироваться в `1.0`
- они влияют на ranking, а не на формат ответа

Поля:

| Поле | Что делает | Если увеличить | Риск |
|---|---|---|---|
| `DefaultTake` | число результатов по умолчанию | API чаще будет возвращать больше хитов | может вырасти шум |
| `MaxTake` | жесткий верхний предел для `take` | можно запросить больше хитов | слишком большие значения ухудшают answer-контекст |
| `HybridCandidateCount` | размер shortlist из FTS перед rerank | rerank увидит больше кандидатов | медленнее поиск |
| `EmbeddingBatchSize` | размер batch для построения embeddings | быстрее индексация при достаточном ресурсе | слишком большой batch может перегрузить Ollama |
| `SnippetLength` | длина `snippet` в ответе | snippet будет информативнее | ответы становятся тяжелее |
| `MaxHitsPerPage` | ограничение одинаковых страниц в топе | выше шанс увидеть соседние chunk'и одной страницы | меньше page diversity |
| `SemanticWeight` | вклад embeddings score | поиск сильнее опирается на смысл | может вытащить семантически близкий, но менее точный chunk |
| `FtsWeight` | вклад FTS score | поиск сильнее опирается на точные слова | может стать хуже на синонимах и жаргоне |
| `TitleCoverageBoost` | boost за совпадения в title | title будет сильнее влиять на ranking | можно переоценить названия-справочники |
| `ContextCoverageBoost` | boost за совпадения в ancestry/context | выше приоритет структурно подходящих страниц | можно переоценить path |
| `ContentCoverageBoost` | boost за совпадения в content | текст страницы сильнее влияет на итоговый score | обычно безопасно |
| `StrongTerminologyWeight` | вес точных alias/canonical совпадений | терминологический словарь влияет сильнее | слишком высокий вес может переобучить поиск на словарь |
| `RelatedTerminologyWeight` | вес связанных, но не идентичных терминов | поиск сильнее учитывает модели/семейства/смежные сущности | при завышении появится шум |
| `ExactPhraseBoost` | boost за точное совпадение фразы | точные формулировки поднимаются выше | может переоценить шаблонные вхождения |
| `AllTermsMatchBoost` | boost если нашлись все terms | документы с полным совпадением токенов поднимаются выше | может штрафовать полезные частичные совпадения |
| `FtsPhraseMatchBoost` | дополнительный boost за phrase match из FTS | точные phrase hits поднимаются выше | обычно безопасно |
| `MinCombinedScore` | минимальный score для попадания в выдачу | выдача становится строже | при слишком высоком значении можно получать пустой результат |
| `AutoIndexOnStartup` | при старте API проверяет консистентность индексов и при необходимости перестраивает их | меньше ручной эксплуатации | первый старт может быть тяжелее |

Что реально ломается:

- обычно ничего не падает
- при плохом тюнинге retrieval просто начинает искать хуже

## RagAnswer

Секция:

```json
"RagAnswer": {
  "MaxPromptHits": 3,
  "SystemPrompt": "Your system prompt here",
  "QuestionLabel": "Вопрос",
  "FragmentsLabel": "Фрагменты",
  "TitleLabel": "Title",
  "UrlLabel": "Url",
  "MetadataLabel": "Metadata",
  "ContextLabel": "Context",
  "SnippetLabel": "Snippet",
  "PromptFooterInstruction": "Сделай краткий ответ только по этим фрагментам."
}
```

Назначение:

- управляет тем, как строится prompt для chat-модели

Важно:

- эта секция не меняет retrieval
- она влияет только на answer-stage поверх уже найденных хитов

Поля:

| Поле | Что делает | Практический эффект |
|---|---|---|
| `MaxPromptHits` | сколько найденных хитов попадет в prompt | слишком большое значение ухудшает answer из-за шума |
| `SystemPrompt` | системная инструкция для chat-модели | главный рычаг поведения answer |
| `QuestionLabel` | подпись перед вопросом в prompt | косметика |
| `FragmentsLabel` | подпись перед блоком источников | косметика |
| `TitleLabel` | подпись поля title | косметика |
| `UrlLabel` | подпись поля url | косметика |
| `MetadataLabel` | подпись поля metadata | косметика |
| `ContextLabel` | подпись поля context | косметика |
| `SnippetLabel` | подпись поля snippet | косметика |
| `PromptFooterInstruction` | финальная инструкция к prompt | влияет на формат и сжатость ответа |

Что реально ломается:

- при плохом `SystemPrompt` answer может стать хуже
- retrieval и search endpoint при этом не ломаются

## ConnectionStrings

Секция:

```json
"ConnectionStrings": {
  "Sqlite": "Data Source=confluence_rag.db"
}
```

Назначение:

- задает путь к SQLite базе

Если значение неверное:

- API либо создаст базу не там, где вы ожидали
- либо не сможет открыть файл

## terminology.json

Этот файл не относится к `appsettings.json`, но влияет на качество retrieval.

См. отдельный документ:

- [TERMINOLOGY.md](./TERMINOLOGY.md)

Коротко:

- файл опционален
- если файла нет, он пустой или JSON поврежден, приложение не падает
- просто отключается terminology expansion layer
