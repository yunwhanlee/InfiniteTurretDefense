using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static MonolithTreeData;

/// <summary>
/// 고대 비석 3갈래 패시브 스킬트리(파괴 9 · 수호 8 · 탐욕 10 = 27노드) UI 매니저
/// </summary>
public class MonolithUIManager : MonoBehaviour
{
    public enum MULTI_MODE { X1, X10, MAX }

    // 갈래별 포인트 색상 (파괴: 크림슨 / 수호: 스틸블루 / 탐욕: 골드)
    private static readonly Color[] BRANCH_COLORS =
    {
        new Color(0.88f, 0.28f, 0.34f, 1f),
        new Color(0.24f, 0.56f, 0.94f, 1f),
        new Color(0.92f, 0.68f, 0.20f, 1f)
    };

    [Header("패널 및 상단 재화 바")]
    public GameObject panelObj;
    public TextMeshProUGUI rebirthStoneTxt; // 보유 환생석 수량
    public TextMeshProUGUI totalLvTxt;      // 누적 강화 Lv
    public Button resetBtn;                 // 초기화 버튼

    [Header("3갈래 탭 버튼 (0:파괴, 1:수호, 2:탐욕)")]
    public Button[] branchTabBtnArr;
    public Image[] branchTabImgArr;
    public Sprite tabActiveSpr;
    public Sprite tabInactiveSpr;

    [Header("트리 영역 (스크롤 뷰 · 연결선 풀 & 노드 슬롯 풀 10개)")]
    public ScrollRect treeScrollRect;
    public RectTransform edgeContainer;
    public Image[] edgeImgPool;             // 최대 14개 연결선 풀
    public Button[] nodeBtnPool;            // 최대 10개 노드 슬롯 풀
    public Image[] nodeFrameImgPool;        // 노드 테두리 프레임
    public Image[] nodeIconImgPool;         // 노드 스킬 아이콘
    public TextMeshProUGUI[] nodeLvTxtPool; // 노드 하단 Lv 텍스트
    public TextMeshProUGUI[] nodeNameTxtPool; // 노드 이름 텍스트
    public GameObject[] nodeLockObjPool;    // 잠금 표시 오브젝트
    public Sprite nodeSelectedSpr;
    public Sprite nodeUnlockedSpr;
    public Sprite nodeLockedSpr;

    [Header("하단 선택 노드 상세 & 배수 강화")]
    public Image detailIconImg;
    public TextMeshProUGUI detailTitleTxt;
    public TextMeshProUGUI detailLvTxt;
    public TextMeshProUGUI detailTypeBadgeTxt;
    public TextMeshProUGUI detailDescTxt;
    public TextMeshProUGUI detailEffectTxt;
    public TextMeshProUGUI detailReqTxt;
    public Button[] multiModeBtnArr;        // 0:x1, 1:x10, 2:MAX
    public Sprite btnGoldSpr;
    public Sprite btnDarkSpr;
    public Button upgradeBtn;
    public TextMeshProUGUI upgradeBtnTxt;

    [Header("비석 27종 아이콘 (파괴 9 / 수호 8 / 탐욕 10)")]
    public Sprite[] destructionIconArr;
    public Sprite[] guardianIconArr;
    public Sprite[] greedIconArr;

    private BRANCH curBranch = BRANCH.DESTRUCTION;
    private int selectedNodeIdx = 0;
    private MULTI_MODE curMultiMode = MULTI_MODE.X1;
    private readonly List<int> curBranchNodeIndices = new List<int>();

    void Start()
    {
        if (panelObj != null)
            panelObj.SetActive(false);

        LoadDefaultIconsIfEmpty();
    }

#region EVENT
    /// <summary>
    /// 비석 패널 닫기 버튼 클릭
    /// </summary>
    public void OnClickCloseBtn()
    {
        if (panelObj != null)
            panelObj.SetActive(false);
    }

    /// <summary>
    /// 3갈래 탭 클릭 (0:파괴, 1:수호, 2:탐욕)
    /// </summary>
    public void OnClickBranchTab(int branchIdx)
    {
        if (branchIdx < 0 || branchIdx >= (int)BRANCH.COUNT) return;
        curBranch = (BRANCH)branchIdx;

        // 해당 갈래 첫 노드를 기본 선택
        for (int i = 0; i < NODES.Length; i++)
        {
            if (NODES[i].branch == curBranch)
            {
                selectedNodeIdx = i;
                break;
            }
        }
        UpdateUI();
        if (treeScrollRect != null)
            treeScrollRect.verticalNormalizedPosition = 1f;
    }

