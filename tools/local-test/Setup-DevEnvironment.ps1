<#
.SYNOPSIS
    PROJECT: CASE UNKNOWN Windows 개발 PC 자동 환경 세팅 스크립트.
.DESCRIPTION
    1) PC 환경 점검 (Unity Hub/CLI/Editor, Git/LFS, .NET SDK)
    2) 별도 로컬 테스트 빌드 폴더(Builds/LocalTest) 및 인스턴스별 로그 폴더(logs/instances) 생성
    3) 누락 도구는 목록을 먼저 출력하고 사용자 승인 시에만 winget으로 설치
    4) 멱등성 보장 및 실행 로그 기록
#>
[CmdletBinding()]
param(
    [string]$ConfigPath = "",
    [switch]$DryRun,
    [switch]$InstallMissing
)

$ErrorActionPreference = "Stop"

$scriptDir = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
if ([string]::IsNullOrWhiteSpace($ConfigPath)) { $ConfigPath = Join-Path $scriptDir "local-test.config.json" }


$repoRoot = (Resolve-Path (Join-Path $scriptDir "..\..")).Path
$config = Get-Content $ConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json

$setupLogDir = Join-Path $repoRoot "logs\setup"
if (-not (Test-Path $setupLogDir)) {
    New-Item -ItemType Directory -Path $setupLogDir -Force | Out-Null
}
$logFile = Join-Path $setupLogDir "dev_setup_$(Get-Date -Format 'yyyyMMdd_HHmmss').log"

function Write-SetupLog([string]$Message, [string]$Level = "INFO") {
    $line = "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [$Level] $Message"
    Write-Host $line
    Add-Content -Path $logFile -Value $line -Encoding UTF8
}

Write-SetupLog "=== PROJECT: CASE UNKNOWN 개발 PC 환경 점검 및 세팅 시작 ==="

# 1. OS 확인
if (-not ($IsWindows -or $env:OS -eq "Windows_NT")) {
    Write-SetupLog "이 스크립트는 Windows 10/11 환경용입니다." "WARN"
}

# 2. 필수 폴더 생성 (빌드/로그 분리)
$dirsToEnsure = @(
    (Join-Path $repoRoot $config.localBuildDir),
    (Join-Path $repoRoot $config.instanceLogDir),
    (Join-Path $repoRoot "UnityGame\Assets\_Project\Network"),
    (Join-Path $repoRoot "UnityGame\Assets\_Project\Chat"),
    (Join-Path $repoRoot "UnityGame\Assets\_Project\Roles")
)

foreach ($dir in $dirsToEnsure) {
    if (-not (Test-Path $dir)) {
        if ($DryRun) {
            Write-SetupLog "[DryRun] 생성 예정: $dir"
        } else {
            New-Item -ItemType Directory -Path $dir -Force | Out-Null
            Write-SetupLog "폴더 생성됨: $dir"
        }
    } else {
        Write-SetupLog "폴더 유지됨: $dir"
    }
}

# 3. 도구 설치 여부 확인
$missing = New-Object 'System.Collections.Generic.List[object]'

$gitOk = [bool](Get-Command git -ErrorAction SilentlyContinue)
Write-SetupLog "Git: $(if ($gitOk) { git --version } else { '미설치' })"
if (-not $gitOk) { $missing.Add(@{ Name = "Git"; Id = $config.tools.gitWingetId }) }

$lfsOk = [bool](Get-Command git-lfs -ErrorAction SilentlyContinue)
Write-SetupLog "Git LFS: $(if ($lfsOk) { git lfs version } else { '미설치' })"
if (-not $lfsOk) { $missing.Add(@{ Name = "Git LFS"; Id = $config.tools.gitLfsWingetId }) }

$dotnetOk = [bool](Get-Command dotnet -ErrorAction SilentlyContinue)
Write-SetupLog ".NET SDK: $(if ($dotnetOk) { dotnet --version } else { '미설치' })"
if (-not $dotnetOk) { $missing.Add(@{ Name = ".NET SDK"; Id = $config.tools.dotnetSdkWingetId }) }

