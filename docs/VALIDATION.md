# 검증 기록

## 2026-12-25 · APK 전 점검과 작은 결함 3건

아래 ‘난이도별 도달·완주 표시’에 이어 APK를 만들기 전에 읽기 점검(QA, 화면, 저장·보안, 빌드 준비)을 하고, 확인한 결함 3건을 고쳐 원본 프로젝트에서 다시 검사했다.

| 범위 | 확인 결과 |
| --- | --- |
| 점검 | APK를 막는 결함은 찾지 못했다. 지도·설정·계정·장비·컬렉션 화면과 일부 모델은 줄 단위로 읽지 않았다. |
| 수정 | 선택 체크 표시(첫 무기 카드, 유물 선택), 패배 정산의 ‘남음’, 새 난이도가 열린 완주에서만 해금 안내. |
| 턴제 모델 검사 | 통과(`BATTLE_CASES_OK`, `PROGRESS_CASES_OK`). 자동 항해(조건마다 500회)는 수정 전 상태에서 예외 없이 끝났다. |
| Unity EditMode / PlayMode | 89건 / 173건 통과, 실패·건너뜀 0. |
| 화면 | 첫 무기 카드의 체크와 패배 정산 문구를 캡처로 확인했다. 유물 선택의 체크는 캡처로 보지 않았다. |

PlayMode 종료 때 `ProjectSettings.asset`의 `m_StackTraceTypes` 끝에 `i`가 다시 붙어 사용자 승인을 받고 지웠다. 원인은 확인하지 못했다. Android 실기기는 확인하지 않았다.

## 2026-12-25 · 난이도별 도달·완주 표시

`37a4538`에 커밋 전 변경을 더한 원본 프로젝트에서 확인했다.

| 범위 | 확인 결과 |
| --- | --- |
| 턴제 모델 검사 | 통과(`BATTLE_CASES_OK`, `PROGRESS_CASES_OK`). |
| Unity EditMode / PlayMode | 89건 / 173건 통과, 실패·건너뜀 0(6000.7.0f1, 창을 띄워 실행). 첫 시도는 라이선스가 없어 시작 전에 종료됐고(코드 198) Unity Hub를 켠 뒤 실행했다. 결과와 로그는 `artifacts/tests/rec/`에 있다. |
| 화면 | 난이도 선택의 `완주`, `17층 도달`, 선택한 행, 기록 없는 행, 잠긴 행을 캡처 2장(`shots/difficulty-records-*.png`)으로 확인했다. 겹침과 잘림은 보이지 않았다. |
| 독립 검수 | QA 코드 검토에서 고칠 결함은 없었다. QA는 실행하지 않았다. |

PlayMode 새 검사는 둘째 줄 글자를 단언하지 않아 표시는 캡처로 확인했다. PlayMode 종료 때 Unity가 `ProjectSettings.asset`의 `m_StackTraceTypes` 끝에 글자 `i`를 붙여 저장해 그 글자만 지웠다. 원인은 확인하지 못했다. Android 실기기의 터치와 글자 크기는 확인하지 않았다.

## 2026-12-24 · 항구 상점과 화면 개편

`7705445`에 커밋 전 변경을 더한 상태를 프로젝트 복사본에서 `tools/Check-Release.ps1`로 확인했다. 결과와 로그는 `artifacts/plan01/release-check/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 턴제 모델 검사 | 통과(`PortShopCases.cs` 추가). 날짜 갱신과 되돌리기, 광고 한도, 구매 중복 거부, 보석 부족, 분해 차익, 강화 난수 유지, 등급 비율, 손상된 상점 값과 광고 대기가 겹친 기록을 봤다. |
| Unity EditMode / PlayMode | 87건 / 172건 통과(새 검사 8건: 상점 구매·광고·잠금·저장 복원·날짜 변경, 저장 실패 안내, 그림만 있는 보상, 특수 전투 입장). |
| 배포 설정 | 정하지 않은 값 6건으로 차단. 전과 같다. |
| 화면 | 항구, 항구 상점, 구매 확인, 보상, 패배 정산, 항해 상점, 내 장비, 특수 전투 입장을 캡처로 확인했다(1920×1080). 이후 고친 ‘도달’ 표시와 날짜 안내 문구는 캡처로 보지 않았다. |
| 독립 검수 | 코드 검토에서 보석이 이중으로 빠지거나 공짜로 얻는 길은 없었다. 6건 중 5건을 고쳤다. 기기 날짜로 하루 한도를 늘리는 것은 서버 없이 막지 못해 남겼다. 검수자는 실행하지 않았고 고친 뒤 재검토는 하지 않았다. |

저장 실패 안내는 실패 상태를 흉내 내어 검사했고 실제 저장 공간 부족은 만들지 않았다. 실기기, 긴 휴대폰 화면, 실제 광고, 상점을 쓴 뒤의 성장 속도는 확인하지 않았다.

## 2026-12-24 · 따뜻한 구름, 이벤트 겹침 방지, 최고 난이도 초반과 30층 보스

아래 ‘무기 설명’에 이어서 바꾼 상태를 프로젝트 복사본에서 `tools/Check-Release.ps1`로 확인했다. 결과와 로그는 `artifacts/plan01/release-check/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 턴제 모델 검사 | 통과. 시드 6,000개로 7종의 비율, 이벤트를 골라 지나는 항해 400회에서 겹침 없음, 규칙 2·3으로 출항한 항해의 이전 종류 유지, 따뜻한 구름의 차단·회복·저장, 최고 난이도 완화의 층 경계를 더했다. |
| Unity EditMode / PlayMode | 87건 / 164건 통과. |
| 배포 설정 | 정하지 않은 값 6건으로 차단. 전과 같다. |
| 화면 | 따뜻한 구름 화면을 캡처로 확인했다(1920×1080). 전용 그림이 없어 모닥불을 쓴다. |
| 독립 검수 | 코드 검토에서 막을 결함은 없었다. 특수 전투 안내의 ‘2~3번’ 문구를 고쳤다. 검수자는 실행하지 않았다. |
| 자동 항해 | 조건마다 2,000회(`artifacts/plan01/sim/final.txt`). 바꾸기 전과의 비교는 [구현 계획](../IMPLEMENTATION_PLAN.md)에 있다. |

화면 제안 1~5의 예시 이미지(`docs/images/ui-1224/`)는 복사본에 시안 코드를 넣어 지금 화면과 같은 상태로 찍었다. 시안 상태에서 터치 크기 검사 2건은 통과했고 전체 검사는 하지 않았다. 시안 코드는 게임에 넣지 않았다. 실기기와 긴 휴대폰 화면은 확인하지 않았다.

## 2026-12-24 · 무기 설명, 화면 오류, 레벨디자인 측정

아래 ‘이벤트 6종’에 이어서 바꾼 상태를 프로젝트 복사본에서 `tools/Check-Release.ps1`로 확인했다. 결과와 로그는 `artifacts/plan01/release-check/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 턴제 모델 검사 | 통과. 무기 36종의 설명과 2·3티어 권총의 실제 스킬 피해·상태 이상이 같은지 더했다. |
| Unity EditMode / PlayMode | 87건 / 164건 통과(새 검사 2건: 무기 교체 화면, 무기 창과 FEVER 안내의 글자 폭·탄약 소모). |
| 배포 설정 | 정하지 않은 값 6건으로 차단. 전과 같다. |
| 화면 | 난이도, 1·2·11·12층 지도, 컬렉션, 상점 정보, 교체, 무기 창, 상태 창, FEVER 안내를 캡처로 확인했다(1920×1080). |
| 독립 검수 | 코드 검토로 2건(FEVER 중 탄약 표시, 지도 안내 위치)을 찾아 고쳤다. 검수자는 실행하지 않았고 고친 뒤 재검토는 하지 않았다. |
| 자동 항해 | 이벤트 비교는 조건마다 3,000회(`artifacts/plan01/sim/`), 레벨디자인 후보 10조건은 2,000회(`artifacts/plan01/lv/`). 후보는 별도 복사본에서만 바꿨다. 해석은 [구현 계획](../IMPLEMENTATION_PLAN.md)에 있다. |

점검 도구가 Unity가 띄운 컴파일 서버까지 기다려 멈추던 문제를 고쳤다. 긴 휴대폰 화면, 지도 최대 확대와 끌기 중의 안내 위치, 실기기는 확인하지 않았다.

## 2026-12-24 · 이벤트 6종, 특수 전투 3종, 공격력 % 나머지 누적

아래 ‘하늘 아트, 저장 방어’에 이어서 바꾼 상태를 프로젝트 복사본에서 `tools/Check-Release.ps1`로 확인했다. 결과와 로그는 `artifacts/plan01/release-check/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 턴제 모델 검사 | 통과(`EventCases.cs` 추가). 시드 6,000개로 종류의 비율과 이전 항해의 규칙 유지, 이벤트마다 막는 조건·지급·효과가 끝나는 때, T2 무기 12종의 정비, 특수 전투 300판의 보상, 공격력 0·2·14·33%에서 누적 피해가 버림 없는 합과 같은지 봤다. |
| Unity EditMode / PlayMode | 87건 / 162건 통과(새 검사 3건: 이벤트 6종 화면, 다음 전투에 효과 적용과 저장 복원, 특수 전투 이름과 물품 3개 보상). |
| 배포 설정 | 아래와 같은 6건이 그대로 남아 차단된다. |
| 화면 | 이벤트 6종, 특수 전투 3종의 지도, 효과 안내, 물품 3개 보상을 캡처로 확인했다. |

