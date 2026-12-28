using Subcom.Realtime;

namespace Subcom.Turns
{
    /// <summary>처음 만날 때 한 번만 보이는 안내. 저장한 비트 위치이므로 순서를 바꾸지 않고 뒤에만 더한다.</summary>
    public enum StoryTip
    {
        Shop, Rest, Event, Relic, Potion, Fever, Heavy, Port, Gate, Map,
        Skill, Empty, Full, Shuffle, Elite, Special, Debuff, Phase, Lose, Clear, Aim, Bomb, Immune, Storm
    }

    public sealed partial class Voyage
    {
        // 0은 정하지 않은 기록(이전 저장 포함)이며 화염이다. 1~5는 속성 번호에 1을 더한 값이다.
        public int StarterRoll;
        public int SeenTips;

        // 훈련 섬을 마치거나 건너뛰었다. 이전 저장은 false이며 TutorialDone이면 다시 보이지 않는다.
        public bool Trained;
        public bool NeedsTraining => !TutorialDone && !Trained && Phase == VoyagePhase.Port;

        /// <summary>첫 항해에서 드는 권총의 속성.</summary>
        public Element StarterElement => StarterRoll == 0 ? Element.Fire : (Element)(StarterRoll - 1);

        /// <summary>출항한 적 없는 새 기록에서만 한 번 정하고, 기본 화염 대신 그 속성의 권총만 등록한다.</summary>
        public bool RollStarter(Element element)
        {
            if (StarterRoll != 0 || TutorialDone || Phase != VoyagePhase.Port || RunId != 0 || (uint)element >= 5)
            {
                return false;
            }
            StarterRoll = (int)element + 1;
            Registered[2 * 5 + (int)Element.Fire] = false;
            Registered[2 * 5 + (int)element] = true;
            return true;
        }

        public bool Seen(StoryTip tip) => (SeenTips & (1 << (int)tip)) != 0;

        /// <summary>설정의 '안내 다시 보기'. 첫 항해에 속한 항구 소개는 다시 열지 않는다.</summary>
        public void ResetTips() => SeenTips &= 1 << (int)StoryTip.Port;

        // 거래가 아니므로 TransactionId를 올리지 않는다. 올리면 진행 중인 광고 요청 번호가 어긋난다.
        public bool MarkSeen(StoryTip tip)
        {
            if (Seen(tip))
            {
                return false;
            }
            SeenTips |= 1 << (int)tip;
            return true;
        }
    }
}
