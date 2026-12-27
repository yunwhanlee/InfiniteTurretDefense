using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Config;

/// <summary>
/// 마력 코어 좌상단 HUD 및 5등급 보관·일괄 개봉 팝업 UI 매니저
/// </summary>
public class MagicCoreUIManager : MonoBehaviour
{
    public const int CORE_GRADE_CNT = 5;

    // 5등급 마력 코어 이름 (0:일반 ~ 4:신화)
    private static readonly string[] CORE_GRADE_NAMES = { "일반", "희귀", "영웅", "전설", "신화" };
    // 시트 매핑 순서: 브론즈(0), 블루(1), 에메랄드(3), 골드날개(2), 암흑적색(4)
    private static readonly int[] SHEET_INDEX_ORDER = { 0, 1, 3, 2, 4 };

    [Header("좌상단 인게임 HUD 배지")]
    public GameObject hudBoxObj;
    public GameObject[] hudRowObjArr;      // 5등급별 가로 행 (보유 1개 이상일 때만 활성)
    public Image[] hudCoreIconArr;         // 5등급 코어 아이콘
    public TextMeshProUGUI[] hudCntTxtArr; // x1000, x300 수량 텍스트
    public GameObject hudEmptyTxtObj;      // 보유 코어 0개일 때 안내 텍스트

    [Header("마력 코어 팝업 UI")]
    public GameObject panelObj;
    public TextMeshProUGUI totalBadgeTxt;  // 보유 N개
    public Button[] gradeSlotBtnArr;       // 상단 5등급 슬롯 버튼
    public Image[] gradeSlotFrameArr;      // 선택 테두리 강조용 프레임 이미지
    public Image[] gradeSlotIconArr;       // 상단 5등급 코어 아이콘
    public TextMeshProUGUI[] gradeSlotTxtArr; // 일반 x14 등
    public Sprite slotSelectedSpr;
    public Sprite slotNormalSpr;

    [Header("중앙 쇼케이스 & 개봉 요약")]
    public TextMeshProUGUI selectedTitleTxt;
    public Image selectedCoreBigImg;
    public TextMeshProUGUI probInfoTxt;
    public TextMeshProUGUI summaryCardTxt;      // 영웅 조각 획득 요약
    public TextMeshProUGUI summaryGoldTxt;      // 골드 획득 요약
    public TextMeshProUGUI summaryRebirthTxt;   // 환생석 획득 요약
    public Button openOneBtn;
    public Button openAllBtn;
    public TextMeshProUGUI openAllBtnTxt;

    [Header("마력 코어 5등급 스프라이트 (0:일반 ~ 4:신화)")]
    public Sprite[] coreGradeSprArr;

    private int selectedGradeIdx = 0; // 현재 선택된 마력 코어 등급 (0~4)

    void Start()
    {
        if (panelObj != null)
            panelObj.SetActive(false);

        LoadDefaultSpritesIfEmpty();
        SelectBestAvailableGrade();
        UpdateHudUI();
    }

#region EVENT
    /// <summary>
    /// 좌상단 마력 코어 HUD 패널 클릭 시 팝업 열기
    /// </summary>
    public void OnClickHudBox()
    {
        ShowPanel();
    }

    /// <summary>
    /// 마력 코어 팝업 닫기
    /// </summary>
    public void OnClickCloseBtn()
    {
        if (panelObj != null)
            panelObj.SetActive(false);
    }

    /// <summary>
    /// 상단 5등급 마력 코어 슬롯 선택
    /// </summary>
    public void OnClickGradeSlot(int gradeIdx)
    {
        if (gradeIdx < 0 || gradeIdx >= CORE_GRADE_CNT) return;
        selectedGradeIdx = gradeIdx;
        UpdatePopupUI();
    }

    /// <summary>
    /// 선택된 등급 마력 코어 1개 열기
    /// </summary>
    public void OnClickOpenOneBtn()
    {
        if (DB._.magicCoreCntArr[selectedGradeIdx] <= 0)
        {
            Util._.ShowErrorMessage("선택한 등급의 마력 코어가 부족합니다.");
            return;
        }

        OpenCores(selectedGradeIdx, 1);
    }

    /// <summary>
    /// 보유 중인 모든 등급 마력 코어 일괄 열기
    /// </summary>
    public void OnClickOpenAllBtn()
    {
        int total = DB._.GetTotalMagicCoreCnt();
        if (total <= 0)
        {
            Util._.ShowErrorMessage("열 수 있는 마력 코어가 없습니다.");
            return;
        }

        int totalCards = 0;
        int totalGold = 0;
        int totalStone = 0;
        int totalRelic = 0;
        int newRelicCnt = 0;

        for (int g = 0; g < CORE_GRADE_CNT; g++)
        {
            int cnt = DB._.magicCoreCntArr[g];
            if (cnt <= 0) continue;

            DB._.AddMagicCore(g, -cnt);
            RollCoreRewards(g, cnt, ref totalCards, ref totalGold, ref totalStone, ref totalRelic, ref newRelicCnt);
        }

        ApplyAndDisplayRewards(total, totalCards, totalGold, totalStone, totalRelic, newRelicCnt);
    }
#endregion

#region FUNC
    /// <summary>
    /// 마력 코어 팝업 열기
    /// </summary>
    public void ShowPanel()
    {
        SelectBestAvailableGrade();
        if (panelObj != null)
            panelObj.SetActive(true);
        UpdatePopupUI();
    }

