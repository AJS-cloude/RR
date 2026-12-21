# Unity 실행과 아트 검수

Unity Hub에서 저장소의 `UnityProject`를 **6000.7.0f1**로 엽니다. 패키지 복원과 최초 임포트가 끝나면 Game 뷰를 세로 540 × 1200 또는 1080 × 2400으로 설정합니다. 한글에는 맑은 고딕, Noto Sans KR 등 설치된 시스템 글꼴이 필요합니다.

## 규루 시작 화면과 Windows 실행본

[GyuruDeck](../UnityProject/Assets/Scenes/GyuruDeck.unity)을 열고 Play를 누릅니다. 무기는 좌우 버튼 또는 ← →, A D로 바꾸고 전장은 룬이나 ↑ ↓로 선택합니다. 우측 자세 버튼이나 Tab으로 무기 → 앞 → 뒤 → 인사 순으로 넘깁니다. 왼쪽 초상화나 E로 표정을 고릅니다. 인물 영역, **공격** 또는 Space로 공격을 확인합니다. **항해 시작**이나 Enter를 누르면 `TurnVoyage`의 항구로 이동합니다. 항구에서 **기록실 → 이전 저장으로 열기**를 선택하면 `FirstPlayable`로 이동합니다. 체험한 장비와 실제 장비는 따로 관리합니다.

아래 명령은 저장소 루트에서 실행합니다. `$editor`는 PC마다 다릅니다. Unity Hub의 설치 위치를 바꾼 PC에서는 `%APPDATA%\UnityHub\secondaryInstallPath.json`에 적힌 폴더 아래 `6000.7.0f1\Editor\Unity.exe`를 지정합니다. 배포본은 `GyuruDeck`, `TurnVoyage`, `FirstPlayable` 순으로 세 씬을 포함합니다. 초기 창은 500×1000이며 크기를 조절할 수 있습니다. 실행 파일과 DLL, 데이터 폴더를 한 묶음으로 배포합니다.

~~~powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
$project = (Resolve-Path -LiteralPath '.\UnityProject').Path
$exe = Join-Path $project 'Builds\RuneRoute_Turn1219_Win64\RuneRoute.exe'
$job = Start-Process -FilePath $editor -ArgumentList @(
    '-batchmode', '-automated', '-force-d3d11', '-quit', '-buildTarget', 'Win64',
    '-projectPath', ('"' + $project + '"'), '-executeMethod', 'Subcom.Editor.GyuruBuild.BuildWindows',
    '-gyuruOutput', ('"' + $exe + '"')
) -WindowStyle Hidden -Wait -PassThru
if ($job.ExitCode -ne 0) { throw 'Windows 빌드 실패' }
~~~

검수판은 위 명령에서 메서드를 `Subcom.Editor.GyuruBuild.BuildReview`로 변경하고 `$exe`는 별도 출력 폴더로 지정합니다. 검수판만 `GYURU_DECK_REVIEW`를 사용하고 빌드별로 별도의 PlayerPrefs 경로를 만듭니다. 실행할 때 `-gyuruReview "새 캡처 폴더 경로"`를 지정하면 [권총·활·검, 앞모습·뒷모습·인사와 기존 홈 화면 7장](pixel84/deck)을 촬영한 뒤 자동 종료합니다. 이미 같은 이름의 PNG가 있으면 중단합니다.

## 턴제 첫 항해와 인계 자료

항구에서 **첫 항해 시작**을 누르고 적의 예고판을 선택합니다. 강조한 두 칸을 끌거나 차례대로 눌러 물과 바람을 맞춥니다. 자유 교환 이후 승리하면 활 또는 샷건을 하나 확정하고 보상 묶음을 선택합니다. 다음 지도에서 항로를 고르거나 메뉴를 열어 정산합니다. 일반판은 기본 ×1과 ×2를 지원합니다. 광고와 ×3 상품은 서비스 연동 전까지 사용할 수 없습니다.

모델은 .NET 10에서 `dotnet run --project tools/TurnChecks/TurnChecks.csproj`와 `dotnet run --project tools/ModelChecks/ModelChecks.csproj`로 확인합니다. 촬영은 위 빌드 명령의 메서드를 `Subcom.Editor.GyuruBuild.BuildFlow`로 바꾸고 `$exe`를 별도의 검수 경로로 지정합니다. 매 빌드마다 격리된 QA 프로필을 생성합니다. 새 검수 빌드와 비어 있는 촬영 폴더를 사용합니다. 일반 실행본에는 검수 옵션을 넣지 않습니다.

