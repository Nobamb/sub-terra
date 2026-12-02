using SubTerra.Shared;
using UnityEngine;

namespace SubTerra.App.UI.Progression
{
    /// <summary>
    /// B-216: 업그레이드 아이콘(가스 저항 썸네일, 산소 소모 감소 호흡 프레임)을 성별에 따라 고른다.
    /// 여자 그림이 없거나 빠진 칸이 있으면 남자 그림으로 넘어간다.
    /// </summary>
    public static class UpgradeGenderIcons
    {
        public static Sprite Pick(Sprite male, Sprite female, PlayerGender gender)
        {
            if (gender == PlayerGender.Female && female != null)
            {
                return female;
            }

            return male;
        }

        /// <summary>여자 프레임은 필요한 장수가 전부 채워져 있을 때만 쓴다. 한 장이라도 비면 남자 프레임 전체를 쓴다.</summary>
        public static Sprite[] PickFrames(Sprite[] male, Sprite[] female, PlayerGender gender)
        {
            if (gender == PlayerGender.Female && IsComplete(female, UpgradeIconFx.MinerBreathFrames))
            {
                return female;
            }

            return male;
        }

        public static bool IsComplete(Sprite[] frames, int required)
        {
            if (frames == null || frames.Length < required)
            {
                return false;
            }

            for (var i = 0; i < required; i++)
            {
                if (frames[i] == null)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
