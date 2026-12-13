# Steam Workshop Listing — Choose Best Priority

## Title
`Choose Best Priority`

## Recommended Tags
- `1.7`
- `Mod`
- `UI`
- `Quality of Life`

## Required Workshop Item
- **Harmony** (`2009463077`)

---

## BBCode Description (Ready to paste into Steam Workshop)

```bbcode
[h1]Choose Best Priority[/h1]
An advanced, clean, and responsive work priority system for [b]RimWorld 1.7[/b].

[h2]Key Features[/h2]
[list]
[*][b]1–9 Priority Scale[/b] — fine-grained control from [b]1[/b] (highest) to [b]9[/b] (lowest) and [b]0[/b] (off), with intuitive color-coded cells.
[*][b]13 Unified Work Groups[/b] — related vanilla and DLC work types are organized into a clean, collapsible tree, while all individual subtasks (WorkGivers) remain configurable.
[*][b]Modded Work Support & Source Mod Labels[/b] — automatically detects work types and subtasks added by other mods and shows [b]which mod added each job[/b] right in the list and tooltip. Especially useful in large modpacks when you have dozens of extra jobs!
[*][b]Drag-and-Drop Tie-Breaking[/b] — reorder both groups and subtasks per colonist (including Ideology slaves) to decide exact execution order when priorities are equal.
[*][b]Per-Subtask Area Bindings[/b] — assign a specific Area to an individual subtask or an entire group. This filters [i]only[/i] the task target without restricting the pawn's global movement.
[*][b]Role Presets & Copy/Paste[/b] — save custom role presets globally across saves (comes with built-in Medic & Cook presets) and copy/paste setups between colonists.
[*][b]Live Mini-Animation Tooltips[/b] — hover over any subtask to see a clear description and a live mini-animation built from real in-game sprites.
[*][b]Instant "Vanilla | CBP" Toggle[/b] — switch between Choose Best Priority and the standard 1–4 vanilla Work tab at any time without losing your CBP setup.
[/list]

[h2]Compatibility & Save Safety[/h2]
[list]
[*][b]Requires:[/b] Harmony (load Choose Best Priority after Harmony and after any other Work Tab mods).
[*][b]Safe to add mid-save:[/b] starts in Vanilla mode by default (configurable in Mod Settings) and imports your vanilla priorities when you switch to CBP mode.
[*][b]Languages:[/b] English, Russian.
[/list]

[h2]Source Code[/h2]
[url=https://github.com/Eblanitus/ChooseBestPriority]GitHub Repository[/url]

[hr][/hr]

[h1]Русское описание[/h1]
Продвинутая система приоритетов работ для [b]RimWorld 1.7[/b]:
[list]
[*]Шкала приоритетов [b]1–9[/b] (1 макс., 9 мин., 0 выкл.) с цветовой кодировкой.
[*][b]13 объединённых групп задач[/b] + автоматическая поддержка работ из других модов.
[*][b]Видно, из какого мода добавлена работа[/b] — для каждой сторонней задачи прямо в списке и в подсказке указывается название мода-источника (очень удобно при большом количестве модов).
[*]Индивидуальный порядок групп и подзадач [b]перетаскиванием[/b] для каждого поселенца (включая рабов из Ideology).
[*][b]Привязка областей[/b] к отдельным подзадачам и группам — ограничивает только цель задачи, не сковывая передвижение пешки.
[*][b]Пресеты ролей[/b] и копирование/вставка настроек между пешками.
[*][b]Живые мини-анимации[/b] в подсказках из игровых спрайтов.
[*]Переключатель [b]«Ванила | CBP»[/b] во вкладке «Работа» для мгновенного возврата к стандартной таблице 1–4.
[/list]
```

---

## Publishing Checklist (RimWorld In-Game Workshop Uploader)
1. Ensure `C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\ChooseBestPriority\` contains ONLY:
   - `About\About.xml`
   - `About\Preview.png` (< 1 MB)
   - `Assemblies\ChooseBestPriority.dll` (no `.pdb` needed)
   - `Languages\English\Keyed\ChooseBestPriority.xml`
   - `Languages\Russian\Keyed\ChooseBestPriority.xml`
2. Launch RimWorld 1.7 with Steam running and enable **Development Mode** in Options.
3. Open **Mods** → select **Choose Best Priority** → click **Upload to Steam Workshop**.
4. In Steam Workshop web page:
   - Paste the BBCode description above.
   - Add **Harmony** as a Required Item.
   - Add 3–4 in-game screenshots (main CBP window, hover tooltip with mini-animation, per-subtask Area picker, Vanilla|CBP switcher).
   - Switch visibility from Hidden/Friends-only to **Public**.
5. After first upload, RimWorld will create `About/PublishedFileId.txt` in `Mods\ChooseBestPriority\About\` — copy it back into the repo if you want future updates to go to the same Workshop item.
