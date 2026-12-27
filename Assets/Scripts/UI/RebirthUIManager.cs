using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Config;

/// <summary>
/// 환생(메타 리셋 및 환생석 정산) UI 매니저
/// </summary>
public class RebirthUIManager : MonoBehaviour
{
    [Header("환생 기준 설정")]
    public int minRebirthStage = 10; // 환생 가능 최소 스테이지 (기본 10)

    [Header("패널 및 텍스트 UI")]
    public GameObject panelObj;
    public TextMeshProUGUI stageInfoTxt;       // 현재 스테이지 | 최고 기록
    public TextMeshProUGUI rewardStoneTxt;     // +840 환생석
    public TextMeshProUGUI bonusBadgeTxt;      // 누적 보너스 표시
    public TextMeshProUGUI rewardLightningTxt; // +3 번개
    public TextMeshProUGUI keepTierTxt;        // 영구 유지 항목 텍스트 (현재 성벽 티어 동적 반영)
    public TextMeshProUGUI fastStartTxt;       // 쾌속 출발 안내 텍스트
    public Button executeBtn;                  // 환생 실행 버튼
    public TextMeshProUGUI executeSubTxt;      // 버튼 하단 요약 텍스트
    public TextMeshProUGUI footerNoticeTxt;    // 하단 환생 조건 안내 텍스트

    void Start()
    {
        if (panelObj != null)
            panelObj.SetActive(false);
    }

#region EVENT
    /// <summary>
    /// 환생 패널 닫기 버튼 클릭
    /// </summary>
    public void OnClickCloseBtn()
    {
        if (panelObj != null)
            panelObj.SetActive(false);
    }

    /// <summary>
    /// 환생 실행 버튼 클릭 (확인 팝업 후 메타 재화 지급 및 회차 초기화)
    /// </summary>
    public void OnClickExecuteRebirthBtn()
    {
        int curStage = GM._.stm.stage;
        if (curStage < minRebirthStage)
        {
            Util._.ShowErrorMessage($"스테이지 {minRebirthStage} 이상 도달 시 환생할 수 있습니다.");
            return;
        }

        int stoneReward = CalcExpectedRebirthStone(curStage);
        int lightningReward = CalcExpectedFastLightning(curStage);

        Util._.ShowConfirmPopup(
            "환생 실행",
            $"환생석 +{stoneReward:N0}, 쾌속의 번개 +{lightningReward}개를\n획득하고 새 회차를 시작할까요?",
            "환생하기",
            () => ExecuteRebirth(stoneReward, lightningReward)
        );
    }
#endregion

#region FUNC
    /// <summary>
    /// 환생 패널 열기 및 최신 정산 수치 갱신
    /// </summary>
    public void ShowPanel()
    {
        if (panelObj != null)
            panelObj.SetActive(true);
        UpdateUI();
    }

    /// <summary>
    /// 현재 도달 스테이지 기준 획득 예정 환생석 계산 (비석 e2 보너스 반영)
    /// </summary>
    public int CalcExpectedRebirthStone(int curStage)
    {
        if (curStage < minRebirthStage) return 0;

        int baseStone = (curStage - minRebirthStage + 1) * 60 + curStage * 10;
        float monolithBonus = (UI._ != null && UI._.monolithUI != null) ? UI._.monolithUI.GetRebirthStoneBonusRate() : 0f;
        float totalRate = 1f + DB._.rebirthCnt * 0.05f + monolithBonus;
        return Mathf.RoundToInt(baseStone * totalRate);
    }

    /// <summary>
    /// 현재 도달 스테이지 기준 획득 예정 쾌속의 번개 계산
    /// </summary>
    public int CalcExpectedFastLightning(int curStage)
    {
        if (curStage < minRebirthStage) return 0;
        return Mathf.Max(1, curStage / 4);
    }

