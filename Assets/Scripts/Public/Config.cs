using UnityEngine;

public static class Config
{
    // 코루틴 대기시간 변수 선언
    public readonly static WaitForSeconds WFS_0_1 = new(0.1f);
    public readonly static WaitForSeconds WFS_0_2 = new(0.2f);
    public readonly static WaitForSeconds WFS_0_5 = new(0.5f);
    public readonly static WaitForSeconds WFS_1 = new(1);
    public readonly static WaitForSeconds WFS_2 = new(2);
    public readonly static WaitForSeconds WFS_3 = new(3);
    public readonly static WaitForSeconds WFS_5 = new(5);
    public readonly static WaitForSeconds WFS_10 = new(10);
    public readonly static WaitForSecondsRealtime WFS_RT_1 = new(1);
    public readonly static WaitForSecondsRealtime WFS_RT_2 = new(2);

    public class Layer
    {
        public static LayerMask ENEMY = LayerMask.GetMask("Enemy"); 
        public static LayerMask TOWER = LayerMask.GetMask("Tower");
        public static LayerMask CHARACTER = LayerMask.GetMask("Character");
    }

    /// <summary> 태그네임 </summary>
    public class TAG
    {
        public static readonly string ENEMY = "Enemy";
        public static readonly string CHARACTER = "Character";
        public static readonly string MISSILE = "Missile";
    }

#region ENUM
    /// <summary> 캐릭터카드 인덱스 (UI Content에 배치 순서) </summary>
    public enum CHR_CATE { ARCHER, WARRIOR, MAGICIAN, HOLYKNIGHT, NINZA, ENGINEER, DRUID, MONK, DARKMAGE }
    /// <summary> 캐릭터 등급 </summary>
    public enum CHR_GRADE { NORMAL, RARE, EPIC, UNIQUE, LEGEND, MYTHIC, PRIME, COUNT }
    /// <summary> 캐릭터 배치 위치 (보통 0~4, 심연 5~6, 악몽 7~8 총 3x3 9슬롯) </summary>
    public enum CHR_PLACE
    {
        NONE = -1,
        CENTER,       // 0: 중앙 (지휘관)
        LEFT,         // 1: 좌
        RIGHT,        // 2: 우
        TOP,          // 3: 상
        BOTTOM,       // 4: 하
        TOP_LEFT,     // 5: 좌상 (심연 해금)
        TOP_RIGHT,    // 6: 우상 (심연 해금)
        BOTTOM_LEFT,  // 7: 좌하 (악몽 해금)
        BOTTOM_RIGHT, // 8: 우하 (악몽 해금)
        COUNT
    }
    /// <summary> 캐릭터 개별 타겟팅 우선순위 모드 </summary>
    public enum TARGET_MODE { NEAREST, BOSS_FIRST, NORMAL_FIRST, COUNT }
    /// <summary> 조합 시너지 태그 (강철 / 암살 / 기술) </summary>
    public enum CHR_TAG { STEEL, ASSASSIN, TECH }
    /// <summary> 적 타입 </summary>
    public enum ENEMY_TYPE { NORMAL, ELITE, BOSS }
    /// <summary> 맵 타입 </summary>
    public enum MAP_TYPE {
        FOREST,         // 초원
        FIELD,          // 황무지
        TOMB,           // 무덤
        OCEAN,          // 해양
        LAVAZONE,       // 용암지대
        MAGIC_DUNGEON,  // 마법던전
        RUINS,          // 유적지
        GOLDEN_TEMPLE,  // 황금신전
        MAX             // 총 맵의 개수
    };
#endregion

#region TABLE & HELPER
    /// <summary> 성벽 진화 10티어 이름 테이블 </summary>
    public static readonly string[] WALL_TIER_NAMES = {
        "나무 목책", "강화 목책", "돌 성벽", "요새 석벽", "철갑 성벽",
        "강철 가시벽", "흑요석 룬벽", "비전 수정벽", "황금 성채", "신화 요새"
    };

    /// <summary> 성벽 진화 10티어별 누적 강화 레벨 조건 </summary>
    public static readonly int[] WALL_TIER_REQ_LV = {
        0, 60, 150, 300, 500, 750, 1050, 1450, 2000, 3000
    };

    /// <summary> 성벽 티어당 방어력 증가 비율 (+5% 곱연산) </summary>
    public const float WALL_TIER_ARMOR_BONUS = 0.05f;