~~~powershell
$dir = Join-Path (Get-Location).Path 'artifacts\voyage1219'
$shots = Join-Path $dir 'Shots04'
if (Test-Path -LiteralPath $shots) { throw '새 촬영 번호를 지정하세요.' }
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$player = Start-Process -FilePath $exe -ArgumentList @(
    '-turnFlow', ('"' + $shots + '"'), '-screen-fullscreen', '0',
    '-screen-width', '450', '-screen-height', '1000', '-force-d3d11',
    '-logFile', ('"' + $shots + '-player.log"')
) -Wait -PassThru
if ($player.ExitCode -ne 0) { throw '촬영 로그를 확인하세요.' }
node tools/TurnArt/FlowGif.cjs Shots04
node tools/TurnArt/PrintFlow.cjs Shots04
node tools/TurnArt/Viewer.cjs Shots04
~~~

촬영 번호는 세 명령과 로그에서 맞춥니다. Node의 sharp 0.35.5, Playwright, 설치된 Chrome과 맑은 고딕을 사용했습니다. Unity 의존성은 추가하지 않습니다. `TURN_FLOW_OK`의 140장과 저장 복원·정산 성공을 확인한 뒤 GIF·PDF·색인을 생성합니다. 교환 도중 기록한 컷 수는 기기 부하에 따라 달라질 수 있습니다. 장면 ID가 달라지면 `tools/TurnArt/story-steps.json`과 촬영 조건을 재검토합니다.

출력은 `artifacts/voyage1219/Handoff/index.html`입니다. 개별 PNG와 도해, 편집 자료는 이 폴더를 통째로 압축해 인계합니다. CSV의 화면 경로는 이 폴더 기준입니다. GIF·PDF·CSV는 `docs/turn1219`에도 동기화합니다. 저장소의 `docs/turn1219/index.html`은 아래 합성 화면 공방입니다.

## 턴제 UI 1219

저장소 전체를 받은 뒤 [index.html](turn1219/index.html)을 로컬에서 연다. 방향키 또는 목록으로 장면을 선택하고 전장·정보·룬 판·효과 및 흑백을 전환한다. F03은 바람 룬을 위로 교환하고 F06d는 완충 버튼으로 발동한다. F07a는 상단 전장의 대응 문구로 보스 상태를 바꾼다. Unity에서는 **Tools → Rune Route → Turn UI 1219**에서 합성 PNG를 본다. 원문이 없는 환경에서는 기본 검사만 실행할 수 있다.

~~~powershell
pwsh -NoProfile -File ./tools/TurnArt/Check-Delivery.ps1
pwsh -NoProfile -File ./tools/TurnArt/Check-Delivery.ps1 -VerifyBrief -AsJson
~~~

재출력 환경은 Node 24, sharp 0.35.5, Playwright 1.62.1, Chrome이다. sharp(Apache-2.0)는 SVG 부품을 출력하고 Playwright(Apache-2.0)는 로컬 페이지의 배치와 조작을 확인한다. 두 모듈은 Node에서 찾을 수 있도록 준비한다. 브라우저 채널은 `RR_CHANNEL`로 지정할 수 있다. 출력 명령은 저장소 루트에서 실행한다.

~~~powershell
node tools/TurnArt/parts.cjs
node tools/TurnArt/render.cjs
node tools/TurnArt/render.cjs --check
node tools/TurnArt/render.cjs --mono F02 F06d F07
node tools/TurnArt/interactions.cjs
~~~

기본 출력은 `docs/turn1219/screens/`의 1080×2400 PNG와 목록을 갱신한다. `--check`와 `--mono`는 540×1200 결과를 각각 `artifacts/turn1219/small`과 `mono`에 둔다. Unity 배치 검사는 에디터가 닫힌 상태에서 `-batchmode -nographics -quit -projectPath "<저장소>/UnityProject" -executeMethod RuneRoute.Editor.TurnArtReview.ValidateAll -logFile "<로그 경로>"`로 실행한다.

## 84색 픽셀 공방