바꾼 뒤의 완주율과 전투 길이는 측정하지 않았다. 기획서 3.12의 모의 실행에는 새 이벤트와 특수 전투가 들어 있지 않다. 이 변경을 넣은 Android 빌드와 독립 검수는 하지 않았다.

## 2026-12-24 · 하늘 아트, 저장 방어, 모션 묶음, Android 시험판

기준은 `main`의 `d5d1345`에 커밋 전 변경을 더한 상태다. 프로젝트 복사본에서 `tools/Check-Release.ps1`로 확인했다. 결과와 로그는 `artifacts/plan01/release-check/`, 빌드 로그는 `artifacts/plan01/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 턴제 모델 검사 | 통과. 저장 한계와 같은 지도 재출항을 더했다. 난수를 되감는 이전 동작으로 되돌리면 새 검사가 실패하는 것도 확인했다. |
| Unity EditMode / PlayMode | 87건 / 159건 통과. |
| Android 빌드 | IL2CPP·ARM64 시험판 APK(강화 난수 수정 전 코드)와 AAB(최종 코드) 생성. 각각 97.6MB, minSdk 26, targetSdk 36. AAB 빌드만 복사본에서 `submitAnalytics`를 껐다. |
| 산출물 점검 | 디버그 금지, ARM64, IL2CPP 통과. **권한 실패**: 게임이 쓰지 않는 `INTERNET`이 들어 있다. `submitAnalytics`를 꺼도 남았고 출처는 찾지 못했다. 자동 백업은 값이 없어 기본으로 켜져 있다. |
| 배포 설정 | **차단 6건**: 회사 이름, 앱 이름, 패키지 ID, 아이콘, 서명 키, target SDK. 아직 정하지 않은 값이라 예상한 결과다. |
| 화면 | 항구, 첫 항해, 정산, 1·11·21층 지도, 이벤트, 일지, 출항 확인, 체험 표정 4종, 전투 1장을 캡처로 확인했다. |
| 독립 검수 | 코드 검토로 5건을 찾아 모두 고쳤고, 재검토에서 출시를 막을 새 결함은 없었다. 검수자는 검사를 실행하지 않았다. |

첫 Android 빌드는 복사본의 `Packages`가 오래되어 실패했다. 실제 프로젝트의 패키지는 정상이었으며 점검 도구가 `Packages`도 맞추게 했다. 점검 도구의 배포 설정 출력에서 Unity 로그를 거르는 수정은 저장된 로그로만 확인했다.

실기기 실행·터치·진동, 메모리 실측, FEVER 중 저장 비용, Android에서 광고 버튼이 잠기는 동작, Git 이력의 비밀값은 확인하지 않았다.

## 2026-12-24 · 효과 없는 포션과 봉인된 칸의 교환 차단

아래 ‘유물 24종’에 이어서 바꾼 상태를 프로젝트 복사본에서 확인했다. 결과와 로그는 `artifacts/plan01/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| Unity PlayMode | `PlayMode-seal.xml` 152건 통과(새 검사 2건: 봉인된 칸의 선택·교환 거부, 효과 없는 포션의 이유 표시와 보존). |
| Unity EditMode | `EditMode-seal.xml` 85건 통과. |
| 턴제 모델 검사 | `TurnChecks-seal.log` 통과. 포션별 막는 조건과 봉인된 칸의 교환을 더했다. |
| 화면 | 봉인된 칸이 있는 전투와 체력 포션 창을 캡처로 확인했다. |

Android와 실제 손가락 터치는 확인하지 않았다. 독립 검수는 하지 않았다.

## 2026-12-24 · 유물 24종, 보스·정예 시험값, 재출항 확인

아래 ‘게임기획서 Ver0.1 반영’에 이어서 바꾼 상태를 프로젝트 복사본에서 확인했다. 결과와 로그는 `artifacts/plan01/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| Unity PlayMode | `PlayMode-relics.xml` 150건 통과(새 검사 2건: 재출항 확인, 새 유물의 전투 적용과 저장). |
| Unity EditMode | `EditMode-relics.xml` 85건 통과. |
| 턴제 모델 검사 | `TurnChecks-relics.log` 통과. 룬 유물과 연쇄 2배는 시드 200개로 유물이 없는 전투와 비교했다. 무작위 전투 4,000판에 FEVER 15초와 연쇄 2배를 섞었다. |

기획서의 완주율과 전투 길이는 다시 측정하지 않았다. 난이도 체감과 Android는 확인하지 않았다.

## 2026-12-24 · 게임기획서 Ver0.1 반영

기준은 `main`의 `d5d1345`에 이번 작업의 커밋 전 변경을 더한 상태다. Unity 6000.7.0f1로 프로젝트 복사본에서 `-runTests`를 실행했다. 결과와 로그는 `artifacts/plan01/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 첫 실행 | `PlayMode-b.xml` 148건 중 1건 실패(`PressDuringLockExtendsIt`). 0.15초 간격의 실시간 검사이며, Unity 두 개를 동시에 돌린 부하 때문으로 판단했다. 이 검사만 8번 반복했을 때 모두 통과했다(`tmp.xml`). |
| Unity PlayMode | `PlayMode-final.xml` 148건 통과(새 검사 6건). |
| Unity EditMode | `EditMode-final.xml` 85건 통과. |
| 턴제 모델 검사 | `TurnChecks-final.log` 통과. 전투 모델은 바꾸지 않았다. |
| 화면 | 항구·컬렉션·장비·보관함·상점·팝업·지도·보상·휴식·이벤트·일지·정산·설정·소모품과 첫 항해를 캡처했다. 전투와 표지는 720×1440과 720×1600에서 봤다(`artifacts/plan01/shots/`). |

새 검사는 화면별 터치 크기와 겹침, 여유 0·39·40·140에서의 전투 배치와 룬 칸 판정, 새 안내의 조건을 본다. 캡처에서 전투 안내가 단어 중간에 끊기는 것을 찾아 두 줄로 나눴다. 보석이 든 보상 묶음에서는 긴 무기 이름의 끝이 조금 잘린다. 기록 비교 화면, 유물 선택 화면, 새 안내 중 잔탄 0·자동 재배치·정예·해로운 효과·보스 단계·완주의 실제 표시는 캡처로 보지 않았다. Android 빌드와 실기기, 실제 손가락 터치는 확인하지 않았다. 독립 검수는 하지 않았다.

## 2026-12-23 · 무기별 공격 모션 1단계

기준은 `main`의 `d0c469c`에 이번 작업의 커밋 전 변경을 더한 상태다. 원본 `UnityProject`에서 창을 띄운 `-runTests`로 실행했다. 결과와 로그는 `artifacts/verify-tap/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 첫 실행 | `PlayMode-motion1.xml` 142건 중 1건 실패. 바람 룬이 먼저 장전해 잔탄 1발 조건이 깨진 검사 준비 문제이며 판을 고정했다. |
| Unity PlayMode | `PlayMode-motion3.xml` 142건 통과(새 검사 24건). |
| Unity EditMode | `EditMode-motion3.xml` 85건 통과. |
| 턴제 모델 검사 | `TurnChecks-motion1.log` 통과. 모델은 바꾸지 않았다. |
| 화면 | 12계열을 1번 칸과 2번 칸에 두고 타격 전후를 캡처했다(`artifacts/verify-tap/shots/motion1`~`motion3`). |

연발 4계열은 타격마다 투사체가 같은 순간 같은 적에게 도착하는지, 연출 전후 전투 상태가 같은지 확인했다. 메이스와 창의 궤적은 피격 섬광과 겹쳐 약하게 보인다. 움직이는 화면의 느낌, 전투 시간 전후 비교, Android 실기기는 확인하지 않았다.

## 2026-12-23 · 딤 뒤 버튼과 첫 항해 조작 안내

기준은 `main`의 `e1275f6`에 아래 두 작업과 이번 작업의 커밋 전 변경을 더한 상태다. 원본 `UnityProject`에서 창을 띄운 `-runTests`로 실행했다. 결과와 로그는 `artifacts/verify-tap/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| Unity PlayMode | `PlayMode-guide2.xml` 118건 통과, 실패와 건너뜀 0건(새 검사 3건). |
| Unity EditMode | `EditMode-guide2.xml` 85건 통과, 실패와 건너뜀 0건. |
| 턴제 모델 검사 | `TurnChecks-guide2.log` 통과. |
| 화면 | 1278×767 에디터 창에서 단계별 20장을 캡처했다(`artifacts/verify-tap/shots/guide1`, 수정 뒤 `guide2`). |

