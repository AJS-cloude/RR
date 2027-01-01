# 코드와 아트 연결

[UnityProject/Assets](../UnityProject/Assets) 아래의 실행 경로를 기준으로 합니다.

| 역할 | 편집 위치 |
| --- | --- |
| 시작 씬과 Windows 빌드 | 시작 씬은 `TurnVoyage`다. [GyuruBuild.cs](../UnityProject/Assets/Subcom/Editor/GyuruBuild.cs)는 일반판을 `TurnVoyage`, `GyuruDeck` 순으로 빌드한다(검수 빌드는 촬영을 위해 반대 순서). 에디터에서 열린 씬이 없으면 [StartSceneSetup](../UnityProject/Assets/Subcom/Editor/StartSceneSetup.cs)이 `TurnVoyage`를 연다. [GyuruDeck.cs](../UnityProject/Assets/Subcom/Runtime/GyuruDeck.cs)는 메인에서 여는 무기 체험 화면이다. |
| 공용 타입 | [Realtime](../UnityProject/Assets/Subcom/Runtime/Realtime)에는 `Element`, `Gear`(장비 이름), `WeaponKind`만 남아 있다. |
| 장비 그림 | [EquipmentArtwork](../UnityProject/Assets/Subcom/Runtime/EquipmentArtwork.cs)와 [연결표 생성기](../UnityProject/Assets/Subcom/Editor/EquipmentArtworkBuilder.cs) |
| 검수 전용 화면 | [RuneRouteDraft](../UnityProject/Assets/RuneRoute/RuneRouteDraft.cs)가 항구, 항로, 전투, 기착지, 모션 공방 화면을 구성합니다. [VoyageState](../UnityProject/Assets/RuneRoute/VoyageState.cs)는 세션 안에서만 유지됩니다. |
| 모션과 레이어 | [RuneMotionV5](../UnityProject/Assets/RuneMotionV5)의 재생·생성 코드, [MotionStage](../UnityProject/Assets/RuneRoute/MotionStage.prefab)의 13개 레이어 |
| 그림과 모델 경로 | [Bindings.json](../UnityProject/Assets/RuneRoute/Editor/Bindings.json)의 경로는 `UnityProject` 기준입니다. 기존 Subcom 그림 149장을 GUID로 대조해 연결했습니다. |

## 턴제 플레이 경로

[Turns](../UnityProject/Assets/Subcom/Runtime/Turns) 기준이다. `Realtime.Element` 등의 공용 타입을 쓴다. 이전 실시간판과 그 저장은 2026-12-22에 지원을 끝냈다.

| 폴더 | 넣는 것 |
| --- | --- |
| `Turns/` | `TurnVoyage`의 생명주기, 전투 밖 입력(`Input`), 공용 그리기(`Canvas`), 저장(`Save`) |
| `Turns/Battle`, `Turns/Progress` | Unity에 의존하지 않는 전투·항해 규칙. `tools/TurnChecks`가 함께 컴파일한다. |
| `Turns/CombatView` | 전투 화면. 입력은 `FightInput`, 모델에 보내는 명령은 `FightCommands`, 재생 순서는 `FightPlayback`, 사건별 연출은 `FightEvents`, 발사 목록과 연발·근접 궤적·보호막은 `FightVolley`. 계열별 값은 `AttackMotion` 표에서 바꾼다 |
| `Turns/Screens` | 전투 밖 화면. 화면 하나에 파일 하나를 두고, 길어지면 `…View`로 그리기를 나눈다. |
| `Turns/Services` | 화면과 무관한 기능과 외부 연결 경계(소리, 진동, 계정, 광고) |
| `Turns/Data` | 이야기 문구와 그림 묶음 |

무언가를 더할 때 고치는 곳은 다음과 같다.

- **무기 계열의 수치**: `Battle/WeaponSpec.cs`의 행. 저장한 무기 번호가 행을 가리키므로 `WeaponKind` 순서를 바꾸지 않는다. 계열 수를 늘리려면 번호 규칙(등급 × 12 + 계열)과 저장 호환을 먼저 정한다.
- **무기 계열의 공격 연출**: `CombatView/AttackMotion.cs`의 행. 피해, 발수, 순서는 바꾸지 않는다.
- **효과음**: `Services/SoundBoard.cs`의 `Sfx`와 `Tones`에 같은 순서로 더하고, 전투 사건에서 내려면 `FightEvents.EventSound`에 연결한다.
- **화면**: `Leaf`에 값을 더하고 `Screens`에 파일을 만든 뒤 `VRender`와 `VBack`에 연결한다.
- **씬 검사**: `TurnVoyageSceneTests.{주제}.cs`. 공용 도우미와 준비·정리는 `TurnVoyageSceneTests.cs`에 둔다.

