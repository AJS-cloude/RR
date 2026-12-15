# 코드와 아트 연결

[UnityProject/Assets](../UnityProject/Assets) 아래의 실행 경로를 기준으로 합니다. `PrototypeSource`는 보존용 초안입니다.

| 역할 | 편집 위치 |
| --- | --- |
| 기존 진행과 저장 | [PrototypeRunner.Campaign.cs](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Campaign.cs)와 [Realtime](../UnityProject/Assets/Subcom/Runtime/Realtime) |
| 홈과 장비 | [PrototypeRunner.Lobby.cs](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Lobby.cs). 홈의 아트 검수 버튼은 두 번째 씬을 로드할 수 있을 때 표시합니다. |
| 전투·퍼즐 입력 | [PrototypeRunner.Fight.cs](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Fight.cs), [PrototypeRunner.Input.cs](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Input.cs) |
| 기존 게임의 장비 그림 | [EquipmentArtwork](../UnityProject/Assets/Subcom/Runtime/EquipmentArtwork.cs)와 [연결표 생성기](../UnityProject/Assets/Subcom/Editor/EquipmentArtworkBuilder.cs) |
| 검수 전용 화면 | [RuneRouteDraft](../UnityProject/Assets/RuneRoute/RuneRouteDraft.cs)가 항구, 항로, 전투, 기착지, 모션 공방 화면을 구성합니다. [VoyageState](../UnityProject/Assets/RuneRoute/VoyageState.cs)는 세션 안에서만 유지됩니다. |
| 모션과 레이어 | [RuneMotionV5](../UnityProject/Assets/RuneMotionV5)의 시트와 클립, [MotionStage](../UnityProject/Assets/RuneRoute/MotionStage.prefab)의 13개 레이어 |
| 그림과 모델 경로 | [Bindings.json](../UnityProject/Assets/RuneRoute/Editor/Bindings.json)의 경로는 `UnityProject` 기준입니다. 기존 Subcom 그림 148장을 GUID로 대조해 연결했습니다. |

## 그림 교체

기존 파일의 `.meta`와 GUID를 유지합니다. 그림 참조와 모션 생성물도 저장소에 포함되어 있어 처음 열 때 재생성할 필요가 없습니다.

- **Subcom → Build Equipment Artwork**는 모델 키를 기존 `Gear.Code` 순서로 연결합니다. 0부터 11까지가 첫 티어이며, 기본 장비의 코드 2는 W30입니다. 방어구 0은 미착용입니다. 참조는 기존 `RunArtwork.asset`과 별도인 `EquipmentArtwork.asset`에 저장됩니다.
- **Tools → Rune Motion V5 → Build Sprite Sheets and Clips**는 시트 교체 후 실행합니다. **Tools → Rune Route → Refresh Art Catalog**로 검수 씬의 그림과 모델 연결을 갱신합니다.
- [편집 원본과 소켓](art01/V52/MotionV5), [조합표와 아이콘](art01/V52/Design), [제작 목록](art01/V52/ArtReview/10_제작목록.csv)은 V5.2 인수 시점 자료입니다. 게임 진행 규칙의 근거는 [기획서 0.6](게임기획서_Ver0.6.md)입니다.
