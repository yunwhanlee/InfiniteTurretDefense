using UnityEngine;

/// <summary>
/// 고대 비석 3갈래 패시브 스킬트리(총 27노드: 파괴 9 · 수호 8 · 탐욕 10) 정적 데이터 정의
/// </summary>
public static class MonolithTreeData
{
    public const int TOTAL_NODE_CNT = 27;

    /// <summary> 비석 3갈래 카테고리 </summary>
    public enum BRANCH { DESTRUCTION, GUARDIAN, GREED, COUNT }

    /// <summary> 개별 패시브 노드 정의 </summary>
    public struct NodeDef
    {
        public int idx;           // 전역 인덱스 (0~26)
        public BRANCH branch;     // 소속 갈래
        public int sheetIdx;      // 갈래별 시트 스프라이트 인덱스
        public string code;       // a1~a9, d1~d8, e1~e10
        public string title;      // 노드 한글 이름
        public string desc;       // 상세 설명
        public int col;           // 그리드 열 (0:좌, 1:중, 2:우)
        public int row;           // 그리드 행 (0~4, 위->아래)
        public bool isKeystone;   // true: 핵심 마일스톤(1 Lv 해금), false: 다중 스탯
        public int maxLv;         // 0이면 무한(∞), 1이면 핵심 해금, 양수면 최대 레벨
        public int reqIdx;        // 해금 선행 노드 인덱스 (-1이면 시작 노드)
        public int reqLv;         // 선행 노드 필요 최소 레벨
        public int[] edgesFrom;   // 트리 연결선 부모 노드 인덱스 목록
        public int baseCost;      // 1레벨 환생석 비용
        public int costStep;      // 레벨당 추가 비용
        public float valPerLv;    // 레벨당 효과 수치
        public string unit;       // 효과 단위 표시 ("%", "골드", "해금" 등)
    }

    public static readonly string[] BRANCH_NAMES = { "파괴", "수호", "탐욕" };
    public static readonly string[] BRANCH_TITLES = { "파괴의 비석", "수호의 비석", "탐욕의 비석" };

