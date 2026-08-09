# Сводка исправлений для научного руководителя

## Краткий итог

Статья и прототип приведены к одной проверяемой формулировке результата:
**редакторское ядро подготовки заготовки цифрового двойника сборочного
объекта**. Работа больше не выдает машинное время за экономию труда, не
называет автоматически построенную цепочку технологическим планом и не
обобщает один дрон на произвольные транспортные объекты. Математическая модель
разводит экземпляры, типы, соединения, ошибки и ручные правила; для дрона
зафиксированы 258 допустимых экземпляров, 48 типов и 47 ребер цепочки.

В Unity введен единый контракт `BuildDraft`, preflight с блокирующими и
предупреждающими ошибками, устойчивые идентификаторы, детерминированный
manifest, проверка графа и отдельные editor/runtime/benchmark/test assembly.
Повторная проверка в Unity 6000.3.9f1 дала **18/18 EditMode-тестов**, а строгая
StandaloneWindows64-сборка завершилась с **0 ошибками и 0 предупреждениями**.

## Замечание → исправление → подтверждение

| Исходное замечание / задача | Что изменено | Раздел локальной статьи | Код или тест | Результат |
|---|---|---|---|---|
| A-01: смешаны экземпляры, типы и операции; недоказанные 66,1% и 2,95× | Введены `n,t,c_b,c_i,a,e,r,v`; автоматическая цепочка имеет `a=t-1`; модель трудоемкости оставлена условной | §2.1 и §2.5 | [проверка цепочки](../unity/Assets/DigitalTwinBuilder/Core/Scripts/Assembly/GraphSystem/AssemblyGraph.cs#L100) | Для дрона `n=258`, `t=48`, `a=47`; проценты и ускорение удалены |
| A-02: неполная формализация алгоритма, неясные `R/V` | Добавлены пред-/постусловия, severity, ID, сохранность экземпляров, типовая совместимость, ацикличность, достижимость, сериализация и политика повтора; `R,V` оставлены эксперту | Algorithm 1 | [единый сервис](../unity/Assets/DigitalTwinBuilder/Core/Scripts/Assembly/CreatorAssembly/Editor/AssemblyGenerationService.cs#L73) | Автоматический выход формально ограничен `S0=<D,C,A0>` |
| A-03: claims шире доказательств | Терминология сужена до editor-authoring слоя; физическая синхронизация, качество готовой сцены, трудовая эффективность и переносимость не заявляются | введение, обсуждение, заключение | [README: scope](../README.md) | Claims соответствуют single-case benchmark |
| A-04: слабое сравнение и размытая новизна | Добавлено прямое сравнение INTERVALES, AssemblifyVR, ARAIAG, AssembleIt; Articulate-Anything обновлен до ICLR 2025 | §1.1 и табл. 1 | — | Новизна сформулирована как детерминированная структуризация Unity-сцены с диагностикой отказов |
| A-05/A-06: воспроизводимость, ссылки и верстка | Описаны фактическая доступность и права; исходный FBX не публикуется; библиография и термины выровнены | §2.6, доступность | [протокол](reproducibility.md), [manifest](input-data-manifest.csv) | Tectonic: 15 страниц, без undefined references и layout warnings; визуально проверены все страницы |
| U-01/U-03: разрозненная генерация и недетерминированный повтор | `BuildDraft(request) → result`, политики replace/stop, сериализованный путь коннекторов и manifest | — | [AssemblyGenerationService](../unity/Assets/DigitalTwinBuilder/Core/Scripts/Assembly/CreatorAssembly/Editor/AssemblyGenerationService.cs#L73), [AssemblyGraph](../unity/Assets/DigitalTwinBuilder/Core/Scripts/Assembly/GraphSystem/AssemblyGraph.cs#L51) | Два запуска проверены тестом на одинаковый manifest |
| U-02/U-05: Editor попадает в runtime; слабая проверка графа | Созданы отдельные asmdef; runtime не ссылается на `UnityEditor`; проверяются узлы, ребра, ссылки, сохранность экземпляров, циклы и достижимость | — | [runtime asmdef](../unity/Assets/DigitalTwinBuilder/Core/DigitalTwinBuilder.Runtime.asmdef), [тесты pipeline](../unity/Assets/DigitalTwinBuilder/Tests/Editor/AssemblyStructureAnalyzerTests.cs#L254) | Runtime-тест пройден; Windows player build успешен |
| U-04/U-08/U-09: некорректный вход проходит дальше, слабый UI, опечатки | Invalid mesh/renderer/skinned/LOD блокируются до группировки; окно показывает стратегию, preflight, counts, ошибки и выход; имена нормализованы с migration aliases | — | [анализатор](../unity/Assets/DigitalTwinBuilder/Core/Scripts/Assembly/Analysis/Editor/AssemblyStructureAnalyzer.cs#L92), [окно](../unity/Assets/DigitalTwinBuilder/Core/Scripts/Assembly/CreatorAssembly/Editor/Window/DigitalTwinBuilderWindow.cs#L16) | Некорректные элементы не получают тип/prefab; legacy-сериализация сохранена |
| U-06/U-07: смешаны analysis и end-to-end; нет raw | Реализованы отдельные измерения; сохраняются все 50 запусков, assignments, seed, версии и ошибки; Python повторно считает CI/F1/ARI | §2.6 и §3 | [benchmark](../unity/Assets/DigitalTwinBuilder/Benchmarks/Editor/ReproducibleBenchmarks.cs), [пересчет](../scripts/analyze-results.py) | 1500 drone analysis timings, 300 scaling timings, 7740 assignments и 50 public E2E timings сохранены |
| R-01–R-06: проект не готов к публичному клону | Подготовлены `unity/docs/scripts/results`, MIT, notices, pinned dependencies, README, PowerShell-команды, CFF, synthetic fixture и checksums | — | [README](../README.md), [лицензии](../THIRD_PARTY_NOTICES.md), [raw](../results/raw), [derived](../results/derived) | В публичном дереве нет статьи, дрона, комнаты, QuickOutline и неподтвержденных FBX/PSD |

## Подтвержденные результаты benchmark

- Combined на шести сценариях дрона: средний pairwise F1 `0,99995`, минимум
  `0,99967`, средний ARI `0,99993`; медиана шести сценарных медиан `5,300 мс`.
- Baseline Combined: `48` групп, F1/ARI `1`, медиана `5,321 мс`, 95% bootstrap
  CI `[5,274; 5,378] мс`.
- Масштабирование: `19,9087 мкс` на кандидата, `R²=0,9993905` на префиксах
  того же дрона. Это наблюдаемая зависимость, не доказательство общей
  асимптотики.
- Публичный fixture: `6` экземпляров, `3` типа, F1/ARI `1`; analysis median
  `119,9 мкс`; end-to-end `50/50` успешных запусков, median `780,6865 мс`,
  3 узла и 2 ребра.
- Положение и кватернионная ориентация маркеров: измеримая ошибка `0`; максимум
  абсолютной ошибки `lossyScale` — `4,5776·10⁻⁵`.

Машиночитаемый источник: [benchmark-summary.json](../results/derived/benchmark-summary.json).

## Проверка реализации

- [EditMode-отчет](../results/test-reports/editmode-tests.md): 18 passed, 0
  failed, 0 skipped, 3,8000788 с; MCP job
  `c4b2596ec1364f45a065a4d40a878c81`. Параллельный clean-tree CLI-запуск не
  стартовал из-за блокировки Unity Licensing Client открытым Editor; перед
  CLI-проверкой из клона Editor необходимо закрыть.
- [StandaloneWindows64-отчет](../results/test-reports/standalone-build.md):
  succeeded, 26,7357378 с, 0 ошибок, 0 предупреждений; MCP job
  `build-fb12b28339`.
- [Raw-данные](../results/raw) и [производные таблицы](../results/derived)
  разделены; опубликованные агрегаты повторно получены скриптом без ручного
  переноса чисел.
- Статья хранится только локально и намеренно исключена из публичного Git;
  семантический diff относительно рассмотренной версии представлен таблицей
  выше.

## Сознательно оставленные ограничения

- Один дрон не дает вывода о переносимости на другие классы изделий.
- Эталонное разбиение операционно задано до искажений и не является независимой
  экспертной разметкой инженерной семантики.
- Автоматический граф — редактируемая цепочная заготовка, а не доказанный
  технологический assembly plan.
- Не измерены активное человеко-время, качество готовой сцены и стоимость
  исправлений; модель трудоемкости остается гипотезой.
- Нет физической телеметрии, двусторонней синхронизации, ISO 23247-интеграции,
  multi-product датасета и пользовательского исследования.
- Точный FBX дрона и legacy-текстуры не распространяются; эксперимент по дрону
  нельзя назвать полностью независимо воспроизводимым.

## Публикация

Публичный репозиторий: [IvanT771/DigitalTwinBuilder](https://github.com/IvanT771/DigitalTwinBuilder).
История изменений доступна на странице [commits](https://github.com/IvanT771/DigitalTwinBuilder/commits/main),
а архивные версии после публикации --- на странице [releases](https://github.com/IvanT771/DigitalTwinBuilder/releases).
