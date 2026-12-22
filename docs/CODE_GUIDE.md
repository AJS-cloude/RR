# 코드와 아트 연결

[UnityProject/Assets](../UnityProject/Assets) 아래의 실행 경로를 기준으로 합니다. `PrototypeSource`는 보존용 초안입니다.

| 역할 | 편집 위치 |
| --- | --- |
| 시작 씬과 Windows 빌드 | [GyuruDeck.cs](../UnityProject/Assets/Subcom/Runtime/GyuruDeck.cs)와 [GyuruBuild.cs](../UnityProject/Assets/Subcom/Editor/GyuruBuild.cs) |
| 기존 진행과 저장 | [PrototypeRunner.Campaign.cs](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Campaign.cs)와 [Realtime](../UnityProject/Assets/Subcom/Runtime/Realtime) |
| 시작 표지, 홈과 장비 | [PrototypeRunner.Lobby.cs](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Lobby.cs) |
| 전투·퍼즐 입력 | [PrototypeRunner.Fight.cs](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Fight.cs), [PrototypeRunner.Input.cs](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Input.cs) |
| 기존 게임의 장비 그림 | [EquipmentArtwork](../UnityProject/Assets/Subcom/Runtime/EquipmentArtwork.cs)와 [연결표 생성기](../UnityProject/Assets/Subcom/Editor/EquipmentArtworkBuilder.cs) |
| 검수 전용 화면 | [RuneRouteDraft](../UnityProject/Assets/RuneRoute/RuneRouteDraft.cs)가 항구, 항로, 전투, 기착지, 모션 공방 화면을 구성합니다. [VoyageState](../UnityProject/Assets/RuneRoute/VoyageState.cs)는 세션 안에서만 유지됩니다. |
| 모션과 레이어 | [RuneMotionV5](../UnityProject/Assets/RuneMotionV5)의 재생·생성 코드, [MotionStage](../UnityProject/Assets/RuneRoute/MotionStage.prefab)의 13개 레이어 |
| 그림과 모델 경로 | [Bindings.json](../UnityProject/Assets/RuneRoute/Editor/Bindings.json)의 경로는 `UnityProject` 기준입니다. 기존 Subcom 그림 149장을 GUID로 대조해 연결했습니다. |

## 턴제 플레이 경로

[Turns](../UnityProject/Assets/Subcom/Runtime/Turns) 기준이다. 기존 실시간판과 `Realtime.Element` 등의 타입을 공유하며 별도의 진행 상태를 사용한다.

| 책임 | 위치와 연결 |
| --- | --- |
| 실행과 입력 | `TurnVoyage.cs`가 생명주기와 화면을 관리한다. `Canvas`와 `CombatView/FightInput`의 입력을 턴 모델과 항해 모델에 보낸다. |
| 전투 | `Battle/TurnBoard`에서 교환을 판정한다. `TurnBattle`이 룬·무기·적·승패를 확정하고 `TurnEvent`를 만든다. `CombatView`는 정해진 순서로 재생한다. 화면 재생이 피해를 다시 적용하지 않는다. |
| 항해 | `Progress/Voyage`의 항로·장비·상점·보상과 거래 번호를 `TurnVoyage.Port/Route/Outfit/Shop/Reward`에서 연결한다. `VoyageServices.Provider`는 Unity 메인 스레드에서 요청 번호와 완료 여부를 돌려준다. |
| 저장 | `TurnVoyage.Save.cs`가 항해와 진행 중 전투를 구분해 `RuneRoute.Voyage.1219.0`과 `.1`에 번갈아 쓴다. 배속과 동작 줄이기 설정도 같은 기록에 넣는다. 두 기록이 모두 손상된 경우 원본을 보존한다. 쓰기 실패 시 현재 상태를 메모리에 유지하고 경고한다. `Restore`는 승패가 이미 확정된 전투 기록을 만나면 `SettleBattle`로 결과만 반영한다. 이 경우 이어하기 화면에서 지도 복귀나 자발 정산을 고를 수 없어야 한다. 진행 중인 전투의 지도 살펴보기(`vMapPreview`) 동안에는 저장하지 않고, 진입 대신 `ResumeSavedFight`로 저장된 전투에 돌아간다. 전투 시간 누계는 저장하지 않으므로 `[TurnFight]` 로그의 `restored=1`은 복원 뒤의 부분 측정이며 시간 통계에서 제외한다. |
| 아트 | `Resources/TurnArtBank.asset`은 신규 부품 81개의 이름과 참조를 묶는다. 기존 `RunArtwork`, `BattleArtwork`, `EquipmentArtwork`, `InterfaceArtwork` 및 Pixel84를 함께 쓴다. |
| 검수 | [모델 검사](../tools/TurnChecks), `Turns/Review`의 첫 항해·전투·항구 분기, [화면별 근거](../tools/TurnArt/story-steps.json)와 [흐름도](../tools/TurnArt/Routes.cjs)를 변경 범위에 맞춰 대조한다. Unity에서는 [TurnModelTests](../UnityProject/Assets/Subcom/Tests/Editor/TurnModelTests.cs)가 전투와 항해를 JsonUtility로 왕복하고, [TurnVoyageSceneTests](../UnityProject/Assets/Subcom/Tests/PlayMode/TurnVoyageSceneTests.cs)가 씬의 저장과 복원을 확인한다. 씬 검사는 `VKey`를 임시 접두어로 바꿔 실제 항해 기록을 건드리지 않는다. |

