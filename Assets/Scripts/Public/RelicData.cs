using UnityEngine;

/// <summary>
/// 유저 개별 유물 보유 및 강화 데이터 (환생 시 영구 유지)
/// </summary>
[System.Serializable]
public class UserRelicData
{
    public int lv;       // 0이면 미보유, 1 이상이면 보유 및 상시 적용
    public int shardCnt; // 중복 획득 조각 수량

    public bool IsOwned => lv > 0;

    public UserRelicData(int lv = 0, int shardCnt = 0)
    {
        this.lv = lv;
        this.shardCnt = shardCnt;
    }
}

/// <summary>
/// 유물 40종(일반 11 · 희귀 11 · 영웅 10 · 전설 8) 정적 마스터 데이터 및 공식
/// </summary>
public static class RelicData
{
    public const int TOTAL_RELIC_CNT = 40;
    public const int MAX_RELIC_LV = 10;

    /// <summary> 유물 4등급 </summary>
    public enum GRADE { COMMON, RARE, EPIC, LEGENDARY, COUNT }

    /// <summary> 유물 상시 패시브 스탯 종류 </summary>
    public enum STAT { ATK, WALL_HP, WALL_ARMOR, ATK_SPD, CRIT_PER, CRIT_DMG, GOLD, REBIRTH_STONE, COUNT }

    /// <summary> 개별 유물 정의 </summary>
    public struct RelicDef
    {
        public int id;         // 0~39
        public GRADE grade;    // 등급
        public int sheetIdx;   // 등급별 시트 내 인덱스
        public string name;    // 한글 이름
        public STAT stat;      // 패시브 스탯 타입
        public float baseVal;  // Lv.1 기본 수치 (%)
        public float perLvVal; // 레벨업당 추가 수치 (%)
    }

    public static readonly string[] GRADE_NAMES = { "일반", "희귀", "영웅", "전설" };
    public static readonly int[] GRADE_TOTALS = { 11, 11, 10, 8 };

    public static readonly Color[] GRADE_COLORS =
    {
        new Color(0.68f, 0.72f, 0.80f, 1f), // 일반: 실버
        new Color(0.32f, 0.66f, 1.00f, 1f), // 희귀: 블루
        new Color(0.73f, 0.44f, 1.00f, 1f), // 영웅: 퍼플
        new Color(1.00f, 0.80f, 0.28f, 1f)  // 전설: 골드
    };