| 책임 | 위치와 연결 |
| --- | --- |
| 실행과 입력 | `TurnVoyage.cs`가 생명주기와 화면을 관리한다. `Canvas`와 `CombatView/FightInput`의 입력을 턴 모델과 항해 모델에 보낸다. 전투 밖에서는 `Go`가 화면 전환마다 누르던 입력을 버리고 `VTapGuard`(0.35초) 동안 잠근다. 잠금 중 새로 누르면 그때부터 다시 잠근다(`Input.VTapLocked`, 상점 구매 잠금에도 적용). `Done`을 거치는 동작은 같은 화면에 남아도 잠긴다. 전투 입력(`FightInput.FightPointer`)은 FEVER 확인창(`FeverPrompt`)에서만 이 잠금을 본다. 이어하기와 일시정지 ‘계속하기’ 직후의 연타가 발동·턴 종료를 누르지 않게 하며, 상단 일시정지·배속 버튼과 그 밖의 전투 조작은 잠그지 않는다. 전투 밖 뒤로 가기(Escape)는 `Input.VPressBack`이 같은 잠금을 거쳐 `VBack`에 넘긴다. 화면의 뒤로·취소와 같은 동작만 하며, 상점 구매 확인은 구매 취소, 광고는 미완료 처리, 그 밖의 항해 중 `Main`은 항해 일지로 간다. 메인·지급 결과·정산 결과와 중단한 전투의 항해 일지는 반응하지 않는다. 전투 중 Escape는 `FightInput`이 따로 처리한다. 화면을 추가하면 `VBack`의 목적지도 정한다. |
| 전투 | `Battle/TurnBoard`에서 교환을 판정한다. `TurnBattle`이 룬·무기·적·승패를 확정하고 `TurnEvent`를 만든다. `CombatView`는 정해진 순서로 재생한다. 화면 재생이 피해를 다시 적용하지 않는다. 화염 룬, 단일 공격, 다중 공격의 첫 표적은 `PickEnemy`가 정한다. 살아 있는 지정 적이 먼저이고, 없으면 교환마다 처음 필요할 때 하나를 뽑아 쓰러질 때까지 유지한다(`focus`는 저장하지 않으며 `Target`을 바꾸지 않는다). 번개·광역은 전원이고 광역은 표적을 뽑지 않으며, 다중의 둘째는 따로 고른다. |
| FEVER 일괄 처리 | 기본 5초(시간 유물 +1초, `FeverLength`). FEVER 중의 교환은 매치·낙하·연쇄와 강타의 직선 4·네모 대응만 바로 처리하고, 룬 효과와 모양은 정산 단계마다 `TurnBattle.Pending`(`FeverStep`, 저장함)에 쌓는다. `Tick`이 만료를 처리할 때 `Release`(`Battle/TurnBattle.Fever.cs`)가 단계 순서대로 룬(바람 장전 포함), 충전, 무기를 한 번씩 적용하고 `Release` 사건을 낸 뒤에 처치·승리·웨이브·적 차례를 판정한다. 탄약은 FEVER 소모량이고 보호막 스킬의 타일 제거는 하지 않는다. `CombatView/FightFever`는 FEVER 중 쌓인 양을 보이고, `FeverEnd`와 `Release` 사이의 타격 사건은 재생하지 않고 합친다. FEVER 중의 판 연출 길이는 `FightDuration`의 고정값이며 배속을 쓰지 않는다. |
| 적 역할과 보스 차이 | `TurnEnemy.Role`(`TurnRole`, 저장 값이므로 뒤에만 더한다)은 일반·특수 전투의 11층부터 `TurnBattle.PickRoles`가 정하고 `ApplyRole`·`PlanRole`이 수치와 예고를 만든다. 전투를 만들 때 `Traits`(현재 `NewTraits` 4)를 남기며 이어 하는 전투는 새 웨이브에도 그때의 규칙을 따른다. 1 이하는 역할과 보스 차이가 없고, 3 이하는 폭풍방패의 속성·탄 능력이 없다. 속성 감소·면역(`FireCut`, `LightningCut`)은 타일 타격이 `HitElement`를, 화상은 `TickEffects`를 거치며 면역에 막힌 `Hit`의 `Text`는 `면역`이다. 무기의 기본 피해는 속성이 없어 `HitEnemy`로 바로 가며 감소·면역을 받지 않는다(룬 추가분과 번개 룬의 해제 횟수는 아래 ‘룬’). 다른 속성 타일은 항상 통하므로 피해를 줄 수 없는 적은 없다. `Raging`은 약화와 대지 약화를 증가로 바꾸며 `Damage`, `Forecast`, `Hurt`가 함께 읽는다. `AmmoBurn`은 공격·강타를 실행할 때 한 번 용량 기준 올림으로 탄을 줄인다. `LightningBreak`(폭풍방패 10)가 있으면 `HitElement`가 번개 타격을 세고, 채운 타격까지 막은 뒤 번개 면역을 없애고 방어막을 지우며 `Groggy` 2를 건다. 타일 정산은 연쇄 단계마다 1회 센다. `Groggy`는 `EnemyTurn`에서만 줄고 `Rank`가 0을 돌려줘 예상 피해에서 빠진다. `Disabled`에 넣지 않는다(풀릴 때 `Plan`을 다시 불러 예고가 바뀐다). `LightningBreak`가 0인 저장 전투는 면역을 유지한다. 폭뢰낭(`SparkSac`)의 `Ready`는 터질 때까지 남은 턴이므로 취소·기절·빙결에서 `Plan`을 다시 부르지 않는다. 폭발은 공격 강화를 받지 않으며 `Forecast`와 `Execute`가 같아야 한다. 30층 보스의 고정 피해는 `VaryBoss`, 2단계 반사는 `HitEnemy`에 있다. 준정예·정예·보스의 구성은 `Progress/Voyage.Foes.cs`가 시드, 층, 지나온 칸으로 계산해 `Voyage.FoeRole`로 `TurnBattle.Create`에 넘기며 저장하거나 난수를 쓰지 않는다. 이 뽑기의 순서를 바꾸면 진행 중인 항해가 달라진다. `Voyage.RosterRule`은 출항할 때 정해 0(이전 항해, `Traits` 2), 1(보스는 수문장), 2(10층 보스를 이긴 뒤라 10·20층에 폭풍방패 추첨)를 남긴다. `Voyage.RosterSet`이 0인 항해는 정예 목록에 피뢰기사·잿불거인·분노장수가 없고 `Traits` 3으로 전투를 만든다. 북채장수의 3연타는 첫 타에만 `ChargeBonus`를 더해 총 4A이며 `Forecast`와 `Execute`가 함께 읽는다. 준정예는 `Elite`가 아니고 `SemiElite`이며, 구름선장은 0번 칸에서 소환하고 쓰러지면 소환병이 풀린다. 임시 그림·색조는 `CombatView/TurnVoyage.FightEnemies.cs`의 `RoleSprites`·`RoleTints`다. |
| 항해 | `Progress/Voyage`의 항로·장비·상점·보상과 거래 번호를 `TurnVoyage.Port/Route/Map/Outfit/Shop/Reward`에서 연결한다. `VoyageServices.Provider`는 Unity 메인 스레드에서 요청 번호와 완료 여부를 돌려준다. |
| 룬 | RR-PLAN-RUNE-1230. `Progress/RuneRules.cs`(개체·칸·난수), `Progress/RunePouch.cs`(가방 6·보관함 40·장착·파편·합성), `Progress/RuneBonus.cs`(짝·공명·상한), `Progress/Voyage.Runes.cs`(항해 연결). 저장은 `Voyage.Pouch`, `VoyageWeapon.Sockets`, `Outfit.Sockets`, `Product.WeaponSockets`, `Voyage.RuneState`이며 format 3에 항목만 더했다. 없는 항목은 `FillSockets`가 빈 룬과 기본 칸으로 채운다(출항 권총 2칸, 그 밖은 티어 수). 칸 난수는 `RuneState`(항구 상점은 `RandomState`에서 갈라낸 값)를 쓴다. 상품 장비는 `CopyGear`로 복사해 보유한다. 합성·도감 화면은 없다(장착 화면은 아래 ‘룬 장착 화면’ 행). **획득**(`Progress/Voyage.RuneSources.cs`): `DrawPack`이 정예 50·보스 100%로(일반·특수는 0) `RewardPack.Runes`에 하나를 넣고(`RuneRules.RollDropTier`, 30층 보스는 희귀 이상, 보스는 `Product.RuneOther`의 둘 중 하나) 난수는 `RuneState`만 쓴다. `SelectPack`이 `Items` 뒤로 옮기며 원소를 고르거나 가방이 가득 차면 `Claim`이다(`Accept` 0·1은 원소, 그 뒤 번호는 `BagRune`의 교체 순서, 교체한 룬은 파편 없이 사라진다). 첫 항해의 `ChooseFirst`는 보관함에 물·번개를 주고 `ChooseStarterRune`이 세 번째를 한 번 준다(화면 S6). `Settle`은 난이도별 10·20·30층을 이긴 첫 번에 `RuneMilestones`·`MilestoneRunes`를 남기며 보관함 한도를 넘겨 준다. 항구 상점은 날짜가 바뀔 때 `PortRune` 하나(시드·날짜·산 개수로 고정, 광고로 바뀌지 않음)를 진열한다. `BuyPortRune`은 화면을 열 때의 진열 번호와 산 개수(`PortRunesBought`)가 다르면 거부하고, 하루 3개(`PortRuneLimit`)까지 다음 룬을 이어 진열한다. `MergeRunes`·`ExchangeRune`은 항구 전용이다. 시작 배치는 무기 종류별 `RunePouch.Layouts`이고 `SetStartRune(kind, index, id)`로 정한다. 도감은 `RunePouch.Codex`의 25비트다. 상품 번호는 `RuneRules.Code`(원소+5×(티어-1))다. **전투**: `BattleWeapons`·`BattleBonuses`가 시작할 때의 효과를 `TurnWeapon.MainRune`(주 룬, 첫 칸)·`Pair`·`Extra`와 `TurnBonuses`에 담는다. 주 룬은 스킬의 상태 이상과 같은 색 타일 충전 2를 정한다. 원소 추가 피해는 공격 한 번에 적마다 첫 타격에만 그 적에게 줄 기본 피해를 기준으로 더하고 `Spare`에 소수를 쌓으며, 감소·면역은 추가분에만 적용하고 짝과 합쳐 50%를 넘지 않는다. 번개 룬 무기 공격은 면역 해제 횟수를 적마다 한 번 센다. 원소 갑옷(`TurnEnemy.ArmorCut`)은 무기 피해만 줄인다. 착용 화염 룬의 반격(`Bonuses.Counter`)은 적 타격마다 화염 피해이며 적의 반격·가시를 부르지 않는다. 장비 쪽은 `RuneSockets`(룬 Id 배열)만 갖고 룬은 `RunePouch`가 소유하므로 장비를 바꾸거나 없앨 때 `Empty`를 먼저 부른다. `Settle`에는 항해 무기 칸을 순서대로 모두 넘기며 `[0]`이 메인 무기다(메인 무기의 룬은 파편이 되지 않는다). `RuneGearBonus.Of`는 계산만 하며 저장한 선택만 켠다. 착용을 실제로 바꾼 뒤마다 `RunePouch.KeepWorn`을 불러 빈 자리를 채운다(부르지 않으면 자동 짝·공명이 켜지지 않는다). 정산 때 보조 무기에 있는 획득 룬은 표시가 없어도 파편이다. 무기 순서 바꾸기(`Voyage.Swap`)는 메인에서 내려가는 무기에 `RunePouch.Demote`를 먼저 부른다. 값은 모두 시험값이며 검사는 `tools/TurnChecks/RuneCases.cs`다. 획득처의 저장 왕복은 `TurnModelTests.RuneSourcesSurviveSavesAtEveryStep`, 보상·항구 상점·정산 화면의 흐름과 다시 열기는 `TurnVoyageSceneTests.RuneSources.cs`가 본다. `Voyage.Swap`은 메인의 획득 룬이 파편 예정이 되는 교환을 `confirmed` 없이 거부한다(`SwapNeedsConfirm`). 지도의 끌기와 정렬은 모두 `VSwapWeapons`(`Screens/TurnVoyage.SwapAsk.cs`)를 거치며, 확인이 필요하면 창을 열고 `순서 바꾸기`를 누를 때만 `confirmed`로 부른다. 창에 적는 룬은 `RunePouch.DemotedRunes`다. 취소 버튼은 연타가 확정으로 이어지지 않게 무기 줄을 덮는다. |
| 아이템 정보 팝업 | `TurnVoyage.ItemInfo.cs`. `VOpenInfo`로 연다. `VDrawInfo`가 뒤 화면을 그린 다음 `vActions`를 비우고 팝업의 동작만 등록하므로 뒤 버튼은 눌리지 않는다. 지도·스크롤은 `VPointer`가 막는다. `Go`와 화면·단계 변경 때 사라진다. |
| 음량·진동 | 소리는 `Services/SoundBoard.cs`, 진동은 `Services/Haptics.cs`가 재생과 기기별 설정을 맡는다. `Screens/TurnVoyage.Volume.cs`의 막대는 뗄 때 저장한다. `Haptics.Buzz`는 `FightEvents`에서 HP가 준 피해를 재생할 때 부른다. Android 분기는 에디터 검사로 컴파일되지 않으므로 바꾸면 Android 컴파일을 따로 확인한다. `Handheld.Vibrate` 참조는 빌드에 VIBRATE 권한을 넣기 위한 것이라 지우지 않는다. |
| 시작 화면 | `TurnVoyage.Cover.cs`가 앱 실행 때 한 번 표지를 그린다. 'Google로 로그인'·'게스트로 시작'(로그인 상태면 '시작')·'데이터 관리' 버튼이 진입점이다. 표지가 덮은 동안에는 지도·스크롤 입력을 받지 않는다. |
| 계정·데이터 관리 | `AccountServices.cs`의 `IAccountServices`가 SDK 경계이며 `Provider`는 기본 null이다(실제 Google SDK·서버 미연결). 화면은 `TurnVoyage.Account.cs`. 서버를 덮기 전에 항상 `Fetch`로 비교하고(덮기 확정 뒤에도 다시 확인), 기록이 다르면 사용자가 고른다. 빈 서버에 로그인만으로 올리는 것은 이 휴대폰의 첫 로그인뿐이며(`Linked` 표시), 이후에는 묻는다. 서버 기록은 `VTryAccept`(저장 검증과 전투 일치)를 통과해야 적용하며, 직전 두 저장 칸을 `Before0`·`Before1`에 남기고 씬을 다시 연다. 보존본은 마지막 적용 직전의 한 부뿐이라 다시 적용하면 그 전 기록은 남지 않으며, 되돌리는 화면은 없다. 실제 SDK를 연결할 때는 서버의 조건부 쓰기(확인 뒤 `Backup` 사이의 변경 거부)와 화면을 벗어나 버린 요청의 중복·뒤늦은 완료 처리가 필요하다. 서버 기록 적용·서버 덮어쓰기·기록 삭제·계정 삭제는 확인 2단계다. 손상 저장(읽기 전용)에서는 백업하지 않는다. 화면을 옮기면 대기 요청을 버려 늦은·중복 응답을 무시한다. 토큰과 계정 정보는 저장하지 않는다. |
| 설정 | 메인의 **설정**(`VOpenSettings`)이 데이터 관리 화면을 연다. 표지의 데이터 관리와 같은 화면이며 뒤로 가면 메인이다. |
| 항로 지도 | `TurnVoyage.Map.cs`가 현재 10층 구간(1~10, 11~20, 21~30)의 배치, 확대·축소(버튼·핀치·휠), 끌기를 맡는다. 칸·연결·배분은 `Progress/Voyage.Chart.cs`의 `Chart(시드, 층)`이 시드와 구간만으로 정하며 `RandomState`를 쓰지 않고 저장하지도 않는다. 선택지 `Voyage.Routes`는 지금 칸에서 이어진 칸(`NextNodes`)이고, 들어간 칸 번호는 `Voyage.Steps`에 남긴다. `Routes`가 연결과 다른 이전 저장(`OnChart` 거짓)은 저장된 선택지를 한 줄로 따로 그린다. `Chart`를 바꾸면 진행 중인 항해의 지도가 달라진다. 선은 회전해 그리므로 그룹 밖에서 `MapClip`으로 자른다. 배율과 위치는 저장하지 않는다. 보스 앞에는 `Chart`와 층에 넣지 않는 휴식 줄이 하나 있다(지도는 구간당 11줄). `Voyage.RestGate`일 때 `Enter`는 층과 `Steps`를 바꾸지 않고 휴식에 들어가며 `GateFloor`를 저장한다. `BeforeBoss`인 동안 화면은 층수 대신 ‘보스 앞’을 쓴다. |
| 이야기 문구 | 하늘을 나는 배의 이야기 문구와 층별 지역은 `Resources/Story/story.json`, `regions.json`에 있고 `Turns/StoryBook`이 읽는다. 새 열쇠는 `TurnModelTests.StoryDataCoversEveryScreenLine`에 더한다. `tip.fever` 둘째 줄의 `{0}`은 화면이 `battle.FeverLength`로 채운다(`TurnVoyage.FillFever`). `StoryBook.Lines`의 배열은 캐시이므로 덮어쓰지 않는다. 게임 수치와 버튼 이름은 여기에 두지 않는다. |
| 튜토리얼·1회 안내 | 첫 항해 무기는 T1 권총(코드 2)으로 고정이며 새 기록은 이 권총만 등록한다. `IsValid`는 코드 2의 직접 획득 등록을 요구한다. 메인 설명 카드는 `TutorialDone` 전의 메인에서 카드의 '다음' 버튼만 받고 마지막 카드 뒤에 저장해 한 번만 보인다. 출항 전 설명 화면은 `TutorialDone` 전까지 들어갈 때마다 보인다. 상점·휴식·보스 앞 휴식·이벤트·유물·포션·FEVER·보스 강타 안내와 2층부터의 새 안내(`FightMetTip`, 가득 찬 무기 칸, 패배·완주 정산)는 `TurnVoyage.Story.cs`의 `VTip`이 화면 상태로 정하고, 보이는 동안의 다음 입력에서 `Voyage.SeenTips`에 저장한다. 거래 번호는 올리지 않는다. `StoryTip`은 저장 비트이므로 순서를 바꾸지 않고 뒤에만 더한다. 조준 안내(`Aim`)는 `FightTip`의 마지막 순서라 다른 전투 안내(포션 포함)를 먼저 보인다. |
| 첫 항해 조작 안내 | 전투 밖은 `Screens/TurnVoyage.Guide.cs`의 `GuideStep` 표와 `VGuideNow`가 단계를 정한다. `Locks`인 단계는 누를 버튼(`vActions`의 이름)만 남기고 나머지를 딤으로 막는다. 아닌 단계는 버튼에 화살표만 붙인다. 전투는 `CombatView/TurnVoyage.FightGuide.cs`의 `FightLessonNow`가 정하고 `FightPointer`에서 다른 누름을 버린다. 순서는 적 예고, 조준, `?` 도움말, 물, 바람, 턴 종료 자리, 마지막 교환, FEVER의 8단계다(8단계 이하, 확인만 하는 단계 3개 이하로 유지한다). 적 예고·`?`·턴 종료 자리는 모델을 바꾸지 않고, 확인 여부는 저장하지 않는다. 이전 저장의 1층 안내 전투는 FEVER를 뺀 7단계이며 '안내 건너뛰기'가 `TurnBattle.SkipTutorial`로 `TutorialStep`을 -1로 만들어 저장한다. 스킬 모양·강타 대응·특수 적은 처음 마주칠 때의 1회 안내가 맡는다. 첫 보상부터 첫 항로 진입까지는 `StoryTip.Map`을 보기 전에만 나온다. |
| 훈련 섬 | 위의 안내 전투는 항해가 아닌 연습 전투다. `Voyage.NeedsTraining`(안내를 마치지 않았고 `Trained`가 아닌 항구)일 때 '첫 항해 시작'이 `CombatView/TurnVoyage.FightTraining.cs`의 `StartFirstVoyage`로 `TurnBattle.CreateTraining`을 연다. 항해는 `Phase.Port` 그대로이고 저장의 `action`은 비워 둔다. 도중의 상태는 `Logbook.training`(전투 JSON과 확인한 안내 단계)에 따로 저장해, 앱을 닫거나 일시정지의 '항구로'로 나간 뒤 '훈련 이어하기'로 잇는다. 누르면 먼저 확인 창에서 '이어하기'와 '건너뛰기'를 묻고, 창 밖과 뒤로 가기는 닫기만 한다. FEVER 중이면 일시정지한 채로 연다. `ReadDrill`의 검증에 탈락하거나 필드가 없는 이전 저장은 처음부터 하며 항해 기록에는 영향이 없다. 정산·측정·1회 안내 기록을 하지 않는다. 승리·건너뛰기는 훈련 기록을 지우고 `Trained`를 저장한 뒤 출항 준비 화면으로 간다. 새 항해의 1층은 보통 전투다. 모델(`Battle/TurnBattle.Training.cs`)은 HP를 1 아래로 내리지 않고, 일괄 공격 전에는 적을 쓰러뜨리지 않는다. 마지막 교환 뒤 게이지를 150으로 채우며, 쌓은 공격이 있는 일괄 공격은 남은 적을 모두 쓰러뜨리고 없으면 게이지를 다시 채운다. 배경은 임시로 대지 배경에 모래색을 덮어 쓴다. |
| 터치 크기 | 한 변 80이 기준이다. 작게 두는 항목은 `TurnVoyageSceneTests.Touch.cs`의 `LeastTouch`에 적는다. 그림보다 넓게 받을 때는 `VWide`를 쓰거나, `VB`를 동작 없이 그리고 `VLink`로 자리를 등록한다. |
| 전투 배치 | `FightExtraHeight`가 40 이상이면 룬 판이 560에서 600으로 커진다(`FightBoardSize`). 판 위쪽(상태 줄, 무기, 이동·FEVER)은 `FightUpperShift`, 아래쪽(포션, 턴 종료)은 `FightExtraHeight`만큼 내린다. 그리기, 입력, 호버, 첫 항해 안내가 같은 사각형을 쓴다. 높이 1200 기준으로 상태 줄 316~408, 무기 줄 408~520, 판 536~1096, 소모품 줄 1114~1198이다. |
| 타일 도움말·스킬 모양 | `CombatView/TurnVoyage.FightHelp.cs`. 머리줄의 `?`(`FightHelpHit`)나 타일을 0.5초 끌지 않고 누르면 `FightPopup.Help`를 연다. 정보 창이라 시간이 흐르고 FEVER가 끝나면 닫힌다. 길게 누르기는 FEVER 중과 첫 전투의 지시가 있는 동안에는 받지 않으며, 한 번이라도 끌기 거리(18)를 넘긴 누름도 제외한다. 타일 수치는 `TurnBattle`의 값을 그대로 읽는다. 화면의 매치 조각은 ‘타일’이고 ‘룬’은 장착하는 룬에만 쓴다. 스킬 모양 도식(`FightShapePatterns`, `RuneShape` 순서)은 무기 칸, 무기 상세 창, 도움말이 함께 쓴다. |
| 전투 기록 | `ReportFightTime`이 `[TurnFight]` 한 줄을 남긴다. `restored=1`이면 교환 횟수, 잃은 HP, FEVER, 강타 취소는 다시 연 뒤의 값이고 `enemyTurns`(`TurnBattle.EnemyTurns`)만 전투 전체의 값이다. |
| 무기 설명 | 위력·범위·탄창·스킬 문구는 `TurnWeapon`의 `AttackInfo`·`AmmoInfo`·`SkillInfo` 한 곳에서 만들고 전투·상점·보상·컬렉션이 함께 쓴다. 전투 계산도 같은 `Guard`를 읽는다. 무기 자체에는 속성이 없고 상태 이상은 주 룬이 있을 때 `SkillInfo`에 붙는다. 공격 효과는 바람 효과 그림을 실행 중에 희게 바꿔 쓴다(`FightActors`의 `WhiteCopy`, 흰색 원화는 없다). 지금 한 번에 쓰는 탄약은 `TurnBattle.AmmoCost`다. |
| 지도 안내 | 보스·공개 범위는 지도 창 밖 위쪽 한 줄에 둔다. 1회 안내와 다음 칸 효과는 `MapNoticeY`가 다음 칸과 지금 칸을 덜 가리는 쪽(위·아래)에 놓는다. |
| 딤과 뒤 버튼 | 뒤 화면을 가리는 창을 더하면 `VPopupOpen`(지도·스크롤·안내 차단)과 `VBack`의 닫기, `Go`의 초기화에 함께 더한다. 딤을 새로 만들면 `vActions`에서 가려진 동작을 빼고, `VReachable`이 가려진 버튼에 거짓을 돌려주게 한다. 그러지 않으면 `VB`가 뒤 버튼을 눌린 모양으로 그린다. 딤 위에서도 누를 수 있는 버튼(전투 일시정지)은 딤 뒤에 다시 그린다. |
| 호버 | 글자는 `GUIStyle.Draw`로 호버 상태 없이 그린다(`GUI.Label`은 hover 글자색을 쓴다). 호버 표시는 색 덧칠만 한다. 항해 화면은 `VHoverArea`, 전투는 `FightHoverArea`(입력 판정과 함께 변경), 체험 화면은 `GyuruDeck.Tap`이 맡는다. 전투에서 올려놓은 것을 찾을 때는 누르기 판정(`FightPauseHit` 등)을 쓰고, 칠하는 자리는 그린 사각형(`FightPauseRect`, `FightSpeedRect`, `FightHelpRect`, `FightWeaponFrame`)을 돌려준다. 항해 화면의 `vActions`는 누르는 자리(`area`)와 칠하는 자리(`art`)를 따로 갖는다. 그림보다 넓게 누르는 버튼은 `VWide`로 그리면 호버가 그림 자리에 맞는다. `VB`와 `VLink`를 따로 부르지 않는다. |
| 적 차례 | 적 행동 재생 중(`FightBoardDimmed`)에만 판을 어둡게 하고 안내를 띄운다. |
| 전투 창 | 무기·적 정보 창(`FightInfoOpen`)에서는 전투 시간이 흐르고 창에 FEVER 남은 초, FEVER가 아니면 남은 이동을 표시한다. FEVER가 끝나면 창을 닫고 진행한다. 교환·선택 잠금은 `FightReady`가 맡는다. 창이 열리면(`FightBoardHidden`) 룬·봉인·힌트를 그리지 않으며 FEVER 중의 무기·적 정보 창만 예외다. 일시정지와 FEVER 확인은 `fightPopup`이 아닌 `FightOverlay`에만 나타난다. 화면 전환(`Go`)이나 '계속하기' 직후의 0.35초 잠금은 FEVER 확인창과, 일시정지로 연 훈련 화면의 누름에 건다(`FightPointer`). |
| 이벤트·특수 전투 종류 | `Voyage.Events.cs`가 지도 시드, 층, 칸으로 계산하며 저장하거나 난수를 쓰지 않는다. `ChartRule` 3부터 적용하고 그 전에 출항한 항해는 화물과 이전 특수 보상만 나온다. 규칙 4부터 이벤트는 시드로 섞은 7종의 순서에서 `Steps`로 센 지나온 이벤트 수만큼 뒤의 것을 고른다(`Draw`). 결과를 층과 시드로 보관하므로 출항할 때 비운다. `StopEvent`와 `TreasureKind`의 순서를 바꾸면 진행 중인 항해가 달라진다. 막는 이유는 `EventBlock`이 돌려주고 화면(`TurnVoyage.Happening.cs`)이 함께 쓴다. `NextMoveLoss`·`NextEnemyHp`는 승리나 정산, `ShopDeal`은 상점을 나갈 때 지운다. 대장장이는 `VoyageWeapon.Tuned`로 요구량을 1 줄인다. 최고 난이도 첫 구간의 완화는 `TurnBattle.GentleStart` 한 곳에서 판정하고 지도의 웨이브 문구도 이 값을 읽는다. |
| 공격력 % 나머지 | `TurnWeapon.Spare`에 1/100 단위로 타격마다 쌓고 100이 되면 피해 1을 더한다. 전투마다 0에서 시작한다. |
| 포션·봉인 차단 | 전투 포션을 쓸 수 없는 이유는 `TurnBattle.PotionBlock`이 돌려주고 `CanUsePotion`과 포션 창이 함께 쓴다. 봉인된 칸이 낀 교환은 `Swap`이 이벤트 없이 거부하고, 화면은 `RefuseSealed`로 안내만 띄운다. |
| 하늘 배경 | `RunArtwork.Skies`를 `VSky(층)`이 구간별로 고른다. 규루가 서는 화면은 `VHarbor`가 발이 바닥에 닿게 자른다. |
| 저장 방어 | `VTryRead`가 `Voyage.FitLimits`(고칠 수 있는 값만 조정) 다음에 `IsValid`를 부른다. 전투 기록은 `VBattleFits`가 종류·무기·포션 칸까지 항해와 대조한다. 새 필드에는 상한을 함께 정한다. |
| 장비 5부위 | 번호는 흉갑 0·목걸이 1·반지 2·머리 3·다리 4(`RuneRules`). 부위의 기본 능력치는 `Voyage.Equipment.cs`의 `SlotStats`로 정하며 부위 번호를 능력치 번호로 쓰지 않는다. 장비 상품 번호는 부위 + 5 × 등급이다. format 1은 `VTryRead`가 검사 전에 `Voyage.UpgradeGear`(`Progress/Voyage.Upgrade.cs`)로 바꾼다. 지급분(`Outfit.Granted`)은 옵션이 없고 재설정·분해할 수 없다. 지급 등급은 착용 방어구를 따르고, 착용이 없으면 보유한 방어구 중 가장 높은 등급이다. 머리·다리 그림은 `EquipmentArtwork`의 `Head`·`Legs`(Head_T1~3, Boots_T1~3)이며 4·5등급은 임시로 T3을 쓴다. 장비 보관함(`VLocker`)은 `VStoredGear`가 고른 착용하지 않은 장비만 보인다. `Voyage.Inventory`에는 착용 중인 장비도 그대로 있으므로 줄 위치는 목록 순서로, `vShelf`·`Equip`·`Dismantle`은 `Inventory` 번호로 다룬다. 장착 해제는 내 장비(`VEquipment`)에서 한다. |
| 저장 format 3 | 무기 속성 삭제. `VTryRead`가 1·2를 읽으면 `IsValid` 뒤에 `Voyage.RetireElements`를 부른다. **업데이트 공통 규칙(2026-12-30 사용자 결정)**: 업데이트 때문에 진행 중 항해를 끝내야 하면 진행 중인 전투를 끝낸 뒤에 안내하고 정산한다. 변환은 `Voyage.SettleForUpdate`를 부른다(다음 format 변경도 같다). 전투와 승리 보상(`FirstChoice`·`Reward`·`Relic`·보상 `Claim`) 중이면 저장 필드 `UpdatePending`만 켜고, 보상을 다 받거나(`GiveItems`) 패배·포기하면 `Settle`이 정산한다. 그 밖의 화면은 바로 정산한다. 정산 대기 항해에는 할인 없는 출항비를 한 번 돌려주며 마지막 보스까지 마쳤으면 반환 없이 안내만 한다. 안내는 확인 버튼 창(`VDrawNotice`)이며 저장 필드 `UpdateNotice`·`UpdateRefund`로 확인 전까지 다시 띄운다. 표지를 넘긴 뒤 어느 화면 위에든 그리며 뒤로 가기는 확인과 같다. 훈련 전투는 대상이 아니다. 속성 조각은 3개당 보석 10개로 바꾼다. 읽기는 저장하지 않으며 다시 읽어도 같은 결과다. 원문은 `Restore`가 `VKey + "Format1"` 또는 `"Format2"`에 한 번 남긴다. 등록 배열(180칸)은 그대로이며 무기의 5칸 중 하나라도 켜져 있으면 보유다(`Voyage.Owns`). |
| 난이도별 기록 | `Voyage.DifficultyBest`(최고 도달 층)와 `DifficultyClears`(완주 비트). 화면은 `BestReach`·`ClearedAt`으로 읽는다. 새 필드가 없는 저장은 10·20·30층 도달 보상 표시와 마지막 항해만 근거로 하며 해금이나 30층 도달로 완주를 추정하지 않는다. `Start`는 마지막 항해의 값을 덮기 전에 `KeepRecord`를 부른다. |
| 출항 시드 | `Sail`은 `Voyage.SailSeed`를 거친다. 1층에 들어가지 않은 항해의 지도는 다시 쓴다. |
| 룬 장착 화면 | 상태와 조작은 `Screens/TurnVoyage.Runes.cs`, 그리기는 `Screens/TurnVoyage.RunesView.cs`. `VOpenRunes(연 곳, 장비 탭, 칸)`으로만 열고 뒤로 가면 연 곳으로 간다. 여는 버튼은 지도·상점·휴식·내 장비·컬렉션에만 둔다(보상과 전투 금지, 사용자 확정). 항구의 무기 탭은 무기가 아니라 시작 배치(`SetStartRune`)를 바꾼다. 누를 수 없는 이유는 `VRuneButton` 한 곳에서 정하고 확정은 `VUseRune`이 한다. 장비의 바뀌는 값은 `Voyage.PreviewGear`로 계산하며 자동으로 켜질 짝과 공명까지 넣는다(`RunePouch.KeepWorn`과 같은 `RuneGearBonus.Kept`). 룬 표시는 `VRuneBadge`, 상품 그림 자리는 `VItemPic`만 쓰므로 룬 그림이 오면 `VRuneBadge`를 바꾼다. 확인 창은 `RuneAsk`(파편 예정, 내 룬 버리기)이고 취소를 창을 연 버튼과 같은 자리에 둔다. 안내 문구의 자리는 `VToastArea`가 정하며, 아래에 버튼이 있는 창을 더하면 여기에도 더한다. 검사는 `TurnVoyageSceneTests.Runes.cs`다. |
| 항구 상점 | 상품·날짜·가격·한도는 `Progress/Voyage.PortShop.cs`, 화면은 `Screens/TurnVoyage.PortShop.cs`. 진열은 `RandomState`를 바꾸지 않아 강화와 항해의 난수에 영향이 없다. 구매 요청에는 화면을 열 때의 `PortStockId`와 구매 수를 담아 두 번째 요청을 거부한다. 잘못된 값은 `FitPort`가 상점만 비운다. 저장한 날짜보다 이전 날짜로는 갱신하지 않지만 기기 날짜를 앞당기는 것은 막지 못한다. |
| 보석 표시, 성장 알림 | `VGemChip`은 오른쪽 위 공용 표시다. `VGrowth`가 알림 하나를 고른다. 항구 버튼 자리는 `VPortGearButton` 등 세 상수이며 알림 점과 첫 안내 카드가 함께 쓴다. |
| 특수 전투 입장 | `Screens/TurnVoyage.SpecialEntry.cs`. 장면 그림은 `VTreasureScene`에서만 고른다. |
| 보상·상점 입력 | 묶음·유물·첫 무기는 `-1`(미선택)에서 시작한다. 지급 결과 목록은 화면 상태다. 상점은 `VBuy` 한 곳에서 구매하고 직후 0.35초 동안 입력을 받지 않는다. |
| 연출 순서 | `FightPlayback`은 첫 매치부터 마지막 낙하까지를 판 줄(매치·낙하)과 공격 줄로 나눠 함께 재생한다. 공격 줄은 해당 연쇄의 매치가 시작된 뒤에 그 사건을 재생하고, 뒤따르는 사건은 두 줄이 끝난 뒤에 시작한다. 모델의 사건 순서는 바꾸지 않는다. |
| 무기 체험 | `TurnVoyage.OpenDeck`이 저장하고 `GyuruDeck`을 연다. 체험 화면은 `TurnVoyage.ReadRecord`로 보유 장비를 읽기만 한다. |
| 저장 | `TurnVoyage.Save.cs`가 항해와 진행 중 전투를 구분해 `RuneRoute.Voyage.1219.0`과 `.1`에 번갈아 쓴다. 배속과 동작 줄이기 설정도 같은 기록에 넣는다. 두 기록이 모두 손상된 경우 원본을 보존한다. 쓰기 실패 시 현재 상태를 메모리에 유지하고 경고하며, 미저장 표시(`vSavePending`)를 두고 `Update`가 `VSaveRetry`(5초, 시험값)마다 다시 쓴다. 저장 안 된 진행은 버리지 않는다. 기록을 다시 읽게 되는 이전 지도 보기(`VPrevious`)와 무기 체험(`OpenDeck`)은 저장에 성공해야 넘어가고, 기록 삭제는 표시를 지운다. 계정의 서버 백업·기록 적용은 아직 저장 결과를 보지 않으므로 서버를 연결하기 전에 막아야 한다. 에디터 검사는 `vWriteFault`로 쓰기 실패를 만든다. `Restore`는 승패가 이미 확정된 전투 기록을 만나면 `SettleBattle`로 결과만 반영한다. 이 경우 이어하기 화면에서 지도 복귀나 자발 정산을 고를 수 없어야 한다. 진행 중인 전투의 지도 살펴보기(`vMapPreview`) 동안에는 저장하지 않고, 진입 대신 `ResumeSavedFight`로 저장된 전투에 돌아간다. 전투 시간 누계는 저장하지 않으므로 `[TurnFight]` 로그의 `restored=1`은 복원 뒤의 부분 측정이며 시간 통계에서 제외한다. |
| 아트 | `Resources/TurnArtBank.asset`은 신규 부품 81개의 이름과 참조를 묶는다. 기존 `RunArtwork`, `BattleArtwork`, `EquipmentArtwork`, `InterfaceArtwork` 및 Pixel84를 함께 쓴다. |
| 검수 | [모델 검사](../tools/TurnChecks), `Turns/Review`의 첫 항해·전투·항구 분기, [화면별 근거](../tools/TurnArt/story-steps.json)와 [흐름도](../tools/TurnArt/Routes.cjs)를 변경 범위에 맞춰 대조한다. Unity에서는 [TurnModelTests](../UnityProject/Assets/Subcom/Tests/Editor/TurnModelTests.cs)가 전투와 항해를 JsonUtility로 왕복하고, [TurnVoyageSceneTests](../UnityProject/Assets/Subcom/Tests/PlayMode/TurnVoyageSceneTests.cs)가 씬의 저장과 복원을 확인한다. 씬 검사는 `VKey`를 임시 접두어로 바꿔 실제 항해 기록을 건드리지 않는다. format 1 저장 표본은 `Tests/PlayMode/Fixtures/Format1`에 고정하고 [SaveFixtures](../UnityProject/Assets/Subcom/Tests/PlayMode/TurnVoyageSceneTests.SaveFixtures.cs)가 재화·장비·무기 보존을 비교한다. 표본은 다시 만들거나 고치지 않는다. |

