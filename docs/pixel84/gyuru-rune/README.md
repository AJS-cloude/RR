# 룬의 항로 · 규루 도트 3차 시안

[얼굴 30장](FaceIndex.png) · [방향 4종과 무기 자세 24종 GIF](GyuruViews.gif) · [F04 전장 비교](F04.png) · [전체 전투 화면](F04-full.png)

![규루의 원거리 사격과 근접 무기 자세](Preview.png)

## 얼굴 비교

저장소를 내려받고 이 폴더의 [index.html](index.html)을 브라우저에서 엽니다. **얼굴 확대**를 누른 다음 **최초 도트 보기**로 같은 위치에서 비교합니다. **LoRA 원본**은 무기를 합성하기 전의 768×768 생성 결과입니다. G05와 G06은 총에 가리던 입선을 3픽셀 위로, G09는 1픽셀 왼쪽으로 옮겼습니다. G07은 **무기**를 끄면 입이 보입니다.

![달리며 조준, 견착 사격, 수평 조준, 장전 준비의 최초 도트와 생성 원본 및 완성본](FaceCompare.png)

## 개발 인계

| 용도 | 이미지 | 셀과 발 기준점 | 좌표와 레이어 |
| --- | --- | --- | --- |
| 소형 방향 4종 | [Turn128](Turn128/sheet.png) | 128 × 128 · (64, 100) | [방향별 정보](Turn128/manifest.json) |
| 대형 방향 4종 | [Turn192](Turn192/sheet.png) | 192 × 192 · (96, 184) | [방향별 정보](Turn192/manifest.json) |
| 원거리 12자세와 근접 12자세 | [Equip](Equip/sheet.png) | 320 × 320 · (160, 248) | [손잡이·무기 7종·레이어](Equip/manifest.json) |

좌상단이 원점이며 오른쪽과 아래쪽이 양수입니다. 장착 레이어는 [인물](Equip/Body), [무기](Equip/Gear), [앞손](Equip/Front) 순서로 겹칩니다. Gear에는 위치와 회전이 적용되어 있습니다. 캐릭터는 [84색 팔레트](../../../tools/Pixel84/palette.json) 중 앞 36색을 씁니다.

F04는 [스토리보드](../../turn1219/storyboard.csv)와 [모션 표](../../turn1219/motion.csv)를 대조한 정지 시안입니다. G01의 발을 (135, 254)에 놓고 섬광을 새 권총 끝 (253, 157)에 맞췄습니다. GIF는 자세별 검수용입니다. Unity에는 기존 전투 동작을 유지합니다.

## 제작 자료

[생성 설정](recipe.json) · [원화 4장](../../../tools/Pixel84/gyuru-rune/Input) · [생성 그래프와 결과 해시](../../../tools/Pixel84/gyuru-rune/Comfy) · [최초 레이어](../../../tools/Pixel84/gyuru-rune/Original)

12월 20일 규루의 설정에서 SD 0.32, Dot 0.91과 시드 505953을 가져왔습니다. 당시 입력을 재생성한 대조용 1장과 원거리·근접·방향별 결과 27장을 [Passes](Passes)에 보관했습니다. 모델 가중치는 포함하지 않았습니다.

저장소 루트에서 Python 3.11 이상으로 원화·그래프·결과 해시를 대조합니다. Node.js와 sharp로 보관된 이미지에서 시트를 다시 조립하면 `artifacts/gyuru-rune/rebuilt/`에 저장됩니다.

```powershell
python tools/Pixel84/gyuru-rune/render-rune.py --verify
node tools/Pixel84/gyuru-rune/bake-rune.cjs
```