    /// <summary> 40종 유물 마스터 테이블 (Assets/Resources/Relic 4개 시트와 1:1 매칭) </summary>
    public static readonly RelicDef[] RELICS = new RelicDef[]
    {
        // ==================== 일반 11종 (0~10) ====================
        new RelicDef { id=0,  grade=GRADE.COMMON, sheetIdx=0,  name="가시 나무 방패",     stat=STAT.WALL_ARMOR,    baseVal=3f,  perLvVal=2f },
        new RelicDef { id=1,  grade=GRADE.COMMON, sheetIdx=1,  name="해골 밀서 두루마리", stat=STAT.ATK,           baseVal=3f,  perLvVal=2f },
        new RelicDef { id=2,  grade=GRADE.COMMON, sheetIdx=2,  name="녹슨 훈련용 단검",   stat=STAT.CRIT_PER,      baseVal=1f,  perLvVal=0.5f },
        new RelicDef { id=3,  grade=GRADE.COMMON, sheetIdx=3,  name="사냥꾼의 나무 활",   stat=STAT.ATK_SPD,       baseVal=2f,  perLvVal=1f },
        new RelicDef { id=4,  grade=GRADE.COMMON, sheetIdx=4,  name="청동 쌍수리검",      stat=STAT.ATK_SPD,       baseVal=2f,  perLvVal=1f },
        new RelicDef { id=5,  grade=GRADE.COMMON, sheetIdx=5,  name="전장의 뿔피리",      stat=STAT.ATK,           baseVal=3f,  perLvVal=2f },
        new RelicDef { id=6,  grade=GRADE.COMMON, sheetIdx=6,  name="강철 주괴",          stat=STAT.WALL_HP,       baseVal=4f,  perLvVal=2.5f },
        new RelicDef { id=7,  grade=GRADE.COMMON, sheetIdx=7,  name="낡은 가죽 견갑",     stat=STAT.WALL_ARMOR,    baseVal=3f,  perLvVal=2f },
        new RelicDef { id=8,  grade=GRADE.COMMON, sheetIdx=8,  name="황금 수집 자석",     stat=STAT.GOLD,          baseVal=4f,  perLvVal=2f },
        new RelicDef { id=9,  grade=GRADE.COMMON, sheetIdx=9,  name="진격의 북",          stat=STAT.ATK_SPD,       baseVal=2f,  perLvVal=1f },
        new RelicDef { id=10, grade=GRADE.COMMON, sheetIdx=10, name="보물 지도",          stat=STAT.GOLD,          baseVal=4f,  perLvVal=2f },

        // ==================== 희귀 11종 (11~21) ====================
        new RelicDef { id=11, grade=GRADE.RARE,   sheetIdx=0,  name="황금 오리 인형",     stat=STAT.GOLD,          baseVal=6f,  perLvVal=3f },
        new RelicDef { id=12, grade=GRADE.RARE,   sheetIdx=1,  name="석공의 수리 망치",   stat=STAT.WALL_HP,       baseVal=7f,  perLvVal=4f },
        new RelicDef { id=13, grade=GRADE.RARE,   sheetIdx=2,  name="강철 기사의 검",     stat=STAT.ATK,           baseVal=6f,  perLvVal=3.5f },
        new RelicDef { id=14, grade=GRADE.RARE,   sheetIdx=3,  name="푸른 마력 지팡이",   stat=STAT.CRIT_DMG,      baseVal=8f,  perLvVal=5f },
        new RelicDef { id=15, grade=GRADE.RARE,   sheetIdx=4,  name="중형 강철 석궁",     stat=STAT.CRIT_PER,      baseVal=1.5f,perLvVal=0.8f },
        new RelicDef { id=16, grade=GRADE.RARE,   sheetIdx=5,  name="강철 원형 방패",     stat=STAT.WALL_ARMOR,    baseVal=6f,  perLvVal=3f },
        new RelicDef { id=17, grade=GRADE.RARE,   sheetIdx=6,  name="검사의 인장",        stat=STAT.ATK,           baseVal=6f,  perLvVal=3.5f },
        new RelicDef { id=18, grade=GRADE.RARE,   sheetIdx=7,  name="강화 밧줄 묶음",     stat=STAT.WALL_HP,       baseVal=7f,  perLvVal=4f },
        new RelicDef { id=19, grade=GRADE.RARE,   sheetIdx=8,  name="빙결 수정 군집",     stat=STAT.CRIT_DMG,      baseVal=8f,  perLvVal=5f },
        new RelicDef { id=20, grade=GRADE.RARE,   sheetIdx=9,  name="부싯돌 화약석",      stat=STAT.ATK,           baseVal=6f,  perLvVal=3.5f },
        new RelicDef { id=21, grade=GRADE.RARE,   sheetIdx=10, name="은빛 판금 견갑",     stat=STAT.WALL_ARMOR,    baseVal=6f,  perLvVal=3f },

        // ==================== 영웅 10종 (22~31) ====================
        new RelicDef { id=22, grade=GRADE.EPIC,   sheetIdx=0,  name="자수정 룬 대검",     stat=STAT.ATK,           baseVal=10f, perLvVal=5f },
        new RelicDef { id=23, grade=GRADE.EPIC,   sheetIdx=1,  name="가시 강철 워해머",   stat=STAT.CRIT_DMG,      baseVal=14f, perLvVal=8f },
        new RelicDef { id=24, grade=GRADE.EPIC,   sheetIdx=2,  name="쌍날 해적 커틀러스", stat=STAT.ATK_SPD,       baseVal=5f,  perLvVal=2.5f },
        new RelicDef { id=25, grade=GRADE.EPIC,   sheetIdx=3,  name="폭발 화약통",        stat=STAT.ATK,           baseVal=10f, perLvVal=5f },
        new RelicDef { id=26, grade=GRADE.EPIC,   sheetIdx=4,  name="자빛 기사단 투구",   stat=STAT.WALL_ARMOR,    baseVal=10f, perLvVal=5f },
        new RelicDef { id=27, grade=GRADE.EPIC,   sheetIdx=5,  name="천리안 황금 펜던트", stat=STAT.CRIT_PER,      baseVal=2.5f,perLvVal=1f },
        new RelicDef { id=28, grade=GRADE.EPIC,   sheetIdx=6,  name="보라 보물 주머니",   stat=STAT.GOLD,          baseVal=10f, perLvVal=5f },
        new RelicDef { id=29, grade=GRADE.EPIC,   sheetIdx=7,  name="예언자의 자수정 구슬",stat=STAT.REBIRTH_STONE,baseVal=5f,  perLvVal=2.5f },
        new RelicDef { id=30, grade=GRADE.EPIC,   sheetIdx=8,  name="자수정 회중시계",    stat=STAT.ATK_SPD,       baseVal=5f,  perLvVal=2.5f },
        new RelicDef { id=31, grade=GRADE.EPIC,   sheetIdx=9,  name="영원의 치유 성배",   stat=STAT.WALL_HP,       baseVal=12f, perLvVal=6f },

        // ==================== 전설 8종 (32~39) ====================
        new RelicDef { id=32, grade=GRADE.LEGENDARY, sheetIdx=0, name="성광의 대검",       stat=STAT.ATK,           baseVal=18f, perLvVal=8f },
        new RelicDef { id=33, grade=GRADE.LEGENDARY, sheetIdx=1, name="불사조 화염궁",     stat=STAT.CRIT_DMG,      baseVal=25f, perLvVal=12f },
        new RelicDef { id=34, grade=GRADE.LEGENDARY, sheetIdx=2, name="뇌전의 대지팡이",   stat=STAT.ATK_SPD,       baseVal=8f,  perLvVal=4f },
        new RelicDef { id=35, grade=GRADE.LEGENDARY, sheetIdx=3, name="황금 날개 방패",    stat=STAT.WALL_ARMOR,    baseVal=16f, perLvVal=8f },
        new RelicDef { id=36, grade=GRADE.LEGENDARY, sheetIdx=4, name="불사조의 루비 심장",stat=STAT.WALL_HP,       baseVal=20f, perLvVal=10f },
        new RelicDef { id=37, grade=GRADE.LEGENDARY, sheetIdx=5, name="황금 모래시계",     stat=STAT.ATK_SPD,       baseVal=8f,  perLvVal=4f },
        new RelicDef { id=38, grade=GRADE.LEGENDARY, sheetIdx=6, name="쾌속의 번개 메달",  stat=STAT.GOLD,          baseVal=18f, perLvVal=8f },
        new RelicDef { id=39, grade=GRADE.LEGENDARY, sheetIdx=7, name="탑의 황제 왕관",    stat=STAT.REBIRTH_STONE, baseVal=10f, perLvVal=5f },
    };

