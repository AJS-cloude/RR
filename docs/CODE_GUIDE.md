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

## V5.2 실제 전투

`FirstPlayable`이 읽는 [BattleArtwork](../UnityProject/Assets/Subcom/Runtime/BattleArtwork.cs)는 V5.2 모션 라이브러리와 전장·룬·포션·결과 화면의 그림 44개를 묶습니다. [원본 대응표](../UnityProject/Assets/Subcom/Editor/BattleArtV52.json)에 적힌 경로는 V5.2 자료 폴더 기준입니다. SHA-256과 Unity GUID가 일치하는 Subcom 그림은 그대로 사용합니다. **Subcom → Build Battle Artwork**가 원본 해시, 시트의 피벗, 프레임과 발동 시점을 검사한 뒤 참조를 갱신합니다.

- [BattleModel](../UnityProject/Assets/Subcom/Runtime/Realtime/BattleModel.cs)은 탄약과 피해를 처리한 공격에만 `SlotFired` 이벤트를 보냅니다. [PrototypeRunner.Motion](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Motion.cs)이 장착 슬롯의 장비 코드와 실제 대상, 속성에 맞는 동작을 재생합니다.
- 검·메이스·창·지팡이는 60fps로 내려찍고, 활과 나머지 모델은 24fps 단발 동작을 사용합니다. 공격당 연출은 한 번입니다. 공방의 연속 재생 옵션은 검수 전용입니다. 동시 공격에서는 주인공 자세 한 개를 표시하고 개별 공격의 효과는 각각 재생합니다.
- 적 4종은 전투 모델의 거리에 따라 접근합니다. 렌더링할 때 같은 위치의 적은 살짝 벌려 배치합니다. 정지·배속은 동작과 효과에 함께 적용됩니다. 적이 처치 판정 직후 사라져도 마지막 피격은 남은 시간 동안 표시합니다.
- [PrototypeRunner.Fight](../UnityProject/Assets/Subcom/Runtime/PrototypeRunner.Fight.cs)가 5속성 3단 배경과 전투 UI를 그립니다. 퍼즐의 색 번호는 `ElementRules.FromTileColor`로 변환합니다. [검수 플레이어](../UnityProject/Assets/Subcom/Editor/BattleArtReview.cs)는 별도의 컴파일 기호로만 임시 저장과 촬영 기능을 활성화합니다.

## 그림 교체

기존 파일의 `.meta`와 GUID를 유지합니다. 그림 참조와 모션 생성물도 저장소에 포함되어 있어 처음 열 때 재생성할 필요가 없습니다.

- **Subcom → Build Equipment Artwork**는 모델 키를 기존 `Gear.Code` 순서로 연결합니다. 0부터 11까지가 첫 티어이며, 기본 장비의 코드 2는 W30입니다. 방어구 0은 미착용입니다. 참조는 기존 `RunArtwork.asset`과 별도인 `EquipmentArtwork.asset`에 저장됩니다.
- **Tools → Rune Motion V5 → Build Sprite Sheets and Clips**는 시트 교체 후 실행합니다. **Tools → Rune Route → Refresh Art Catalog**로 검수 씬의 그림과 모델 연결을 갱신합니다.
- [편집 원본과 소켓](art01/V52/MotionV5), [조합표와 아이콘](art01/V52/Design), [제작 목록](art01/V52/ArtReview/10_제작목록.csv)은 V5.2 인수 시점 자료입니다. 게임 진행 규칙의 근거는 [기획서 0.6](게임기획서_Ver0.6.md)입니다.
