<#
.SYNOPSIS
출시 후보를 한 번에 점검합니다. Unity 검사는 실제 프로젝트가 아닌 복사본에서 실행합니다.
.EXAMPLE
pwsh -NoProfile -File ./tools/Check-Release.ps1 -Project ./artifacts/verify-7.0/UnityProject
pwsh -NoProfile -File ./tools/Check-Release.ps1 -Apk ./artifacts/release/rune.aab
#>
param(
    [string]$Project,
    [string]$Apk,
    [string]$Output = './artifacts/release-check',
    [switch]$AllowTestBuild
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$unity = 'C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor'
$failed = [System.Collections.Generic.List[string]]::new()
New-Item -ItemType Directory -Force $Output | Out-Null
$Output = (Resolve-Path $Output).Path

# -Wait는 Unity가 띄운 컴파일 서버까지 기다려 멈춘다. Unity 본체만 기다린다.
function Invoke-Unity([string[]]$Arguments) {
    $process = Start-Process "$unity/Unity.exe" -PassThru -ArgumentList $Arguments
    $process.WaitForExit()
}

function Report([string]$Name, [bool]$Ok, [string]$Detail) {
    Write-Host ("{0}  {1}  {2}" -f $(if ($Ok) { '통과' } else { '실패' }), $Name, $Detail)
    if (-not $Ok) { $failed.Add($Name) }
}

if ($Project) {
    $Project = (Resolve-Path $Project).Path
    if ($Project -eq (Join-Path $root 'UnityProject')) { throw '실제 프로젝트가 아닌 복사본 경로를 지정하세요.' }
    robocopy (Join-Path $root 'UnityProject/Assets') (Join-Path $Project 'Assets') /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw '프로젝트 복사 실패' }
    Copy-Item (Join-Path $root 'UnityProject/ProjectSettings/*') (Join-Path $Project 'ProjectSettings') -Force
    # 패키지 목록이 오래되면 기기 전용 코드의 컴파일이 실패한다.
    Copy-Item (Join-Path $root 'UnityProject/Packages/*') (Join-Path $Project 'Packages') -Recurse -Force

    Push-Location (Join-Path $root 'tools/TurnChecks')
    dotnet run -c Debug *> "$Output/model.log"
    Report '턴제 모델' ($LASTEXITCODE -eq 0 -and (Select-String -Quiet 'PROGRESS_CASES_OK' "$Output/model.log")) ''
    Pop-Location

    foreach ($mode in 'EditMode', 'PlayMode') {
        $xml = "$Output/$mode.xml"
        Remove-Item $xml -ErrorAction Ignore
        # 실시간 입력 검사가 있어 동시에 돌리지 않는다.
        Invoke-Unity @('-force-d3d11', '-buildTarget', 'Win64', '-projectPath', "`"$Project`"", '-runTests',
            '-testPlatform', $mode, '-testResults', "`"$xml`"", '-logFile', "`"$Output/$mode.log`"")
        $run = if (Test-Path $xml) { ([xml](Get-Content $xml -Raw)).'test-run' }
        Report $mode ($run -and [int]$run.total -gt 0 -and $run.passed -eq $run.total) "$($run.passed) / $($run.total)"
    }

    Invoke-Unity @('-batchmode', '-quit', '-buildTarget', 'Android', '-projectPath', "`"$Project`"",
        '-executeMethod', 'Subcom.Editor.ReleaseBuild.Check', '-logFile', "`"$Output/settings.log`"")
    $blocked = Get-Content "$Output/settings.log" | Select-String '^- .*(니다|하세요)$'
    Report '배포 설정' (Select-String -Quiet 'RR_RELEASE_SETTINGS_OK' "$Output/settings.log") ($blocked -join '  ')
}

if ($Apk) {
    $Apk = (Resolve-Path $Apk).Path
    if ([IO.Path]::GetExtension($Apk) -eq '.aab') {
        # 배포 파일은 바로 읽을 수 없어 bundletool로 기기용 APK를 만들어 검사한다. 서명은 확인하지 않는다.
        $android = "$unity/Data/PlaybackEngines/AndroidPlayer"
        $bundletool = Get-ChildItem "$android/Tools" -Filter 'bundletool-all-*.jar' | Select-Object -First 1
        $set = "$Output/universal.apks"
        & "$android/OpenJDK/bin/java.exe" -jar $bundletool.FullName build-apks --mode=universal --overwrite "--bundle=$Apk" "--output=$set" *> "$Output/bundletool.log"
        if ($LASTEXITCODE -ne 0) { throw "AAB 변환 실패. $Output/bundletool.log" }
        Write-Host "정보  AAB  $([math]::Round((Get-Item $Apk).Length / 1MB, 1))MB  SHA256 $((Get-FileHash $Apk).Hash)"
        $Apk = "$Output/universal.apk"
        $zip = [IO.Compression.ZipFile]::OpenRead($set)
        [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('universal.apk'), $Apk, $true)
        $zip.Dispose()
    }
    $tool = Get-ChildItem "$unity/Data/PlaybackEngines/AndroidPlayer/SDK/build-tools" -Recurse -Filter aapt2.exe |
        Sort-Object FullName | Select-Object -Last 1
    $badging = & $tool.FullName dump badging $Apk
    $manifest = (& $tool.FullName dump xmltree --file AndroidManifest.xml $Apk) -join "`n"
    $manifest | Set-Content "$Output/manifest.txt"
    $native = ($badging | Select-String '^native-code').ToString()
    $names = [IO.Compression.ZipFile]::OpenRead($Apk)
    $entries = $names.Entries.FullName
    $names.Dispose()
    Report '디버그 금지' ($manifest -notmatch 'debuggable.*=true') ''
    Report 'ARM64' ($native -match 'arm64-v8a' -and $native -notmatch 'armeabi|x86') $native
    Report 'IL2CPP' ($entries -contains 'lib/arm64-v8a/libil2cpp.so') ''
    $id = [regex]::Match(($badging | Select-Object -First 1), "name='([^']+)'").Groups[1].Value
    Report '패키지 ID' ($AllowTestBuild -or $id -notmatch 'internaltest|DefaultCompany') $id
    # 지금 게임은 네트워크와 저장소 권한을 쓰지 않는다. SDK를 붙이면 이유를 확인하고 목록에 더한다.
    $allowed = 'android.permission.VIBRATE', "$id.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION"
    $extra = $badging | Select-String "^uses-permission: name='([^']+)'" |
        ForEach-Object { $_.Matches[0].Groups[1].Value } | Where-Object { $_ -notin $allowed }
    Report '권한' (-not $extra) ($extra -join ', ')
    $backup = if ($manifest -match 'allowBackup[^\n]*=(true|false)') { $Matches[1] } else { '값 없음(기본 켜짐)' }
    Write-Host "정보  자동 백업  $backup"
    Write-Host "정보  용량  $([math]::Round((Get-Item $Apk).Length / 1MB, 1))MB  SHA256 $((Get-FileHash $Apk).Hash)"
    $badging | Select-String '^(package|sdkVersion|targetSdkVersion|minSdkVersion)' | ForEach-Object { Write-Host "정보  $_" }
}

if (-not $Project -and -not $Apk) { throw '-Project 또는 -Apk를 지정하세요.' }
if ($failed.Count) { Write-Host "RR_RELEASE_CHECK_FAILED $($failed -join ', ')"; exit 1 }
Write-Host 'RR_RELEASE_CHECK_OK'
