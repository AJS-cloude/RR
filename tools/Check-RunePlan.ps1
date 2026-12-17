#requires -Version 7.0
param(
    [string]$PlanRoot,
    [ValidateNotNullOrEmpty()][string]$Task,
    [ValidateNotNullOrEmpty()][string]$WithTask,
    [switch]$Files,
    [switch]$AsJson
)

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

# 목록의 상대 경로는 지정한 루트 아래에서만 읽는다.
function Get-PlanFile([string]$Root, [string]$Relative) {
    $path = $Root
    foreach ($part in $Relative -split '[/\\]') {
        if (!$part -or $part -match '[:*?"<>|]|[. ]$') {
            throw "허용되지 않는 상대 경로입니다. $Relative"
        }
        $path = Join-Path $path $part
        $item = Get-Item -LiteralPath $path -Force -ErrorAction SilentlyContinue
        if (!$item -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "파일이 없거나 링크 경로입니다. $path"
        }
    }
    if ($item.PSIsContainer) {
        throw "파일 대신 폴더가 지정되었습니다. $path"
    }
    return $path
}

function Get-SlideCount([string]$Path) {
    $deck = [IO.Compression.ZipFile]::OpenRead($Path)
    $stream = $null
    try {
        # 슬라이드 파일 번호와 실제 발표 순서는 다를 수 있다.
        $xml = [xml]::new()
        $xml.XmlResolver = $null
        $stream = $deck.GetEntry('ppt/presentation.xml').Open()
        $xml.Load($stream)
        return @($xml.presentation.sldIdLst.sldId).Count
    }
    finally {
        if ($null -ne $stream) { $stream.Dispose() }
        $deck.Dispose()
    }
}

function Get-AnchorIds([string]$Html, [string]$Tag) {
    $pattern = '<' + $Tag + '\b[^>]*\sid\s*=\s*(["''])([^"'']+)\1'
    $seen = [Collections.Generic.HashSet[string]]::new()
    foreach ($match in [regex]::Matches($html, $pattern)) {
        $anchor = $match.Groups[2].Value
        if (!$seen.Add($anchor)) { throw "HTML 앵커 중복입니다. <$Tag> #$anchor" }
        $anchor
    }
}

function Get-ShapeSummary([string]$Html) {
    # v0.8 §12.1.3, §12.1.8의 좌표를 왼쪽 위부터 0~63으로 센다.
    $targets = @{ bow = 19; shot = 35 }
    $marks = @{ bow = 17..20; shot = 34, 35, 42, 43 }
    $cell = [regex]'<i class="(src|tar|mark|)" style="--a:var\(--(e[0-4])\)"></i>'
    foreach ($id in 'wait', 'bow', 'shot') {
        $section = [regex]::Match($Html, '(?s)<section id="' + $id + '">.*?</section>').Value
        $board = [regex]::Match($section, '(?s)<div class="runes">(.*?)</div>').Groups[1].Value
        $cells = $cell.Matches($board)
        if ($cells.Count -ne 64 -or $cell.Replace($board, '').Trim()) {
            throw "#$id 도해의 룬 64칸을 확인할 수 없습니다."
        }
        $elements = @($cells | ForEach-Object { $_.Groups[2].Value })
        if ($id -eq 'wait') {
            $start = $elements
            if ($start[27] -ne 'e0' -or $start[19] -ne 'e4' -or $start[35] -ne 'e3') {
                throw 'S05의 4열에서 3~5행이 뇌·화·지 순서가 아닙니다.'
            }
            $labels = @{ 27 = 'src'; 19 = 'tar'; 35 = 'tar' }
        }
        else {
            # 두 예시 모두 S05에서 독립적으로 한 번만 교환한다.
            $expected = $start.Clone()
            $target = $targets[$id]
            $expected[27], $expected[$target] = $start[$target], $start[27]
            if (($elements -join '') -ne ($expected -join '')) {
                throw "#$id 도해가 S05에서 한 번만 교환한 64칸과 다릅니다."
            }
            $labels = @{}
            foreach ($index in $marks[$id]) {
                if ($elements[$index] -ne 'e0') { throw "#$id 도해의 완성 모양에 화 이외의 룬이 있습니다." }
                $labels[$index] = 'mark'
            }
        }
        for ($i = 0; $i -lt 64; $i++) {
            if ($cells[$i].Groups[1].Value -cne [string]$labels[$i]) {
                throw "#$id 도해의 $([math]::Floor($i / 8) + 1)행 $($i % 8 + 1)열 강조 표시가 다릅니다."
            }
        }
    }
    return 'S05~S07 도해 64칸씩 일치 · 4행 4열 화 ↔ 위 뇌 → 3행 2~5열 직선 / 아래 지 → 5~6행 3~4열 정사각형'
}

