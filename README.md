# Генератор autounattend.xml — русская версия

Настольное приложение для Windows, которое собирает файл `autounattend.xml` —
ответы для автоматической установки Windows 10 и 11. Русский интерфейс,
работает без интернета, результат — обычный XML, который кладётся в корень
установочной флешки.

![Главное окно](docs/screenshot-main.png)

## Возможности

- Язык, регион, до трёх раскладок клавиатуры.
- Локальные учётные записи и автоматический вход.
- Имя компьютера, часовой пояс, блокировка, срок действия пароля, аудит процессов.
- Wi-Fi (открытая сеть, WPA2/WPA3, готовый XML-профиль) и AppLocker.
- Выбор редакции Windows, ключ, обход проверки TPM/Secure Boot/RAM.
- Автоматическая разметка диска (GPT/MBR, раздел восстановления, размеры),
  выбор образа по редакции, номеру или имени, файл подкачки.
- Оптимизация системы: UAC, SmartScreen, Windows Update, телеметрия,
  гибернация, быстрый запуск и другие параметры.
- Проводник, панель задач, меню «Пуск», эффекты, значки рабочего стола.
- Обои, экран блокировки, тёмная/светлая тема, акцентный цвет.
- Скрипты после установки, гостевые дополнения VirtualBox/VMware/VirtIO/Parallels.
- Пресеты: «Русская Windows 11», «Как на сайте», «Один локальный администратор»,
  «Минимальный вывод».

![Учётные записи](docs/screenshot-accounts.png)

## Как это работает