## 규루 SD와 전장 타일

- `GyuruDeck`은 `EquipmentArtwork`의 무기 아이콘 이름으로 대기·공격 클립을 찾는다. 자세와 초상화는 체험용 상태다. 미리보기 전장만 다시 조립하며 `CloseDeck`에서 `TurnVoyage`를 연다. [씬 검수 코드](../UnityProject/Assets/Subcom/Runtime/GyuruDeck.Review.cs)는 검수용 Windows 컴파일에서만 활성화한다.
- [캐릭터 시트](pixel84/gyuru.html)의 큰 그림은 원화에서 만든 디자인 시안이다. `atlas.cjs`가 `GyuruSD.png`·`GyuruAction.png`·`GyuruMotion.png`에서 전신 16자세를 읽는다. 자세별 중심과 발을 기준으로 가로와 세로에 같은 배율을 적용해 시작 씬 384×384와 전투 128×128을 각각 원화에서 만든다. 발 피벗은 (192, 300)과 (64, 100)이다. 검의 청록색 궤적은 무기 레이어에 들어 있으므로 새 시트를 사용하는 동안에만 기존 검의 섬광을 생략한다. 다른 무기는 128셀 기준으로 총구·끝점과 기존 효과의 차이를 보정한다.

- [제작 코드](../tools/Pixel84)에서 `pose.cjs`가 `Art/Animations/motion.json`의 타격 시각에 맞춰 전신 자세와 손 위치, 무기 각도를 고른다. `aviator.cjs`는 렌즈 반짝임을, `weapons.cjs`는 12계열 3단계 무기를 그린다. `jacket.cjs`가 파츠를 나누고 손잡이와 시위가 손이나 얼굴을 덮지 않도록 처리한다. `hero.cjs`가 시트를 출력한다.
- `showcase.cjs`는 `Resources/Pixel84/Showcase/`에 앞·뒤·인사의 `Turn.png`와 `GyuruFaces.png`에서 만든 256×256 표정 네 칸의 `Portrait.png`를 출력한다. `Cels.png`에는 전신 16장, `Gear.png`에는 무기와 효과 780장이 들어 있다. `Guide.json`은 72개 클립의 프레임마다 전신 번호 + 16 × 장비 번호 + 16384 × (상체 세로 이동량 + 3)을 기록한다. 상체가 움직일 때도 발은 고정한다. `GyuruDeck.cs`, 캐릭터 시트, [동작 모음](pixel84/GyuruSprite.gif)의 생성기 `sampler.cjs`가 이 표를 공유한다.
- [시트와 지도](../UnityProject/Assets/Subcom/Resources/Pixel84)는 각각 `Hero/{모델}/{동작}.png`와 `Fields/{테마}.png`, `Fields/{테마}.json`이다. [분리 레이어와 비무장 프레임](../UnityProject/Assets/Subcom/Art/Pixel84)은 개발용이다. 스윙의 순서는 Base → Face → Hair → Head1 → Upper2 → Forearm → 무기 → Cuff3 → Hand3다.
- [Pixel84](../UnityProject/Assets/Subcom/Runtime/Pixel84.cs)가 시작 씬과 턴제 전투에 쓰는 시트를 읽고 전장을 조립한다. 프레임과 타격 시점은 기존 Library에서 가져온다. `FlashOffset`은 발동 뒤 효과 프레임의 표시 좌표만 조절한다.
- `landscape.cjs`는 반복되는 하늘·건축·상면·전면 조각을 8×8 타일로 구성한다. 지도는 왼쪽 위부터 30열×12행이며 각 셀은 16열 타일 시트의 0부터 시작하는 번호다. `BuildField`가 Unity의 아래쪽 기준과 축을 맞추고 테마별로 한 번 조립한다.
- [공방](pixel84/index.html)과 턴제 UI는 같은 `data.js` 및 타일 PNG를 사용한다. 공방은 프레임을 1부터 표시한다. 내부 애니메이션과 동작 CSV는 0부터 센다. [Pixel84Review](../UnityProject/Assets/Subcom/Editor/Pixel84Review.cs)는 에디터 검증 전용이다.

