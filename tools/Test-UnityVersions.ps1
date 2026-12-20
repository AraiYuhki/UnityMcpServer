#requires -Version 7
<#
.SYNOPSIS
    複数のUnityバージョンで、パッケージの EditMode / PlayMode テストを順番に実行する。

.DESCRIPTION
    tools/unity-test/manifest-<系列>.json がある系列ごとに使い捨てのプロジェクトを作り、batchmode でテストする。
    開発用プロジェクトは開かないので、Editor で開いたままでも実行できる。Windows 専用。

.EXAMPLE
    ./tools/Test-UnityVersions.ps1
    各系列の、インストール済みで最も新しいEditorを使う。

.EXAMPLE
    ./tools/Test-UnityVersions.ps1 -Versions 6000.0, 6000.6.0f1
    系列またはバージョンを指定する。
#>
[CmdletBinding()]
param(
    [string[]]$Versions,
    [string]$HubEditorPath = 'C:\Program Files\Unity\Hub\Editor',
    [string]$WorkPath = (Join-Path ([IO.Path]::GetTempPath()) 'unity-mcp-test'),
    [int]$TimeoutMinutes = 15,
    # Library のキャッシュを捨てて最初からインポートする
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'
$packageName = 'jp.xeon.unity-mcp-server'
$packagePath = (Resolve-Path (Join-Path $PSScriptRoot "../Packages/$packageName")).Path
$manifestDirectory = Join-Path $PSScriptRoot 'unity-test'

function Get-VersionLine([string]$version) {
    return ($version -split '\.')[0..1] -join '.'
}

function Get-InstalledEditor {
    if (-not (Test-Path $HubEditorPath)) {
        return @()
    }

    return @(Get-ChildItem $HubEditorPath -Directory |
        Where-Object { Test-Path (Join-Path $_.FullName 'Editor/Unity.exe') } |
        Sort-Object { [version]($_.Name -replace '[abf]\d+.*$', '') } |
        ForEach-Object Name)
}

# 指定（系列またはバージョン）を、実行するバージョンへ解決する。無ければ Version は空になる。
function Resolve-Target([string]$requested, [string[]]$installed) {
    $found = $installed | Where-Object { $_ -eq $requested -or (Get-VersionLine $_) -eq $requested } |
        Select-Object -Last 1
    return [pscustomobject]@{ Requested = $requested; Version = $found }
}

function New-TestProject([string]$version) {
    $template = Join-Path $manifestDirectory "manifest-$(Get-VersionLine $version).json"
    if (-not (Test-Path $template)) {
        throw "$template がありません。この系列用の manifest を追加してください。"
    }

    $project = Join-Path $WorkPath $version
    if ($Clean -and (Test-Path $project)) {
        Remove-Item $project -Recurse -Force
    }

    New-Item -ItemType Directory -Force (Join-Path $project 'Assets'), (Join-Path $project 'Packages') | Out-Null

    # Unity が manifest を書き換えるため、毎回作り直す
    $manifest = Get-Content $template -Raw | ConvertFrom-Json -AsHashtable
    $manifest.dependencies[$packageName] = 'file:' + ($packagePath -replace '\\', '/')
    $manifest.testables = @($packageName)
    $manifest | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $project 'Packages/manifest.json')
    Remove-Item (Join-Path $project 'Packages/packages-lock.json') -ErrorAction SilentlyContinue
    return $project
}

# テストを実行し、時間内に終わったかを返す
function Invoke-UnityTest([string]$version, [string]$project, [string]$platform, [string]$resultPath, [string]$logPath) {
    $startInfo = [Diagnostics.ProcessStartInfo]::new((Join-Path $HubEditorPath "$version/Editor/Unity.exe"))
    $arguments = '-batchmode', '-projectPath', $project, '-runTests', '-testPlatform', $platform,
        '-testResults', $resultPath, '-logFile', $logPath
    foreach ($argument in $arguments) {
        $startInfo.ArgumentList.Add($argument)
    }

    $process = [Diagnostics.Process]::Start($startInfo)
    if ($process.WaitForExit([timespan]::FromMinutes($TimeoutMinutes))) {
        return $true
    }

    $process.Kill($true)
    return $false
}