    /// <summary>
    /// 트리 내 슬롯 버튼 클릭 시 해당 노드 선택
    /// </summary>
    public void OnClickNodeSlot(int poolIdx)
    {
        if (poolIdx < 0 || poolIdx >= curBranchNodeIndices.Count) return;
        selectedNodeIdx = curBranchNodeIndices[poolIdx];
        UpdateUI();
        if (treeScrollRect != null)
            treeScrollRect.verticalNormalizedPosition = 1f;
    }

    /// <summary>
    /// 배수 강화 모드 토글 (0:x1, 1:x10, 2:MAX)
    /// </summary>
    public void OnClickMultiModeBtn(int modeIdx)
    {
        if (modeIdx < 0 || modeIdx > (int)MULTI_MODE.MAX) return;
        curMultiMode = (MULTI_MODE)modeIdx;
        UpdateDetailUI();
    }

    /// <summary>
    /// 선택된 노드 강화하기 버튼 클릭
    /// </summary>
    public void OnClickUpgradeNodeBtn()
    {
        NodeDef node = NODES[selectedNodeIdx];
        int curLv = DB._.GetMonolithLv(selectedNodeIdx);

        if (!IsUnlocked(node, DB._.monolithLvArr))
        {
            NodeDef req = NODES[node.reqIdx];
            Util._.ShowErrorMessage($"선행 노드 [{req.title} Lv.{node.reqLv}] 달성이 필요합니다.");
            return;
        }
        if (IsMaxLevel(node, curLv))
        {
            Util._.ShowErrorMessage("이미 최대 레벨에 도달했습니다.");
            return;
        }

        int upgCnt = CalcUpgradeCount(node, curLv);
        int totalCost = CalcTotalCost(node, curLv, upgCnt);
        if (DB._.rebirthStone < totalCost)
        {
            Util._.ShowErrorMessage("환생석이 부족합니다.");
            return;
        }

        DB._.rebirthStone -= totalCost;
        DB._.SetMonolithLv(selectedNodeIdx, curLv + upgCnt);

        // 성벽 체력/방어 관련 노드 강화 시 타워 스탯 즉시 반영
        if (node.branch == BRANCH.GUARDIAN && GM._.tower != null)
            GM._.tower.InitData();

        UpdateUI();
        Util._.ShowUnderBarMessage($"[{node.title}] Lv.{curLv + upgCnt} 강화 완료!");
    }

    /// <summary>
    /// 비석 전체 초기화 버튼 클릭 (투자한 환생석 100% 환불)
    /// </summary>
    public void OnClickResetBtn()
    {
        int totalRefund = CalcTotalInvestedStones();
        if (totalRefund <= 0)
        {
            Util._.ShowErrorMessage("초기화할 강화 내역이 없습니다.");
            return;
        }

        Util._.ShowConfirmPopup(
            "비석 초기화",
            $"모든 비석 패시브를 초기화하고\n투자한 환생석 {totalRefund:N0}개를 100% 환불받을까요?",
            "초기화",
            () => {
                DB._.rebirthStone += totalRefund;
                DB._.ResetMonolithLevels();
                if (GM._.tower != null) GM._.tower.InitData();
                UpdateUI();
                Util._.ShowUnderBarMessage($"비석 초기화 완료! 환생석 +{totalRefund:N0} 환불");
            }
        );
    }
#endregion

#region FUNC
    /// <summary>
    /// 비석 패널 열기 및 전체 트리 UI 갱신
    /// </summary>
    public void ShowPanel()
    {
        LoadDefaultIconsIfEmpty();
        if (panelObj != null)
            panelObj.SetActive(true);
        UpdateUI();
        if (treeScrollRect != null)
            treeScrollRect.verticalNormalizedPosition = 1f;
    }

