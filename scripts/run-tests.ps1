<#
.SYNOPSIS
  EditMode / PlayMode テストを Unity バッチモードで実行し、行カバレッジが閾値以上かを判定する品質ゲート。

.DESCRIPTION
  1. EditMode → PlayMode の順に -runTests を実行（Code Coverage パッケージで OpenCover XML を出力）
  2. 両モードの OpenCover XML を「ファイル + 行」単位で統合し、1回でも実行された行を covered とする
  3. 行カバレッジ (%) が -Threshold 未満、またはテスト失敗・0件なら exit 1

  Unity Editor で同じプロジェクトを開いたままでは実行できない（バッチモードがプロジェクトをロックするため）。
  unity-cli で Editor を使っている場合は、先に Editor を閉じること。

.PARAMETER Threshold
  合格に必要な行カバレッジ (%)。既定 90（constitution の品質ゲート）。

.PARAMETER AssemblyFilter
  計測対象アセンブリの Code Coverage フィルタ。既定はゲーム本体の asmdef（CardGame.*）からテストを除いたもの。

.PARAMETER Modes
  実行するテストモード。既定 EditMode と PlayMode の両方。
#>
[CmdletBinding()]
param(
    [double]$Threshold = 90,
    [string]$AssemblyFilter = '+CardGame.*,-CardGame.*.Tests*,-CardGame.Tests*',
    [string[]]$Modes = @('EditMode', 'PlayMode'),
    [string]$UnityEditor = $env:UNITY_EDITOR,
    # Editor でプロジェクトを開いたまま実行するとき、Assets/Packages/ProjectSettings を複製した
    # ミラー（既定: %LOCALAPPDATA%\CardGameTestMirror）でテストする。結果はこのリポジトリの TestResults に出す。
    [switch]$Mirror,
    # 特定のテストだけを実行する（Unity の -testFilter。デバッグ用。ゲート判定には使わない）
    [string]$TestFilter,
    [string]$MirrorPath = (Join-Path $env:LOCALAPPDATA 'CardGameTestMirror')
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$projectRoot = $repoRoot
if ($Mirror) {
    New-Item -ItemType Directory -Force -Path $MirrorPath | Out-Null
    foreach ($dir in @('Assets', 'Packages', 'ProjectSettings')) {
        # /MIR で削除も反映。robocopy の終了コード 0〜7 は成功
        robocopy (Join-Path $repoRoot $dir) (Join-Path $MirrorPath $dir) /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "ミラーへの複製に失敗しました: $dir (robocopy $LASTEXITCODE)" }
    }
    $projectRoot = (Resolve-Path $MirrorPath).Path
    Write-Host "ミラーで実行: $projectRoot"
}

