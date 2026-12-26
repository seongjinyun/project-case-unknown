<#
.SYNOPSIS
    빌드된 테스트 클라이언트를 별도 인스턴스 ID와 분리된 로그 파일로 실행한다.
#>
[CmdletBinding()]
param(
    [string]$ConfigPath = "",
    [string]$InstanceId = "build-client-1",
    [ValidateSet("local", "steam480")]
    [string]$TestMode = "local",
    [string]$HostAddress = "",
    [int]$Port = 0
)

$ErrorActionPreference = "Stop"

$scriptDir = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
if ([string]::IsNullOrWhiteSpace($ConfigPath)) { $ConfigPath = Join-Path $scriptDir "local-test.config.json" }


$repoRoot = (Resolve-Path (Join-Path $scriptDir "..\..")).Path
$config = Get-Content $ConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json

$exePath = Join-Path $repoRoot (Join-Path $config.localBuildDir $config.localExecutableName)
if (-not (Test-Path $exePath)) {
    Write-Error "테스트 빌드 실행 파일을 찾을 수 없습니다: $exePath (먼저 Unity에서 '$($config.localBuildDir)' 경로로 Windows 빌드를 생성하세요.)"
    exit 1
}

$logDir = Join-Path $repoRoot $config.instanceLogDir
if (-not (Test-Path $logDir)) {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
}

$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$unityLogFile = Join-Path $logDir "unity_client_${InstanceId}_${stamp}.log"
$addr = if ($HostAddress) { $HostAddress } else { $config.localHostAddress }
$targetPort = if ($Port -gt 0) { $Port } else { $config.localPort }

if ($TestMode -eq "steam480") {
    Write-Warning "Steam App ID 480 모드입니다. 동일 Steam 계정으로 Editor Host와 Client를 동시에 실행하면 인증/세션 충돌이 발생할 수 있습니다."
}

$argsList = @(
    "-logFile", "`"$unityLogFile`"",
    "--role=client",
    "--test-mode=$TestMode",
    "--instance-id=$InstanceId",
    "--host=$addr",
    "--port=$targetPort",
    "--log-dir=`"$logDir`""
)

Write-Host "클라이언트 실행: $exePath"
Write-Host "인스턴스 ID: $InstanceId | 모드: $TestMode | 로그: $unityLogFile"
Start-Process -FilePath $exePath -ArgumentList $argsList
