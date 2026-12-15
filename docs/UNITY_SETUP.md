# Unity 실행과 아트 검수

Unity Hub에서 저장소의 `UnityProject`를 **6000.7.0f1**로 엽니다. 패키지 복원과 최초 임포트가 끝나면 Game 뷰를 세로 540 × 1200 또는 1080 × 2400으로 설정합니다. 한글에는 맑은 고딕, Noto Sans KR 등 설치된 시스템 글꼴이 필요합니다.

## 두 씬 오가기

1. **Subcom → Open First Playable**로 [기존 게임](../UnityProject/Assets/Scenes/FirstPlayable.unity)을 열고 Play를 누릅니다. 처음 실행되는 씬입니다. 장비 그림은 컬렉션, 내 장비, 출발, 전투 슬롯, 상점과 정비에서 확인할 수 있습니다.
2. 홈 왼쪽의 **아트 검수**를 누릅니다. 시작하기를 누르면 검수용 항구가 열립니다. 검수 씬만 열 때는 **Tools → Rune Route → Open Art 01**을 선택합니다.
3. 항구 왼쪽의 **모션 공방**에서 36개 모델, 속성 5종, 적 4종을 바꿔 봅니다. 분리 파츠를 지원하는 동작은 원본과 분리 재생을 전환할 수 있습니다.
4. 전투 입장 → 룰렛 돌리기 → 출발 → 일반전으로 이동합니다. 8×8 보드 맨 위의 두 번째 룬과 바로 아래 룬을 누르면 첫 매치가 만들어집니다.
5. 검수 중에는 **F1** 또는 오른쪽 위 메뉴로 화면 목록을 엽니다. 바로가기는 해당 장면의 예시 상태를 만듭니다. **게임으로 돌아가기**를 누르면 검수 세션을 종료하고 기존 게임의 홈으로 복귀합니다.

## 화면만 비교하기

저장소를 내려받은 뒤 [검수 페이지](art01/index.html)를 로컬 브라우저로 엽니다. 좌우 방향키로 화면을 넘기고, 큰 그림을 누르면 PNG가 열립니다. GitHub에서는 [캡처 폴더](art01/Preview)를 바로 열 수 있습니다.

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

실행 결과와 검증 범위는 [VALIDATION](VALIDATION.md)에 기록합니다.
