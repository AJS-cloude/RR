# 코드와 아트 연결

[UnityProject/Assets](../UnityProject/Assets) 아래의 실행 경로를 기준으로 합니다. `PrototypeSource`는 보존용 초안입니다.

| 역할 | 편집 위치 |
| --- | --- |
| 시작 및 Windows 빌드 | [GyuruDeck.cs](../UnityProject/Assets/Subcom/Runtime/GyuruDeck.cs), [GyuruBuild.cs](../UnityProject/Assets/Subcom/Editor/GyuruBuild.cs) |
| 턴제 전투·룬 입력 | [TurnBattle](../UnityProject/Assets/Subcom/Runtime/Turns/Battle), [TurnVoyage.FightInput](../UnityProject/Assets/Subcom/Runtime/Turns/CombatView/TurnVoyage.FightInput.cs) |
| 항해·저장·성장 | [Voyage](../UnityProject/Assets/Subcom/Runtime/Turns/Progress), [TurnVoyage.Save](../UnityProject/Assets/Subcom/Runtime/Turns/TurnVoyage.Save.cs) |
| 캐릭터·전장 공용 로더 | [Pixel84.cs](../UnityProject/Assets/Subcom/Runtime/Pixel84.cs), [Pixel84Review](../UnityProject/Assets/Subcom/Editor/Pixel84Review.cs) |
| 아트 검수 화면 | [RuneRouteDraft](../UnityProject/Assets/RuneRoute/RuneRouteDraft.cs) (실제 진행과 분리) |
| 모션·레이어 | [RuneMotionV5](../UnityProject/Assets/RuneMotionV5), [MotionStage](../UnityProject/Assets/RuneRoute/MotionStage.prefab) |

## 턴제 플레이 경로

[Turns](../UnityProject/Assets/Subcom/Runtime/Turns) 기준이다. 2026-12-21 이후 턴제 단일 실행판이다. `Subcom.Realtime` 네임스페이스의 `Element`, `WeaponKind`, `Gear` 등 공유 데이터 타입은 당분간 사용하지만 실시간 플레이 씬·러너·자동 전투 흐름은 제거했다.

| 책임 | 위치와 연결 |
| --- | --- |
| 실행과 입력 | `TurnVoyage.cs`가 생명주기와 화면을 관리한다. `Canvas`와 `CombatView/FightInput`의 입력을 턴 모델과 항해 모델에 보낸다. |
| 전투 | `Battle/TurnBoard`에서 교환을 판정한다. `TurnBattle`이 룬·무기·적·승패를 확정하고 `TurnEvent`를 만든다. `CombatView`는 정해진 순서로 재생한다. 화면 재생이 피해를 다시 적용하지 않는다. |
| 항해 | `Progress/Voyage`의 항로·장비·상점·보상과 거래 번호를 `TurnVoyage.Port/Route/Outfit/Shop/Reward`에서 연결한다. `VoyageServices.Provider`는 Unity 메인 스레드에서 요청 번호와 완료 여부를 돌려준다. |
| 저장 | `TurnVoyage.Save.cs`가 항해와 진행 중 전투를 구분해 `RuneRoute.Voyage.1219.0`과 `.1`에 번갈아 쓴다. 두 기록이 모두 손상된 경우 원본을 보존한다. 쓰기 실패 시 현재 상태를 메모리에 유지하고 경고한다. |
| 아트 | `Resources/TurnArtBank.asset`은 신규 부품 81개의 이름과 참조를 묶는다. 기존 `RunArtwork`, `BattleArtwork`, `EquipmentArtwork`, `InterfaceArtwork` 및 Pixel84를 함께 쓴다. |
| 검수 | [모델 검사](../tools/TurnChecks), `Turns/Review`의 첫 항해·전투·항구 분기, [화면별 근거](../tools/TurnArt/story-steps.json)와 [흐름도](../tools/TurnArt/Routes.cjs)를 변경 범위에 맞춰 대조한다. |

## 규루 SD와 전장 타일

- `GyuruDeck`은 `EquipmentArtwork`의 무기 아이콘 이름으로 대기·공격 클립을 찾는다. 자세와 초상화는 체험용 상태다. 미리보기 전장만 다시 조립하며 `EnterVoyage`에서 `TurnVoyage`를 연다. 검수 빌드에서도 `TurnVoyage`로 이동한다. [씬 검수 코드](../UnityProject/Assets/Subcom/Runtime/GyuruDeck.Review.cs)는 검수용 Windows 컴파일에서만 활성화한다.
- [캐릭터 시트](pixel84/gyuru.html)의 큰 그림은 원화에서 만든 디자인 시안이다. `atlas.cjs`가 `GyuruSD.png`·`GyuruAction.png`·`GyuruMotion.png`에서 전신 16자세를 읽는다. 자세별 중심과 발을 기준으로 가로와 세로에 같은 배율을 적용해 시작 씬 384×384와 전투 128×128을 각각 원화에서 만든다. 발 피벗은 (192, 300)과 (64, 100)이다. 검의 청록색 궤적은 무기 레이어에 들어 있으므로 새 시트를 사용하는 동안에만 기존 검의 섬광을 생략한다. 다른 무기는 128셀 기준으로 총구·끝점과 기존 효과의 차이를 보정한다.