Генерация XML и импорт чужих файлов опираются на открытую библиотеку
[Schneegans.Unattend](https://github.com/cschneegans/unattend-generator)
(лицензия MIT). Исходники библиотеки лежат в `src\UnattendGenerator` в виде
вендорной копии — это позволяет собирать приложение без интернета.

Русский слой — `src\UnattendGeneratorRu.Core`:

- `SettingsModel` — все настройки в плоской модели;
- `ConfigurationFactory` — модель → `Configuration` библиотеки;
- `UnattendXmlService` — генерация XML и импорт;
- `UpdateService` — проверка обновлений;
- `Presets`, `Catalog`, `SettingsInitializer` — пресеты и справочники.

Приложение дописывает в XML комментарий `<!-- UGRU:1:<base64> -->` со снимком
настроек. Благодаря этому собственные файлы импортируются без потерь.

## Требования

- Windows 10/11 x64.
- Для сборки — .NET SDK 10 (`dotnet --version` → 10.x).
- Готовый `dist\UnattendGeneratorRu.exe` ничего не требует: среда выполнения
  включена в файл (~62 МБ).

## Сборка и запуск

Скриптов и решения (`.sln`) нет, проект собирается указанием csproj:

```powershell
cd D:\Repository\Tools\unattend-generator-ru

# сборка
dotnet build src\UnattendGeneratorRu.Core\UnattendGeneratorRu.Core.csproj
dotnet build src\UnattendGeneratorRu.App\UnattendGeneratorRu.App.csproj

# запуск из исходников
dotnet run --project src\UnattendGeneratorRu.App\UnattendGeneratorRu.App.csproj
```

Публикация одного exe:

```powershell
dotnet publish src\UnattendGeneratorRu.App\UnattendGeneratorRu.App.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false `
  -o dist
```

Результат: `dist\UnattendGeneratorRu.exe`.

Тесты:

```powershell
dotnet test tests\UnattendGeneratorRu.Tests\UnattendGeneratorRu.Tests.csproj
```

## Использование

1. Запустите `UnattendGeneratorRu.exe`.
2. Выберите пресет и нажмите «Применить» — или настройте разделы вручную.
3. Нажмите «Сохранить XML…» и сохраните файл как `autounattend.xml`.
4. Скопируйте `autounattend.xml` в **корень** установочной флешки (рядом с
   папками `sources`, `boot`).
5. Загрузитесь с флешки. Windows подхватит ответы автоматически.

Важно: разметка диска удаляет все данные на выбранном диске. Проверяйте
номер диска и параметры разделов перед установкой.

Файл `autounattend.xml` содержит учётные данные (пароли в открытом или
закодированном Base64 виде) и снимок настроек в комментарии. Храните его как
секретный документ и не выкладывайте в открытый доступ.

### Импорт

- Файл, созданный этой программой, восстанавливает все настройки (комментарий
  `UGRU` внутри XML).
- Чужой `autounattend.xml` (в том числе с сайта Schneegans) разбирается
  частично: язык и раскладки, имя компьютера, часовой пояс, локальные учётные
  записи, автовход, ключ, параметры OOBE. Об остальном приложение предупреждает,
  а настройки сбрасываются к значениям по умолчанию.

## Обновления

Кнопка «Обновления» в шапке:

1. Проверяет последний релиз репозитория `Dastriz/unattend-generator-ru`
   через GitHub API.
2. Одновременно проверяет последний коммит библиотеки
   `cschneegans/unattend-generator` и сообщает, появились ли там изменения.
3. Если доступна новая версия, скачивает `.exe` из ассета релиза, запускает
   замену файла после выхода и перезапускает приложение.

Обновление работает только для опубликованного exe (не для `dotnet run`).

### Как выпустить релиз

1. Поднимите версию в `src\UnattendGeneratorRu.App\UnattendGeneratorRu.App.csproj`
   (`Version`, `AssemblyVersion`, `FileVersion`, `InformationalVersion`).
2. Соберите и опубликуйте exe (команда выше).
3. Создайте GitHub Release с тегом `vX.Y.Z` и приложите
   `dist\UnattendGeneratorRu.exe` как ассет.
4. Проверьте обновление из предыдущей версии.

Пока релизов нет, кнопка сообщает: «Релизы ещё не опубликованы».

### Как перенести новые возможности из upstream

1. Скачайте свежую версию `cschneegans/unattend-generator` (ветка `master`).
2. Замените содержимое `src\UnattendGenerator` (кроме `UnattendGenerator.csproj`,
   если менялся набор ресурсов).
3. Обновите `BundledUpstreamCommit` в `src\UnattendGeneratorRu.Core\UpdateService.cs`.
4. Добавьте новые поля в `SettingsModel`, `ConfigurationFactory` и разделы UI.
5. Прогоните `dotnet test` и соберите exe.

## Установка, переустановка и откат

Приложение портативное и не пишет в реестр.

- **Установка:** скопируйте `UnattendGeneratorRu.exe` в любую папку и запустите.
- **Переустановка/обновление:** замените exe новой версией. Настройки хранятся
  в ваших XML-файлах, поэтому ничего не теряется.
- **Откат:** скачайте exe предыдущей версии со страницы релизов и замените
  текущий файл. Если приложение не запускается после обновления, удалите exe
  и возьмите файл из `dist` или из архива предыдущего релиза.
- **Сброс настроек:** выберите пресет «Русская Windows 11» и нажмите
  «Применить».

Бэкап перед экспериментами — это сохранённый `autounattend.xml`; повторный
импорт вернёт все параметры.

## Структура

```
src\UnattendGenerator\        вендорная библиотека Schneegans (MIT)
src\UnattendGeneratorRu.Core\ модель, пресеты, генерация, импорт, обновления
src\UnattendGeneratorRu.App\  WPF-интерфейс
tests\UnattendGeneratorRu.Tests\
tools\                        служебные скрипты (иконка, скриншоты)
docs\                         скриншоты
dist\                         опубликованный exe (в Git не входит)
```

## Ограничения

- Импорт чужих файлов частичный: полный парсер XML→настройки в библиотеке
  отсутствует, поэтому для своих файлов используется снимок модели.
- Проверка обновлений требует интернет и наличия релиза на GitHub.
- Автоматическая разметка диска рассчитана на чистую установку: все разделы
  на выбранном диске будут удалены.

## Лицензии

- Приложение и русский слой — MIT, автор Dastriz.
- Библиотека `Schneegans.Unattend` — MIT, © Christoph Schneegans.
  Текст лицензии: `src\UnattendGenerator\LICENSE.txt`.
- Сторонние уведомления: `THIRD-PARTY-NOTICES.md`.