    /// <summary>
    /// 외부(몬스터 처치 등)에서 마력 코어 획득 시 호출하여 HUD와 팝업을 즉시 갱신
    /// </summary>
    public void GainMagicCore(int gradeIdx, int amount = 1)
    {
        DB._.AddMagicCore(gradeIdx, amount);
        UpdateHudUI();
        if (panelObj != null && panelObj.activeSelf)
            UpdatePopupUI();
    }

    /// <summary>
    /// 좌상단 반투명 마력 코어 HUD 수량 갱신 (보유량 1개 이상인 등급만 표시)
    /// </summary>
    public void UpdateHudUI()
    {
        if (DB._ == null || DB._.magicCoreCntArr == null) return;

        int visibleCnt = 0;
        for (int i = 0; i < CORE_GRADE_CNT; i++)
        {
            int cnt = DB._.magicCoreCntArr[i];
            bool hasAny = cnt > 0;
            if (hasAny) visibleCnt++;

            if (hudRowObjArr != null && i < hudRowObjArr.Length && hudRowObjArr[i] != null)
                hudRowObjArr[i].SetActive(hasAny);

            if (hudCoreIconArr != null && i < hudCoreIconArr.Length && hudCoreIconArr[i] != null && coreGradeSprArr != null && i < coreGradeSprArr.Length && coreGradeSprArr[i] != null)
                hudCoreIconArr[i].sprite = coreGradeSprArr[i];

            if (hudCntTxtArr != null && i < hudCntTxtArr.Length && hudCntTxtArr[i] != null)
                hudCntTxtArr[i].text = $"x{cnt:N0}";
        }

        if (hudEmptyTxtObj != null)
            hudEmptyTxtObj.SetActive(visibleCnt == 0);
    }

    /// <summary>
    /// 마력 코어 팝업 전체 UI 갱신
    /// </summary>
    public void UpdatePopupUI()
    {
        if (DB._ == null || DB._.magicCoreCntArr == null) return;

        int total = DB._.GetTotalMagicCoreCnt();
        if (totalBadgeTxt != null)
            totalBadgeTxt.text = $"보유 {total:N0}개";

        for (int i = 0; i < CORE_GRADE_CNT; i++)
        {
            int cnt = DB._.magicCoreCntArr[i];
            if (gradeSlotFrameArr != null && i < gradeSlotFrameArr.Length && gradeSlotFrameArr[i] != null)
            {
                if (slotSelectedSpr != null && slotNormalSpr != null)
                    gradeSlotFrameArr[i].sprite = (i == selectedGradeIdx) ? slotSelectedSpr : slotNormalSpr;
            }
            if (gradeSlotIconArr != null && i < gradeSlotIconArr.Length && gradeSlotIconArr[i] != null)
            {
                if (coreGradeSprArr != null && i < coreGradeSprArr.Length && coreGradeSprArr[i] != null)
                    gradeSlotIconArr[i].sprite = coreGradeSprArr[i];
                gradeSlotIconArr[i].color = cnt > 0 ? Color.white : new Color(0.42f, 0.45f, 0.52f, 0.85f);
            }
            if (gradeSlotTxtArr != null && i < gradeSlotTxtArr.Length && gradeSlotTxtArr[i] != null)
                gradeSlotTxtArr[i].text = $"{CORE_GRADE_NAMES[i]} x{cnt:N0}";
        }

        int selCnt = DB._.magicCoreCntArr[selectedGradeIdx];
        if (selectedTitleTxt != null)
            selectedTitleTxt.text = $"선택된 코어: {CORE_GRADE_NAMES[selectedGradeIdx]} 마력 코어 (보유 {selCnt:N0}개)";

        if (selectedCoreBigImg != null && coreGradeSprArr != null && selectedGradeIdx < coreGradeSprArr.Length && coreGradeSprArr[selectedGradeIdx] != null)
            selectedCoreBigImg.sprite = coreGradeSprArr[selectedGradeIdx];

        if (probInfoTxt != null)
        {
            int relicPct = 10 + selectedGradeIdx * 6;
            int cardPct = 60 - selectedGradeIdx * 3;
            int resPct = 100 - relicPct - cardPct;
            probInfoTxt.text = $"영웅 조각 {cardPct}%   |   유물 {relicPct}%   |   골드·환생석 {resPct}%";
        }

        if (openOneBtn != null)
            openOneBtn.interactable = selCnt > 0;
        if (openAllBtn != null)
            openAllBtn.interactable = total > 0;
        if (openAllBtnTxt != null)
            openAllBtnTxt.text = $"모두 열기 ({total:N0}개)";
    }