## 턴제 UI 시안의 편집 경로

- [검수 화면](turn1219/index.html)의 `gallery.js`가 장면과 레이어를 선택한다. `battle.js/.css`는 전투, `harbor.js/.css`는 항해를 담당한다. [합성 상태](turn1219/scenes.csv)는 게임 모델의 저장 데이터와 연결하지 않는다.
- `icons.js`와 `frames.js`는 [부품 목록](turn1219/parts.csv)의 편집 도안이다. [출력 도구](../tools/TurnArt/parts.cjs)가 PNG와 최초 임포트 설정을 만든다. 표시 크기는 폭 600의 논리 좌표, 모서리 보존 폭은 출력 PNG 픽셀이다. 가변 패널과 버튼은 Sliced를 사용한다. 투명 UI와 원화는 분리한다.
- Gemini의 도트 도안을 바탕으로 이번 턴 피해 예고 `DueNow`와 완충 `FeverReady`를 12칸으로 정리했다. 선택 프레임은 표적에, 공격 표식은 피해 예고에만 붙인다. 완충의 발광은 동작 줄이기 설정을 따른다. 기획 원문과 계정 자료는 제작 도구에 넣지 않는다.
- [신규 보스 시트](../UnityProject/Assets/Subcom/Art/Enemies/Turn1219/TideCrown.png)는 이번 게임용으로 생성한 원화다. 좌우 반쪽을 따로 사용한다. V5.2 그림은 [참조 목록](turn1219/sources.txt)에 경로로 남긴다. [Unity 검수 창](../UnityProject/Assets/Subcom/Editor/TurnArtReview.cs)은 Editor 전용이다.