    /// <summary>
    /// 스탯 종류의 한글 이름 반환
    /// </summary>
    public static string GetStatName(STAT stat)
    {
        switch (stat)
        {
            case STAT.ATK:           return "모든 영웅 공격력";
            case STAT.WALL_HP:       return "성벽 최대 체력";
            case STAT.WALL_ARMOR:    return "성벽 방어력";
            case STAT.ATK_SPD:       return "모든 영웅 공격속도";
            case STAT.CRIT_PER:      return "치명타 확률";
            case STAT.CRIT_DMG:      return "치명타 피해";
            case STAT.GOLD:          return "골드 획득량";
            case STAT.REBIRTH_STONE: return "환생석 획득량";
            default:                 return "능력치";
        }
    }

    /// <summary>
    /// 다음 유물 레벨업에 필요한 조각 수량 반환
    /// </summary>
    public static int GetRequiredShards(int curLv)
    {
        return Mathf.Max(2, curLv * 2 + 1); // Lv.1->2: 3개, Lv.2->3: 5개, Lv.3->4: 7개...
    }

    /// <summary>
    /// 특정 유물의 현재 레벨 패시브 수치(%) 계산
    /// </summary>
    public static float GetRelicValue(RelicDef def, int lv)
    {
        if (lv <= 0) return 0f;
        return def.baseVal + (lv - 1) * def.perLvVal;
    }
}