새 검사는 입력을 막는 단계마다 화면을 40 간격으로 눌러 안내한 곳 밖에서는 화면과 기록이 바뀌지 않는지 본다. 첫 전투의 승리와 보상은 적 HP를 0으로 만들어 이어 갔다. 가려진 버튼의 눌린 모양은 판정값으로만 확인했다. 실제 손가락 터치, 플레이어 빌드, Android 실기기는 확인하지 않았다.

## 2026-12-23 · 코드 분할과 미사용 정리

기준은 `main`의 `e1275f6`에 아래 DEV6 수정과 이번 작업의 커밋 전 변경을 더한 상태다. 원본 `UnityProject`에서 창을 띄운 `-runTests`로 실행했다. 결과와 로그는 `artifacts/verify-tap/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 첫 실행 | `PlayMode-split1`은 테스트 파일의 `using` 누락으로 컴파일에 실패했다. 고친 뒤 다시 실행했다. |
| Unity PlayMode | `PlayMode-split3.xml` 115건 통과, 실패와 건너뜀 0건. |
| Unity EditMode | `EditMode-split3.xml` 85건 통과, 실패와 건너뜀 0건(무기 표 순서와 효과음 개수 검사 2건 추가). |
| 턴제 모델 검사 | `TurnChecks-split3.log` 통과. 무작위 전투 4,000판의 사망 경로 집계가 분할 전과 같다. |
| 조건부 코드 | `TURN_FLOW_REVIEW`, `GYURU_DECK_REVIEW`, `UNITY_ANDROID` 분기를 각각 C# 컴파일러로 컴파일했다. 오류 0건. |

소리와 진동 검사는 읽는 이름만 새 클래스에 맞췄고 기대값은 바꾸지 않았다. 전후 화면 캡처 비교, 실제 플레이어 빌드, Android 실기기는 확인하지 않았다.

## 2026-12-23 · DEV6 패배 직후 종료와 남은 충전

기준은 `main`의 `e1275f6`에 이번 작업의 커밋 전 변경을 더한 상태다. Unity 6000.7.0f1로 원본 `UnityProject`를 창을 띄운 `-runTests`로 실행했다. 결과와 로그는 `artifacts/verify-tap/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 수정 전 실패 확인 | `PlayMode-loss-before2.xml` 115건 중 새 검사 4건 실패, `EditMode-loss-before2.xml` 83건 중 새 검사 4건 실패(새 검사 12건 가운데 8건은 정상 동작 대조군). `tools/TurnChecks`는 무작위 전투 시드 56에서 실패. |
| Unity PlayMode | `PlayMode-loss-after.xml` 115건 통과, 실패와 건너뜀 0건. |
| Unity EditMode | `EditMode-loss-after.xml` 83건 통과, 실패와 건너뜀 0건. |
| 턴제 모델 검사 | `TurnChecks-loss-after.log` 통과. 고정 시드 4,000판에서 수락된 행동마다 저장 검증을 확인했다. 요구량만큼 충전이 남은 패배는 171판이었다. |

PlayMode 검사는 새 기록과 옛 불량 기록, 부활을 쓴 경우와 쓰지 않은 경우를 각각 세 번 다시 불러와 패배 정산과 보석 지급이 한 번만 되는지 본다. 앱 재실행은 씬을 다시 불러와 대신했다. 수정 전 PlayMode 실패는 모두 기록 검증 단계에서 멈췄으므로 지도로 돌아가는 화면까지 재현한 것은 아니다. 옛 불량 기록은 충전 값을 넣어 만든 것이며 이전 빌드가 실제로 남긴 저장은 아니다. 실제 앱 강제 종료와 Android는 확인하지 않았다.

## 2026-12-23 · 아이템 그림·정보 팝업·중간층 칸 수·설정·진동

기준은 `main`의 `3cbcea7`에 아래 FEVER 확인창 잠금과 이번 작업의 커밋 전 변경을 더한 상태다. Unity 6000.7.0f1로 임시 폴더의 복사본을 창을 띄운 `-runTests`로 실행했다. 결과와 로그는 `artifacts/verify-tap/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 첫 실행 | `PlayMode-ui1.xml` 110건 중 2건 실패. 팝업을 누르면 뒤에 가린 상점 안내가 ‘본 것’으로 저장되던 결함 1건과 검사 데이터 문제 1건이며 모두 고쳤다. |
| Unity PlayMode | `PlayMode-ui2.xml` 111건 통과, 실패와 건너뜀 0건. |
| Unity EditMode | `EditMode-ui2.xml` 71건 통과, 실패와 건너뜀 0건. |
| 턴제 모델 검사 | `TurnChecks-ui1.log` 통과. 이후 모델은 바꾸지 않았다(공백 정리 한 곳 제외). |
| 화면 | 에디터에서 600×1200으로 지도·상점·팝업·보상·지급 결과·설정·빈 가방을 캡처해 확인했다(`artifacts/verify-tap/shots/`). 보상 내용은 캡처용으로 만든 값이다. |
| Android 진동 코드 | `TurnVoyage.Vibration.cs`만 넣은 별도 소형 프로젝트를 Android용으로 내보내 컴파일과 `android.permission.VIBRATE` 포함을 확인했다. |

게임 전체의 Android 빌드, 실제 진동, 손가락으로 끄는 슬라이드바, 실제 터치와 뒤로 가기, 작은 화면의 글자 크기는 확인하지 않았다.

## 2026-12-23 · DEV7 전투 재개 직후의 FEVER 확인창 잠금

기준은 `main`의 `3cbcea7`에 이번 작업의 커밋 전 변경을 더한 상태다. ‘이어하기’나 일시정지 ‘계속하기’를 연타하면 두 번째 누름이 FEVER 확인창의 버튼을 누르던 문제를 0.35초 잠금으로 막았다. 모델, 씬, 저장 형식은 바꾸지 않았다.

Unity 6000.7.0f1로 임시 폴더의 프로젝트 복사본을 창을 띄운 `-runTests`로 실행했다. 결과와 로그는 `artifacts/verify-tap/results/`에 있다. 수정 전 실행은 검사는 최종본, `Runtime`은 누름·뗌 처리만 `FightPointer`로 분리하고 잠금은 넣지 않은 상태다.

| 범위 | 확인 결과 |
| --- | --- |
| 수정 전 실패 확인 | `PlayMode-before.xml` 102건 중 새 검사 12건 실패(새 검사 16건 가운데 4건은 정상 조작 대조군), `EditMode-before.xml` 67건 통과. |
| Unity PlayMode | `PlayMode-after.xml` 102건 통과, 실패와 건너뜀 0건. |
| Unity EditMode | `EditMode-after.xml` 67건 통과, 실패와 건너뜀 0건. |

모델 변경이 없어 `tools/TurnChecks`는 실행하지 않았다. 검사는 `FightPointer`를 직접 호출한다. 실제 입력에서 `FightPointer`까지의 연결과 화면 좌표 변환, 빌드, 실제 마우스·터치 연타, Android 실기기는 확인하지 않았다.

## 2026-12-23 · 메인의 설정 창

`artifacts/verify-tut/results/`의 `EditMode-set1.xml` 59건, `PlayMode-set1.xml` 73건이 통과했다(설정 열기·복귀 검사 1건 추가). 화면 배치, 터치, Android는 확인하지 않았다.

## 2026-12-23 · 로그인 화면과 데이터 관리

`artifacts/verify-tut/results/`의 `EditMode-acc2.xml` 59건, `PlayMode-acc2.xml` 72건이 통과했다. 계정 검사는 가짜 공급자를 썼다. 실제 SDK·서버, 화면 배치, 터치, Android는 확인하지 않았다.

## 2026-12-23 · 시작 화면(표지) 복원

`artifacts/verify-tut/results/`의 `EditMode-cover.xml` 59건, `PlayMode-cover.xml` 60건이 통과했다(표지 표시·해제와 저장 불변 검사 1건 추가). 화면 배치, 터치, Android는 확인하지 않았다.

## 2026-12-23 · 하늘 배 이야기와 첫 항해 안내

기준은 `main`의 `eb05f01`에 이번 작업의 커밋 전 변경을 더한 상태다. Unity 6000.7.0f1로 `artifacts/verify-7.0/`의 복사본을 `-runTests`로 실행했다. 결과와 로그는 `artifacts/verify-tut/results/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| Unity EditMode | `EditMode-r2.xml` 59건 통과, 실패와 건너뜀 0건. |
| Unity PlayMode | `PlayMode-r2.xml` 59건 통과, 실패와 건너뜀 0건. |
| 턴제 모델 검사 | `tools/TurnChecks` 통과(`TurnChecks.log`). |