    /// <summary>
    /// 상단 재화 · 3갈래 탭 · 중앙 트리 그래프 · 하단 상세 카드 전체 갱신
    /// </summary>
    public void UpdateUI()
    {
        if (DB._ == null) return;

        // 1. 상단 재화 바
        if (rebirthStoneTxt != null)
            rebirthStoneTxt.text = $"{DB._.rebirthStone:N0}";
        if (totalLvTxt != null)
            totalLvTxt.text = $"누적 강화 Lv.{DB._.GetTotalMonolithLv():N0}";

        // 2. 3갈래 탭 비주얼
        if (branchTabImgArr != null)
        {
            for (int i = 0; i < branchTabImgArr.Length; i++)
            {
                if (branchTabImgArr[i] == null) continue;
                bool active = (i == (int)curBranch);
                if (tabActiveSpr != null && tabInactiveSpr != null)
                    branchTabImgArr[i].sprite = active ? tabActiveSpr : tabInactiveSpr;
                branchTabImgArr[i].color = active ? BRANCH_COLORS[i] : Color.white;
            }
        }

        // 3. 현재 갈래 노드 목록 추출 및 배치
        curBranchNodeIndices.Clear();
        for (int i = 0; i < NODES.Length; i++)
            if (NODES[i].branch == curBranch)
                curBranchNodeIndices.Add(i);

        RenderTreeGraph();
        UpdateDetailUI();
    }

