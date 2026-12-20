param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $project = Join-Path $PSScriptRoot 'src\GestureStudio\GestureStudio.csproj'
    [xml]$xml = Get-Content -LiteralPath $project
    $version = $xml.Project.PropertyGroup.Version
    if ($version -match '^(\d+\.\d+)\.0$') { $version = $Matches[1] }
    $dist = Join-Path $PSScriptRoot 'dist'
    $publish = Join-Path $dist 'win-x64'
    New-Item -ItemType Directory -Force $publish | Out-Null
    $buildNumber = [DateTime]::UtcNow.ToString("yyyyMMddHHmmss")
    dotnet publish -p:BuildNumber=$buildNumber -p:UseSharedCompilation=false $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -p:PublishTrimmed=false -o $publish
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
    $exe = Join-Path $publish 'GestureStudio.exe'
    if ($Test) {
        $testDir = Join-Path $dist ('test-' + [guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Force $testDir | Out-Null
        $process = Start-Process -FilePath $exe -ArgumentList '--test' -WorkingDirectory $testDir -WindowStyle Hidden -PassThru
        if (!$process.WaitForExit(60000)) { throw 'Tests timed out.' }
        $result = Get-Content -LiteralPath (Join-Path $testDir 'result.txt') -Raw
        Write-Host $result
        if ($process.ExitCode -ne 0 -or !$result.StartsWith('PASS')) { throw 'Tests failed.' }
        # Also test startup without the artificial synchronization context of --test.
        $startup = Start-Process -FilePath $exe -ArgumentList '--startup-test' -WorkingDirectory $testDir -WindowStyle Hidden -PassThru
        if (!$startup.WaitForExit(30000)) { throw 'Startup test timed out.' }
        if ($startup.ExitCode -ne 0) { throw 'Startup test failed.' }
        $status = Get-Content -LiteralPath (Join-Path $testDir 'startup-result.txt') -Raw
        Write-Host $status
        if (!$status.StartsWith('Visible=True Loaded=True Busy=0')) { throw 'Startup did not finish.' }
    }
    $archive = Join-Path $dist "GestureStudio-$version-win-x64.zip"
    $files = @($exe, "$publish\onnxruntime.dll", "$publish\onnxruntime_providers_shared.dll")
    foreach ($notice in @('LICENSE','ThirdPartyNotices.txt','MobileSAM-LICENSE.txt')) {
        Copy-Item "$PSScriptRoot\src\GestureStudio\Models\$notice" "$publish\$notice" -Force
        $files += "$publish\$notice"
    }
    Compress-Archive -LiteralPath $files -DestinationPath $archive -Force -CompressionLevel NoCompression
    Set-Content -LiteralPath (Join-Path $dist "build-number.txt") -Value $buildNumber -Encoding ascii
    Write-Host "Built $archive (build-$buildNumber)"
} finally { Pop-Location }