- [제작 코드](../tools/Pixel84)에서 `pose.cjs`가 `Art/Animations/motion.json`의 타격 시각에 맞춰 전신 자세와 손 위치, 무기 각도를 고른다. `aviator.cjs`는 렌즈 반짝임을, `weapons.cjs`는 12계열 3단계 무기를 그린다. `jacket.cjs`가 파츠를 나누고 손잡이와 시위가 손이나 얼굴을 덮지 않도록 처리한다. `hero.cjs`가 시트를 출력한다.
- `showcase.cjs`는 `Resources/Pixel84/Showcase/`에 앞·뒤·인사의 `Turn.png`와 `GyuruFaces.png`에서 만든 256×256 표정 네 칸의 `Portrait.png`를 출력한다. `Cels.png`에는 전신 16장, `Gear.png`에는 무기와 효과 780장이 들어 있다. `Guide.json`은 72개 클립의 프레임마다 전신 번호 + 16 × 장비 번호 + 16384 × (상체 세로 이동량 + 3)을 기록한다. 상체가 움직일 때도 발은 고정한다. `GyuruDeck.cs`, 캐릭터 시트, [동작 모음](pixel84/GyuruSprite.gif)의 생성기 `sampler.cjs`가 이 표를 공유한다.
- [시트와 지도](../UnityProject/Assets/Subcom/Resources/Pixel84)는 각각 `Hero/{모델}/{동작}.png`와 `Fields/{테마}.png`, `Fields/{테마}.json`이다. [분리 레이어와 비무장 프레임](../UnityProject/Assets/Subcom/Art/Pixel84)은 개발용이다. 스윙의 순서는 Base → Face → Hair → Head1 → Upper2 → Forearm → 무기 → Cuff3 → Hand3다.
- [Pixel84.cs](../UnityProject/Assets/Subcom/Runtime/Pixel84.cs)가 84색 무기 모션 시트 로딩, 섬광 보정 좌표, 전장 타일 조립을 공용으로 처리한다. 이전 `PrototypeRunner.Pixel84`의 정적 유틸리티를 턴제 전용 독립 타입으로 분리했다.
- `landscape.cjs`는 8×8 타일로 30열×12행 전장을 조립한다. `TurnVoyage.FightActors`가 `Pixel84.BuildField`로 전장을 읽고 전투 종료 시 인스턴스 텍스처를 해제한다. 기존 실시간 좌표·이벤트 처리 규칙은 더 이상 개발 대상이 아니다.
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

## 턴제 게임의 공용 아트와 UI

- [InterfaceArtwork](../UnityProject/Assets/Subcom/Resources/InterfaceArtwork.asset), [RunArtwork](../UnityProject/Assets/Subcom/Resources/RunArtwork.asset), [EquipmentArtwork](../UnityProject/Assets/Subcom/Resources/EquipmentArtwork.asset)는 `TurnVoyage`와 `GyuruDeck`에서 재사용한다. 기존 파일의 GUID와 에셋 참조를 보존한다.
- 신규 턴제 UI는 `TurnArtBank`, `TurnVoyage.Canvas`, `Turns/CombatView`, `TurnVoyage.Port/Shop/Reward/Outfit`에서 표시한다. 실시간판의 `PrototypeRunner.View/Shop/Fight`는 삭제되어 참조하지 않는다.
- 캐릭터와 적 연출은 `TurnVoyage.FightActors`와 `TurnVoyage.FightPlayback`이 담당한다. 전투 모델은 `TurnBattle`이며 UI 연출은 게임의 피해·탄약·턴 판정을 다시 계산하지 않는다.
- 아트 갱신 시 36종 무기 모델명·시트 발동 이벤트 및 공용 에셋 참조를 유지한다. 과거 실시간 검수 사진은 아트 비교 자료로만 사용한다.

## 그림 교체

기존 파일의 `.meta`와 GUID를 유지합니다. 그림 참조와 모션 생성물도 저장소에 포함되어 있어 처음 열 때 재생성할 필요가 없습니다.

- **Subcom → Build Equipment Artwork**는 모델 키를 기존 `Gear.Code` 순서로 연결합니다. 0부터 11까지가 첫 티어이며, 기본 장비의 코드 2는 W30입니다. 방어구 0은 미착용입니다. 참조는 기존 `RunArtwork.asset`과 별도인 `EquipmentArtwork.asset`에 저장됩니다.
- 모션을 편집할 때는 `Animations/Sheets`의 원본과 `Animations/motion.json`을 사용합니다. **Tools → Rune Motion V5 → Build Sprite Sheets and Clips**는 `Generated`가 이미 있으면 덮어쓰기를 막기 위해 중단합니다. 새로 생성해야 할 때는 별도 작업 사본에서 먼저 검증합니다. **Tools → Rune Route → Refresh Art Catalog**로 검수 씬의 그림과 모델 연결을 갱신합니다.
- [편집 원본과 소켓](art01/V52/MotionV5), [조합표와 아이콘](art01/V52/Design), [제작 목록](art01/V52/ArtReview/10_제작목록.csv)은 V5.2 인수 시점 자료입니다. 게임 진행 규칙은 [내부 기획 v0.8과 원문 목록](../README.md#문서-안내)에서 확인합니다. 새 파일을 맡을 때는 [담당 파일 조회](UNITY_SETUP.md#기획-참조-검사)로 다른 작업과의 중복을 먼저 확인합니다.
