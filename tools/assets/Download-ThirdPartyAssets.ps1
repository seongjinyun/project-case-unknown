<#
.SYNOPSIS
    PROJECT: CASE UNKNOWN 무료 CC0/OFL/ISC 에셋 자동 다운로드 및 Unity ThirdParty 폴더 배치 스크립트.
.DESCRIPTION
    1) 직접 다운로드 URL이 열려 있는 무료 에셋을 tools/assets/cache/ 에 내려받습니다.
    2) UnityGame/Assets/ThirdParty/ 하위에 압축을 해제합니다. (Unity 에디터를 열면 자동 임포트됩니다.)
    3) -OpenManualLinks 옵션 사용 시 itch.io / Mixamo 등 수동 클릭이 필요한 페이지를 브라우저로 엽니다.
    4) PowerShell 5.1 호환 및 멱등성 보장(이미 설치된 폴더는 기본 스킵, -Force로 재다운로드).
#>
[CmdletBinding()]
param(
    [switch]$DryRun,
    [switch]$Force,
    [switch]$OpenManualLinks
)

$ErrorActionPreference = "Stop"

# PowerShell 5.1 호환 스크립트 경로 계산 (param 밖에서 처리)
$scriptDir = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
$repoRoot = (Resolve-Path (Join-Path $scriptDir "..\..")).Path
$cacheDir = Join-Path $scriptDir "cache"
$thirdPartyDir = Join-Path $repoRoot "UnityGame\Assets\ThirdParty"

function Write-AssetLog([string]$Message, [string]$Level = "INFO") {
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] [$Level] $Message"
}

Write-AssetLog "=== PROJECT: CASE UNKNOWN 무료 에셋 자동 준비 스크립트 ==="
Write-AssetLog "대상 폴더: $thirdPartyDir"

if (-not $DryRun) {
    foreach ($d in @($cacheDir, $thirdPartyDir)) {
        if (-not (Test-Path $d)) {
            New-Item -ItemType Directory -Path $d -Force | Out-Null
        }
    }
}

# 자동 다운로드 가능 목록 (모두 CC0 / SIL OFL 1.1 / ISC)
$autoAssets = @(
    @{
        Name = "Pretendard (한글 주 폰트, SIL OFL 1.1)"
        Url = "https://github.com/orioncactus/pretendard/releases/download/v1.3.9/Pretendard-1.3.9.zip"
        ZipName = "Pretendard-1.3.9.zip"
        TargetDir = (Join-Path $thirdPartyDir "Fonts\Pretendard")
    },
    @{
        Name = "Kenney Interface Sounds (UI 효과음 100종, CC0)"
        Url = "https://github.com/Calinou/kenney-interface-sounds/archive/refs/heads/master.zip"
        ZipName = "kenney-interface-sounds.zip"
        TargetDir = (Join-Path $thirdPartyDir "Kenney\InterfaceSounds")
    },
    @{
        Name = "Quaternius Universal Animation Library Standard (애니메이션 120+, CC0)"
        Url = "https://github.com/J-Ponzo/gltf-universal-animation-library/archive/refs/heads/main.zip"
        ZipName = "quaternius-universal-anim.zip"
        TargetDir = (Join-Path $thirdPartyDir "Quaternius\Animations")
    },
    @{
        Name = "Lucide Icons (UI 벡터 아이콘, ISC)"
        Url = "https://github.com/lucide-icons/lucide/archive/refs/heads/main.zip"
        ZipName = "lucide-icons.zip"
        TargetDir = (Join-Path $thirdPartyDir "Icons\Lucide")
    }
)

# 수동 다운로드 안내 목록 (itch.io 클릭 또는 로그인 필요)
$manualAssets = @(
    @{ Name = "KayKit Furniture Bits (실내 가구, CC0)"; Url = "https://kaylousberg.itch.io/furniture-bits"; Target = "Assets\ThirdParty\KayKit\FurnitureBits" },
    @{ Name = "Quaternius Universal Base Characters (플레이어/NPC, CC0)"; Url = "https://quaternius.com/packs/universalbasecharacters.html"; Target = "Assets\ThirdParty\Quaternius\Characters" },
    @{ Name = "Quaternius Ultimate Modular Characters (모듈러 의상, CC0)"; Url = "https://quaternius.com/packs/ultimatemodularcharacters.html"; Target = "Assets\ThirdParty\Quaternius\ModularCharacters" },
    @{ Name = "Kenney Furniture Kit GLB (보조 가구 140종, CC0)"; Url = "https://eclair-assets.itch.io/furniture-kit-glb-pack-140-free-cc0-3d-models"; Target = "Assets\ThirdParty\Kenney\FurnitureKit" },
    @{ Name = "Kenney Graveyard Kit (창밖/호러 소품, CC0)"; Url = "https://kenney-assets.itch.io/graveyard-kit"; Target = "Assets\ThirdParty\Kenney\GraveyardKit" },
    @{ Name = "Adobe Mixamo (특수 애니메이션, Adobe ID 필요)"; Url = "https://www.mixamo.com/"; Target = "Assets\ThirdParty\Mixamo" }
)

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

foreach ($asset in $autoAssets) {
    $zipPath = Join-Path $cacheDir $asset.ZipName
    $target = $asset.TargetDir

    if ((Test-Path $target) -and -not $Force) {
        Write-AssetLog "이미 설치됨 (스킵): $($asset.Name) -> $target"
        continue
    }

    if ($DryRun) {
        Write-AssetLog "[DryRun] 다운로드 예정: $($asset.Name) | $($asset.Url)"
        continue
    }

    try {
        if (-not (Test-Path $zipPath) -or $Force) {
            Write-AssetLog "다운로드 중: $($asset.Name)..."
            Invoke-WebRequest -Uri $asset.Url -OutFile $zipPath -UseBasicParsing
        }

        if (Test-Path $target) {
            Remove-Item -Path $target -Recurse -Force
        }
        New-Item -ItemType Directory -Path $target -Force | Out-Null

        Write-AssetLog "압축 해제 중: $target"
        Expand-Archive -Path $zipPath -DestinationPath $target -Force
        Write-AssetLog "완료: $($asset.Name)"
    }
    catch {
        Write-AssetLog "실패: $($asset.Name) — $($_.Exception.Message)" "WARN"
    }
}

Write-Host ""
Write-AssetLog "=== 수동 다운로드 필요 항목 (itch.io 클릭 / 로그인 필요) ==="
foreach ($m in $manualAssets) {
    Write-Host " - $($m.Name)"
    Write-Host "   URL: $($m.Url)"
    Write-Host "   배치 위치: UnityGame\$($m.Target)"
    if ($OpenManualLinks -and -not $DryRun) {
        Start-Process $m.Url
    }
}

Write-Host ""
Write-AssetLog "완료! Unity Hub에서 UnityGame 프로젝트를 열면 Assets\ThirdParty 내 파일이 자동으로 임포트됩니다."
Write-AssetLog "주의: 다운로드된 대용량 파일은 .gitignore로 Git 추적에서 제외됩니다."