    /// <summary> 전체 27개 노드 정의 테이블 </summary>
    public static readonly NodeDef[] NODES = new NodeDef[]
    {
        // ==================== 1. 파괴의 비석 (0 ~ 8, 9개) ====================
        new NodeDef { idx=0,  branch=BRANCH.DESTRUCTION, sheetIdx=0, code="a1", title="영웅 공격력",   desc="배치된 모든 영웅의 기본 공격력이 영구 증가합니다.",              col=0, row=0, isKeystone=false, maxLv=0,  reqIdx=-1, reqLv=0, edgesFrom=new int[]{},       baseCost=20,  costStep=15, valPerLv=5f,  unit="%" },
        new NodeDef { idx=1,  branch=BRANCH.DESTRUCTION, sheetIdx=1, code="a2", title="공격 속도",     desc="배치된 모든 영웅의 공격속도(APS)가 영구 증가합니다.",           col=2, row=0, isKeystone=false, maxLv=20, reqIdx=-1, reqLv=0, edgesFrom=new int[]{},       baseCost=25,  costStep=20, valPerLv=3f,  unit="%" },
        new NodeDef { idx=2,  branch=BRANCH.DESTRUCTION, sheetIdx=2, code="a3", title="치명타 확률",   desc="영웅 전체 치명타 확률이 영구 증가합니다.",                      col=0, row=1, isKeystone=false, maxLv=15, reqIdx=0,  reqLv=3, edgesFrom=new int[]{0},      baseCost=35,  costStep=25, valPerLv=1.5f,unit="%" },
        new NodeDef { idx=3,  branch=BRANCH.DESTRUCTION, sheetIdx=3, code="a4", title="스킬 쿨감",     desc="모든 영웅 액티브 스킬 쿨타임이 영구 감소합니다.",               col=2, row=1, isKeystone=false, maxLv=15, reqIdx=1,  reqLv=3, edgesFrom=new int[]{1},      baseCost=40,  costStep=30, valPerLv=2f,  unit="%" },
        new NodeDef { idx=4,  branch=BRANCH.DESTRUCTION, sheetIdx=4, code="a5", title="치명타 피해",   desc="치명타 적중 시 피해 배율이 영구 증가합니다.",                   col=0, row=2, isKeystone=false, maxLv=20, reqIdx=2,  reqLv=3, edgesFrom=new int[]{2},      baseCost=50,  costStep=35, valPerLv=10f, unit="%" },
        new NodeDef { idx=5,  branch=BRANCH.DESTRUCTION, sheetIdx=5, code="a6", title="보스 특공",     desc="보스 · 엘리트 · 황금 보물몹 대상 최종 피해 +25% 영구 적용!",     col=1, row=2, isKeystone=true,  maxLv=1,  reqIdx=2,  reqLv=3, edgesFrom=new int[]{2, 3},   baseCost=250, costStep=0,  valPerLv=25f, unit="%" },
        new NodeDef { idx=6,  branch=BRANCH.DESTRUCTION, sheetIdx=6, code="a7", title="웨이브 가속",   desc="일반 웨이브 진행 및 스폰 속도를 가속해 파밍 효율을 높입니다.",  col=2, row=2, isKeystone=false, maxLv=5,  reqIdx=3,  reqLv=3, edgesFrom=new int[]{3},      baseCost=80,  costStep=60, valPerLv=6f,  unit="%" },
        new NodeDef { idx=7,  branch=BRANCH.DESTRUCTION, sheetIdx=7, code="a8", title="극치명타",      desc="치명타 발생 시 15% 확률로 2.5배 극치명타가 발동합니다.",        col=1, row=3, isKeystone=true,  maxLv=1,  reqIdx=5,  reqLv=1, edgesFrom=new int[]{5},      baseCost=500, costStep=0,  valPerLv=250f,unit="%" },
        new NodeDef { idx=8,  branch=BRANCH.DESTRUCTION, sheetIdx=8, code="a9", title="처형자의 낙인", desc="체력 15% 이하 일반 몬스터를 즉시 처형합니다. (물량 방어 극대화)",col=1, row=4, isKeystone=true,  maxLv=1,  reqIdx=7,  reqLv=1, edgesFrom=new int[]{7},      baseCost=900, costStep=0,  valPerLv=15f, unit="%" },

        // ==================== 2. 수호의 비석 (9 ~ 16, 8개) ====================
        new NodeDef { idx=9,  branch=BRANCH.GUARDIAN,    sheetIdx=0, code="d1", title="성벽 체력",     desc="성벽 타워 최대 체력이 영구 증가합니다.",                        col=0, row=0, isKeystone=false, maxLv=0,  reqIdx=-1, reqLv=0, edgesFrom=new int[]{},       baseCost=20,  costStep=15, valPerLv=8f,  unit="%" },
        new NodeDef { idx=10, branch=BRANCH.GUARDIAN,    sheetIdx=1, code="d2", title="자동 수리",     desc="초당 성벽 회복량이 영구 증가합니다.",                           col=2, row=0, isKeystone=false, maxLv=20, reqIdx=-1, reqLv=0, edgesFrom=new int[]{},       baseCost=25,  costStep=20, valPerLv=6f,  unit="%" },
        new NodeDef { idx=11, branch=BRANCH.GUARDIAN,    sheetIdx=2, code="d3", title="방어 효율",     desc="성벽 방어력 피해 감소 공식 효율이 영구 증가합니다.",            col=0, row=1, isKeystone=false, maxLv=20, reqIdx=9,  reqLv=3, edgesFrom=new int[]{9},      baseCost=35,  costStep=25, valPerLv=4f,  unit="%" },
        new NodeDef { idx=12, branch=BRANCH.GUARDIAN,    sheetIdx=3, code="d4", title="가시 반격",     desc="성벽 피격 시 방어력 비례 반사 피해가 강화됩니다.",              col=2, row=1, isKeystone=false, maxLv=10, reqIdx=10, reqLv=3, edgesFrom=new int[]{10},     baseCost=40,  costStep=30, valPerLv=12f, unit="%" },
        new NodeDef { idx=13, branch=BRANCH.GUARDIAN,    sheetIdx=4, code="d5", title="보스 방벽",     desc="보스전 시작 시 최대 체력 30% 보호막이 자동 생성됩니다.",        col=1, row=2, isKeystone=true,  maxLv=1,  reqIdx=11, reqLv=3, edgesFrom=new int[]{11, 12}, baseCost=250, costStep=0,  valPerLv=30f, unit="%" },
        new NodeDef { idx=14, branch=BRANCH.GUARDIAN,    sheetIdx=5, code="d6", title="상태이상 저항", desc="적 엘리트·보스의 강타 피해를 추가로 경감합니다.",               col=2, row=2, isKeystone=false, maxLv=10, reqIdx=12, reqLv=3, edgesFrom=new int[]{12},     baseCost=55,  costStep=40, valPerLv=3f,  unit="%" },
        new NodeDef { idx=15, branch=BRANCH.GUARDIAN,    sheetIdx=6, code="d7", title="오버힐 쉴드",   desc="최대 체력 초과 회복량을 임시 보호막으로 전환합니다.",           col=1, row=3, isKeystone=true,  maxLv=1,  reqIdx=13, reqLv=1, edgesFrom=new int[]{13},     baseCost=500, costStep=0,  valPerLv=100f,unit="%" },
        new NodeDef { idx=16, branch=BRANCH.GUARDIAN,    sheetIdx=7, code="d8", title="성벽 1회 부활", desc="회차당 1회 성벽 파괴 시 체력 50%로 부활 + 주변 적 넉백!",       col=1, row=4, isKeystone=true,  maxLv=1,  reqIdx=15, reqLv=1, edgesFrom=new int[]{15},     baseCost=900, costStep=0,  valPerLv=50f, unit="%" },

        // ==================== 3. 탐욕의 비석 (17 ~ 26, 10개) ====================
        new NodeDef { idx=17, branch=BRANCH.GREED,       sheetIdx=0, code="e1", title="골드 획득량",      desc="처치 및 보상 골드 획득량이 영구 증가합니다.",                col=0, row=0, isKeystone=false, maxLv=0,  reqIdx=-1, reqLv=0, edgesFrom=new int[]{},          baseCost=20,  costStep=15, valPerLv=6f,   unit="%" },
        new NodeDef { idx=18, branch=BRANCH.GREED,       sheetIdx=1, code="e2", title="환생석 획득",      desc="환생 시 지급되는 환생석 보상이 영구 증가합니다.",            col=2, row=0, isKeystone=false, maxLv=20, reqIdx=-1, reqLv=0, edgesFrom=new int[]{},          baseCost=30,  costStep=25, valPerLv=5f,   unit="%" },
        new NodeDef { idx=19, branch=BRANCH.GREED,       sheetIdx=2, code="e3", title="강화 할인",        desc="성벽 3종 및 영웅 스킬 골드 강화 비용을 할인합니다.",         col=0, row=1, isKeystone=false, maxLv=15, reqIdx=17, reqLv=3, edgesFrom=new int[]{17},        baseCost=35,  costStep=25, valPerLv=2f,   unit="%" },
        new NodeDef { idx=20, branch=BRANCH.GREED,       sheetIdx=3, code="e4", title="코어 드랍률",      desc="몬스터 마력 코어 드랍률 및 상위 코어 확률이 증가합니다.",    col=2, row=1, isKeystone=false, maxLv=15, reqIdx=18, reqLv=3, edgesFrom=new int[]{18},        baseCost=40,  costStep=30, valPerLv=4f,   unit="%" },
        new NodeDef { idx=21, branch=BRANCH.GREED,       sheetIdx=4, code="e5", title="시작 골드",        desc="환생 직후 초반 스킵용 시작 골드를 지원받습니다.",            col=0, row=2, isKeystone=false, maxLv=10, reqIdx=19, reqLv=3, edgesFrom=new int[]{19},        baseCost=45,  costStep=35, valPerLv=2000f,unit="골드" },
        new NodeDef { idx=22, branch=BRANCH.GREED,       sheetIdx=5, code="e6", title="빠른 배속 유지",   desc="환생 시 배속 자동 유지 + 3~4배속 피버 골드 +15%!",           col=1, row=2, isKeystone=true,  maxLv=1,  reqIdx=17, reqLv=3, edgesFrom=new int[]{17, 18},    baseCost=250, costStep=0,  valPerLv=15f,  unit="%" },
        new NodeDef { idx=23, branch=BRANCH.GREED,       sheetIdx=6, code="e7", title="보물몹 출현",      desc="황금 슬라임 · 미믹 보물 몬스터 출현 빈도가 증가합니다.",     col=2, row=2, isKeystone=false, maxLv=10, reqIdx=20, reqLv=3, edgesFrom=new int[]{20},        baseCost=55,  costStep=40, valPerLv=5f,   unit="%" },
        new NodeDef { idx=24, branch=BRANCH.GREED,       sheetIdx=7, code="e8", title="보스 보상 2배",    desc="보스 격파 시 20% 확률로 전리품(코어/상자) 2배 지급!",        col=0, row=3, isKeystone=true,  maxLv=1,  reqIdx=21, reqLv=3, edgesFrom=new int[]{21},        baseCost=450, costStep=0,  valPerLv=20f,  unit="%" },
        new NodeDef { idx=25, branch=BRANCH.GREED,       sheetIdx=8, code="e9", title="코어 자동개봉",    desc="획득한 마력 코어 자동 개봉 토글을 해금합니다. (방치 극대화)", col=2, row=3, isKeystone=true,  maxLv=1,  reqIdx=23, reqLv=3, edgesFrom=new int[]{23},        baseCost=450, costStep=0,  valPerLv=1f,   unit="해금" },
        new NodeDef { idx=26, branch=BRANCH.GREED,       sheetIdx=9, code="e10",title="시작 웨이브 점프", desc="환생 시 최고 도달 스테이지의 40% 구간부터 즉시 출발합니다!", col=1, row=4, isKeystone=true,  maxLv=1,  reqIdx=22, reqLv=1, edgesFrom=new int[]{22, 24, 25},baseCost=900, costStep=0,  valPerLv=40f,  unit="%" },
    };

