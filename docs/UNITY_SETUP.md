# Unity 실행과 아트 검수

Unity Hub에서 저장소의 `UnityProject`를 **6000.7.0f1**로 엽니다. 패키지 복원과 최초 임포트가 끝나면 Game 뷰를 세로 540 × 1200 또는 1080 × 2400으로 설정합니다. 한글에는 맑은 고딕, Noto Sans KR 등 설치된 시스템 글꼴이 필요합니다.

## 실제 전투 V5.2

첫 씬인 **FirstPlayable**에서 표지의 **시작하기**를 눌러 메인으로 이동합니다. 전투 입장 → 난이도 선택 → 룰렛 → 출발 → 일반전으로 들어갑니다. 이전에 저장한 회차가 있으면 이어하기를 선택할 수 있습니다. 일반 몬스터, 사수, 정예, 보스의 피격 동작과 전장별 효과를 확인합니다. 우측 상단에서 배속과 일시정지를 조작합니다.

[실제 전투 13장](art01/Battle)은 Windows에서 첫 씬을 실행해 촬영했습니다. [오프라인 검수 페이지](art01/index.html)의 **실제 전투**에서 같은 장비의 대기와 발동이 연달아 나옵니다.

## 게임과 검수 씬 열기

1. **Subcom → Open First Playable**로 [기존 게임](../UnityProject/Assets/Scenes/FirstPlayable.unity)을 열고 Play를 누릅니다. 표지에서 **시작하기**를 누릅니다. 장비 그림은 컬렉션, 내 장비, 출발, 전투 슬롯, 상점과 정비에서 확인할 수 있습니다.
2. 검수 씬을 열려면 플레이를 중지한 뒤 **Tools → Rune Route → Open Art 01**을 선택합니다. Play를 누르고 **시작하기**를 누르면 검수용 항구가 열립니다.
3. 항구 왼쪽의 **모션 공방**에서 36개 모델, 속성 5종, 적 4종을 바꿔 봅니다. 분리 파츠를 지원하는 동작은 원본과 분리 재생을 전환할 수 있습니다.
4. 전투 입장 → 룰렛 돌리기 → 출발 → 일반전으로 이동합니다. 8×8 보드 맨 위의 두 번째 룬과 바로 아래 룬을 누르면 첫 매치가 만들어집니다.
5. 검수 중에는 **F1** 또는 오른쪽 위 메뉴로 화면 목록을 엽니다. 바로가기는 해당 장면의 예시 상태를 만듭니다. **게임으로 돌아가기**를 누르면 검수 세션을 종료하고 기존 게임의 홈으로 복귀합니다.

## 화면만 비교하기

메인에서 **내 장비**로 이동해 석문과 폭포 배경을 확인합니다. 방어구를 착용하면 재킷이 표시됩니다. 미착용 시에는 규루의 전신 기본 복장으로 돌아갑니다.

저장소를 내려받은 뒤 [검수 페이지](art01/index.html)를 로컬 브라우저로 엽니다. 첫 분류에서 메인과 내 장비를 선택하고 **일시정지**와 **다음 프레임**으로 규루의 호흡을 살펴봅니다. 좌우 방향키로 화면을 넘기고, 큰 그림을 누르면 PNG가 열립니다. GitHub에서는 [캡처 폴더](art01/Preview)를 바로 열 수 있습니다.

## 검사 다시 실행하기

Unity Test Runner에서 EditMode와 PlayMode를 각각 실행합니다. 자동 아트 검수는 해당 프로젝트를 닫은 뒤 저장소 루트에서 다음 PowerShell 명령으로 실행합니다. 플레이 모드 종료와 동시에 [캡처 27장](art01/Preview)이 갱신됩니다.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
$project = Join-Path (Get-Location).Path 'UnityProject'
$log = Join-Path $project 'ArtReviewQA.log'
$job = Start-Process -FilePath $editor -ArgumentList @(
    '-batchmode', '-automated', '-force-d3d11', '-projectPath', ('"' + $project + '"'),
    '-screen-width', '540', '-screen-height', '1200',
    '-executeMethod', 'RuneRoute.Editor.ArtReviewQA.Run', '-logFile', ('"' + $log + '"')
) -WindowStyle Hidden -Wait -PassThru
if ($job.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'RuneRoute QA PASS' -Quiet)) {
    throw "검수 실패. 로그를 확인하세요. $log"
}
```

### 첫 씬에서 전투 다시 촬영하기

Windows에서 저장소 루트를 열고 위와 같은 `$editor`, `$project`를 사용합니다. 전투 검수용 실행 파일은 별도 폴더에 만듭니다. 플레이어가 촬영하는 동안 창을 표시한 상태로 둡니다. 검수용 저장은 메모리에서만 유지됩니다.

```powershell
$exe = Join-Path $project 'Builds\BattleQA\Review.exe'
$shots = Join-Path $project 'Builds\BattleQA\Captures'
$job = Start-Process -FilePath $editor -ArgumentList @(
    '-batchmode', '-automated', '-force-d3d11', '-quit', '-buildTarget', 'Win64',
    '-projectPath', ('"' + $project + '"'), '-executeMethod', 'Subcom.Editor.BattleArtReview.Build',
    '-battleArtBuild', ('"' + $exe + '"')
) -WindowStyle Hidden -Wait -PassThru
if ($job.ExitCode -ne 0) { throw '전투 검수용 플레이어 빌드 실패' }
$log = Join-Path $project 'Builds\BattleQA\Review.log'
$game = Start-Process -FilePath $exe -ArgumentList @(
    '-battleArtReview', ('"' + $shots + '"'), '-screen-fullscreen', '0',
    '-screen-width', '500', '-screen-height', '1000', '-force-d3d11', '-logFile', ('"' + $log + '"')
) -WindowStyle Normal -Wait -PassThru
if ($game.ExitCode -ne 0 -or
    !(Select-String -LiteralPath $log -SimpleMatch 'BATTLE_ART_LIVE_MODELS_OK count=36' -Quiet) -or
    !(Select-String -LiteralPath $log -SimpleMatch 'BATTLE_ART_CAPTURE_OK count=13' -Quiet)) {
    throw "전투 검수 실패. 로그를 확인하세요. $log"
}
```

같은 검수용 실행 파일에서 메인과 장비창만 촬영하려면 아래 명령을 실행합니다. 세 화면마다 0초부터 3.2초까지 11장을 남깁니다. 원본과 일치하는 중복 프레임은 검수 페이지에서 한 파일을 공유합니다.

```powershell
$folder = Join-Path $project ('Builds\BattleQA\Lobby-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$log = $folder + '.log'
$game = Start-Process -FilePath $exe -ArgumentList @(
    '-lobbyArtReview', ('"' + $folder + '"'), '-screen-fullscreen', '0',
    '-screen-width', '500', '-screen-height', '1000', '-force-d3d11', '-logFile', ('"' + $log + '"')
) -WindowStyle Normal -Wait -PassThru
if ($game.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'LOBBY_ART_CAPTURE_OK count=33' -Quiet)) {
    throw "메인과 장비창 검수 실패. 로그를 확인하세요. $log"
}
```

실행 결과와 검증 범위는 [VALIDATION](VALIDATION.md)에 기록합니다.