    /// <summary> 심연 / 악몽 슬롯 해금 기준 스테이지 </summary>
    public const int ABYSS_UNLOCK_STAGE = 9;
    public const int NIGHTMARE_UNLOCK_STAGE = 17;

    /// <summary>
    /// TMP 인라인 코인 스프라이트 가격 문자열 반환 (<sprite name=coin> 1,000)
    /// </summary>
    public static string FormatCoin(int price)
    {
        return $"<sprite name=coin> {price:N0}";
    }

    /// <summary>
    /// 캐릭터 직업에 해당하는 조합 태그 반환
    /// </summary>
    public static CHR_TAG GetCharaTag(CHR_CATE cate)
    {
        switch (cate)
        {
            case CHR_CATE.WARRIOR:
            case CHR_CATE.HOLYKNIGHT:
            case CHR_CATE.MONK:
                return CHR_TAG.STEEL;
            case CHR_CATE.ARCHER:
            case CHR_CATE.NINZA:
            case CHR_CATE.DRUID:
                return CHR_TAG.ASSASSIN;
            default:
                return CHR_TAG.TECH;
        }
    }

    /// <summary>
    /// 조합 태그 한글 이름 반환
    /// </summary>
    public static string GetTagName(CHR_TAG tag)
    {
        switch (tag)
        {
            case CHR_TAG.STEEL:    return "강철";
            case CHR_TAG.ASSASSIN: return "암살";
            default:               return "기술";
        }
    }

    /// <summary>
    /// 조합 태그 배지 색상 반환
    /// </summary>
    public static Color GetTagColor(CHR_TAG tag)
    {
        switch (tag)
        {
            case CHR_TAG.STEEL:    return new Color(0.165f, 0.482f, 0.894f, 1f); // #2A7BE4 파랑
            case CHR_TAG.ASSASSIN: return new Color(0.839f, 0.200f, 0.290f, 1f); // #D6334A 빨강
            default:               return new Color(0.478f, 0.259f, 0.851f, 1f); // #7A42D9 보라
        }
    }

    /// <summary>
    /// 타겟팅 모드 한글 이름 반환
    /// </summary>
    public static string GetTargetModeName(TARGET_MODE mode)
    {
        switch (mode)
        {
            case TARGET_MODE.BOSS_FIRST:   return "보스우선";
            case TARGET_MODE.NORMAL_FIRST: return "일반우선";
            default:                       return "가까운적";
        }
    }

    /// <summary>
    /// 캐릭터별 중앙 지휘관 오라 설명 문자열 반환 (등급 비례 수치 반영)
    /// </summary>
    public static string GetCommanderAuraDesc(CHR_CATE cate, CHR_GRADE grade)
    {
        int g = (int)grade;
        switch (cate)
        {
            case CHR_CATE.ARCHER:
                return $"지휘관 오라: 매의 가호 (사거리 +{8 + g}%, 치명타 +{2 + g}%)";
            case CHR_CATE.WARRIOR:
                return $"지휘관 오라: 전장의 포효 (공격력 +{5 + g * 2}%, 보스딜 +{5 + g * 2}%)";
            case CHR_CATE.HOLYKNIGHT:
                return $"지휘관 오라: 수호의 성역 (성벽 회복·보호막 +{15 + g * 3}%)";
            case CHR_CATE.MAGICIAN:
                return $"지휘관 오라: 마력의 샘 (전체 스킬 쿨감 +{3f + g * 1.5f:0.#}%)";
            case CHR_CATE.NINZA:
                return $"지휘관 오라: 백파킷 (처치 골드 +{10 + g * 5}%)";
            case CHR_CATE.ENGINEER:
                return $"지휘관 오라: 과부하 설계 (포탑·광역 피해 +{10f + g * 2.5f:0.#}%)";
            case CHR_CATE.DRUID:
                return $"지휘관 오라: 세계수의 숨결 (아군 공속 +{6 + g * 2}%, 덩굴 둔화 +{5 + g}%)";
            case CHR_CATE.MONK:
                return $"지휘관 오라: 금강불괴 (성벽 방어력 +{10 + g * 3}%, 치명피해 +{15 + g * 5}%)";
            case CHR_CATE.DARKMAGE:
                return $"지휘관 오라: 심연의 저주 (적 받는 피해 +{8 + g * 2}%)";
            default:
                return "지휘관 오라: 중앙 배치 시 아군 강화";
        }
    }
#endregion
}