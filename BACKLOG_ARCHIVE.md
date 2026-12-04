# Выполненные пункты бэклога SourceGit

## 1. Закрытие окон по Esc

**Выполнено.** Закрытие по `Esc` включено в окнах Compare, Blame, истории файла и папки, деталей коммита, сравнения ревизий и сравнения подмодулей.

Базовое окно `ChromelessWindow` уже обрабатывает `Esc`, если включён `CloseOnESC`. В окне настроек этот флаг включён. Встроенные диалоги обрабатываются отдельно. `Launcher` вызывает `CancelPopup`, который оставляет диалог открытым во время выполнения операции.

Исходники — [ChromelessWindow.cs](src/Views/ChromelessWindow.cs#L106), [Preferences.axaml.cs](src/Views/Preferences.axaml.cs#L136), [Launcher.axaml.cs](src/Views/Launcher.axaml.cs#L297), [LauncherPage.cs](src/ViewModels/LauncherPage.cs#L108).

## 6. Открытие окна Local Changes по Ctrl+Space

**Выполнено.** В Dashboard сочетание `Ctrl+Space` открывает окно Local Changes.