    /// <summary>
    /// 특정 등급 코어 N개 개봉 처리
    /// </summary>
    private void OpenCores(int gradeIdx, int count)
    {
        DB._.AddMagicCore(gradeIdx, -count);

        int totalCards = 0;
        int totalGold = 0;
        int totalStone = 0;
        int totalRelic = 0;
        int newRelicCnt = 0;
        RollCoreRewards(gradeIdx, count, ref totalCards, ref totalGold, ref totalStone, ref totalRelic, ref newRelicCnt);

        ApplyAndDisplayRewards(count, totalCards, totalGold, totalStone, totalRelic, newRelicCnt);
    }

    /// <summary>
    /// 등급별 코어 보상 추첨 (영웅 카드 조각 + 골드 + 환생석 + 40종 유물 드롭)
    /// </summary>
    private void RollCoreRewards(int gradeIdx, int count, ref int totalCards, ref int totalGold, ref int totalStone, ref int totalRelic, ref int newRelicCnt)
    {
        int tierMult = 1 << gradeIdx; // 1, 2, 4, 8, 16배
        int unlockableHeroCnt = UI._.charaCltUI != null ? UI._.charaCltUI.charaCardArr.Length : 6;
        float relicChance = (10 + gradeIdx * 6) * 0.01f;

        for (int i = 0; i < count; i++)
        {
            // 랜덤 영웅 조각 지급
            int randCate = Random.Range(0, unlockableHeroCnt);
            int cardGain = Random.Range(1, 3) * tierMult;
            DB._.userCharaDataArr[randCate].cardCnt += cardGain;
            totalCards += cardGain;

            // 골드 지급
            int goldGain = (500 + GM._.stm.stage * 150) * tierMult;
            totalGold += goldGain;

            // 희귀 이상 코어는 소량 환생석 보너스 지급
            if (gradeIdx >= 1)
                totalStone += gradeIdx * 5;

            // 유물 40종 드롭 판정 (코어 등급이 높을수록 상위 유물 범위 확장)
            if (Random.value < relicChance)
            {
                int maxId = (gradeIdx == 0) ? 22 : (gradeIdx == 1 ? 32 : RelicData.TOTAL_RELIC_CNT);
                int minId = (gradeIdx >= 3) ? 22 : 0;
                int relicId = Random.Range(minId, maxId);
                bool isNew = DB._.GrantRelic(relicId, 1);
                totalRelic++;
                if (isNew) newRelicCnt++;
            }
        }
    }

    /// <summary>
    /// 추첨된 보상을 유저 DB에 반영하고 요약 영역 및 HUD 갱신
    /// </summary>
    private void ApplyAndDisplayRewards(int openedCnt, int totalCards, int totalGold, int totalStone, int totalRelic, int newRelicCnt)
    {
        GM._.Coin += totalGold;
        DB._.rebirthStone += totalStone;

        if (summaryCardTxt != null) summaryCardTxt.text = $"x{totalCards:N0}";
        if (summaryGoldTxt != null) summaryGoldTxt.text = $"<sprite name=coin> +{totalGold:N0}";
        if (summaryRebirthTxt != null) summaryRebirthTxt.text = $"+{totalStone:N0}";

        if (UI._.charaCltUI != null) UI._.charaCltUI.UpdateUI();
        UpdateHudUI();
        UpdatePopupUI();

        string relicMsg = totalRelic > 0 ? $", 유물 +{totalRelic}{(newRelicCnt > 0 ? $" (NEW {newRelicCnt}!)" : "")}" : "";
        Util._.ShowUnderBarMessage($"마력 코어 {openedCnt}개 개봉! (조각 +{totalCards}, 골드 +{totalGold:N0}{relicMsg})");
    }

    /// <summary>
    /// 보유 수량이 있는 가장 높은 등급 코어를 기본 선택
    /// </summary>
    private void SelectBestAvailableGrade()
    {
        if (DB._ == null || DB._.magicCoreCntArr == null) return;
        for (int i = CORE_GRADE_CNT - 1; i >= 0; i--)
        {
            if (DB._.magicCoreCntArr[i] > 0)
            {
                selectedGradeIdx = i;
                return;
            }
        }
        selectedGradeIdx = 0;
    }

    /// <summary>
    /// 인스펙터 스프라이트 미연결 시 Resources/Icons/MagicCoreSheet에서 자동 로드
    /// </summary>
    private void LoadDefaultSpritesIfEmpty()
    {
        if (coreGradeSprArr != null && coreGradeSprArr.Length == CORE_GRADE_CNT && coreGradeSprArr[0] != null)
            return;

        Sprite[] loaded = Resources.LoadAll<Sprite>("Icons/MagicCoreSheet");
        if (loaded == null || loaded.Length < CORE_GRADE_CNT) return;

        coreGradeSprArr = new Sprite[CORE_GRADE_CNT];
        for (int i = 0; i < CORE_GRADE_CNT; i++)
        {
            int idx = SHEET_INDEX_ORDER[i];
            if (idx < loaded.Length)
                coreGradeSprArr[i] = loaded[idx];
        }
    }
#endregion
}