    /// <summary>
    /// 환생 UI 전체 텍스트 및 버튼 활성 상태 갱신
    /// </summary>
    public void UpdateUI()
    {
        int curStage = GM._.stm != null ? GM._.stm.stage : DB._.stage;
        int maxStage = Mathf.Max(DB._.maxReachedStage, curStage);
        int stoneReward = CalcExpectedRebirthStone(curStage);
        int lightningReward = CalcExpectedFastLightning(curStage);
        bool canRebirth = curStage >= minRebirthStage;

        if (stageInfoTxt != null)
            stageInfoTxt.text = $"현재 스테이지 {curStage}   |   최고 기록 {maxStage}";

        if (rewardStoneTxt != null)
            rewardStoneTxt.text = canRebirth ? $"+ {stoneReward:N0} 환생석" : "0 환생석";

        int bonusPct = DB._.rebirthCnt * 5;
        if (bonusBadgeTxt != null)
            bonusBadgeTxt.text = bonusPct > 0 ? $"누적 +{bonusPct}%" : "첫 환생";

        if (rewardLightningTxt != null)
            rewardLightningTxt.text = canRebirth ? $"+{lightningReward} 번개" : "+0 번개";

        int wallTier = DB._.userTowerUpgData != null ? DB._.userTowerUpgData.wallTier : 0;
        if (keepTierTxt != null)
            keepTierTxt.text = $"• 영웅 등급 · 보유 카드\n• 성벽 진화 티어 (T{wallTier + 1} 유지)\n• 고대 비석 스킬트리\n• 유물 도감 · 타겟팅 설정";

        int startStage = GetFastStartStage();
        if (fastStartTxt != null)
        {
            fastStartTxt.text = (startStage > 1)
                ? $"쾌속 출발 적용: 환생 즉시 {startStage}스테이지부터 시작!"
                : "쾌속 출발: 비석 [시작 웨이브 점프] 해금 시 상위 스테이지 출발";
        }

        if (executeBtn != null)
            executeBtn.interactable = canRebirth;

        if (executeSubTxt != null)
        {
            executeSubTxt.text = canRebirth
                ? $"환생석 +{stoneReward:N0} · 쾌속의 번개 +{lightningReward} 즉시 획득"
                : $"스테이지 {minRebirthStage} 달성 필요 (현재 {curStage}/{minRebirthStage})";
        }

        if (footerNoticeTxt != null)
            footerNoticeTxt.text = $"※ 스테이지 {minRebirthStage} 이상 도달 시 환생 가능 (현재 보유 환생석: {DB._.rebirthStone:N0})";
    }

    /// <summary>
    /// 쾌속 출발 시작 스테이지 계산 (비석 e10 노드 연동)
    /// </summary>
    private int GetFastStartStage()
    {
        if (UI._ != null && UI._.monolithUI != null)
            return UI._.monolithUI.GetFastStartStage();
        return 1;
    }

    /// <summary>
    /// 실제 환생 실행: 메타 재화 지급 -> 회차 초기화 -> 배치 영웅·타워·스테이지 재구축
    /// </summary>
    private void ExecuteRebirth(int stoneReward, int lightningReward)
    {
        int startStage = GetFastStartStage();

        // 1. 메타 재화 및 누적 환생 횟수 지급 (영구 유지)
        DB._.rebirthStone += stoneReward;
        DB._.fastLightning += lightningReward;
        DB._.rebirthCnt++;

        // 2. 회차 데이터(골드, 성벽 Lv, 영웅 스킬 Lv) 초기화
        GM._.Coin = 0;
        DB._.ResetRunDataForRebirth(startStage);

        // 3. 타워 스탯 재초기화 (성벽 티어 보너스 유지)
        GM._.tower.InitData();

        // 4. 배치된 영웅들의 인게임 스킬 레벨 초기화 반영 (카드/등급/배치 유지)
        CharaCard[] cards = UI._.charaCltUI.charaCardArr;
        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] != null && cards[i].GetPlace() != CHR_PLACE.NONE)
            {
                GM._.crm.RemoveChara(cards[i]);
                GM._.crm.PlaceChara(cards[i]);
            }
        }

        // 5. 스테이지 복귀 및 관련 UI 전체 동기화
        GM._.stm.ResetForRebirth(startStage);
        UI._.towerUpgUI.ResetRunUpgradesForRebirth();
        UI._.charaCltUI.UpdateUI();
        if (UI._.magicCoreUI != null) UI._.magicCoreUI.UpdateHudUI();

        panelObj.SetActive(false);
        Util._.ShowUnderBarMessage($"환생 완료! 환생석 +{stoneReward:N0} 획득!");
    }
#endregion
}
