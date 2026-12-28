# 룬의 항로 · RR

룬을 맞춰 탄약을 채우고 무기 조합을 바꿔 가며 항해하는 Unity 2D 모바일 게임입니다. ‘룬의 항로’는 가제입니다.

**현재 실행판**은 규루의 무기 체험에서 **항해 시작**을 누르면 턴제 항구로 들어갑니다. 화염 권총으로 출항해 적을 지정하고 물과 바람 룬을 차례로 맞춰 보세요. 첫 승리에서 바람 활이나 물 샷건을 장착한 뒤 다음 항로를 고릅니다. 2026-12-22 사용자 결정으로 이전 실시간판(`FirstPlayable`)은 삭제했으며 그 저장은 이어갈 수 없습니다.

[첫 항해와 조건별 분기 GIF](docs/turn1219/VoyageFlow.gif) · [전체 흐름과 상세도 10장](docs/turn1219/Flowchart.pdf) · [스토리보드 35쪽](docs/turn1219/Storyboard.pdf) · [140장 색인](docs/turn1219/storyboard.csv) · [원문 26화면 대조](docs/turn1219/screen-map.csv) · [기획·아트 대조표](docs/turn1219/runtime-rules.csv)

[구현 범위와 미정 사항](PROJECT_CONTEXT.md#2026-12-19-턴제-전환) · [실행과 촬영](docs/UNITY_SETUP.md) · [검사 결과](docs/VALIDATION.md) · [남은 작업](IMPLEMENTATION_PLAN.md#다음-개발-순서)

## 규루 SD와 84색 타일 전장

[규루 캐릭터 시트](docs/pixel84/gyuru.html)에서 앞모습·뒷모습·인사·권총·활·검 동작을 눌러 보세요. [Unity 시작 화면](docs/pixel84/deck)에서도 자세와 표정, 무기와 전장을 바꿀 수 있습니다. 체험에서 고른 무기는 새 항해의 해금 상태에 영향을 주지 않습니다.

![규루의 앞모습과 뒷모습, 인사, 권총·활·검 동작과 표정 네 가지](docs/pixel84/GyuruSprite.gif)

[로비 원화](UnityProject/Assets/Subcom/Art/Characters/Lobby/GyuruSteam01/Gyuru_Engineer_Standing.png) · [표정 원화](docs/pixel84/GyuruFaces.png) · [SD 전신](docs/pixel84/GyuruSD.png) · [공격 자세](docs/pixel84/GyuruAction.png) · [연결 자세](docs/pixel84/GyuruMotion.png)

[픽셀 공방](docs/pixel84/index.html)에서 무기 36종의 144개 동작을 재생하고 5개 전장을 조립할 수 있습니다. 저장소를 내려받은 뒤 브라우저에서 파일을 여세요. **타일 조립 → 칸 선택 → 타일 선택 → 배치 저장**으로 편집한 지도를 JSON으로 내보냅니다. [전장 5종 비교 GIF](docs/pixel84/Gyuru.gif)는 세 무기를 한 화면에 배치했습니다.

[Unity 적용 전후 비교](docs/pixel84/GyuruCompare.png) · [이전 실시간 전투 13장](docs/pixel84/live) · [팔레트](tools/Pixel84/palette.json) · [시트와 타일 연결](docs/CODE_GUIDE.md#규루-sd와-전장-타일) · [재생과 검수](docs/UNITY_SETUP.md#84색-픽셀-공방)

## 12월 19일 턴제 UI 시안

저장소를 내려받아 [검수 화면](docs/turn1219/index.html)을 브라우저에서 열거나 Unity에서 **Tools → Rune Route → Turn UI 1219**를 선택하세요. 아래는 일반전, 보스 강타 취소, 상점의 합성 시안입니다. 턴제 적용 결과는 [Unity 촬영본](docs/turn1219/Storyboard.pdf)에서 확인하세요.

<p>
  <img src="docs/turn1219/screens/F01.png" width="31%" alt="선택한 적과 공격 예고">
  <img src="docs/turn1219/screens/F07.png" width="31%" alt="보스 파손과 강타 취소">
  <img src="docs/turn1219/screens/H07.png" width="31%" alt="항로 상점">
</p>

[전체 77장](docs/turn1219/scenes.csv) · [투명 부품과 기준점](docs/turn1219/parts.csv) · [타격과 효과음 시점](docs/turn1219/motion.csv) · [검수 방법](docs/UNITY_SETUP.md#턴제-ui-1219)

## 규루의 호흡과 내 장비

[메인과 장비창의 호흡 재생](docs/art01/index.html)에서 한 주기를 멈추거나 한 프레임씩 넘길 수 있습니다. 게임에서 **내 장비**를 누르면 석문 너머로 폭포가 보입니다.

<p>
  <img src="docs/art01/Lobby/Home_00.png" width="31%" alt="메인 항구 광장">
  <img src="docs/art01/Lobby/Equipment_00.png" width="31%" alt="내 장비 미착용">
  <img src="docs/art01/Lobby/Armor_04.png" width="31%" alt="중장갑을 입은 규루">
</p>

## 이전 실시간판의 전투 기록

아래 그림은 2026-12-22에 삭제한 실시간판(`FirstPlayable`)을 촬영한 기록입니다. 현재 실행판의 화면이 아닙니다.

<p>
  <img src="docs/pixel84/live/02_Water_Bow_Attack.png" width="31%" alt="장궁 발동과 사수 피격">
  <img src="docs/pixel84/live/05_Lightning_Staff_Attack.png" width="31%" alt="뇌 속성과 보스 피격">
  <img src="docs/pixel84/live/06_Wind_Sword_Idle.png" width="31%" alt="검 대기와 풍 전장">
</p>

[교체 전 V5.2 화면](docs/art01/Battle) · [기존 검수 갤러리](docs/art01/index.html) · [전투 리소스 연결](docs/CODE_GUIDE.md#규루-sd와-전장-타일)

## 항구와 모션 공방

Unity 편집기에서 **Tools → Rune Route → Open Art 01**을 선택하고 Play를 누르면 V5.2 항구, 전투, 상점, 모션 공방을 둘러볼 수 있습니다. **F1**로 화면 목록을 엽니다. 게임을 실행하려면 Play를 멈추고 `GyuruDeck` 씬을 엽니다. 검수용 진행은 게임 저장에 반영되지 않습니다.

<p>
  <img src="docs/art01/Preview/03_Home.png" width="31%" alt="항구 광장">
  <img src="docs/art01/Preview/12_Shop.png" width="31%" alt="여우 상점">
  <img src="docs/art01/Preview/22_Studio.png" width="31%" alt="모션 공방">
</p>

[검수 씬 화면 27장](docs/art01/Preview) · [오프라인 검수 페이지](docs/art01/index.html) · [그림 제작 목록](docs/art01/V52/ArtReview/10_제작목록.csv) · [원본 파츠와 모델](docs/art01/V52/MotionV5)

[Unity 아트 폴더](UnityProject/Assets/Subcom/Art) · [종류별 파일 위치와 교체 방법](docs/CODE_GUIDE.md#아트-파일-찾기)

## 문서 안내

2026-12-19 턴제 전환의 기획 결정서와 아트 제작서 v1.0은 12월 18일 시안 전체와 기존 실시간 기획 중 변경한 범위를 대체합니다. [원문 등록 정보](docs/planning/turn-1219.json)는 `../261219/`에 보관한 원본과 대조합니다. 나머지 기획은 **2026-12-17 내부 기획 v0.8**에서 확인합니다. 원문 5종은 `../20261217/`에 별도로 보관합니다. [기획 참조 검사](docs/UNITY_SETUP.md#기획-참조-검사)로 원문과 작업별 담당 파일을 확인할 수 있습니다.

| 확인할 내용 | v0.8 원문 | 읽는 기준 |
|---|---|---|
| 규칙과 예외 | `게임기획서_Ver0.8.md` | 본문과 표가 기준입니다. §2.7은 로그인 순서, §12는 첫 항해와 출시 준비, §13은 개정 원칙을 다룹니다. |
| 기획 요약 | `게임기획서_Ver0.8.pptx` | 68쪽입니다. 본문 내 구판 PPT 쪽 번호와 구분합니다. |
| 화면과 조작 | `게임_화면구성안_Ver0.8.html`, `게임화면구성안_Ver0.8.pptx` | HTML 화면 ID와 화면구성안 31쪽의 실제 페이지를 대조합니다. |
| 이동과 처리 | `게임_Flow모음_Ver0.8.html` | `#play`는 이용자 동선, `#sys`는 시스템 처리입니다. |

v0.8로 겹치는 규칙과 화면을 갱신했습니다. [기획 v0.6](docs/게임기획서_Ver0.6.md), [화면안 v0.7](docs/게임화면구성안_Ver0.7.pptx), [v0.5 전달서](docs/planning/2026-10-30_Ver0.5_개발전달서.md)는 이전 구현과 회귀 검사의 근거로 보존합니다. V5.2는 룬의 아트 자료 버전입니다.

| 필요할 때 | 문서 | 관리 범위 |
|---|---|---|
| 처음 시작할 때 | 이 README | 문서 목록·바로 실행·인계 |
| 작업 규칙 확인 | [AGENTS.md](AGENTS.md) | Claude·GPT 담당 구분, 보존·코드·문서 작성 규칙과 기획 양식 |
| Claude 개발 지침 | [CLAUDE.md](CLAUDE.md) | Claude Code의 담당 범위와 작업 순서 |
| 지금 구현된 것 확인 | [PROJECT_CONTEXT.md](PROJECT_CONTEXT.md) | 현재 기능·시험 설정·자료 출처·핵심 이력 |
| 작업별 원문·담당 확인 | [작업 목록](docs/planning/rune-v08.json) · [검사 도구](tools/Check-RunePlan.ps1) | 13개 작업의 절·화면·확인 항목·담당 파일 후보 |
| 무기별 공격 연출 제안 | [무기별 공격 모션 정리](docs/planning/2026-12-23_무기별공격모션.md) | 12계열의 동작 제안·새 그림 요청안·적용 순서 |
| 그림 요청 | [그림 요청서](docs/planning/2026-12-24_그림요청서.md) | 이벤트·지도·유물·등불·하늘 등 필요한 그림의 크기·위치·확인 조건 |
| 메인 상점 기획안(제안) | [메인 상점](docs/planning/2026-12-24_메인상점.md) | 항구에서 보석으로 재료·장비를 파는 상점의 품목·가격·갱신·화면·완료 조건 |
| 적 역할·보스 차이(제안) | [적 역할과 보스 차이](docs/planning/2026-12-28_적역할과보스.md) | 새 적 4종, 20·30층 보스 차이, 필요한 그림, 일반 적 강화 비교 결과 |
| 그림 요청: 새 적 | [새 적 그림 요청서](docs/planning/2026-12-29_그림요청서_새적.md) | 새 적 15종, 폭풍방패, 능력 아이콘의 규격과 우선순위 |
| 다음 개발 작업 결정 | [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md) | DEV 진척·의존 관계·AC 완료 조건 |
| 코드/UI 수정 | [CODE_GUIDE.md](docs/CODE_GUIDE.md) | 파일 지도·실행 흐름·UI 레퍼런스 적용 |
| 설치·실행·조작 | [UNITY_SETUP.md](docs/UNITY_SETUP.md) | 도구 경로·현재 씬·조작·검사 실행·Android 절차 |
| 검증 결과 확인 | [VALIDATION.md](docs/VALIDATION.md) | 실행 근거·통과 범위·미검증·과거 검사 이력 |

## 바로 실행

1. Unity Hub에서 기존 `UnityProject/`를 Unity **6000.7.0f1**로 엽니다. 12월 15일 Android 대상 임포트 성공 기록이 있습니다. 실행 검증 범위는 [검증 기록](docs/VALIDATION.md)을 확인하세요.
2. [GyuruDeck.unity](UnityProject/Assets/Scenes/GyuruDeck.unity) → Play → **항해 시작** → 항구에서 **첫 항해 시작** 순으로 진행합니다.
3. 적을 지정하고 인접 룬을 끌거나 차례로 눌러 직선이나 2×2 매치를 만듭니다.

프로젝트는 이미 존재합니다. 새로 생성하지 않습니다. 실행 문제와 검사는 [설치·실행 안내](docs/UNITY_SETUP.md), 결과는 [검증 기록](docs/VALIDATION.md)을 확인합니다.

## 개발 채팅에 전달

개발은 Claude Code에서, 기획과 아트는 GPT에서 진행합니다. 아래는 Claude Code에 전달할 문장입니다.

> RR에서 AGENTS.md를 읽고 턴제 전환은 `-VerifyBrief`와 DEV 번호를 확인하세요. v0.8 참조 검사에서 첫 항해 1층은 `-Task first`, 보급 선택과 저장은 `-Task supply`입니다. 작업별 원문과 현재 코드를 확인하고 편집 파일을 나누세요. 실제로 실행한 검사와 남은 미검증 항목을 구분해 주세요.

## 2026-10-30 문서 병합

활성 문서를 **19개에서 8개로 통합**했습니다. 병합 전 19개 원본은 경로 구조와 바이트를 유지한 로컬 ZIP 백업 `artifacts/backups/docs-before-merge-20261030-213301.zip`에 보관했고 파일별 SHA256 일치를 확인했습니다. 기존 코드 백업과 외부 제공 기획서는 건드리지 않았습니다. 과거 백업과 병합 기록은 이 Git 저장소에 포함되지 않습니다.

| 이전 문서 | 현재 확인할 위치 |
|---|---|
| DEVELOPMENT_HANDOFF.md | 이 문서의 인계 + PROJECT_CONTEXT + CODE_GUIDE + UNITY_SETUP |
| Ver.0.5 변경점과 개발현황 | PROJECT_CONTEXT / IMPLEMENTATION_PLAN / VALIDATION |
| FIRST_PLAYABLE / TOOLCHAIN_STATUS | UNITY_SETUP |
| UI_REFERENCE_HANDOFF | CODE_GUIDE의 UI 적용 절차 |
| SWAP_COMBAT / DESIGN_UPDATE | PROJECT_CONTEXT의 이력·출처 + v0.5 개발 전달서 |
| Ver.0.5 기획서 검토 | v0.5 개발 전달서의 쟁점·검토 + IMPLEMENTATION_PLAN |
| planning README / TEMPLATE / 운영기준 | 이 문서의 목록 + AGENTS의 문서 운영·양식 |

이전 링크는 위 표의 문서를 사용하세요. 상세 병합·보존 검증 목록은 로컬 병합 기록 `artifacts/docs-merge-20261030.json`에 있습니다. 백업 속 과거 문서는 현재 규칙으로 사용하지 않습니다.
