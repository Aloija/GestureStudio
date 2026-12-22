# Сборка Gesture Studio

## MobileSAM перед первой сборкой

В src/GestureStudio/Models положите следующие файлы (в готовом ZIP всё уже есть):

- [mobile-sam-encoder.onnx](https://huggingface.co/comet3d/mobile-sam-onnx/resolve/main/mobile-sam-encoder.onnx) и [mobile-sam-decoder.onnx](https://huggingface.co/comet3d/mobile-sam-onnx/resolve/main/mobile-sam-decoder.onnx) из экспорта Comet3D. Сверьте SHA-256 по карточке модели.
- Из [Microsoft.ML.OnnxRuntime 1.20.1](https://www.nuget.org/api/v2/package/Microsoft.ML.OnnxRuntime/1.20.1) извлеките обе DLL из runtimes/win-x64/native, LICENSE и ThirdPartyNotices.txt прямо в Models.
- Из [Microsoft.ML.OnnxRuntime.Managed 1.20.1](https://www.nuget.org/api/v2/package/Microsoft.ML.OnnxRuntime.Managed/1.20.1) извлеките lib/net8.0/Microsoft.ML.OnnxRuntime.dll прямо в Models. Пакеты nupkg открываются как ZIP.
- Сохраните [лицензию MobileSAM](https://github.com/ChaoningZhang/MobileSAM/blob/master/LICENSE) как MobileSAM-LICENSE.txt с указанием авторов Zhang et al. и [экспорта Comet3D](https://huggingface.co/comet3d/mobile-sam-onnx).

## Сборка из исходников

На Windows установите .NET 8 SDK. Из корня репозитория в PowerShell:

    dotnet build src/GestureStudio/GestureStudio.csproj -c Release
    powershell -ExecutionPolicy Bypass -File .\build.ps1

Готовая автономная сборка и ZIP будут в папке dist. Скрипт использует NuGet для восстановления необходимых пакетов среды выполнения, если их ещё нет локально.

Для запуска встроенных проверок:

    powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test

Проверки создают отдельный временный каталог и не работают с пользовательской библиотекой.

## Публикация обновления

После успешного запуска `build.ps1 -Test` опубликуйте ZIP из `dist` как обычный выпуск GitHub Releases. Используйте тег `build-<номер>`, где номер берётся из `dist/build-number.txt` той же сборки. Для переходного выпуска 1.1.0 загрузите ZIP под именем GestureStudio-1.0-win-x64.zip для совместимости с резервной проверкой версии 1.0. Далее используйте полную версию в имени ZIP. Не заменяйте архив в уже опубликованном выпуске. Приложение сравнивает номера сборок последнего стабильного выпуска и установленной копии.

Пример для версии 1.1.1 с настроенным GitHub CLI

    $number = (Get-Content .\dist\build-number.txt -Raw).Trim()
    gh release create "build-$number" .\dist\GestureStudio-1.1.1-win-x64.zip --target (git rev-parse HEAD) --title "Gesture Studio 1.1.1 · $number" --notes "Описание изменений на русском языке"