[동작 표](turn1219/motion.csv)의 좌표는 전장 왼쪽 위를 기준으로 오른쪽·아래가 양수다. 전장은 화면 y=56부터 시작한다. 시트는 `Art/Animations/motion.json`의 발 기준점 (64, 100)과 0부터 센 프레임을 적용한다. 이벤트와 지연은 프레임 단위다. 음향, 보조 무기 간격, 이펙트 연결은 제작 제안이다. 연출 중 대상이 사라지면 원점으로 복귀하고 모델의 타격 판정을 다시 요청하지 않는다.

## 아트 파일 찾기

게임과 검수 씬의 PNG는 [Assets/Subcom/Art](../UnityProject/Assets/Subcom/Art)에서 관리합니다. 예를 들어 장궁 1단계의 아이콘은 `Weapons/Models/Bow1.png`, 대기와 발사 동작은 `Animations/Sheets/Hero/Bow1/`에 있습니다.

| 폴더 | 찾을 수 있는 자료 |
| --- | --- |
| [Characters](../UnityProject/Assets/Subcom/Art/Characters) | 규루의 로비 전신과 복장 파츠, 전투 호흡 프레임, 상인 그림 |
| [Enemies](../UnityProject/Assets/Subcom/Art/Enemies) | 보존한 적 정지 그림 4장. 현재 전투의 대기·피격 동작은 `Animations/Sheets/Enemy`에 있습니다. |
| [Weapons](../UnityProject/Assets/Subcom/Art/Weapons) | `Models`에 장비 모델 36종, `TierIcons`에 기존 티어별 아이콘 21장 |
| [Armor](../UnityProject/Assets/Subcom/Art/Armor) | `Icons`에 방어구 5종, `Outfits`에 부위별 아이콘 |
| [Items](../UnityProject/Assets/Subcom/Art/Items) | 포션, 증폭기, 패시브, 유물 |
| [Animations](../UnityProject/Assets/Subcom/Art/Animations) | `motion.json`과 원본 시트. `Sheets` 아래에 Hero, Enemy, FX, Layer가 있습니다. |
| [Effects](../UnityProject/Assets/Subcom/Art/Effects) | 기존 시전 효과 프레임. V5.2의 속성별 발동·피격 시트는 `Animations/Sheets/FX`에 있습니다. |
| [Backgrounds](../UnityProject/Assets/Subcom/Art/Backgrounds) | 속성별 전장, 로비, 상점, 공통 배경 |
| [UI](../UnityProject/Assets/Subcom/Art/UI) | Battle, Lobby, Map, Shop, Rest 화면 전용 그림과 문구 |
| [Shared](../UnityProject/Assets/Subcom/Art/Shared) | 공용 룬, 프레임, 아이콘, 문구, 도형 |
| [Generated](../UnityProject/Assets/Subcom/Art/Generated) | 모션 생성기가 만든 텍스처, 스프라이트, UI·World 클립과 Library.asset |