## 규루 SD와 전장 타일

- `GyuruDeck`은 `EquipmentArtwork`의 무기 아이콘 이름으로 대기·공격 클립을 찾는다. 자세와 초상화는 체험용 상태다. 미리보기 전장만 다시 조립하며 `EnterVoyage`에서 `TurnVoyage`를 연다. 이전 표지 검수용 `GYURU_DECK_REVIEW`에서만 `FirstPlayable`로 바로 연결된다. 기존 시작 표지 콜백은 게임 씬을 직접 시작할 때만 작동한다. [씬 검수 코드](../UnityProject/Assets/Subcom/Runtime/GyuruDeck.Review.cs)는 검수용 Windows 컴파일에서만 활성화한다.
- [캐릭터 시트](pixel84/gyuru.html)의 큰 그림은 원화에서 만든 디자인 시안이다. `atlas.cjs`가 `GyuruSD.png`·`GyuruAction.png`·`GyuruMotion.png`에서 전신 16자세를 읽는다. 자세별 중심과 발을 기준으로 가로와 세로에 같은 배율을 적용해 시작 씬 384×384와 전투 128×128을 각각 원화에서 만든다. 발 피벗은 (192, 300)과 (64, 100)이다. 검의 청록색 궤적은 무기 레이어에 들어 있으므로 새 시트를 사용하는 동안에만 기존 검의 섬광을 생략한다. 다른 무기는 128셀 기준으로 총구·끝점과 기존 효과의 차이를 보정한다.

- [제작 코드](../tools/Pixel84)에서 `pose.cjs`가 `Art/Animations/motion.json`의 타격 시각에 맞춰 전신 자세와 손 위치, 무기 각도를 고른다. `aviator.cjs`는 렌즈 반짝임을, `weapons.cjs`는 12계열 3단계 무기를 그린다. `jacket.cjs`가 파츠를 나누고 손잡이와 시위가 손이나 얼굴을 덮지 않도록 처리한다. `hero.cjs`가 시트를 출력한다.
- `showcase.cjs`는 `Resources/Pixel84/Showcase/`에 앞·뒤·인사의 `Turn.png`와 `GyuruFaces.png`에서 만든 256×256 표정 네 칸의 `Portrait.png`를 출력한다. `Cels.png`에는 전신 16장, `Gear.png`에는 무기와 효과 780장이 들어 있다. `Guide.json`은 72개 클립의 프레임마다 전신 번호 + 16 × 장비 번호 + 16384 × (상체 세로 이동량 + 3)을 기록한다. 상체가 움직일 때도 발은 고정한다. `GyuruDeck.cs`, 캐릭터 시트, [동작 모음](pixel84/GyuruSprite.gif)의 생성기 `sampler.cjs`가 이 표를 공유한다.
- [시트와 지도](../UnityProject/Assets/Subcom/Resources/Pixel84)는 각각 `Hero/{모델}/{동작}.png`와 `Fields/{테마}.png`, `Fields/{테마}.json`이다. [분리 레이어와 비무장 프레임](../UnityProject/Assets/Subcom/Art/Pixel84)은 개발용이다. 스윙의 순서는 Base → Face → Hair → Head1 → Upper2 → Forearm → 무기 → Cuff3 → Hand3다.
- [PrototypeRunner.Motion](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Motion.cs)은 프레임과 타격 시점을 기존 Library에서 가져오고, 시트에 대응하는 새 텍스처를 쓴다. `FlashOffset`은 발동 뒤 효과 프레임의 표시 좌표만 조절한다. [PrototypeRunner.Pixel84](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Pixel84.cs)가 전투에 쓰는 동작을 캐시한다. 누락된 시트나 지도는 기존 전투 아트 경로로 복귀한다.
- `landscape.cjs`는 반복되는 하늘·건축·상면·전면 조각을 8×8 타일로 구성한다. 지도는 왼쪽 위부터 30열×12행이며 각 셀은 16열 타일 시트의 0부터 시작하는 번호다. `BuildField`가 Unity의 아래쪽 기준과 축을 맞추고 테마별로 한 번 조립한다. `PrototypeRunner.Fight`가 화면에 배치하고 종료할 때 조립 텍스처를 해제한다. `FirstPlayable`의 전장은 y=74부터 높이 230이다. 발 y=231은 지도의 약 65번째 픽셀, 단면은 86번째 픽셀인 화면 y≈280부터다.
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