[캐릭터 시트](pixel84/gyuru.html)에서 원화와 SD 시안을 확인하고 동작을 눌러 한 번씩 재생한다. 전체 동작은 [공방](pixel84/index.html)에서 연다. 동작을 고르고 재생·정지 또는 좌우 키로 프레임을 확인한다. **기준선**으로 발과 전면의 간격을 본다. **타일 조립**에서 지도의 칸을 고르고 아래 타일을 눌러 교체한다. **배치 저장**은 선택 전장용 JSON을 별도 파일로 저장한다. **불러오기** 전에는 같은 전장을 선택한다. JSON에는 전장 이름이 없고 타일 번호는 전장마다 다르다. 브라우저에서 작업 중인 변경은 게임 원본과 분리된다.

제작 도구는 위 턴제 UI와 같은 Node 환경을 쓴다. `hero.cjs`는 [SD 전신](pixel84/GyuruSD.png) 4장, [공격](pixel84/GyuruAction.png) 6장, [연결 동작](pixel84/GyuruMotion.png) 6장과 [표정](pixel84/GyuruFaces.png) 4장을 읽어 시작 씬과 전투 시트를 만든다. `landscape.cjs`는 기본 전장 5개의 PNG와 JSON을 함께 재생성한다. 수동 편집한 지도는 별도로 보관한다. `data.cjs`는 현재 지도와 타이밍을 공방 및 턴제 UI에 반영한다.

~~~powershell
node tools/Pixel84/hero.cjs
node tools/Pixel84/landscape.cjs
node tools/Pixel84/data.cjs
node tools/Pixel84/check.cjs
node tools/Pixel84/preview.cjs
node tools/Pixel84/reel.cjs
node tools/Pixel84/sampler.cjs
~~~

Unity 배치 검증은 위와 같은 방법으로 `-executeMethod Subcom.Editor.Pixel84Review.ValidateAll`을 사용한다. 실제 플레이 확인은 아래의 FirstPlayable 전투 촬영 절차를 따른다.

## 실제 전투 V5.2

**FirstPlayable**을 직접 실행하면 표지의 **시작하기**를 눌러 메인으로 이동합니다. 전투 입장 → 난이도 선택 → 룰렛 → 출발 → 일반전으로 들어갑니다. 이전에 저장한 회차가 있으면 이어하기를 선택할 수 있습니다. 일반 몬스터, 사수, 정예, 보스의 피격 동작과 전장별 효과를 확인합니다. 우측 상단에서 배속과 일시정지를 조작합니다.

[84색 교체 후 13장](pixel84/live)과 [V5.2 교체 전 13장](art01/Battle)은 Windows에서 FirstPlayable을 실행해 촬영했습니다. [과거 검수 페이지](art01/index.html)와 Art 01 검수 씬은 이전 동작을 보존합니다.

## 게임과 검수 씬 열기

1. **Subcom → Open First Playable**로 [기존 게임](../UnityProject/Assets/Scenes/FirstPlayable.unity)을 열고 Play를 누릅니다. 표지에서 **시작하기**를 누릅니다. 장비 그림은 컬렉션, 내 장비, 출발, 전투 슬롯, 상점과 정비에서 확인할 수 있습니다.
2. 검수 씬을 열려면 플레이를 중지한 뒤 **Tools → Rune Route → Open Art 01**을 선택합니다. Play를 누르고 **시작하기**를 누르면 검수용 항구가 열립니다.
3. 항구 왼쪽의 **모션 공방**에서 36개 모델, 속성 5종, 적 4종을 바꿔 봅니다. 분리 파츠를 지원하는 동작은 원본과 분리 재생을 전환할 수 있습니다.
4. 전투 입장 → 룰렛 돌리기 → 출발 → 일반전으로 이동합니다. 8×8 보드 맨 위의 두 번째 룬과 바로 아래 룬을 누르면 첫 매치가 만들어집니다.
5. 검수 중에는 **F1** 또는 오른쪽 위 메뉴로 화면 목록을 엽니다. 바로가기는 해당 장면의 예시 상태를 만듭니다. **게임으로 돌아가기**를 누르면 검수 세션을 종료하고 기존 게임의 홈으로 복귀합니다.

## 화면만 비교하기

메인에서 **내 장비**로 이동해 석문과 폭포 배경을 확인합니다. 방어구를 착용하면 재킷이 표시됩니다. 미착용 시에는 규루의 전신 기본 복장으로 돌아갑니다.