$hubPaths = @(
    "C:\Program Files\Unity Hub\Unity Hub.exe",
    "$env:LOCALAPPDATA\Programs\Unity Hub\Unity Hub.exe"
)
$hubExe = $hubPaths | Where-Object { Test-Path $_ } | Select-Object -First 1
Write-SetupLog "Unity Hub: $(if ($hubExe) { $hubExe } else { '미설치' })"
if (-not $hubExe) { $missing.Add(@{ Name = "Unity Hub"; Id = $config.tools.unityHubWingetId }) }

$unityCli = Get-Command unity -ErrorAction SilentlyContinue
Write-SetupLog "Unity CLI: $(if ($unityCli) { $unityCli.Source } else { '미설치 (Unity Hub 4.0+ 설치 후 확인 권장)' })"

$editorRoot = "C:\Program Files\Unity\Hub\Editor"
$matchingEditor = $null
if (Test-Path $editorRoot) {
    $matchingEditor = Get-ChildItem $editorRoot -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -like "$($config.unityVersion)*" } | Select-Object -First 1
}
Write-SetupLog "Unity Editor ($($config.unityVersion) LTS): $(if ($matchingEditor) { $matchingEditor.Name } else { '미설치' })"

# 4. 누락 도구 설치 안내 및 사용자 승인 후 설치
if ($missing.Count -gt 0) {
    Write-SetupLog "설치가 필요한 항목: $(($missing | ForEach-Object { $_.Name }) -join ', ')" "WARN"
    if ($InstallMissing -and -not $DryRun) {
        $confirm = Read-Host "위 항목을 winget으로 설치하시겠습니까? (Y/N)"
        if ($confirm -in @("Y", "y")) {
            foreach ($item in $missing) {
                Write-SetupLog "설치 중: $($item.Name) ($($item.Id))"
                winget install --id $item.Id -e --accept-package-agreements --accept-source-agreements
            }
        } else {
            Write-SetupLog "사용자가 설치를 건너뛰었습니다." "WARN"
        }
    } else {
        Write-SetupLog "자동 설치하려면 -InstallMissing 옵션을 사용하세요."
    }
}

# 4-1. Unity Editor 자동 설치 (Unity CLI 감지 시 사용자 승인 후 실행)
if (-not $matchingEditor) {
    Write-SetupLog "Unity Editor ($($config.unityVersion) LTS)가 설치되어 있지 않습니다." "WARN"
    if ($InstallMissing -and -not $DryRun) {
        $unityCliAfter = Get-Command unity -ErrorAction SilentlyContinue
        if ($unityCliAfter) {
            $confirmEditor = Read-Host "Unity CLI로 Unity $($config.unityVersion) LTS를 설치하시겠습니까? (Y/N)"
            if ($confirmEditor -in @("Y", "y")) {
                Write-SetupLog "Unity CLI로 Editor 설치 실행: unity install lts"
                & unity install lts
            } else {
                Write-SetupLog "사용자가 Unity Editor 설치를 건너뛰었습니다." "WARN"
            }
        } else {
            Write-SetupLog "Unity Hub 설치 후 Unity Hub를 실행하여 'Installs > Install Editor > Unity $($config.unityVersion) LTS'를 설치하세요." "WARN"
            Write-SetupLog "참고: Unity Hub 4.0+는 Unity CLI(unity install lts)를 함께 제공합니다." "INFO"
        }
    } else {
        Write-SetupLog "Unity Editor 설치가 필요하면 -InstallMissing으로 실행하거나 Unity Hub에서 직접 설치하세요."
    }
}

# 5. 로컬 테스트 주의사항 안내
Write-SetupLog "기본 로컬 테스트 모드: $($config.defaultTestMode) ($($config.localHostAddress):$($config.localPort))"
Write-SetupLog "주의: Steam App ID 480 테스트 시 동일 PC에서 같은 Steam 계정으로 두 인스턴스를 실행하면 충돌할 수 있습니다." "WARN"
Write-SetupLog "완료 (로그: $logFile)"