화면 배치와 글자 잘림, 안내 문구의 겹침, 터치에서 ‘본 것’ 저장까지의 연결, 검수 빌드 촬영, Android 실기기는 확인하지 않았다.

## 2026-12-23 · DEV7 전투 밖 뒤로 가기

기준은 `main`의 `02550d4`에 이번 작업의 커밋 전 변경을 더한 상태다. 전투 밖 Escape를 화면의 뒤로·취소와 같게 하고 0.35초 입력 잠금을 적용했다(2026-12-23 사용자 승인). 모델, 씬, 저장 형식, 전투 입력은 바꾸지 않았다.

Unity 6000.7.0f1로 `artifacts/verify-7.0/`의 복사본을 창을 띄운 `-runTests`로 실행했다. 결과와 로그는 `artifacts/verify-back/results/`에 있다. 수정 전 실행은 검사는 최종본, `VBack`은 기존 동작(항해 중 메인에서 항해 일지로, 잠금 없음)만 옮긴 상태다.

| 범위 | 확인 결과 |
| --- | --- |
| 수정 전 실패 확인 | `PlayMode-before.xml` 54건 중 새 검사 8건 실패, `EditMode-before.xml` 51건 통과. |
| Unity EditMode | `EditMode-after.xml` 51건 통과, 실패와 건너뜀 0건. |
| Unity PlayMode | `PlayMode-after.xml` 54건 통과, 실패와 건너뜀 0건. |
| 턴제 모델 검사 | `tools/TurnChecks` 통과(`TurnChecks.log`). |

검사는 `VBack`·`VPressBack`을 직접 호출한다. Escape 키 입력에서 `VPressBack`까지의 연결, 빌드, 수동 조작, Android 실기기의 버튼식·제스처 뒤로 가기는 확인하지 않았다.

## 2026-12-23 · DEV6 보스 앞 필수 휴식

기준은 `main`의 `926559e`에 화면 전환 입력 잠금과 이번 작업의 커밋 전 변경을 더한 상태다. 10·20·30층 보스 앞에서 층수에 넣지 않는 휴식을 반드시 거친다(2026-12-23 사용자 결정). 지도 생성(`Voyage.Chart`)은 바꾸지 않았고, 저장에 휴식을 거친 보스 층 `GateFloor`를 더했다. 필드가 없는 이전 저장은 보스에 들어가기 전에 휴식을 거친다.

Unity 6000.7.0f1로 `artifacts/verify-7.0/`의 복사본을 창을 띄운 `-runTests`로 실행했다. 결과와 로그는 그 폴더의 `results/`에 있다. 수정 전 실행은 검사는 최종본, `Runtime`은 이 작업 전(입력 잠금 포함) 상태다.

| 범위 | 확인 결과 |
| --- | --- |
| 수정 전 실패 확인 | `EditMode-before.xml` 51건 중 9건 실패(새 검사 8건, 갱신한 검사 1건), `PlayMode-before.xml` 43건 중 새 검사 1건 실패. |
| Unity EditMode | `EditMode-after.xml` 51건 통과, 실패와 건너뜀 0건. |
| Unity PlayMode | `PlayMode-after.xml` 43건 통과, 실패와 건너뜀 0건. |
| 턴제 모델 검사 | `tools/TurnChecks` 통과(`TurnChecks.log`). |

지도의 휴식 줄과 연결선, 라벨 겹침 등 화면 모양은 확인하지 않았다. 검수 빌드 촬영(`PortReview`), 빌드, 수동 조작, Android 실기기도 확인하지 않았다. 9층의 휴식 칸을 고르면 휴식이 연달아 두 번 나온다.

## 2026-12-23 · DEV7 화면 전환 직후의 입력 잠금

기준은 `main`의 `926559e`에 커밋 전 작업 변경을 더한 상태다. 전투 밖에서 화면이 바뀐 직후 0.35초 동안 입력을 받지 않고, 잠금 중 새로 누르면 다시 0.35초를 잠근다. ‘항해 종료 후 정산’의 연타가 같은 자리의 ‘정산 확정’을 누를 수 있던 문제 때문이다. 버튼 배치는 UI 배치 기획 전이라 바꾸지 않았다(2026-12-23 사용자 결정). 모델, 씬, 저장 형식, 전투 입력은 바꾸지 않았다.

아래 표는 프로젝트 기준인 6000.7.0f1 설치 전에 6000.7.1f1로 실행한 것이다. 원본의 에디터 버전이 바뀌지 않도록 `Assets`, `Packages`, `ProjectSettings`를 `artifacts/verify-taplock/`에 복사해 창을 띄운 `-runTests`로 실행했다. Unity의 결과와 로그는 그 폴더의 `results/`에 있다. 턴제 모델 검사는 콘솔 출력만 확인했고 로그 파일은 남기지 않았다. 같은 날 6000.7.0f1을 설치한 뒤 새 복사본 `artifacts/verify-7.0/`에서 같은 변경본을 다시 실행해 PlayMode 42건과 EditMode 43건이 통과했다(그 결과 파일은 이후 보스 앞 휴식 검사를 실행할 때 지워져 남아 있지 않다). 수정 전 실패 확인은 6000.7.1f1에서만 했다.

| 범위 | 확인 결과 |
| --- | --- |
| 수정 전 실패 확인 | 검사와 동작이 같은 판정 함수 추출만 적용한 `PlayMode-before.xml` 42건 중 추가한 9건 실패, 33건 통과. |
| Unity PlayMode | 적용 뒤 `PlayMode-after.xml` 42건 통과, 실패와 건너뜀 0건. |
| Unity EditMode | `EditMode-after.xml` 43건 통과, 실패와 건너뜀 0건. |
| 턴제 모델 검사 | `tools/TurnChecks` 두 묶음 통과. |

검사는 동작을 직접 호출하므로 실제 마우스·터치의 누름과 뗌이 차단되는지는 증명하지 않는다. 잠금 연장은 메서드 호출로만 확인했고, 마우스 누름을 그 메서드에 넘기는 연결은 코드로만 확인했다. 잠금 중 지도 끌기·핀치·스크롤을 받지 않는 것은 검사하지 않았으며, 전환 프레임이 0.35초보다 길면 잠금이 바로 풀릴 수 있다(추정). 0.35초 이상 간격의 두 번 누름은 막지 않는다. 지도 ‘진입’ 직후의 연타는 전투의 턴 종료 확인창이나 포션 창을 열 수 있다(소비 없음). 빌드, 수동 조작, Android 실기기는 확인하지 않았다.

## 2026-12-23 · DEV7 전투 창의 퍼즐 가림과 정보 창 시간

