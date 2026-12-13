# Choose Best Priority

![Choose Best Priority](About/Preview.png)

Advanced work priority system for **RimWorld 1.7**.

## Features
- **1–9 priority scale** (`1` highest, `9` lowest, `0` off) with clear color coding
- **13 unified work groups** that merge related vanilla/DLC work types into a clean tree, plus automatic detection of modded work types and subtasks
- **Source mod labels** — instantly see which mod added any third-party subtask right in the list and tooltip (especially handy in large modpacks)
- **Drag-and-drop ordering** for both groups and individual subtasks per colonist (including Ideology slaves)
- **Per-subtask and per-group Area bindings** — restrict where a specific task is performed without globally restricting pawn movement
- **Role presets** (built-in Medic & Cook + custom user presets saved across colonies) and **Copy / Paste** between pawns
- **Live mini-animation tooltips** rendered from real in-game sprites
- **Instant "Vanilla | CBP" switcher** right in the Work tab — return to the vanilla 1–4 table anytime while preserving CBP settings
- **Localization:** English & Russian (`Languages/English`, `Languages/Russian`)

## Metadata
- **RimWorld version:** 1.7
- **PackageId:** `krote.choosebestpriority`
- **Author:** Krote
- **Version:** 1.0.0

## Dependencies & Load Order
- Requires **Harmony** (`brrainz.harmony`).
- Load **after** `Harmony` (and after other Work Tab mods if installed).
- Safe to add to an existing save (imports your current vanilla priorities when CBP mode is enabled).

## Build from Source
```powershell
dotnet build Source/ChooseBestPriority.csproj -c Release
```
If RimWorld is installed in a custom location:
```powershell
dotnet build Source/ChooseBestPriority.csproj -c Release -p:RimWorldDir="C:\Path\To\RimWorld"
```

## License
Distributed under the [MIT](LICENSE) license.

---

## Русский

Продвинутая система приоритетов работ для **RimWorld 1.7**:
- Шкала приоритетов **1–9** (`1` макс., `9` мин., `0` выкл.)
- **13 объединённых групп задач** + автоматическая поддержка работ из сторонних модов
- **Источник мода для каждой сторонней работы** — прямо в списке и в подсказке видно, из какого именно мода добавлена задача (особенно полезно в больших сборках модов)
- Индивидуальный порядок групп и подзадач **перетаскиванием** для каждого поселенца (включая рабов из Ideology)
- **Привязка областей** к отдельным подзадачам и целым группам (ограничивает только цель задачи, а не передвижение пешки)
- **Пресеты ролей** и копирование/вставка настроек между пешками
- **Живые мини-анимации** в подсказках, собранные из реальных спрайтов игры
- Переключатель **«Ванила | CBP»** в шапке вкладки «Работа» для мгновенного возврата к стандартной таблице 1–4
- Полная локализация на **английский** и **русский** языки

### Лицензия
Распространяется под лицензией [MIT](LICENSE).