[SpriteIndex.csv](../UnityProject/Assets/Subcom/Art/SpriteIndex.csv)는 기존 그림 1,108장의 색인입니다. `RelativePath`는 이 CSV가 있는 폴더를 기준으로 하고 `SourcePath`는 인수 당시의 경로입니다. 검수 씬의 `Bindings.json`은 `UnityProject` 기준입니다. 파일을 옮길 때는 해당 경로와 `.meta`를 함께 유지합니다. [Resources](../UnityProject/Assets/Subcom/Resources)에 있는 세 연결표에서 실제 게임이 참조하는 그림을 확인할 수 있습니다.

## 공용 UI 및 상점 연결

- [InterfaceArtwork](../UnityProject/Assets/Subcom/Resources/InterfaceArtwork.asset)는 프레임, 버튼, 게이지, 조작 아이콘과 속성별 보석을 담습니다. `TurnVoyage`가 읽어 씁니다.
- [RunArtwork](../UnityProject/Assets/Subcom/Resources/RunArtwork.asset)는 표지 글자, 호흡 프레임 시점, 휴식의 모닥불(초당 7장)처럼 시작 씬과 턴제 화면이 함께 쓰는 그림을 참조합니다.
- 사용자 이름, 수치나 상태에 따라 달라지는 문구, 현재 항해의 경로는 실행 중 그립니다. 검수 씬 전용 화면, 구버전 문구 이미지와 정지 적 그림은 원본 자료로 보존합니다.