- [InterfaceArtwork](../UnityProject/Assets/Subcom/Resources/InterfaceArtwork.asset)는 [View](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.View.cs)에서 쓰는 프레임, 버튼, 게이지, 조작 아이콘과 속성별 보석을 담습니다. 프레임은 가장자리를 보존하도록 아홉 구역으로 나눠 그립니다. [Route](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Route.cs)는 룰렛 원판과 보석만 회전시키며 바늘은 12시 방향에 고정합니다. 지도 노드의 위치와 이동 가능 여부는 기존 회차 데이터를 따릅니다.
- [Shop](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Shop.cs)은 [RunArtwork](../UnityProject/Assets/Subcom/Resources/RunArtwork.asset)의 상인과 배경 10장씩을 같은 순서로 초당 5장 재생하고 카운터를 덧그립니다. 휴식의 모닥불 3장은 초당 7장 재생합니다. 보상과 상점은 같은 상품 그림 선택 함수를 사용합니다.
- 유물 그림 순서는 `RunProgress.RelicNames`, 포션 그림 순서는 `RunProgress.PotionNames`와 일치해야 합니다. 상점 상품에는 종류 번호가 있고, 보유 포션에는 등급과 종류를 합친 번호가 있습니다. 보유 포션의 그림과 사용 효과를 정할 때는 `RunProgress.PotionType`으로 종류를 구합니다.
- 사용자 이름, 수치나 상태에 따라 달라지는 문구, 현재 회차의 경로선은 실행 중 그립니다. 검수 씬 전용 화면, 구버전 문구 이미지와 정지 적 그림은 원본 자료로 보존합니다.

## 메인과 내 장비

게임을 실행해 첫 씬으로 `FirstPlayable`을 열면 `Page.Cover`에서 [cover.png](../UnityProject/Assets/Subcom/Art/Backgrounds/Shared/cover.png)를 표시합니다. [RunArtwork](../UnityProject/Assets/Subcom/Resources/RunArtwork.asset)가 원본 그림을 참조합니다. 표지를 누르면 `Page.Home`으로 전환합니다. 회차를 끝내거나 아트 검수에서 돌아올 때는 다시 표지를 띄우지 않습니다.

[RunArtwork](../UnityProject/Assets/Subcom/Resources/RunArtwork.asset)는 V5.2의 화면 배치표에서 Home의 Sunport(0013)와 Locker의 Port(0742)를 각각 참조합니다. [로비 코드](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Lobby.cs)는 장비창의 석문에 나침반과 그림자를 얹고, 장비 변경 버튼 두 개를 그림 아래에 배치합니다.