function Resolve-UnityEditor {
    param([string]$Explicit)
    if ($Explicit -and (Test-Path $Explicit)) { return $Explicit }
    $versionFile = Join-Path $projectRoot 'ProjectSettings/ProjectVersion.txt'
    $version = (Select-String -Path $versionFile -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
    $candidates = @(
        (Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"),
        "/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity",
        (Join-Path $HOME "Unity/Hub/Editor/$version/Editor/Unity")
    )
    foreach ($c in $candidates) { if ($c -and (Test-Path $c)) { return $c } }
    throw "Unity $version が見つかりません。環境変数 UNITY_EDITOR に Unity 実行ファイルのパスを設定してください。"
}

$editor = Resolve-UnityEditor $UnityEditor
$resultsDir = Join-Path $repoRoot 'TestResults'
$coverageDir = Join-Path $repoRoot 'CodeCoverage'
foreach ($d in @($resultsDir, $coverageDir)) {
    if (Test-Path $d) { Remove-Item -Recurse -Force $d }
    New-Item -ItemType Directory -Force -Path $d | Out-Null
}

$failed = $false
$summary = [ordered]@{}

foreach ($mode in $Modes) {
    $resultXml = Join-Path $resultsDir "$mode-results.xml"
    $log = Join-Path $resultsDir "$mode.log"
    $coverageOptions = "generateAdditionalMetrics;dontClear;assemblyFilters:$AssemblyFilter;pathFilters:-**/Tests/**"
    # 自分たちのテストアセンブリだけを実行する（testables に入れたパッケージのテストは除く）
    $assemblies = if ($mode -eq 'EditMode') {
        'CardGame.Core.Tests.EditMode;CardGame.Ai.Tests.EditMode;CardGame.App.Tests.EditMode'
    } else {
        'CardGame.App.Tests.PlayMode'
    }
    $unityArgs = @(
        '-batchmode', '-projectPath', "`"$projectRoot`"",
        '-runTests', '-testPlatform', $mode,
        '-assemblyNames', "`"$assemblies`"",
        '-testResults', "`"$resultXml`"",
        '-enableCodeCoverage',
        '-coverageResultsPath', "`"$coverageDir`"",
        '-coverageOptions', "`"$coverageOptions`"",
        '-logFile', "`"$log`""
    )
    if ($TestFilter) { $unityArgs += @('-testFilter', "`"$TestFilter`"") }
    Write-Host "== $mode テスト実行中 ($editor)"
    $proc = Start-Process -FilePath $editor -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow
    if (-not (Test-Path $resultXml)) {
        Write-Host "  結果ファイルがありません (exit $($proc.ExitCode))。ログ: $log" -ForegroundColor Red
        $failed = $true
        continue
    }
    [xml]$r = Get-Content -Raw $resultXml
    $run = $r.'test-run'
    $summary[$mode] = "total=$($run.total) passed=$($run.passed) failed=$($run.failed) skipped=$($run.skipped)"
    Write-Host "  $($summary[$mode]) (exit $($proc.ExitCode))"
    if ([int]$run.failed -gt 0 -or [int]$run.total -eq 0 -or [int]$run.passed -eq 0 -or $proc.ExitCode -ne 0) {
        $failed = $true
    }
}

# ---- OpenCover XML を統合して行カバレッジを計算 ----
$lines = @{}   # key: "<file>|<line>" -> covered(bool)
$xmlFiles = Get-ChildItem -Path $coverageDir -Recurse -Filter '*.xml' |
    Where-Object { $_.FullName -match 'opencov' }
foreach ($f in $xmlFiles) {
    [xml]$x = Get-Content -Raw $f.FullName
    foreach ($module in $x.CoverageSession.Modules.Module) {
        $fileMap = @{}
        foreach ($file in $module.Files.File) { $fileMap[$file.uid] = $file.fullPath }
        foreach ($sp in $module.SelectNodes('.//SequencePoint')) {
            $path = $fileMap[$sp.fileid]
            if (-not $path -or $path -match '[\\/]Tests[\\/]') { continue }
            $key = "$path|$($sp.sl)"
            $hit = [int]$sp.vc -gt 0
            if ($lines.ContainsKey($key)) { $lines[$key] = $lines[$key] -or $hit } else { $lines[$key] = $hit }
        }
    }
}

$total = $lines.Count
$covered = @($lines.Values | Where-Object { $_ }).Count
$pct = if ($total -gt 0) { [math]::Round(100.0 * $covered / $total, 2) } else { 0 }

# ファイル別の内訳（未達ファイルの特定用）
$perFile = $lines.GetEnumerator() | Group-Object { $_.Key.Substring(0, $_.Key.LastIndexOf('|')) } | ForEach-Object {
    $c = @($_.Group | Where-Object { $_.Value }).Count
    [pscustomobject]@{
        File    = [IO.Path]::GetRelativePath($projectRoot, $_.Name)
        Covered = $c
        Total   = $_.Count
        Percent = [math]::Round(100.0 * $c / $_.Count, 1)
    }
} | Sort-Object Percent

$report = [ordered]@{
    threshold       = $Threshold
    lineCoverage    = $pct
    coveredLines    = $covered
    coverableLines  = $total
    tests           = $summary
    files           = $perFile
}
$report | ConvertTo-Json -Depth 4 | Set-Content -Encoding utf8 (Join-Path $resultsDir 'coverage-summary.json')

Write-Host ''
$perFile | Format-Table -AutoSize | Out-String | Write-Host
Write-Host "行カバレッジ: $pct% ($covered / $total 行)  閾値: $Threshold%"

if ($total -eq 0) {
    Write-Host '計測対象の行が 0 です（アセンブリフィルタか asmdef を確認）。不合格。' -ForegroundColor Red
    exit 1
}
if ($failed) {
    Write-Host 'テストに失敗・0件・未完了があります。不合格。' -ForegroundColor Red
    exit 1
}
if ($pct -lt $Threshold) {
    Write-Host "カバレッジが閾値未満です。不合格。" -ForegroundColor Red
    exit 1
}
Write-Host '品質ゲート合格。' -ForegroundColor Green
exit 0