## 메인과 내 장비

[RunArtwork](../UnityProject/Assets/Subcom/Resources/RunArtwork.asset)는 V5.2의 화면 배치표에서 Home의 Sunport(0013)와 Locker의 Port(0742)를 각각 참조합니다. 2026-12-24부터 두 화면 모두 하늘 항구(`Lobby`)를 그리며 `EquipmentPort` 참조는 남아 있지만 화면에서 쓰지 않습니다. 화면은 [TurnVoyage.Port](../UnityProject/Assets/Subcom/Runtime/Turns/Screens/TurnVoyage.Port.cs)와 `TurnVoyage.Outfit`이 그립니다. 아래는 연결된 그림의 규격입니다.

- 메인과 장착 화면은 정비사 전신(0393)의 하체를 고정하고 상체를 움직입니다. 원본 Unity 프로젝트의 HarborPreview와 같이 0.32초 단위로 0, 0, 1, 2, 3, 3, 3, 2, 1, 0 순서로 올립니다. 작은 창에서도 단계마다 최소 한 픽셀 움직입니다. 상의 세 벌(0439~0441)과 T3 등 장식(0442)이 상체를 따라갑니다.
- 내 장비에서 방어구 미착용 시 원본 아트 ZIP의 '02_원본/10_원화/01_규루/로비_10프레임'을 재생합니다. 원화 10장은 중복을 제외하면 5장입니다. [프레임 검사](../UnityProject/Assets/Subcom/Tests/Editor/LobbyArtworkTests.cs)는 전신 PNG 0737~0741을 01, 01, 03, 04, 05, 06, 05, 04, 03, 01 순으로 참조하는지 확인합니다.