function Get-LogError([string]$logPath) {
    if (-not (Test-Path $logPath)) {
        return @('ログがありません')
    }

    $patterns = 'error CS\d+', 'Package \[.+\] cannot be found', 'another Unity instance', 'No valid Unity Editor license'
    return @(Select-String -Path $logPath -Pattern $patterns | ForEach-Object { $_.Line.Trim() } |
        Select-Object -Unique -First 5)
}

function New-Result([string]$version, [string]$status, [string]$detail, [string[]]$messages = @()) {
    return [pscustomobject]@{ Version = $version; Status = $status; Detail = $detail; Messages = $messages }
}

function Read-TestResult([string]$version, [string]$resultPath, [string]$logPath) {
    if (-not (Test-Path $resultPath)) {
        return New-Result $version 'ERROR' "テスト結果がありません。ログ: $logPath" (Get-LogError $logPath)
    }

    $xml = [xml](Get-Content $resultPath -Raw)
    $run = $xml.'test-run'
    $detail = "$($run.passed) / $($run.total) 成功"
    if ([int]$run.total -gt 0 -and [int]$run.failed -eq 0 -and [int]$run.passed -gt 0) {
        return New-Result $version 'PASS' $detail
    }

    $failures = @($xml.SelectNodes("//test-case[@result='Failed']") | ForEach-Object fullname)
    return New-Result $version 'FAIL' $detail $failures
}

function Test-Platform([string]$version, [string]$project, [string]$platform) {
    $resultPath = Join-Path $project "results-$platform.xml"
    $logPath = Join-Path $project "editor-$platform.log"
    Remove-Item $resultPath, $logPath -ErrorAction SilentlyContinue

    Write-Host "Unity $version で $platform テストしています..."
    if (-not (Invoke-UnityTest $version $project $platform $resultPath $logPath)) {
        $result = New-Result $version 'ERROR' "$TimeoutMinutes 分で終わらないため中止しました。ログ: $logPath"
    } else {
        $result = Read-TestResult $version $resultPath $logPath
    }

    return $result | Add-Member -NotePropertyName Platform -NotePropertyValue $platform -PassThru
}

function Test-Version([string]$version) {
    $project = New-TestProject $version
    foreach ($platform in 'EditMode', 'PlayMode') {
        Test-Platform $version $project $platform
    }
}

# 引用符なしの 6000.0 は数値として 6000 になり、-File 経由ではカンマ区切りが1つの文字列になるため揃える
$Versions = @($Versions -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ } |
    ForEach-Object { $_ -match '^\d+$' ? "$_.0" : $_ })

if (-not $Versions) {
    $Versions = Get-ChildItem $manifestDirectory -Filter 'manifest-*.json' |
        ForEach-Object { $_.BaseName -replace '^manifest-', '' } |
        Sort-Object { [version]$_ }
}

$installed = Get-InstalledEditor
$results = foreach ($target in $Versions | ForEach-Object { Resolve-Target $_ $installed }) {
    if (-not $target.Version) {
        New-Result $target.Requested 'SKIP' 'Editor がインストールされていません'
        continue
    }

    Test-Version $target.Version
}

$results | Format-Table Version, Platform, Status, Detail -AutoSize | Out-Host
foreach ($result in $results | Where-Object { $_.Messages }) {
    Write-Host "--- $($result.Version) $($result.Platform)"
    $result.Messages | ForEach-Object { Write-Host "  $_" }
}

# 1件でも成功以外（未実施を含む）があれば失敗とする
if (@($results | Where-Object Status -ne 'PASS').Count -gt 0) {
    exit 1
}

exit 0