    /// <summary>
    /// 특정 노드의 다음 레벨 강화 비용(환생석) 계산
    /// </summary>
    public static int GetUpgradeCost(NodeDef node, int curLv)
    {
        return node.baseCost + curLv * node.costStep;
    }

    /// <summary>
    /// 특정 노드에 현재 레벨까지 누적 투자한 총 환생석 계산 (초기화 100% 환불용)
    /// </summary>
    public static int GetTotalSpent(NodeDef node, int curLv)
    {
        int sum = 0;
        for (int lv = 0; lv < curLv; lv++)
            sum += GetUpgradeCost(node, lv);
        return sum;
    }

    /// <summary>
    /// 선행 조건 충족 여부 판정
    /// </summary>
    public static bool IsUnlocked(NodeDef node, int[] lvArr)
    {
        if (node.reqIdx < 0) return true;
        if (lvArr == null || node.reqIdx >= lvArr.Length) return false;
        return lvArr[node.reqIdx] >= node.reqLv;
    }

    /// <summary>
    /// 현재 레벨이 최대 레벨에 도달했는지 판정 (maxLv == 0이면 무한 강화 가능)
    /// </summary>
    public static bool IsMaxLevel(NodeDef node, int curLv)
    {
        return node.maxLv > 0 && curLv >= node.maxLv;
    }

    /// <summary>
    /// 레벨 텍스트 포맷 (예: "Lv.5/20", "Lv.12/∞", "해금 완료")
    /// </summary>
    public static string FormatLevelShort(NodeDef node, int curLv)
    {
        if (node.isKeystone)
            return curLv > 0 ? "★ 해금" : "◆ 미해금";
        return node.maxLv <= 0 ? $"Lv.{curLv}/∞" : $"Lv.{curLv}/{node.maxLv}";
    }

    /// <summary>
    /// 현재/다음 효과 요약 문자열 생성
    /// </summary>
    public static string FormatEffectCompare(NodeDef node, int curLv)
    {
        if (node.isKeystone)
            return curLv > 0 ? "<color=#48D880>핵심 효과 활성화 완료!</color>" : "해금 시 영구 패시브 즉시 적용";

        float curVal = curLv * node.valPerLv;
        if (IsMaxLevel(node, curLv))
            return $"현재 효과 +{curVal:0.#}{node.unit} <color=#FACC48>(MAX)</color>";

        float nextVal = (curLv + 1) * node.valPerLv;
        return $"현재 효과 +{curVal:0.#}{node.unit}  <color=#48D880>→  +{nextVal:0.#}{node.unit}</color>";
    }
}
