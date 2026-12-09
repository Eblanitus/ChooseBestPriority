# Choose Best Priority

Продвинутая система приоритетов работ для **RimWorld 1.7**.

## Возможности
- Шкала приоритетов **1–9**
- **13 объединённых групп задач**
- Индивидуальный порядок групп и подзадач перетаскиванием
- Привязка областей к отдельным задачам
- Пресеты ролей и профили колонии
- Индикатор слепых зон и живые мини-анимации подсказок
- Переключатель **«Ванила | CBP»** для мгновенного возврата к стандартной таблице

## Метаданные
- **Версия игры:** RimWorld 1.7
- **PackageId:** `krote.choosebestpriority`
- **Автор:** Krote
- **Версия мода:** 1.0.0

## Зависимости и порядок загрузки
- Требуется **Harmony** (`brrainz.harmony`).
- Загружать **после** `Harmony` (и после других модов Work Tab, если они установлены).

## Установка
1. Скачайте репозиторий (или клонируйте его) в папку `RimWorld\Mods\ChooseBestPriority`:
   ```powershell
   git clone https://github.com/Eblanitus/ChooseBestPriority.git
   ```
2. Включите **Choose Best Priority** в списке модов в игре.

## Сборка из исходников
```powershell
dotnet build Source/ChooseBestPriority.csproj -c Release
```
При нестандартном расположении игры укажите путь через параметр:
```powershell
dotnet build Source/ChooseBestPriority.csproj -c Release -p:RimWorldDir="C:\Path\To\RimWorld"
```

## Лицензия
Распространяется под лицензией [MIT](LICENSE).