    /// <summary>
    /// 3열 x 5행 트리 노드 배치 및 연결선 렌더링
    /// </summary>
    private void RenderTreeGraph()
    {
        // 3갈래(파괴/수호/탐욕) 공통 트리 좌표 (108x108 대형 노드, 가로 ±162, 세로 174px 여유 배치 — 글씨 겹침 0)
        float[] colX = { -162f, 0f, 162f };
        float[] rowY = { 366f, 192f, 18f, -156f, -330f };

        Dictionary<int, Vector2> posMap = new Dictionary<int, Vector2>();

        // 1. 노드 슬롯 배치 및 상태 표시
        for (int p = 0; p < nodeBtnPool.Length; p++)
        {
            if (nodeBtnPool[p] == null) continue;
            bool visible = p < curBranchNodeIndices.Count;
            nodeBtnPool[p].gameObject.SetActive(visible);
            if (!visible) continue;

            int nodeIdx = curBranchNodeIndices[p];
            NodeDef node = NODES[nodeIdx];
            int lv = DB._.GetMonolithLv(nodeIdx);
            bool unlocked = IsUnlocked(node, DB._.monolithLvArr);
            bool selected = (nodeIdx == selectedNodeIdx);

            Vector2 pos = new Vector2(colX[node.col], rowY[node.row]);
            posMap[nodeIdx] = pos;

            RectTransform rt = nodeBtnPool[p].GetComponent<RectTransform>();
            rt.anchoredPosition = pos;

            // 테두리 스프라이트 & 색상
            if (nodeFrameImgPool != null && p < nodeFrameImgPool.Length && nodeFrameImgPool[p] != null)
            {
                if (selected && nodeSelectedSpr != null)
                    nodeFrameImgPool[p].sprite = nodeSelectedSpr;
                else if (unlocked && nodeUnlockedSpr != null)
                    nodeFrameImgPool[p].sprite = nodeUnlockedSpr;
                else if (nodeLockedSpr != null)
                    nodeFrameImgPool[p].sprite = nodeLockedSpr;

                nodeFrameImgPool[p].color = selected
                    ? Color.white
                    : (unlocked ? (lv > 0 ? Color.white : new Color(0.85f, 0.88f, 0.96f, 1f)) : new Color(0.55f, 0.58f, 0.68f, 1f));
            }

            // 스킬 아이콘
            if (nodeIconImgPool != null && p < nodeIconImgPool.Length && nodeIconImgPool[p] != null)
            {
                nodeIconImgPool[p].sprite = GetNodeSprite(node);
                nodeIconImgPool[p].color = unlocked ? Color.white : new Color(0.32f, 0.35f, 0.42f, 0.9f);
            }

            // 잠금 배지
            if (nodeLockObjPool != null && p < nodeLockObjPool.Length && nodeLockObjPool[p] != null)
                nodeLockObjPool[p].SetActive(!unlocked);

            // 레벨 & 이름 라벨
            if (nodeLvTxtPool != null && p < nodeLvTxtPool.Length && nodeLvTxtPool[p] != null)
            {
                nodeLvTxtPool[p].text = FormatLevelShort(node, lv);
                nodeLvTxtPool[p].color = (lv > 0) ? new Color(1f, 0.86f, 0.36f, 1f) : (unlocked ? Color.white : new Color(0.6f, 0.65f, 0.75f, 1f));
            }
            if (nodeNameTxtPool != null && p < nodeNameTxtPool.Length && nodeNameTxtPool[p] != null)
            {
                nodeNameTxtPool[p].text = node.isKeystone ? $"◆{node.title}" : node.title;
                nodeNameTxtPool[p].color = node.isKeystone ? new Color(1f, 0.88f, 0.48f, 1f) : Color.white;
            }
        }

        // 2. 연결선(Edge) 렌더링
        int edgeUsed = 0;
        for (int p = 0; p < curBranchNodeIndices.Count; p++)
        {
            int childIdx = curBranchNodeIndices[p];
            NodeDef child = NODES[childIdx];
            if (child.edgesFrom == null) continue;

            for (int e = 0; e < child.edgesFrom.Length; e++)
            {
                if (edgeImgPool == null || edgeUsed >= edgeImgPool.Length) break;
                int parentIdx = child.edgesFrom[e];
                if (!posMap.ContainsKey(parentIdx) || !posMap.ContainsKey(childIdx)) continue;

                Image lineImg = edgeImgPool[edgeUsed++];
                if (lineImg == null) continue;
                lineImg.gameObject.SetActive(true);

                Vector2 a = posMap[parentIdx];
                Vector2 b = posMap[childIdx];
                Vector2 diff = b - a;
                float dist = diff.magnitude;
                float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

                RectTransform lrt = lineImg.rectTransform;
                lrt.anchoredPosition = (a + b) * 0.5f;
                lrt.sizeDelta = new Vector2(dist, 7f);
                lrt.localRotation = Quaternion.Euler(0f, 0f, angle);

                bool lit = IsUnlocked(child, DB._.monolithLvArr);
                lineImg.color = lit ? BRANCH_COLORS[(int)curBranch] : new Color(0.32f, 0.37f, 0.48f, 0.7f);
            }
        }
        if (edgeImgPool != null)
        {
            for (int i = edgeUsed; i < edgeImgPool.Length; i++)
                if (edgeImgPool[i] != null) edgeImgPool[i].gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 하단 선택 노드 상세 정보 및 배수 강화 버튼 갱신
    /// </summary>
    private void UpdateDetailUI()
    {
        NodeDef node = NODES[selectedNodeIdx];
        int curLv = DB._.GetMonolithLv(selectedNodeIdx);
        bool unlocked = IsUnlocked(node, DB._.monolithLvArr);
        bool isMax = IsMaxLevel(node, curLv);

        if (detailIconImg != null)
            detailIconImg.sprite = GetNodeSprite(node);
        if (detailTitleTxt != null)
            detailTitleTxt.text = node.title;
        if (detailLvTxt != null)
            detailLvTxt.text = FormatLevelShort(node, curLv);
        if (detailTypeBadgeTxt != null)
            detailTypeBadgeTxt.text = node.isKeystone ? "◆ 핵심 마일스톤" : "■ 패시브 스탯";
        if (detailDescTxt != null)
            detailDescTxt.text = node.desc;
        if (detailEffectTxt != null)
            detailEffectTxt.text = FormatEffectCompare(node, curLv);

        if (detailReqTxt != null)
        {
            if (unlocked || node.reqIdx < 0)
                detailReqTxt.text = "";
            else
                detailReqTxt.text = $"선행 조건: [{NODES[node.reqIdx].title} Lv.{node.reqLv}] 필요";
        }

        // 배수 버튼 토글 표시
        if (multiModeBtnArr != null)
        {
            for (int i = 0; i < multiModeBtnArr.Length; i++)
            {
                if (multiModeBtnArr[i] == null) continue;
                Image img = multiModeBtnArr[i].GetComponent<Image>();
                if (img != null && btnGoldSpr != null && btnDarkSpr != null)
                    img.sprite = (i == (int)curMultiMode) ? btnGoldSpr : btnDarkSpr;
            }
        }

        // 강화 버튼 텍스트 & 인터랙션
        if (isMax)
        {
            if (upgradeBtnTxt != null) upgradeBtnTxt.text = node.isKeystone ? "해금 완료" : "최대 레벨 (MAX)";
            if (upgradeBtn != null) upgradeBtn.interactable = false;
        }
        else if (!unlocked)
        {
            if (upgradeBtnTxt != null) upgradeBtnTxt.text = "선행 조건 미달";
            if (upgradeBtn != null) upgradeBtn.interactable = false;
        }
        else
        {
            int cnt = CalcUpgradeCount(node, curLv);
            int cost = CalcTotalCost(node, curLv, cnt);
            bool canAfford = DB._.rebirthStone >= cost;
            string cntTag = (cnt > 1) ? $" (+{cnt})" : "";
            if (upgradeBtnTxt != null)
                upgradeBtnTxt.text = $"{cost:N0}  {(node.isKeystone ? "해금하기" : "강화하기")}{cntTag}";
            if (upgradeBtn != null)
                upgradeBtn.interactable = canAfford;
        }
    }

    /// <summary>
    /// 현재 배수 모드(x1/x10/MAX)에 따른 실제 강화 가능 횟수 계산
    /// </summary>
    private int CalcUpgradeCount(NodeDef node, int curLv)
    {
        if (node.isKeystone) return 1;
        int remain = node.maxLv > 0 ? Mathf.Max(0, node.maxLv - curLv) : 999;
        if (remain <= 0) return 0;

        if (curMultiMode == MULTI_MODE.X1) return 1;
        if (curMultiMode == MULTI_MODE.X10) return Mathf.Min(10, remain);

        // MAX: 보유 환생석으로 가능한 최대 횟수
        int count = 0;
        int spent = 0;
        int stones = DB._.rebirthStone;
        while (count < remain && count < 100)
        {
            int nextCost = GetUpgradeCost(node, curLv + count);
            if (spent + nextCost > stones) break;
            spent += nextCost;
            count++;
        }
        return Mathf.Max(1, count);
    }

    /// <summary>
    /// 지정 횟수 연속 강화 시 총 환생석 비용 합산
    /// </summary>
    private int CalcTotalCost(NodeDef node, int curLv, int count)
    {
        int sum = 0;
        for (int i = 0; i < count; i++)
            sum += GetUpgradeCost(node, curLv + i);
        return sum;
    }

    /// <summary>
    /// 전체 27노드에 누적 투자한 환생석 총합 계산
    /// </summary>
    private int CalcTotalInvestedStones()
    {
        int sum = 0;
        for (int i = 0; i < NODES.Length; i++)
            sum += GetTotalSpent(NODES[i], DB._.GetMonolithLv(i));
        return sum;
    }

    /// <summary>
    /// 노드 정의에 해당하는 27종 전용 스프라이트 반환
    /// </summary>
    private Sprite GetNodeSprite(NodeDef node)
    {
        Sprite[] arr = null;
        if (node.branch == BRANCH.DESTRUCTION) arr = destructionIconArr;
        else if (node.branch == BRANCH.GUARDIAN) arr = guardianIconArr;
        else arr = greedIconArr;

        if (arr != null && node.sheetIdx >= 0 && node.sheetIdx < arr.Length)
            return arr[node.sheetIdx];
        return null;
    }

    /// <summary>
    /// 인스펙터 미연결 시 Resources/Icons/MonolithSkillIcons에서 27종 자동 로드
    /// </summary>
    private void LoadDefaultIconsIfEmpty()
    {
        if (destructionIconArr == null || destructionIconArr.Length < 9 || destructionIconArr[0] == null)
            destructionIconArr = Resources.LoadAll<Sprite>("Icons/MonolithSkillIcons/destruction_3x3");
        if (guardianIconArr == null || guardianIconArr.Length < 8 || guardianIconArr[0] == null)
            guardianIconArr = Resources.LoadAll<Sprite>("Icons/MonolithSkillIcons/guardian_4x2");
        if (greedIconArr == null || greedIconArr.Length < 10 || greedIconArr[0] == null)
            greedIconArr = Resources.LoadAll<Sprite>("Icons/MonolithSkillIcons/greed_5x2");
    }

    // ==================== 타 시스템 연동용 패시브 보너스 조회 API ====================
    /// <summary> 영웅 공격력 추가 배율 반환 (a1) </summary>
    public float GetHeroAtkBonusRate() => DB._ != null ? DB._.GetMonolithLv(0) * 0.05f : 0f;
    /// <summary> 환생석 획득 추가 배율 반환 (e2) </summary>
    public float GetRebirthStoneBonusRate() => DB._ != null ? DB._.GetMonolithLv(18) * 0.05f : 0f;
    /// <summary> 시작 웨이브 점프 해금 여부 및 출발 스테이지 반환 (e10) </summary>
    public int GetFastStartStage()
    {
        if (DB._ == null || DB._.GetMonolithLv(26) <= 0) return 1;
        return Mathf.Max(1, Mathf.FloorToInt(DB._.maxReachedStage * 0.4f));
    }
    /// <summary> 마력 코어 자동 개봉 해금 여부 반환 (e9) </summary>
    public bool IsCoreAutoOpenUnlocked() => DB._ != null && DB._.GetMonolithLv(25) > 0;
#endregion
}
