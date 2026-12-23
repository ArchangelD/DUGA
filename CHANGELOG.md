# Changelog / Список изменений

## 2.81

This release brings together improvements developed since [2.74](https://github.com/ArchangelD/DUGA/releases/tag/v2.74).

### English

- **Cascade layout:** preserve already-open parent geometry when opening a nested branch; fit the new branch locally and prioritize its parent's direction. Improved deep-branch space and caption placement near monitor edges.
- **Hover animation:** four selectable modes (Circular, Soft zoom, Pulse, No animation), separate from unfolding. Existing reduced-motion behavior is respected.
- **Monitor backdrop:** refined physical-pixel fitting of the optional blur backdrop, including a one-pixel boundary adjustment. Physical display/compositor seams are not guaranteed to disappear.
- **Branding:** updated DUGA imagery in native app windows and supporting dialogs.
- **Icon customization:** offline Phosphor gallery with 1,512 names and 11 styles; English/Russian search, per-shortcut color choices, preview, reset to original icons, and custom icons included in layout backups. The eight built-in presets remain available.
- **One-click collapse:** right-click the center orb to fold all open shortcut or settings branches; right-click a closed orb to open settings. Shortcut context menus and one-level Back remain unchanged. The tray-hide cross is available via middle-click.

[Download installer](https://github.com/ArchangelD/DUGA/releases/download/v2.81/DUGA-Setup-2.81.exe) · [Download portable](https://github.com/ArchangelD/DUGA/releases/download/v2.81/DUGA.exe) · [Release](https://github.com/ArchangelD/DUGA/releases/tag/v2.81)

### Русский

Обновление объединяет улучшения после [2.74](https://github.com/ArchangelD/DUGA/releases/tag/v2.74).

- **Дуги:** при открытии вложенной ветки сохраняется геометрия открытых родителей; новая ветка подстраивается под место с приоритетом направления родительского луча. Улучшено расположение глубоких дуг и подписей у края монитора.
- **Наведение:** четыре режима (по кругу, мягкое увеличение, пульс, без анимации) отдельно от раскрытия. Сохранена поддержка уменьшенных анимаций Windows.
- **Фоновое размытие:** уточнены физические границы слоя монитора, включая подгонку кромки на один пиксель. Исчезновение стыков на любой аппаратной конфигурации не гарантируется.
- **Оформление:** обновлены изображения DUGA в нативных окнах и диалогах.
- **Значки:** офлайн-галерея Phosphor (1 512 названий, 11 стилей), поиск на двух языках, отдельные цвета по ярлыкам, предпросмотр и возврат исходного значка. Пользовательские значки сохраняются в резервной копии раскладки. Восемь прежних встроенных вариантов сохранены.
- **Единое сворачивание:** ПКМ по центральному шару сворачивает все открытые дуги ярлыков и настроек; ПКМ по закрытому шару открывает настройки. Контекстное меню ярлыка и «Назад» на один уровень работают по-прежнему. Средняя кнопка мыши показывает крестик скрытия в трей.

[Установщик](https://github.com/ArchangelD/DUGA/releases/download/v2.81/DUGA-Setup-2.81.exe) · [Портативная версия](https://github.com/ArchangelD/DUGA/releases/download/v2.81/DUGA.exe) · [Релиз](https://github.com/ArchangelD/DUGA/releases/tag/v2.81)

## 2.74

This release brings together improvements developed since [2.48](https://github.com/ArchangelD/DUGA/releases/tag/v2.48).

### English

- **Widgets and displays:** independent launcher widgets with their own layout and appearance, managed from the tray; monitor-relative placement.
- **Orb materials:** eight styles, improved high-DPI rendering, wallpaper-adaptive colors and five reflection patterns. Optional moving reflections work during drag and while stationary.
- **Animation:** smooth 450 ms liquid transitions between orb styles; improved unfolding for all branches, with gradual icon appearance and less repeated rendering.
- **Hover feedback:** gentle icon enlargement with a traveling light ring, including nested shortcuts and settings icons. Reduced-motion mode uses a static accent; high-DPI circular plates are smoother.
- **Icons and layout:** use larger native application icons where available; improved spacing, label collision handling, nested arc alignment and fitting near monitor edges.
- **Behavior:** optional auto-collapse after 30 seconds; hiding to the tray and restoring individual widgets; improved inactive-orb appearance without forcing always-on-top.

The **dark installer** and **portable EXE** contain the same application. Exit the running version before switching. Both are unsigned. SHA-256 checksums are provided with the release.

[Download installer](https://github.com/ArchangelD/DUGA/releases/download/v2.74/DUGA-Setup-2.74.exe) · [Download portable](https://github.com/ArchangelD/DUGA/releases/download/v2.74/DUGA.exe) · [Release](https://github.com/ArchangelD/DUGA/releases/tag/v2.74)

### Русский

Обновление объединяет улучшения, разработанные после [2.48](https://github.com/ArchangelD/DUGA/releases/tag/v2.48).

- **Виджеты и мониторы:** независимые экземпляры со своими ярлыками, оформлением и положением, управление из трея.
- **Материалы:** восемь стилей шара, улучшенное сглаживание, адаптация оттенков к обоям и пять рисунков бликов. Блики движутся при перетаскивании шара, а движение в покое включается отдельно.
- **Анимации:** жидкая трансформация между стилями за 450 мс; более равномерное раскрытие всех веток, плавное появление значков и сокращение повторной отрисовки.
- **Наведение:** деликатное увеличение значка и световой ободок с бегущим бликом, в том числе во вложенных дугах и настройках. В режиме уменьшения анимаций Windows — статичная подсветка. Улучшено сглаживание круглых подложек при высоком DPI.
- **Значки и расположение:** используются более крупные оригинальные значки приложений, если они доступны. Улучшено расположение подписей, выравнивание вложенных дуг и их размещение около края монитора.
- **Поведение:** автоматическое сворачивание через 30 секунд можно отключить; улучшены скрытие и восстановление отдельных виджетов из трея. Вид шара при потере фокуса сохраняется без обязательного режима поверх всех окон.

**Установщик и портативный EXE** содержат одно приложение. Перед обновлением закройте запущенную версию через трей. Файлы не подписаны; контрольные суммы SHA-256 приложены к релизу.

[Установщик](https://github.com/ArchangelD/DUGA/releases/download/v2.74/DUGA-Setup-2.74.exe) · [Портативная версия](https://github.com/ArchangelD/DUGA/releases/download/v2.74/DUGA.exe) · [Релиз](https://github.com/ArchangelD/DUGA/releases/tag/v2.74)

## 2.48

Dark high-DPI bilingual installer and portable package. See the [original release notes](https://github.com/ArchangelD/DUGA/releases/tag/v2.48).

Тёмный установщик с поддержкой высокого DPI и двух языков, портативная версия. См. [описание релиза](https://github.com/ArchangelD/DUGA/releases/tag/v2.48).

[MIT License](LICENSE) © 2026 Daniil Lobachev.