try {
    $repo = [IO.Path]::GetDirectoryName($PSScriptRoot)
    $index = Get-PlanFile $repo 'docs/planning/rune-v08.json'
    $plan = Get-Content -LiteralPath $index -Raw | ConvertFrom-Json
    $kinds = 'rules', 'ruleSlides', 'screens', 'screenSlides', 'flow'
    if ($plan.version -ne '0.8' -or $plan.sourceFolder -notmatch '^[0-9]{8}$' -or
        $plan.sources -isnot [array] -or $plan.sources.Count -ne $kinds.Count -or
        $plan.owners -isnot [pscustomobject] -or !@($plan.owners.PSObject.Properties).Count -or
        $plan.tasks -isnot [array] -or !$plan.tasks.Count) {
        throw 'v0.8 기획 목록의 버전, 원본 폴더, 원문 5종, 역할 및 작업 목록을 확인하세요.'
    }
    if (!$PlanRoot) { $PlanRoot = Join-Path (Split-Path -LiteralPath $repo) $plan.sourceFolder }
    $PlanRoot = [IO.Path]::GetFullPath($PlanRoot, $PWD.ProviderPath)
    if ($PlanRoot -match '^[/\\]{2}' -or ![IO.Directory]::Exists($PlanRoot) -or
        ([IO.File]::GetAttributes($PlanRoot) -band [IO.FileAttributes]::ReparsePoint)) {
        throw "원문 5개가 있는 로컬 폴더를 지정하세요. $PlanRoot"
    }
    $sourcePaths = @{}
    foreach ($source in $plan.sources) {
        if ($source.kind -cnotin $kinds -or $sourcePaths.ContainsKey($source.kind) -or
            $source.file -match '[/\\]' -or $source.sha256 -cnotmatch '^[0-9a-f]{64}$') {
            throw "원문 종류, 파일명 또는 SHA256 형식 오류가 있습니다. $($source.kind)"
        }
        $path = Get-PlanFile $PlanRoot $source.file
        if ($path -in $sourcePaths.Values -or (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $source.sha256) {
            throw "원문 중복 또는 SHA256 불일치입니다. $path"
        }
        $sourcePaths[$source.kind] = $path
    }

    $sections = @{}
    $line = 0
    foreach ($text in [IO.File]::ReadLines($sourcePaths.rules)) {
        $line++
        if ($text -match '^#{2,4}\s+(\d+(?:\.\d+)*)\.?\s+(.+)$') {
            if ($sections.ContainsKey($Matches[1])) { throw "기획서 절 번호 중복입니다. $($Matches[1])" }
            $sections[$Matches[1]] = [ordered]@{ id = $Matches[1]; line = $line; title = $Matches[2] }
        }
    }
    $screenHtml = [IO.File]::ReadAllText($sourcePaths.screens)
    $anchors = @(Get-AnchorIds $screenHtml 'section')
    $shapeSummary = Get-ShapeSummary $screenHtml
    $flow = @(Get-AnchorIds ([IO.File]::ReadAllText($sourcePaths.flow)) 'h1')
    foreach ($anchor in 'play', 'sys') {
        if ($anchor -cnotin $flow) { throw "Flow HTML에 #$anchor 앵커가 없습니다." }
    }
    $ruleCount = Get-SlideCount $sourcePaths.ruleSlides
    $slideCount = Get-SlideCount $sourcePaths.screenSlides
    if ($ruleCount -ne 68 -or $slideCount -ne 31) {
        throw "v0.8 PPT 쪽수 불일치입니다. 기획서 $ruleCount/68쪽, 화면구성안 $slideCount/31쪽"
    }

    $assigned = @{}
    foreach ($role in $plan.owners.PSObject.Properties) {
        if ($role.Name -cnotmatch '^[a-zA-Z][a-zA-Z0-9_-]*$' -or $role.Value -isnot [array] -or !$role.Value.Count) {
            throw "담당 역할과 파일 목록을 확인하세요. $($role.Name)"
        }
        foreach ($relative in $role.Value) {
            $path = Get-PlanFile $repo $relative
            if ($assigned.ContainsKey($path)) {
                throw "담당 파일 중복입니다. $relative ($($assigned[$path]), $($role.Name))"
            }
            $assigned[$path] = $role.Name
        }
    }

    # 한 작업을 출력할 때도 목록 전체의 참조를 검증한다.
    $tasks = [ordered]@{}
    foreach ($work in $plan.tasks) {
        $id = $work.id
        if (!$id -or $tasks.Contains($id) -or !$work.title -or !$work.goal -or !$work.check -or $work.open -isnot [string]) {
            throw "작업 ID 중복 또는 필수 정보 누락입니다. $id"
        }
        foreach ($field in 'sections', 'screens', 'pages', 'owners') {
            $values = $work.$field
            if ($values -isnot [array] -or !$values.Count -or @($values | Sort-Object -Unique).Count -ne $values.Count) {
                throw "[$id] $field 항목은 중복 없는 비어 있지 않은 배열이어야 합니다."
            }
        }
        foreach ($section in $work.sections) {
            if (!$sections.ContainsKey($section)) { throw "[$id] 기획서에 $section 절이 없습니다." }
        }
        foreach ($screen in $work.screens) {
            if ($screen -cnotin $anchors) { throw "[$id] 화면 HTML에 #$screen 앵커가 없습니다." }
        }
        foreach ($page in $work.pages) {
            if ($page -isnot [long] -or $page -lt 1 -or $page -gt $slideCount) {
                throw "[$id] 화면구성안 $page 쪽이 없습니다. (1~$slideCount 쪽)"
            }
        }
        foreach ($name in $work.owners) {
            if ($name -cnotin $plan.owners.PSObject.Properties.Name) { throw "[$id] 알 수 없는 역할입니다. $name" }
        }
        $tasks[$id] = $work
    }
    if ($Task -and !$tasks.Contains($Task)) {
        throw "알 수 없는 작업 ID입니다. $Task (가능한 작업 $($tasks.Keys -join ', '))"
    }
    if ($WithTask -and (!$Task -or $WithTask -eq $Task -or !$tasks.Contains($WithTask))) {
        throw "-Task와 -WithTask에 목록의 서로 다른 작업 ID를 지정하세요. ($Task, $WithTask)"
    }

    $result = [ordered]@{
        ok = $true
        status = '기획 참조 검사 통과 · 구현·플레이 미검증'
        version = $plan.version
        slideCounts = @{ ruleSlides = $ruleCount; screenSlides = $slideCount }
        flowAnchors = $flow
        shapeSummary = $shapeSummary
    }
    if ($Task) {
        $work = $tasks[$Task]
        $owners = [ordered]@{}
        foreach ($name in $work.owners) {
            $owners[$name] = $plan.owners.$name
        }
        if ($WithTask) {
            $result.withTask = $tasks[$WithTask].id
            $result.sharedOwners = [ordered]@{}
            foreach ($name in $owners.Keys) {
                if ($name -in $tasks[$WithTask].owners) {
                    $result.sharedOwners[$name] = $owners[$name]
                }
            }
        }
        $result.task = [ordered]@{
            id = $work.id
            title = $work.title
            goal = $work.goal
            sources = $sourcePaths
            sections = @(foreach ($section in $work.sections) { $sections[$section] })
            screens = $work.screens
            pages = $work.pages
            owners = $owners
            check = $work.check
            open = $work.open
        }
    }
    else {
        $result.tasks = @($plan.tasks | Select-Object id, title)
    }
    if ($AsJson) {
        $result | ConvertTo-Json -Depth 8
        exit 0
    }
    "룬의 항로 v$($result.version) · $($result.status)"
    "기획서 PPT $($ruleCount)쪽 · 화면구성안 PPT $($slideCount)쪽 · Flow #play #sys"
    if (!$Task) {
        foreach ($work in $result.tasks) { "  $($work.id)  $($work.title)" }
        exit 0
    }

    "[$($work.id)] $($work.title)"
    "목표  $($work.goal)"
    "기획  $($sourcePaths.rules) (절 제목의 구판 PPT 쪽수는 참고용)"
    foreach ($ref in $result.task.sections) {
        "  $($ref.id)  $($ref.title) ($($ref.line)행)"
    }
    "화면  $($sourcePaths.screens)  #$($work.screens -join ' #')"
    if ($Task -eq 'shape') { $shapeSummary }
    "화면구성안 PPT 실제 쪽수  $($sourcePaths.screenSlides)  $($work.pages -join ', ')쪽"
    "Flow  $($sourcePaths.flow)  #play #sys"
    foreach ($name in $owners.Keys) {
        "담당  $name ($($owners[$name].Count)개 파일)"
        if ($Files) {
            foreach ($relative in $owners[$name]) { "  $relative" }
        }
    }
    "검증  $($work.check)"
    "주의·확인  $($work.open)"
    if ($WithTask) {
        "동시 편집 주의  $Task + $WithTask"
        if (!$result.sharedOwners.Count) { '  공통 담당 파일 없음' }
        foreach ($name in $result.sharedOwners.Keys) {
            "  $name"
            foreach ($relative in $result.sharedOwners[$name]) { "    $relative" }
        }
    }
}
catch {
    $message = "기획 참조 검사 실패 · $($_.Exception.Message)"
    if ($AsJson) {
        [ordered]@{ ok = $false; status = $message } | ConvertTo-Json
    }
    else {
        [Console]::Error.WriteLine($message)
    }
    exit 1
}
