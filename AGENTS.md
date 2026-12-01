# AGENTS.md — unattend-generator-ru

Генератор `autounattend.xml` (RU): вендорная библиотека Schneegans + слой
`UnattendGeneratorRu.Core` + WPF-оболочка.

## Что легко сломать

- `src\UnattendGenerator` — вендорная копия upstream (namespace
  `Schneegans.Unattend`, net10.0, `OutputType=Library`), не править.
  RU-слой — `src\UnattendGeneratorRu.Core`: `SettingsModel` (JSON) →
  `ConfigurationFactory` → `Configuration`, пресеты, импорт/экспорт
  `autounattend.xml`, `UpdateService` (GitHub Releases).
- `.sln` нет, `dotnet build` из корня папки падает: собирать csproj явно —
  `dotnet build src\UnattendGeneratorRu.Core\UnattendGeneratorRu.Core.csproj`,
  затем `src\UnattendGeneratorRu.App\UnattendGeneratorRu.App.csproj`.
- `src\UnattendGeneratorRu.App` — WPF-оболочка (страницы в `Pages\`), `tests\` —
  xunit, `docs\` — скриншоты. Публикация одного exe — команда из README,
  результат `dist\UnattendGeneratorRu.exe` (~62 МБ, в Git не входит).
- Точный импорт своих файлов держится на комментарии `<!-- UGRU:1:<base64> -->`
  в XML: формат нельзя менять без обратной совместимости. Файлы сайта
  Schneegans импортируются через URL в первом комментарии (`SiteUrlImporter`);
  прочие `autounattend.xml` разбираются только частично.
- `SiteUrlImporter` повторяет имена полей формы сайта. При добавлении новых
  возможностей сайта сначала добавить параметр в импортёр и тест, иначе
  импорт будет ругаться предупреждением или молча терять настройку.
- `SettingsValidator` дублирует ограничения upstream и отдаёт ошибки
  по-русски с номером страницы. Номера страниц должны совпадать с порядком
  пунктов `Nav` в `MainWindow.xaml`; при добавлении проверки — тест в
  `SettingsValidatorTests`.
- Поиск настраивается списком `MainViewModel.Index`: новый параметр без записи
  в индекс не найдётся.
- Тёмная тема работает только через `DynamicResource`: `StaticResource`
  замораживает кисть и не обновляется. Кастомный шаблон ComboBox не учитывает
  `DisplayMemberPath`, поэтому элементы списков переопределяют `ToString()`.
- Примеры для больших полей — в `Examples.cs`; кнопка «Вставить пример» должна
  иметь тот же `Visibility`, что и поле, иначе висит при скрытом режиме.
  Плашки `controls:Note` (`info`/`warning`/`danger`) — для предупреждений сайта.
- Upstream `UnattendGenerator.Lookup<T>` не поддерживает `StartFolder`
  (бросает `NotSupportedException`); папки «Пуска» брать из
  `Generator.StartFolders`.
- `UpdateService` сравнивает версию exe с релизами `Dastriz/unattend-generator-ru`;
  до первого релиза кнопка «Обновления» сообщает, что релизов нет.
- Исходники Core — UTF-8 с кириллицей: PowerShell 5.1 показывает кракозябры,
  файл при этом цел.
- В файле ответов могут оказаться пароли пользователя — их не пересказывать
  и не коммитить.