- 메인과 장착 화면은 정비사 전신(0393)의 하체를 고정하고 상체를 움직입니다. 원본 Unity 프로젝트의 HarborPreview와 같이 0.32초 단위로 0, 0, 1, 2, 3, 3, 3, 2, 1, 0 순서로 올립니다. 작은 창에서도 단계마다 최소 한 픽셀 움직입니다. 상의 세 벌(0439~0441)과 T3 등 장식(0442)이 상체를 따라갑니다.
- 내 장비에서 방어구 미착용 시 원본 아트 ZIP의 '02_원본/10_원화/01_규루/로비_10프레임'을 재생합니다. 원화 10장은 중복을 제외하면 5장입니다. [프레임 검사](../UnityProject/Assets/Subcom/Tests/Editor/LobbyArtworkTests.cs)는 전신 PNG 0737~0741을 01, 01, 03, 04, 05, 06, 05, 04, 03, 01 순으로 참조하는지 확인합니다.

## V5.2 실제 전투

`FirstPlayable`이 읽는 [BattleArtwork](../UnityProject/Assets/Subcom/Runtime/BattleArtwork.cs)는 V5.2 모션 라이브러리와 전장·룬·포션·결과 화면의 그림 44개를 묶습니다. [원본 대응표](../UnityProject/Assets/Subcom/Editor/BattleArtV52.json)에 적힌 경로는 V5.2 자료 폴더 기준입니다. SHA-256과 Unity GUID가 일치하는 Subcom 그림은 그대로 사용합니다. **Subcom → Build Battle Artwork**가 원본 해시, 시트의 피벗, 프레임과 발동 시점을 검사한 뒤 참조를 갱신합니다.

- [BattleModel](../UnityProject/Assets/Subcom/Runtime/Realtime/BattleModel.cs)은 탄약과 피해를 처리한 공격에만 `SlotFired` 이벤트를 보냅니다. [PrototypeRunner.Motion](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Motion.cs)이 장착 슬롯의 장비 코드와 실제 대상, 속성에 맞는 동작을 재생합니다.
- 검·메이스·창·지팡이는 60fps로 내려찍고, 활과 나머지 모델은 24fps 단발 동작을 사용합니다. 공격당 연출은 한 번입니다. 공방의 연속 재생 옵션은 검수 전용입니다. 동시 공격에서는 주인공 자세 한 개를 표시하고 개별 공격의 효과는 각각 재생합니다.
- 적 4종은 전투 모델의 거리에 따라 접근합니다. 렌더링할 때 같은 위치의 적은 살짝 벌려 배치합니다. 정지·배속은 동작과 효과에 함께 적용됩니다. 적이 처치 판정 직후 사라져도 마지막 피격은 남은 시간 동안 표시합니다.
- [PrototypeRunner.Fight](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Fight.cs)가 5속성 3단 배경과 전투 UI를 그립니다. 퍼즐의 색 번호는 `ElementRules.FromTileColor`로 변환합니다. [검수 플레이어](../UnityProject/Assets/Subcom/Editor/BattleArtReview.cs)는 별도의 컴파일 기호로만 임시 저장과 촬영 기능을 활성화합니다.

## 그림 교체

기존 파일의 `.meta`와 GUID를 유지합니다. 그림 참조와 모션 생성물도 저장소에 포함되어 있어 처음 열 때 재생성할 필요가 없습니다.

- **Subcom → Build Equipment Artwork**는 모델 키를 기존 `Gear.Code` 순서로 연결합니다. 0부터 11까지가 첫 티어이며, 기본 장비의 코드 2는 W30입니다. 방어구 0은 미착용입니다. 참조는 기존 `RunArtwork.asset`과 별도인 `EquipmentArtwork.asset`에 저장됩니다.
- 모션을 편집할 때는 `Animations/Sheets`의 원본과 `Animations/motion.json`을 사용합니다. **Tools → Rune Motion V5 → Build Sprite Sheets and Clips**는 `Generated`가 이미 있으면 덮어쓰기를 막기 위해 중단합니다. 새로 생성해야 할 때는 별도 작업 사본에서 먼저 검증합니다. **Tools → Rune Route → Refresh Art Catalog**로 검수 씬의 그림과 모델 연결을 갱신합니다.
- [편집 원본과 소켓](art01/V52/MotionV5), [조합표와 아이콘](art01/V52/Design), [제작 목록](art01/V52/ArtReview/10_제작목록.csv)은 V5.2 인수 시점 자료입니다. 게임 진행 규칙은 [내부 기획 v0.8과 원문 목록](../README.md#문서-안내)에서 확인합니다. 새 파일을 맡을 때는 [담당 파일 조회](UNITY_SETUP.md#기획-참조-검사)로 다른 작업과의 중복을 먼저 확인합니다.
