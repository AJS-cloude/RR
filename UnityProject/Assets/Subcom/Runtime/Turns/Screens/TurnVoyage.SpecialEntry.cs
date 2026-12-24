using UnityEngine;

namespace Subcom.Turns
{
    // 특수 전투 입장 직전 화면. 모델은 '전투 시작'을 눌렀을 때만 바꾼다.
    public sealed partial class TurnVoyage
    {
        // 장면 그림은 여기서만 고른다. 전용 그림은 600×470 자리에 맞춘다.
        private Texture2D VTreasureScene(TreasureKind treasure) => treasure switch
        {
            TreasureKind.Ship => vRun.Lobby,
            TreasureKind.Vault => vRun.Sanctuary,
            TreasureKind.Mine => VSky(run.NextFloor),
            _ => vRun.Treasure
        };

        private void VSpecialEntry()
        {
            int node = Mathf.Clamp(vOption, 0, run.Routes.Length - 1);
            TreasureKind treasure = run.TreasureAt(run.NextFloor, run.NodeOf(node));
            VPic(VTreasureScene(treasure), 0, 100, 600, 470, ScaleMode.ScaleAndCrop);
            VHeader($"{run.NextFloor}층", () => Go());
            VP(18, 590, 564, 250, VInk, VGold);
            VT(38, 604, 524, 66, VStopName(StopKind.Special, treasure), 34, VGold);
            VT(35, 690, 530, 52, VTreasureInfo(treasure), 23, VWhite);
            string effects = VPendingEffects();
            if (effects.Length > 0)
            {
                VC(44, 758, 512, 2, VLine);
                VT(35, 772, 530, 48, effects, 21, VMint);
            }
            VB(24, 979, 552, 84, "지도로", () => Go());
            VFoot("전투 시작", () =>
            {
                vOption = 0;
                Done(run.Enter(node));
            });
        }
    }
}