저장소를 내려받은 뒤 [검수 페이지](art01/index.html)를 로컬 브라우저로 엽니다. 첫 분류에서 메인과 내 장비를 선택하고 **일시정지**와 **다음 프레임**으로 규루의 호흡을 살펴봅니다. 좌우 방향키로 화면을 넘기고, 큰 그림을 누르면 PNG가 열립니다. GitHub에서는 [캡처 폴더](art01/Preview)를 바로 열 수 있습니다.

## 기획 참조 검사

PowerShell 7에서 RR 저장소 루트를 열고 실행합니다. 기획 원문은 기본적으로 저장소 옆 `20261217` 폴더에서 읽습니다. 다른 곳에 보관할 때는 마지막 명령처럼 `-PlanRoot`를 지정합니다.

```powershell
Set-Location -LiteralPath 'F:\[6]rune\RR'
pwsh -NoProfile -File ./tools/Check-RunePlan.ps1
pwsh -NoProfile -File ./tools/Check-RunePlan.ps1 -Task first -Files
pwsh -NoProfile -File ./tools/Check-RunePlan.ps1 -Task first -WithTask shape
pwsh -NoProfile -File ./tools/Check-RunePlan.ps1 -Task shape -PlanRoot '../20261217' -AsJson
```

- 기본 명령은 [작업 목록](planning/rune-v08.json) 전체와 원문 5개의 SHA-256, 기획서 절, HTML 앵커, PPT 쪽수·범위, 담당 파일의 존재와 중복을 검사합니다. S05의 두 교환을 S06·S07의 64칸 및 강조 위치와 비교합니다.
- `-Task`로 목표, 원문 행과 화면, 담당 범위, 검증 항목을 확인합니다. `-Files`로 파일을 펼치고 `-WithTask`로 두 작업의 공통 후보를 찾습니다. 실제로 수정할 파일만 나누고 공통 파일은 한 명이 맡습니다.
- `-AsJson`은 자동 검사에 씁니다. 종료 코드 0은 참조 검사 성공, 1은 검사 실패입니다. 실패하면 원문 위치와 버전부터 확인합니다. 원문을 개정한 경우 변경 절과 영향을 받는 작업을 대조한 뒤 목록과 기준 해시를 함께 갱신합니다.
- 참조가 맞아도 규칙 해석이나 게임 실행 결과는 따로 확인합니다. 원문이 없는 환경에서는 해당 기획 근거를 미확인으로 두고 가능한 코드 검사부터 진행합니다.

## 모델 회귀 검사

.NET 10 SDK가 설치된 환경에서 기존 [모델 검사](../tools/ModelChecks/Program.cs)를 실행합니다. 복원 직후 같은 환경에서 반복할 때는 `--no-restore`를 덧붙일 수 있습니다.

```powershell
dotnet run --project ./tools/ModelChecks/ModelChecks.csproj
```

기존 턴제 시험도 포함합니다. 관련 규칙을 바꿀 때는 해당 모델에 실패 사례를 추가한 뒤 아래 Unity 검사에서 실제 화면과 저장·복귀를 확인합니다.

## 검사 다시 실행하기

Unity Test Runner에서 EditMode와 PlayMode를 각각 실행합니다. 에디터를 닫은 상태에서는 아래처럼 배치로 실행하고 `EditMode`를 `PlayMode`로 바꿔 한 번 더 실행합니다. 턴제 씬 검사는 임시 저장 키를 쓰고 끝날 때 지웁니다.

```powershell
$results = Join-Path (Get-Location).Path 'artifacts\tests'
New-Item -ItemType Directory -Force -Path $results | Out-Null
$job = Start-Process -FilePath $editor -ArgumentList @(
    '-batchmode', '-force-d3d11', '-projectPath', ('"' + $project + '"'),
    '-runTests', '-testPlatform', 'EditMode',
    '-testResults', ('"' + $results + '\EditMode.xml"'), '-logFile', ('"' + $results + '\EditMode.log"')
) -WindowStyle Hidden -Wait -PassThru
if ($job.ExitCode -ne 0) { throw '실패한 검사를 EditMode.xml에서 확인하세요.' }
```

 자동 아트 검수는 해당 프로젝트를 닫은 뒤 저장소 루트에서 다음 PowerShell 명령으로 실행합니다. 플레이 모드 종료와 동시에 [캡처 27장](art01/Preview)이 갱신됩니다.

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

### FirstPlayable에서 전투 다시 촬영하기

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