기준은 `main`의 `8322fc6`에 커밋 전 작업 변경을 더한 상태다. 사용자 결정은 [구현 계획](../IMPLEMENTATION_PLAN.md)을 따른다. 창이 열리면 룬·봉인·힌트를 그리지 않으며(빈 칸 배경은 남긴다) FEVER 중의 무기·적 정보 창만 예외다. 무기·적 정보 창에서는 전투 시간이 흐르고, FEVER 중이면 남은 초를, 아니면 남은 이동을 표시한다. FEVER 밖의 무기·적 창까지 가리는 것은 같은 날의 추가 결정이다. 일시정지 창에서 중단할 때는 열려 있던 정보 창을 닫는다. 모델, 씬, 저장 형식은 바꾸지 않았다. 창을 띄운 에디터에서 `-runTests`로 실행했으며 로그와 화면은 로컬 `artifacts/dev1223/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 수정 전 실패 확인 | `PlayMode-B-before.xml` 31건 중 `InfoWindowsKeepFeverTimeRunning`·`FeverEndingClosesInfoWindow`·`PuzzleRunesAreHiddenBehindOtherWindows` 3건 실패, 28건 통과. |
| 중단 시 창 닫기의 수정 전 실패 | 다른 수정만 적용한 `PlayMode-B-before2.xml` 32건 중 `SuspendingFightClosesInfoWindow` 1건 실패, 31건 통과. |
| 수정 후 1차 | `PlayMode-B-after.xml` 33건 중 `FeverEndingClosesInfoWindow` 1건이 재생 대기 20초 초과로 실패, 32건 통과. `PlayMode-B-recheck.xml`에서 해당 검사를 포함한 2건을 다시 실행해 통과했다. |
| 추가 결정 전 통과 | 검사의 재생 대기 함수를 고친 뒤 `PlayMode-B-final.xml` 33건 통과. |
| 추가 결정의 수정 전 실패 | 가림 검사만 새 규칙으로 바꿔 그 1건을 실행한 `PlayMode-B2-before.xml`에서 실패(FEVER가 아닌 무기 창). |
| Unity PlayMode | 최종 `PlayMode-B2-final.xml` 33건 통과, 실패와 건너뜀 0건. |
| Unity EditMode | 최종 `EditMode-B2-final.xml` 43건 통과, 실패와 건너뜀 0건. |
| 턴제 모델 검사 | `tools/TurnChecks` 두 묶음 통과(`TurnChecks-B2.log`). |
| 화면 | 일시정지·상태·턴 종료·포션·FEVER 확인 창은 `shots/`(779×1213 게임 뷰)에서 룬 없이 빈 칸만 보인다. `shots-b2/`의 5장에서는 FEVER가 아닌 무기·적 창이 룬을 가리고 `남은 이동 3회`를, FEVER 중 무기·적 창이 룬을 보이며 `FEVER 남은 시간 6.9초`를 표시한다. FEVER 중 무기 창 위의 일시정지는 룬을 가린다. `shots/`의 무기·적 화면은 FEVER 중의 것이다. |

1차 실패의 원인은 확정하지 못했다. 창을 띄운 실행에서 포커스를 잃어 일시정지가 걸리면 재생이 멈추므로 이것이 유력하다. 대기 함수는 일시정지를 풀고 그 횟수를 로그에 남기도록 바꿨고 제한 시간은 그대로다. 이후 통과한 `B-final`·`B2-final` 실행에는 해제 로그가 없어 추정이 맞는지는 확인되지 않았다.

`[TurnFight]`의 `active`·`input`·`feverInput`에는 이번부터 무기·적 정보 창을 보는 시간이 들어간다. 이전 로그와 정의가 다르므로 그대로 비교하지 않는다. 다른 창의 시간은 계속 제외한다.

다음 두 가지는 코드를 읽어 확인했고 화면이나 전용 검사로는 확인하지 않았다. 첫 항해 중 정보 창을 여닫아도 `TutorialStep`·힌트 칸·판은 바뀌지 않으며, 닫으면 같은 단계의 안내를 다시 그린다. FEVER가 아닐 때 앱을 벗어났다가 `계속하기`를 누르면 룬을 가린 정보 창으로 돌아온다(FEVER 중 복귀 뒤 시간 진행은 검사에 있다).

`FeverEndingInDefeatLogsOnce`와 수정 전 실행 뒤에 보강한 단언(누적 시간, 힌트 대기, 이동 0에서의 만료, 연출 중 입력, 이어하기 뒤 입력 가능 등)은 수정 전 실패를 확인하지 않았다. 화면은 창 상태를 직접 넣는 임시 검사로 찍었으며 그 검사 파일은 삭제했다. 실제 터치로 창을 여닫는 흐름, 첫 항해 안내 중의 정보 창 화면, 연쇄·적 차례 도중의 일시정지 화면, 정보 창을 연 채 씬에 다시 들어오는 경우, 빌드와 Android 실기기는 확인하지 않았다.

## 2026-12-23 · DEV7 전투 화면 좌우 여백의 상태창 열림

기준은 `main`의 `0d5add2`에 커밋 전 작업 변경을 더한 상태다. 상태창 탭 판정이 세로 위치만 보아 좌우 여백을 눌러도 창이 열렸고, FEVER 중에는 창이 열린 동안 남은 시간도 멈췄다. `TurnVoyage.FightInput`의 탭과 호버가 같은 상태 띠 영역(x 0~600, y 304~358)을 쓰도록 바꾸고 `TurnVoyageSceneTests`에 4건을 추가했다. 모델, 씬, 저장 형식은 바꾸지 않았다. 창을 띄운 에디터에서 `-runTests`로 실행했으며(`-batchmode` 아님) 로그는 로컬 `artifacts/dev1223/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 수정 전 실패 확인 | 검사만 추가한 `PlayMode-before.xml`에서 26건 중 `StatusStripIgnoresSideMargins`·`MarginTapKeepsFeverRunning`·`RestoredFightIgnoresSideMargins` 3건 실패, 23건 통과. |
| Unity PlayMode | 코드 적용 뒤 `PlayMode-after.xml` 26건 통과, 실패와 건너뜀 0건. |
| Unity EditMode | `EditMode-after.xml` 43건 통과, 실패와 건너뜀 0건. |
| 컴파일 | 오류 없음. |

남은 동작: 여백(x=-5)에서 누르고 띠 안(x=5)에서 떼면 상태창이 열린다. 반대 방향은 열리지 않는다. 다른 전투 버튼처럼 뗀 좌표로 판정한다.

추가한 검사는 탭 함수를 직접 호출하고 FEVER 시간은 0.1초를 직접 넣으므로 실제 터치의 누름·뗌 흐름과 프레임에 따른 감소는 증명하지 않는다. 여백은 안전 영역의 가로/세로 비가 0.5보다 클 때 생긴다. 모델은 바꾸지 않아 .NET 모델 검사는 실행하지 않았다. 빌드와 수동 조작, Android 실기기의 터치 좌표·안전 영역·멀티터치는 확인하지 않았다.

## 2026-12-22 · 구간 지도 배분 조합

기준은 `main`의 `212634a`에 커밋 전 작업 변경을 더한 상태다. 상점·이벤트·정예·특수 전투의 수를 1~상한에서 뽑고 섞어 놓도록 `Voyage.Chart`를 바꿨다.

| 범위 | 확인 결과 |
| --- | --- |
| 분포 측정 | 지도 30,000장. 네 종류가 모두 상한인 지도 1.13% → 0.01%, 같은 종류가 길로 바로 이어진 지도 74.6% → 0.1%, 2~9번째 층의 일반전 비율 평균 44.4% → 50.9%, 최소 0% → 31.3%. |
| 턴제 모델 검사 | `tools/TurnChecks` 통과. 종류마다 한 칸 이상과 절반 이하 조건을 추가했다. |
| Unity EditMode | 43건 통과, 실패와 건너뜀 0건. |
| Unity PlayMode | 22건 통과, 실패와 건너뜀 0건. |
| Windows 빌드 | 일반 빌드 성공. 실행 파일은 실행해 보지 않았다. |

검수·흐름 빌드는 다시 만들지 않았다. 지도 화면과 난이도 체감, Android 실기기는 확인하지 않았다.

## 2026-12-22 · 턴제 사용성 개선 7건

기준은 `main`의 `ec0dd92`에 커밋 전 작업 변경을 더한 상태다. 항목은 [구현 계획](../IMPLEMENTATION_PLAN.md)의 결정 기록을 따른다.

| 범위 | 확인 결과 |
| --- | --- |
| 턴제 모델 검사 | `tools/TurnChecks` 통과. |
| Unity EditMode | 특수 전투 배분까지 반영한 뒤 43건 통과, 실패와 건너뜀 0건. |
| Unity PlayMode | 같은 변경본에서 22건 통과, 실패와 건너뜀 0건. |
| Windows 빌드 | 같은 변경본에서 일반·검수·흐름 빌드 3종 성공. 실행 파일은 실행해 보지 않았다. |

QA는 지도 변경 전 코드를 읽는 정적 검토만 했고, 10층 구간 지도와 갈림길·배분(특수 전투 포함), 딤, 호버는 QA 검토를 거치지 않았다. 화면 배치, 실제 마우스·터치 입력, 핀치, Android 실기기는 확인하지 않았다. 검사는 동작을 직접 호출한다.

## 2026-12-22 · 실시간판 삭제