## V5.2 실제 전투

`GyuruDeck`과 `TurnVoyage`가 읽는 [BattleArtwork](../UnityProject/Assets/Subcom/Runtime/BattleArtwork.cs)는 V5.2 모션 라이브러리와 전장·룬·포션·결과 화면의 그림 44개를 묶습니다. [원본 대응표](../UnityProject/Assets/Subcom/Editor/BattleArtV52.json)에 적힌 경로는 V5.2 자료 폴더 기준입니다. SHA-256과 Unity GUID가 일치하는 Subcom 그림은 그대로 사용합니다. **Subcom → Build Battle Artwork**가 원본 해시, 시트의 피벗, 프레임과 발동 시점을 검사한 뒤 참조를 갱신합니다.

- 턴제 전투의 표시는 [CombatView](../UnityProject/Assets/Subcom/Runtime/Turns/CombatView)가 담당합니다. 전투 결과는 `TurnBattle`이 확정하며 화면은 `TurnEvent` 순서대로 동작과 효과를 재생합니다.

## 그림 교체

기존 파일의 `.meta`와 GUID를 유지합니다. 그림 참조와 모션 생성물도 저장소에 포함되어 있어 처음 열 때 재생성할 필요가 없습니다.

- **Subcom → Build Battle Artwork**는 원본 202장을 검사하고 게임이 찾는 시트만 `Resources/GameMotions.asset`에 담습니다. 규루 시트는 시간과 칸 배치만 복사하고 그림은 Pixel84에서 읽습니다. `AttackMotion` 표에서 쓰는 클립이 바뀌면 다시 실행합니다. 빠지면 `BattleArtworkTests`가 실패합니다.
- **Subcom → Check Android Release**는 배포를 막는 설정을 로그에 모읍니다. 빌드 명령은 [UNITY_SETUP](UNITY_SETUP.md)에 있습니다.
- **Subcom → Build Equipment Artwork**는 모델 키를 `Gear.Names`와 같은 순서(등급 × 12 + `WeaponKind`)로 연결합니다. 0부터 11까지가 첫 티어이며, 기본 장비의 코드 2는 W30입니다. 방어구 0은 미착용입니다. 참조는 기존 `RunArtwork.asset`과 별도인 `EquipmentArtwork.asset`에 저장됩니다.
- 모션을 편집할 때는 `Animations/Sheets`의 원본과 `Animations/motion.json`을 사용합니다. **Tools → Rune Motion V5 → Build Sprite Sheets and Clips**는 `Generated`가 이미 있으면 덮어쓰기를 막기 위해 중단합니다. 새로 생성해야 할 때는 별도 작업 사본에서 먼저 검증합니다. **Tools → Rune Route → Refresh Art Catalog**로 검수 씬의 그림과 모델 연결을 갱신합니다.
- [편집 원본과 소켓](art01/V52/MotionV5), [조합표와 아이콘](art01/V52/Design), [제작 목록](art01/V52/ArtReview/10_제작목록.csv)은 V5.2 인수 시점 자료입니다. 게임 진행 규칙은 [내부 기획 v0.8과 원문 목록](../README.md#문서-안내)에서 확인합니다. 새 파일을 맡을 때는 [담당 파일 조회](UNITY_SETUP.md#기획-참조-검사)로 다른 작업과의 중복을 먼저 확인합니다.
