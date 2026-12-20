# Gesture Studio

Приложение для художественной практики по фотографиям. Windows 10/11, x64, WPF / .NET 8.

## Возможности

- Случайные референсы из выбранных папок и подпапок, в том числе сетевых.
- Таймер, свободная практика, смешанные тренировки, рисование по памяти и перерывы.
- Инструменты анализа изображения: масштаб, отражение, поворот, ч/б, сетка, размытие, постеризация и прозрачность окна.
- Папки и разметка: наследование тегов, пользовательские категории и теги, кисть, фильтры с независимыми условиями для каждой основной категории, пресеты.
- Дневник, серии дней практики, избранное, исключения и импорт/экспорт данных.

## Запуск

Распакуйте архив готовой Windows-сборки и запустите GestureStudio.exe. Установка .NET Runtime для автономной сборки не нужна.

## Сборка из исходников

На Windows установите .NET 8 SDK. Из корня репозитория в PowerShell:

    dotnet build src/GestureStudio/GestureStudio.csproj -c Release
    powershell -ExecutionPolicy Bypass -File .\build.ps1

Готовая автономная сборка и ZIP будут в папке dist. Скрипт использует NuGet для восстановления необходимых пакетов среды выполнения, если их ещё нет локально.

Для запуска встроенных проверок:

    powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test

Проверки создают отдельный временный каталог и не работают с пользовательской библиотекой.

## Данные

Настройки, разметка, история и индекс хранятся в %LOCALAPPDATA%\GestureStudio. Оригиналы изображений не копируются в приложение. Перед изменением формата данных создаётся резервная копия настроек. При переносе на другой компьютер можно воспользоваться экспортом в разделе «Настройки → Данные».

## Версии

Первая оформленная версия — 1.0. Мелкие изменения фиксируются отдельными коммитами. Номер версии в GestureStudio.csproj повышается при выпуске нового релиза.

Исходники и тесты хранятся в репозитории. Готовые большие ZIP-файлы удобно размещать в GitHub Releases. Личные данные, локальные индексы, отпечатки и фото в Git не включаются.


## MobileSAM перед первой сборкой

В src/GestureStudio/Models положите следующие файлы (в готовом ZIP всё уже есть):

- [mobile-sam-encoder.onnx](https://huggingface.co/comet3d/mobile-sam-onnx/resolve/main/mobile-sam-encoder.onnx) и [mobile-sam-decoder.onnx](https://huggingface.co/comet3d/mobile-sam-onnx/resolve/main/mobile-sam-decoder.onnx) из экспорта Comet3D. Сверьте SHA-256 по карточке модели.
- Из [Microsoft.ML.OnnxRuntime 1.20.1](https://www.nuget.org/api/v2/package/Microsoft.ML.OnnxRuntime/1.20.1) извлеките обе DLL из runtimes/win-x64/native, LICENSE и ThirdPartyNotices.txt прямо в Models.
- Из [Microsoft.ML.OnnxRuntime.Managed 1.20.1](https://www.nuget.org/api/v2/package/Microsoft.ML.OnnxRuntime.Managed/1.20.1) извлеките lib/net8.0/Microsoft.ML.OnnxRuntime.dll прямо в Models. Пакеты nupkg открываются как ZIP.
- Сохраните [лицензию MobileSAM](https://github.com/ChaoningZhang/MobileSAM/blob/master/LICENSE) как MobileSAM-LICENSE.txt с указанием авторов Zhang et al. и [экспорта Comet3D](https://huggingface.co/comet3d/mobile-sam-onnx).

В сессии палочка находится под постеризацией. Зажмите ЛКМ и ведите палочкой по объектам для выделения. Shift + ЛКМ включает лассо, Alt вычитает из выделения. Ctrl + Z отменяет весь проход. ПКМ открывает настройки выделения. Обработка на CPU локальная.