기준은 `main`의 `85adc6a`에 삭제 작업 변경을 더한 상태다. 사용자 결정으로 `FirstPlayable`과 실시간 코드·검사·`tools/ModelChecks`를 삭제했다. 범위는 [PROJECT_CONTEXT](../PROJECT_CONTEXT.md#2026-12-22-실시간판-삭제)에 있다. Unity 결과는 로컬 `artifacts/tests/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 턴제 모델 검사 | `tools/TurnChecks` 통과. |
| Unity EditMode | `EditMode.xml` 39건 통과, 실패와 건너뜀 0건. |
| Unity PlayMode | `PlayMode.xml` 12건 통과, 실패와 건너뜀 0건. |

검사 수가 줄어든 것은 실시간판 검사를 함께 삭제했기 때문이다. Windows 일반 빌드(`GyuruBuild.BuildWindows`)와 검수 빌드(`BuildReview`)는 성공했고, 만든 실행 파일은 실행해 보지 않았다. 수동 조작과 Android 실기기는 확인하지 않았다. 아래 과거 절의 `FirstPlayable`, `ModelChecks`, 실시간 검수 명령은 삭제 전 기록이며 다시 실행할 수 없다.

## 2026-12-22 · DEV7 복원 전투의 시간 로그 표시

기준은 `main`의 `56541a5`에 커밋 전 작업 변경을 더한 상태다. 전투 시간 누계는 저장하지 않으므로 `[TurnFight]` 로그 끝에 `restored=0|1`을 붙여 복원 뒤의 부분 측정을 구분한다. 저장 형식은 바꾸지 않았다. `TurnVoyageSceneTests`에 2건을 추가했다. 로그는 로컬 `artifacts/tests/`에 남겼으며, 적용 뒤의 `EditMode.xml`·`PlayMode.xml`은 이후 실행이 덮어썼다.

| 범위 | 확인 결과 |
| --- | --- |
| 수정 전 실패 확인 | 검사만 추가한 `PlayMode-before.xml`에서 22건 중 `RestoredFightIsMarkedInTimeLog`·`ResumedFightIsMarkedInTimeLog` 2건 실패, 20건 통과. |
| Unity PlayMode | 코드 적용 뒤 `PlayMode.xml` 22건 통과, 실패와 건너뜀 0건. |
| Unity EditMode | `EditMode.xml` 84건 통과, 실패와 건너뜀 0건. |

모델은 바꾸지 않아 .NET 모델 검사는 실행하지 않았다. 추가한 검사는 로그 함수를 직접 호출하므로 승리 연출 끝의 출력 시점은 증명하지 않는다. 승패가 확정된 기록에 다시 접속하면 결과만 반영하고 `[TurnFight]`를 남기지 않으므로 치른 전투 수와 로그 줄 수가 다를 수 있다. Android 실기기는 확인하지 않았다.

## 2026-12-22 · DEV7 포커스 이탈 시 터치 초기화

기준은 `main`의 `31ffd6f`에 커밋 전 작업 변경을 더한 상태다. 앱·창을 벗어날 때 전투의 누름과 메뉴의 누름을 버리도록 `TurnVoyage.OnApplicationPause`를 바꾸고 `TurnVoyageSceneTests`에 5건을 추가했다. 로그는 로컬 `artifacts/dev1222/`에 있다.

| 범위 | 확인 결과 |
| --- | --- |
| 컴파일 | Unity 6000.7.0f1에 포함된 C# 컴파일러로 기존 빌드 응답 파일을 써서 `Subcom.Runtime`과 `Subcom.PlayMode.Tests` 성공. 에디터를 통한 컴파일은 아니다. |
| 정적 검토 | 변경한 코드와 검사의 접근 이름·초기 상태·저장 격리를 대조했다. |
| 수정 전 실패 확인 | `TurnVoyage.cs` 변경만 뺀 `PlayMode-before.xml`에서 20건 중 `FocusLossDropsHeldFightTouch`·`PauseDropsHeldFightTouchWithoutChangingBattle`·`FocusLossDropsHeldMenuTouch` 3건 실패, 17건 통과. |
| Unity PlayMode | 변경을 되돌려 넣은 `PlayMode-after.xml` 20건 통과, 실패와 건너뜀 0건. |
| Unity EditMode | `EditMode-after.xml` 84건 통과, 실패와 건너뜀 0건. |

첫 배치 실행은 라이선스가 없어 검사 전에 종료 코드 198로 끝났고, Unity Hub를 켠 뒤 위 결과를 얻었다. 빌드와 수동 조작은 하지 않았다. 추가한 검사는 눌린 상태를 직접 넣으므로 실제 터치 흐름은 증명하지 않는다. Android와 Windows의 복귀 시 터치 전달은 확인하지 않았다.

## 2026-12-21 · 턴제 복원 보강

기준은 `main`의 `5bd3820`에 커밋 전 작업 변경을 더한 상태다. Windows 11, Unity 6000.7.0f1 Win64 D3D11, .NET SDK 10.0.402에서 실행했다. 로그는 로컬 `artifacts/dev1221/`에 있다. [실행 방법](UNITY_SETUP.md#검사-다시-실행하기)

| 범위 | 확인 결과 |
| --- | --- |
| 변경 전 기준선 | `TurnChecks`의 `BATTLE_CASES_OK`·`PROGRESS_CASES_OK`, `EditMode0.xml` 64건 통과. |
| 모델 | 변경 후 `TurnChecks` 두 묶음과 `ModelChecks` 42건 통과. 이번에 모델 규칙은 바꾸지 않았다. |
| Unity EditMode | `EditMode1.xml` 84건 통과, 실패와 건너뜀 0건. 신규 20건은 난이도 4종 × 전투 4종을 입력마다 JsonUtility로 저장·복원해 같은 입력의 결과가 일치하는지, 무효 교환 뒤 저장 내용이 그대로인지, 첫 항해·상점·휴식 단계의 항해 기록이 왕복하는지 본다. |
| Unity PlayMode | `PlayMode1.xml` 14건 통과, 실패와 건너뜀 0건. 신규 4건은 `TurnVoyage` 씬에서 첫 항해 두 수 뒤 재진입 시 같은 전투 복원, 패배 확정 기록의 재진입 시 절반 정산 1회, 승리 확정 기록의 보상 1회, 배속과 동작 줄이기 복원을 임시 저장 키로 확인한다. 패배 검사를 수정 전 코드에 돌려 실패를 확인하는 절차는 생략했다. |
| Windows 빌드 | `BuildWin.log`의 `GYURU_DECK_BUILD_OK review=False`, `BuildFlow.log`의 `review=True`. 일반판에서만 컴파일되는 광고 대기 화면 코드를 포함한다. 일반판 실행과 수동 조작은 하지 않았다. |
| 첫 항해 자동 플레이 | 검수판 450×1000에서 `Shots01-player.log`의 `TURN_FLOW_OK shots=140 swaps=6 size=450x1000 restore=true settlement=true`. 두 수 뒤 전투 화면과 이어하기 화면을 눈으로 확인했다. GIF·PDF·인계 폴더는 다시 만들지 않았다. |

같은 날 [사용자 결정 네 가지](../IMPLEMENTATION_PLAN.md#2026-12-21-사용자-결정과-반영)를 반영한 뒤 다시 실행했다.

| 범위 | 확인 결과 |
| --- | --- |
| 모델 | `TurnChecks` 두 묶음 통과. 추가 행동 2회 유물로 다음 웨이브 이동 5회, 이동 감소 상태에서 FEVER 발동 시 이동 복구, 전투 중 자발 정산 거부, 전투 밖 패배 정산 거부, 잔액 100의 패배 환산 7을 추가로 본다. |
| Unity | `EditMode2.xml` 84건, `PlayMode2.xml` 15건 통과. 신규 1건은 전투 중 이전 지도를 살펴본 뒤 같은 전투로 복귀하는지 확인한다. |
| 빌드와 자동 플레이 | `BuildWin2.log`·`BuildFlow2.log` 성공. `Shots02-player.log`의 `TURN_FLOW_OK shots=140 swaps=6 size=450x1000 restore=true settlement=true`. |

강타 대체 조건을 삭제한 마지막 변경본에서 한 번 더 실행했다. `TurnChecks` 두 묶음(대응 모양이 없는 5×5 판의 직선 3이 강타를 취소·약화하지 않는 사례 포함), `EditMode3.xml` 84건, `PlayMode3.xml` 15건, `BuildWin3.log`·`BuildFlow3.log`, `Shots03-player.log`의 `TURN_FLOW_OK shots=140`이 통과했다.

30층 완주 정산과 ×3 개방까지 넣은 최종 변경본도 같은 순서로 실행했다. `TurnChecks` 두 묶음(난이도 네 개의 30층 완주 정산, 완주 후 새 항해 포함), `ModelChecks` 42건, `EditMode5.xml` 84건, `PlayMode5.xml` 15건, `BuildWin5.log`·`BuildFlow5.log`, `Shots05-player.log`의 `TURN_FLOW_OK shots=140`이 통과했다. 30층 완주 결과 화면과 ×3 배속의 실제 재생 시간은 화면으로 확인하지 못했다.

살펴보기 중인 지도의 복귀 버튼과 비활성화한 정산 버튼, 일시정지 창의 바뀐 버튼은 자동 플레이 경로에 없어 눈으로 확인하지 못했다.

미검증은 다음과 같다. Android 기기가 연결돼 있지 않아 DEV7의 터치·안전 영역·배속별 시간과 강제 종료 후 재시작은 확인하지 못했다. 실제 광고·결제 연동, 일반판에서 광고 버튼을 눌렀을 때의 안내 문구, 전투 판 경계 터치 보정은 실행으로 확인하지 않았다. 배치 실행 중 Unity가 `ProjectSettings`의 `MultiplayerManager.asset`·`UnityConnectSettings.asset`을 고쳐 쓰고 `ProjectSettings/Packages/`를 만들었다. 의도한 변경이 아니므로 사용자 확인을 받아 실행할 때마다 되돌렸다.

## 2026-12-19 · DEV1~7과 ART–1219

기준은 `art`의 `6d85647`이며 `main`의 `f0f1cd7`을 포함한다. 첫 항해의 기본 연결을 실시간판에서 턴제판으로 변경했다. [실행 절차](UNITY_SETUP.md#턴제-첫-항해와-인계-자료)와 [기획 절·시험값·검사별 대조](turn1219/runtime-rules.csv)를 참조한다. 아래 로그의 기준 경로는 `artifacts/voyage1219/`다.

| 범위 | 확인 결과 |
| --- | --- |
| 원문과 합성 | `Check-Delivery.ps1 -VerifyBrief`로 원문 5종 SHA256, HTML·PPTX 각각 26장, 합성 77장, 신규 부품 81개와 참조 153개 확인. `interactions.cjs` 합성 상호작용과 흑백 전환 통과. v0.8 `Check-RunePlan.ps1 -Task first` 참조 확인. |
| DEV1~6 모델 | .NET 10.0.300에서 `TurnChecks.log`의 `BATTLE_CASES_OK` 및 `PROGRESS_CASES_OK`, `ModelChecks.log`의 기존 32건 통과. 교환 무효·연쇄·반격·부활·완충·보스·광고 중복과 실패·상품 이월·강화·정산·복귀 검사 포함. 4층 전투 후 5층 상점과 6층 전투에서 복귀하면 4층을 표시하고 다음 진입은 6층이 되도록 수정 후 회귀 검사했다. |
| Unity | 6000.7.0f1 Win64 D3D11의 격리한 프로필에서 `EditMode.xml` 54건, `PlayMode.xml` 6건 통과. 실패와 건너뜀 0건. 신규 턴 모델 검사는 별도 .NET 실행이다. `Pixel84/check.cjs`와 에디터 검사에서 144시트·6,504프레임, 전장 5종, 씬과 신규 부품 참조를 확인했다. |
| 첫 항해 | `TurnReview01` 540×1080 중간 점검, 450×1000에서 무기 회전 좌표와 첫 화면 촬영 시점 수정. `TurnReview04.log` 및 `Shots04-player.log`에서 `TURN_FLOW_OK shots=140 swaps=6 size=450x1000 restore=true settlement=true` 확인. 촬영용 항해 시드 1219, 첫 판 난수 상태 9. 두 수 후 직렬화한 판·예고·탄약·이동을 같은 프로세스에서 다시 읽어 일치 확인. 6수 승리 후 활 선택, 37골드와 환산 보석 3개 확인. 정산 중복 0. |
| 아트와 분기 | [GIF](turn1219/VoyageFlow.gif)의 64장은 실제 첫 항해 절차, 76장은 전투·성장·상점·패배 등 개별 재현이다. 검수 모드에서 게임 입력 함수와 상태를 이용해 촬영했다. [원문 화면 26개](turn1219/screen-map.csv)에 대응하는 F01~08과 H01~12를 [스토리보드](turn1219/Storyboard.pdf)와 [흐름도](turn1219/Flowchart.pdf)에 연결했다. 광고 완료·취소는 모의 콜백이다. GIF는 140프레임 159.19초로 편집했다. |
| 일반판 | `RuneRoute_Turn1219_Win64.log`에서 `review=False` 확인. 빌드 씬 순서, 기존 저장 키와 턴제 키, 촬영 진입점·시험 광고 코드 제외 확인. 배포 ZIP 176파일의 CRC와 실행 파일 일치 확인. 실제 플레이 저장으로 배포본을 구동하지 않았다. |

남은 검증은 Android 모듈과 연결 기기가 필요한 DEV7이다. 안전 영역·최하단 동시 터치·흑백 구분·배속별 동일 입력 및 FEVER 10초·강제 종료 후 재시작·일반전 60~90초 목표를 실기기에서 확인한다. 검수용 자동 입력의 경과 시간은 플레이 시간 측정에서 제외한다. 실광고와 구매·복구, 보스 전 구간의 최종 아트 수량과 밸런스는 보류했다.

## 2026-12-19 · ART–84

기준은 `art`의 `94c2266`이며 `main`의 `f0f1cd7`을 포함한다. 이전 SD에서 얼굴과 신체 비율이 달라진다는 사용자 피드백에 따라 [표정 원화](pixel84/GyuruFaces.png)와 기존 참고 11장을 대조해 [전신 16자세](CODE_GUIDE.md#규루-sd와-전장-타일)를 새로 만들었다. [재현 절차](UNITY_SETUP.md#84색-픽셀-공방)를 사용했다.

| 검사 | 결과 |
|---|---|
| 전신·표정 | `PIXEL84_CHECK_OK`. 384×384 전신 16장과 앞·뒤·인사 24프레임의 최하단 y=299, 표정 4종, 72개 대기·공격 클립의 장비 780칸과 전투 시트에서 겹치는 화소의 일치를 확인했다. |
| 전투 시트 | 무기 36종 · 144시트 · 6,504프레임에서 최하단 y=99를 확인했다. 분리 시트 20개와 스윙 12종의 합성 대조, 비무장 23장 검사 통과. 캐릭터와 무기 36색, 전장 48색. |
| 맵 | 8×8 타일을 30×12칸으로 조립한다. 바람 117종, 물 106종, 화염 105종, 번개 124종, 대지 135종을 확인했다. |
| 브라우저 | `PIXEL84_PREVIEW_OK`. 동작 144개 로드, 속도·프레임·기준선과 전장 5개 교체·취소·초기화, 지도 저장·복원 확인. 잘못된 지도 입력 14개는 기존 배치를 유지했다. [캐릭터 시트](pixel84/gyuru.html) 동작 6종은 재생 후 원래 자세로 돌아왔다. 너비 1280과 375에서 표시를 확인했다. [SD 동작 모음](pixel84/GyuruSprite.gif)은 1152×940, 96프레임이고 [전장 비교](pixel84/Gyuru.gif)는 720×288, 270프레임이다. |
| Unity 6000.7.0f1 | `PIXEL84_OK sheets=144 frames=6504 fields=5`. `Models.log` 모델 검사 32개, 별도 프로필에서 `EditMode.xml` 54개, `PlayMode.xml` 6개 통과. 건너뜀 0개. |
| Windows 시작 씬 | `HDDeck.log`의 `GYURU_DECK_SCENE_OK weapons=36 fields=5 poses=3 expressions=4 clips=72` 및 `HDShots-player.log`의 `GYURU_DECK_REVIEW_OK 500x1000`. [무기 세 가지, 앞·뒤·인사, 홈 진입](pixel84/deck) 7장을 촬영했다. [이전 빌드와 같은 크기로 나란히 비교](pixel84/GyuruCompare.png)했다. |
| Windows 실전 | `HDLive-player.log`에서 `BATTLE_ART_LIVE_MODELS_OK count=36`과 `BATTLE_ART_CAPTURE_OK count=13`을 확인했다. [대기와 발동 6쌍 및 일시정지](pixel84/live)를 500×1000으로 저장했다. |
| Windows 배포본 | `RuneRoute_GyuruHD_Win64.log`의 `GYURU_DECK_BUILD_OK review=False`. 빌드의 두 씬 순서, 회사·제품명과 기존 저장 키를 대조했다. 런타임 DLL에서 두 검수 인자 및 자동 촬영기가 빠졌음을 확인했다. ZIP 174개 파일의 CRC 검사 통과. |
| 턴제 시안 | 전투 시안 31장에 새 규루와 보정한 섬광 위치를 반영했다. 두 해상도에서 각각 77장 합성, 조작 검사와 1219 원문 대조 통과. 신규 부품 81개와 참조 경로 153개를 확인했다. |

검수 로그는 로컬 `artifacts/gyuru-sprite/`에 있다. 게임 진입과 전투는 저장을 격리한 검수판에서 자동 촬영했다. 144개 클립의 전체 검사는 파일과 재생기 기준이다. 실제 전투는 `FirstPlayable`의 실시간 모델이 발동하는 대기·단발·스윙을 대상으로 했다. 배포본 키보드·마우스 수동 조작, Android 기기 표시·성능과 턴제 런타임은 미검증이다.

## 2026-12-19 · ART–1219

기준 커밋 `f0f1cd7`에서 [검수 절차](UNITY_SETUP.md#턴제-ui-1219)를 적용했다. 저장소에 없는 실행 로그는 `artifacts/turn1219/qa/`에 보관했다.

| 대상 | 결과와 범위 |
|---|---|
| 납품 검사 | 기본 검사와 `-VerifyBrief` 통과. 기획 원문 5개 SHA256, 화면안 HTML·PPTX 각 26장, 출력 77장, 신규 PNG 81개, 참조 PNG 163개. |
| 브라우저 | 540×1200과 1080×2400에서 각 77장 합성, 경계·연결·누락 검사 통과. 적 선택과 공격 예고 분리, 무효 교환, 6개 권총, 적 차례, FEVER 발동·일시정지, 보스 취소·약화, 웨이브·보상, 복귀와 흑백 전환을 확인했다. |
| Unity 6000.7.0f1 | 첫 임포트 검사에서 완전 불투명한 게이지 부품이 검출됐다. 세 가지 채움의 모서리를 투명 처리하고 출력 검사에 알파 최솟값 조건을 추가했다. 재실행 `UnityFinal.log`에 `TURN_ART_1219_OK screens=77 parts=80`, 별도 보스 시트 검사 포함, 종료 0. |
| 기존 모델 | `ModelChecks.log` 32개 통과. 새 턴제 규칙은 검수용 상태로만 표시한다. |

실기기 터치, Android 성능, 턴제 런타임, 실제 광고와 복원은 이 검사 범위에서 제외했다.

## 2026-12-18 내부 기획 v0.8과 작업 분담

기준은 RR `96eedf4`의 실행 코드와 2026-12-17 원문이다. [참조 검사와 모델 검사 실행법](UNITY_SETUP.md#기획-참조-검사)을 따른다. 기획서와 화면 구성은 읽기 전용으로 대조했다.

| 검사 대상 | 확인 결과 | 범위 |
|---|---|---|
| 원문 일치 | 5개 모두 `20261217.zip` 내부 파일과 바이트 일치 | 기획서 MD·PPT, 화면안 HTML·PPT, Flow HTML. [목록](planning/rune-v08.json)에 SHA-256 기록 |
| 작업과 참조 | 13개 작업, 기획서 31개 절, HTML 화면 30개, 담당 13개 그룹의 파일 44개 | 두 PPT는 각각 68·31쪽. 표시한 화면 쪽수의 범위, Flow `#play`·`#sys`, 파일 존재와 담당 중복을 확인 |
| S05~S07 | 시작판에서 두 교환을 독립적으로 적용해 각 결과판 64칸과 강조 좌표 일치 | 화면안에 그려진 직선과 사각형을 대조. 실제 전투 중 피해·장전·방어 판정은 미검증 |
| 검사 도구 독립 시험 | **32건 통과, 실패 0건** | 기본·목록·작업별 조회 15건, 잘못된 참조 및 ID 거부 8건, 공유 파일·출력·입력 검증 6건, 메모리에서 바꾼 도해 오류 감지 3건 |
| 기존 모델 | **32건 통과, 실패 0건** | .NET SDK 10.0.300. 기존 Combat 18건, Realtime 9건, Campaign 5건. `dotnet run --project ./tools/ModelChecks/ModelChecks.csproj --no-restore`로 재실행 |

로컬 `artifacts/workflow/20261218/`에 `ModelChecks.log`, `RunePlanIndependent.log`와 독립 검사 재현용 `Test-RunePlanIndependent.ps1`을 보관했다. 오류 입력은 임시 작업 목록과 메모리상의 화면안으로 시험했다. 이 폴더는 Git에서 제외한다.

이번 범위는 작업 규칙과 참조 도구다. Unity 프로젝트와 게임 리소스는 바꾸지 않았다. 첫 항해 구현, Unity 컴파일·플레이, Android 실기기, 실제 로그인, 결제·광고 및 이용자 관찰은 이번 결과에 포함하지 않는다.

## 2026-12-16 시작 표지

- 빌드 목록에서 첫 씬이 `FirstPlayable`이고 씬에 `PrototypeRunner`가 연결되어 있음을 확인했다. `RunArtwork`의 표지 관련 참조 6개를 원본 PNG 및 메타 파일과 대조했다. 표지는 941×1672의 [cover.png](../UnityProject/Assets/Subcom/Art/Backgrounds/Shared/cover.png)다.
- Unity 6000.7.0f1에 포함된 Roslyn으로 런타임, 에디터, EditMode 테스트, PlayMode 테스트 어셈블리 4개를 컴파일했다. 오류와 경고는 없었다.
- [그림 연결 검사](../UnityProject/Assets/Subcom/Tests/Editor/LobbyArtworkTests.cs)와 [표지 대기·홈 전환·재진입 검사](../UnityProject/Assets/Subcom/Tests/PlayMode/RealtimeSceneTests.cs)를 추가했다. 이번에는 Unity Test Runner 실행, 실제 화면 표시와 터치까지 확인하지 못했다.

## 2026-12-15 아트 폴더 통합 후

- Unity 프로젝트 PNG 1,561장이 모두 [Subcom/Art](../UnityProject/Assets/Subcom/Art)에 있다. 이동 전후 그림과 기존 메타 파일의 내용이 일치하고 폴더 12개의 메타 파일이 추가됐다.
- [SpriteIndex.csv](../UnityProject/Assets/Subcom/Art/SpriteIndex.csv) 1,108행의 상대 경로·GUID·SHA-256을 실물 파일과 비교했다. 검수 카탈로그의 그림 ID 159개와 모델 키 36개는 각각 기존에 연결된 GUID와 일치했다. 원본 시트와 생성 텍스처 202쌍의 SHA-256도 일치했다.
- 씬·프리팹·에셋·클립의 GUID를 프로젝트와 Unity UI 패키지에서 대조했다. 찾을 수 없는 참조는 없었다.
- ModelChecks 32개가 통과했다. Unity 6000.7.0f1의 Roslyn과 참조 라이브러리를 사용해 런타임 및 에디터 어셈블리 4개를 컴파일했다.
- Unity 배치 실행은 라이선스 클라이언트 연결 실패로 테스트 시작 전에 종료됐다(코드 199). 폴더 변경 후 에디터 임포트, EditMode·PlayMode와 실제 화면은 확인하지 못했다.

## 폴더 통합 전 아트 검수

2026-12-15에 `RR`의 `06e9c08`에서 분기한 아트 작업을 Windows와 Unity 6000.7.0f1에서 확인했습니다. [실행과 재검사 방법](UNITY_SETUP.md)

| 검사 | 확인 결과 |
| --- | --- |
| .NET ModelChecks | 32개 통과 |
| Unity EditMode | 39개 통과. 메인과 장비 배경, 호흡 순서와 주기, 상의 레이어를 확인했다. 장비 36종의 동작과 효과, 룬과 포션의 순서, 동일 속성 장비의 슬롯 구분 검사 포함 |
| [메인과 내 장비](art01/index.html) | 배경 2장, 호흡 10프레임과 착용 레이어 4장의 SHA-256을 V5.2 원본과 대조했다. Windows 500 × 1000에서 메인, 미착용, 중장갑 각각 11회 촬영했다. 0초와 3.2초의 PNG가 일치하고 1.6초는 달랐다. 발과 하단 UI는 고정됐다. |
| 검수 페이지 | 데스크톱과 모바일 너비에서 43개 화면, 세 가지 호흡의 일시정지, 한 프레임 넘기기와 반복 재생, 화면 분류와 화살표 이동을 확인했다. |
| V5.2 실전 동작 | FirstPlayable 검수 플레이어에서 장비 36종을 각각 출항시켜 실제 공격 이벤트, 발동 시트 및 피격 효과를 대조했다. 36종 모두 통과 |
| [실전 캡처](art01/Battle) | 500 × 1000에서 풍·수·지·화·뇌, 적 4종, 보드 3종을 포함해 여섯 장비의 대기와 발동 12장, 일시정지 1장 촬영 |
| 그림 연결 | 전장과 전투 UI 44개의 GUID와 SHA-256, 모션 시트 202장의 원본 및 생성 텍스처를 V5.2와 대조했다. 기존 호흡 그림과 정지 적의 런타임 참조를 해제했다. |
| Unity PlayMode | 5개 통과, 실패와 건너뜀 0개 |
| [아트 검수](../UnityProject/Assets/RuneRoute/Editor/ArtReviewQA.cs) | 카탈로그 그림 159개, 시트 202장, 128 × 128 프레임 7,409개, 클립 612개, 13개 레이어와 모델 36종의 전환 확인 |
| 게임과 검수 씬 | 화면 목록에서 복귀 버튼 입력 후 FirstPlayable 생성, 장비 그림 36개·방어구 5개·패시브 4개 확인, 검수 씬 재진입 통과 |
| 화면 진행 | 장비 장착, 패시브, 출항, 룬 교환, 일시정지와 재개, 첫 승리, 상점과 체크포인트 복귀, 휴식 강화, 정산과 다음 구간 확인 |
| [화면 캡처](art01/Preview) | 기본 화면 22장 외에 360 × 800, 390 × 844, 7×7과 5×5 보드, 휴식 강화까지 총 27장 생성 |
| Windows 64비트 | 두 씬을 포함한 플레이어 빌드 성공. 검수용 ZIP의 파일 무결성과 두 씬의 포함 여부 확인 |

검수 씬의 수치는 연출용입니다. 이 결과에는 Android 설치와 실기기 터치, 장시간 메모리 사용량, 상용 결제 검증이 포함되지 않습니다. Windows 실행본은 빌드 폴더에 두고 Git에서 제외했습니다.

## 2026-12-23 전체 검토 후속

Unity 6000.7.0f1 복사본 프로젝트에서 실행. 결함 수정 후 EditMode 59/59·PlayMode 80/80, 재미·편의 반영 후 EditMode 67/67·PlayMode 86/86, TurnChecks(BATTLE_CASES_OK, PROGRESS_CASES_OK). 화면 배치 육안 확인, 소리 청취, Android 실기기는 미검증.
