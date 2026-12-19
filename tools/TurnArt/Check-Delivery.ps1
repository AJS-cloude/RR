#requires -Version 7.0
param(
    [switch]$VerifyBrief,
    [switch]$AsJson
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath([IO.Path]::Combine($PSScriptRoot, '..', '..'))
$docs = 'docs/turn1219'
$art = 'UnityProject/Assets/Subcom/Art'

# 대괄호가 포함된 작업 경로를 리터럴로 처리하고 중간 폴더의 링크도 거부한다.
function Get-DeliveryFile([string]$Relative, [string]$Root = $repo) {
    $path = $Root
    foreach ($segment in $Relative.Split('/')) {
        if (!$segment -or $segment -match '[\\:*?"<>|\x00-\x1f]|[. ]$') {
            throw '상대 경로에 허용되지 않는 요소가 있습니다.'
        }
        $path = [IO.Path]::Combine($path, $segment)
        $item = Get-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        if (!$item -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "파일 누락 또는 링크 경로 · $Relative"
        }
    }
    if ($item.PSIsContainer) {
        throw "파일이 필요한 위치입니다 · $Relative"
    }
    return $path
}

function Assert-DeliveryPng([string]$Relative, [string]$Size) {
    $file = [IO.File]::OpenRead((Get-DeliveryFile $Relative))
    try {
        $header = [byte[]]::new(24)
        $end = [byte[]]::new(12)
        if ($file.Length -lt 57 -or $file.Read($header, 0, 24) -ne 24 -or
            [BitConverter]::ToString($header, 0, 16) -ne '89-50-4E-47-0D-0A-1A-0A-00-00-00-0D-49-48-44-52') {
            throw "PNG 헤더 오류 · $Relative"
        }
        $file.Position = $file.Length - 12
        if ($file.Read($end, 0, 12) -ne 12 -or [BitConverter]::ToString($end) -ne '00-00-00-00-49-45-4E-44-AE-42-60-82') {
            throw "PNG 종료 블록 오류 · $Relative"
        }
        $width = [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($header, 16))
        $height = [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($header, 20))
        $actual = '{0}×{1}' -f $width, $height
        if ($width -le 0 -or $height -le 0 -or $actual -cne $Size) {
            throw "PNG 크기 불일치 · $Relative · 목록 $Size · 실제 $actual"
        }
    }
    finally {
        $file.Dispose()
    }
}

function Confirm-TurnBrief {
    $plan = Get-Content -LiteralPath (Get-DeliveryFile 'docs/planning/turn-1219.json') -Raw -Encoding utf8 | ConvertFrom-Json
    $required = 'RR–ART–1219', 'RR–PLAN–1219', 'html', 'pdf', 'pptx'
    if ($plan.briefRoot -cne '261219' -or $plan.briefs.Count -ne $required.Count -or $plan.briefScreens -ne 26) {
        throw '원문 등록 정보가 다릅니다.'
    }
    $root = [IO.Directory]::GetParent($repo).FullName
    $files = @{}
    foreach ($entry in $plan.briefs) {
        $id = $entry.id
        if ($id -cnotin $required -or $files.ContainsKey($id) -or $entry.sha256 -notmatch '^[0-9a-f]{64}$') {
            throw '원문 분류 또는 SHA256 등록 오류입니다.'
        }
        $path = Get-DeliveryFile "261219/$($entry.path)" $root
        if ($files.ContainsValue($path) -or (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash -ne $entry.sha256) {
            throw "중복 원문 또는 SHA256 불일치 · $id"
        }
        $files[$id] = $path
    }
    $htmlCount = [regex]::Matches([IO.File]::ReadAllText($files.html), '<main\b').Count
    $deck = [IO.Compression.ZipFile]::OpenRead($files.pptx)
    try {
        $xml = [xml]::new()
        $xml.XmlResolver = $null
        $stream = $deck.GetEntry('ppt/presentation.xml').Open()
        try {
            $xml.Load($stream)
        }
        finally {
            $stream.Dispose()
        }
        $slideCount = @($xml.presentation.sldIdLst.sldId).Count
    }
    finally {
        $deck.Dispose()
    }
    if ($htmlCount -ne $plan.briefScreens -or $slideCount -ne $plan.briefScreens) {
        throw "화면구성안 장수 불일치 · HTML $htmlCount · PPTX $slideCount"
    }
    return $slideCount
}

try {
    $scenes = @(Import-Csv -LiteralPath (Get-DeliveryFile "$docs/scenes.csv") -Encoding utf8)
    $parts = @(Import-Csv -LiteralPath (Get-DeliveryFile "$docs/parts.csv") -Encoding utf8)
    $sources = @(Get-Content -LiteralPath (Get-DeliveryFile "$docs/sources.txt") -Encoding utf8)
    if (!$scenes.Count -or !$parts.Count -or !$sources.Count) {
        throw '납품 목록이 비어 있습니다.'
    }

    $sceneIds = @{}
    $partIds = @{}
    $guids = @{}
    $references = @{}
    foreach ($scene in $scenes) {
        $id = $scene.ID
        if ($id -cnotmatch '^[FH]\d{2}[a-z]*$' -or $sceneIds.ContainsKey($id) -or $scene.'합성 PNG' -cne "screens/$id.png") {
            throw "화면 ID 중복 또는 경로 오류 · $id"
        }
        Assert-DeliveryPng "$docs/screens/$id.png" '1080×2400'
        $sceneIds[$id] = $true
    }
    $required = @(1..8 | ForEach-Object { 'F{0:00}' -f $_ })
    $required += @(1..12 | ForEach-Object { 'H{0:00}' -f $_ })
    foreach ($id in $required) {
        if (!$sceneIds.ContainsKey($id)) {
            throw "기본 화면 누락 · $id"
        }
    }

    foreach ($part in $parts) {
        $id = $part.ID
        $relative = $part.'Art 상대경로'
        if ($id -cnotmatch '^[A-Za-z][A-Za-z0-9]*$' -or $partIds.ContainsKey($id) -or
            ($relative -cne "UI/Turn1219/$id.png" -and $relative -cne 'Enemies/Turn1219/TideCrown.png') -or
            [IO.Path]::GetFileNameWithoutExtension($relative) -cne $id) {
            throw "부품 ID 중복 또는 경로 오류 · $id"
        }
        Assert-DeliveryPng "$art/$relative" $part.'원본 px'
        $meta = Get-Content -LiteralPath (Get-DeliveryFile "$art/$relative.meta") -Raw -Encoding utf8
        $guid = [regex]::Match($meta, '(?m)^guid: ([a-f0-9]{32})\r?$').Groups[1].Value
        if (!$guid -or $meta -cnotmatch '(?m)^TextureImporter:\s*$') {
            throw "TextureImporter 또는 GUID 누락 · $relative"
        }
        if ($guids.ContainsKey($guid)) {
            throw "GUID 중복 · $relative · $($guids[$guid])"
        }
        $guids[$guid] = $relative
        $partIds[$id] = $relative
    }
    if ($partIds.Count -lt 2 -or $partIds['TideCrown'] -cne 'Enemies/Turn1219/TideCrown.png') {
        throw 'UI 부품 또는 보스 시트가 목록에 없습니다.'
    }

    # 목록에서 행만 빠진 경우도 납품 폴더의 PNG 수와 대조한다.
    $screenDir = [IO.Path]::Combine($repo, $docs, 'screens')
    $uiDir = [IO.Path]::Combine($repo, $art, 'UI/Turn1219')
    $enemyDir = [IO.Path]::Combine($repo, $art, 'Enemies/Turn1219')
    if ([IO.Directory]::GetFiles($screenDir, '*.png').Length -ne $scenes.Count -or
        ([IO.Directory]::GetFiles($uiDir, '*.png').Length + [IO.Directory]::GetFiles($enemyDir, '*.png').Length) -ne $parts.Count) {
        throw '화면 또는 부품 폴더에 목록에 없는 PNG가 있습니다.'
    }
    foreach ($source in $sources) {
        $isPixel84 = $source -cmatch '^UnityProject/Assets/Subcom/Resources/Pixel84/(Hero/[A-Za-z0-9]+/[A-Za-z0-9]+|Fields/(Sky|Water|Fire|Lightning|Earth))\.png$'
        if ((!$source.StartsWith("$art/", [StringComparison]::Ordinal) -and !$isPixel84) -or $source -cnotmatch '\.png$' -or $references.ContainsKey($source)) {
            throw "그림 참조 범위 이탈 또는 중복 · $source"
        }
        $null = Get-DeliveryFile $source
        $references[$source] = $true
    }
    $briefScreens = $null
    if ($VerifyBrief) {
        $briefScreens = Confirm-TurnBrief
    }
    $result = [ordered]@{
        ok = $true
        scenes = $scenes.Count
        parts = $parts.Count
        sources = $sources.Count
        briefVerified = [bool]$VerifyBrief
        briefScreens = $briefScreens
        gameplayVerified = $false
    }
    if ($AsJson) {
        $result | ConvertTo-Json
    }
    else {
        "미리보기·납품 파일 검사 통과 · 화면 $($result.scenes)장 · 부품 $($result.parts)개 · 그림 참조 $($result.sources)개 · 실제 플레이 미검증"
        if ($VerifyBrief) {
            "원문 5개 SHA256 일치 · 화면구성안 HTML·PPTX 각각 $($briefScreens)장"
        }
    }
}
catch {
    $message = $_.Exception.Message
    if ($AsJson) {
        [ordered]@{
            ok = $false
            error = $message
            gameplayVerified = $false
        } | ConvertTo-Json
    }
    else {
        [Console]::Error.WriteLine("납품 파일 검사 실패 · $message")
    }
    exit 1
}
