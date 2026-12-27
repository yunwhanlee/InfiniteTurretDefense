using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using static Config;

/// <summary>
/// 타워 캐릭터배치 버튼 클래스
/// </summary>
[Serializable]
public struct TowerPlaceBtn
{
    public bool isLocked;
    public Button seatBtn;
    public Image charaImg;
    public GameObject lockedFrameObj;
    public TextMeshProUGUI priceTxt;
}

/// <summary>
/// 타워 업그레이드 버튼 클래스
/// </summary>
[Serializable]
public class TowerUpgradeBtn
{
    public const int MAX_UPGRADE_HP_LV = 1000;
    public const int MAX_UPGRADE_ARMOR_LV = 1000;
    public const int MAX_UPGRADE_HEAL_LV = 1000;

    public GameObject btnObj;
    public TextMeshProUGUI levelTxt;
    public TextMeshProUGUI valTxt;
    public TextMeshProUGUI priceTxt;

    /// <summary>
    /// 레벨 표시 문자열 반환
    /// </summary>
    private string GetLv(int lv, int maxLv)
    {
        return lv < maxLv ? $"Lv.{lv}" : "Lv.MAX";
    }

    /// <summary>
    /// 최대 레벨 여부에 따른 버튼 활성화 제어
    /// </summary>
    private void ActiveBtn(bool isNotMaxLv)
    {
        btnObj.SetActive(isNotMaxLv);
    }

    /// <summary>
    /// 체력 업그레이드 UI 업데이트
    /// </summary>
    public void UpdateHpCardUI(int lv, int totalPrice)
    {
        levelTxt.text = GetLv(lv, MAX_UPGRADE_HP_LV);
        valTxt.text = $"+{lv * TowerUpgradeUIManager.UPGRADE_HP_UNIT:N0}";
        priceTxt.text = FormatCoin(totalPrice);
        ActiveBtn(lv < MAX_UPGRADE_HP_LV);
    }

    /// <summary>
    /// 방어력 업그레이드 UI 업데이트
    /// </summary>
    public void UpdateArmorCardUI(int lv, int totalPrice)
    {
        levelTxt.text = GetLv(lv, MAX_UPGRADE_ARMOR_LV);
        valTxt.text = $"+{lv:N0}";
        priceTxt.text = FormatCoin(totalPrice);
        ActiveBtn(lv < MAX_UPGRADE_ARMOR_LV);
    }

    /// <summary>
    /// 회복력 업그레이드 UI 업데이트
    /// </summary>
    public void UpdateHealCardUI(int lv, int totalPrice)
    {
        levelTxt.text = GetLv(lv, MAX_UPGRADE_HEAL_LV);
        valTxt.text = $"+{lv:N0}";
        priceTxt.text = FormatCoin(totalPrice);
        ActiveBtn(lv < MAX_UPGRADE_HEAL_LV);
    }
}

/// <summary>
/// 타워 업그레이드 UI 매니저
/// </summary>
public class TowerUpgradeUIManager : MonoBehaviour
{
    public enum UPG_IDX { HP, ARMOR, HEAL }
    public enum MULTI_MODE { X1, X10, MAX }

    public GameObject panelObj; // 패널
    public TowerPlaceBtn[] charaPlaceBtnArr; // 캐릭터 배치 버튼 (3x3 총 9슬롯)
    public bool[] isPlaceLockedArr; // 캐릭터 배치 잠김여부 배열

    public TowerUpgradeBtn[] upgradeBtnArr; // 타워 업그레이드 버튼

    [Header("성벽 진화 바 UI")]
    public Image evoTowerIconImg;
    public TextMeshProUGUI evoTierTitleTxt;
    public TextMeshProUGUI evoBonusTxt;
    public Slider evoSlider;
    public TextMeshProUGUI evoProgressTxt;

    [Header("배수 강화 토글 (x1 / x10 / MAX)")]
    public Button[] multiModeBtnArr;
    public Sprite btnActiveGoldSpr;
    public Sprite btnInactiveDarkSpr;
    private MULTI_MODE curMultiMode = MULTI_MODE.X1;

    public bool isChangeCharaMode; // 캐릭터 변경 모드 트리거
    public CHR_PLACE changePlaceIdx; // 변경할 캐릭터 배치 위치

    // 좌석별 잠금해제 가격 (0:중앙, 1~4:보통 골드, 5~6:심연, 7~8:악몽)
    readonly int[] placePriceArr = { 0, 5000, 50000, 100000, 20000, 150000, 200000, 300000, 500000 };

    // 업그레이드
    public static int UPGRADE_HP_UNIT = 100;
    private int upgradeHpLv = 1;
    private int upgradeArmorLv = 1;
    private int upgradeHealLv = 1;

    Tower tower;

    void Awake()
    {
        isPlaceLockedArr = new bool[] { false, true, true, true, true, true, true, true, true };
    }

    void Start()
    {
        tower = GM._.tower;

        // DB에서 타워 저장 데이터 동기화
        if (DB._ != null && DB._.userTowerUpgData != null)
        {
            var data = DB._.userTowerUpgData;
            if (data.isPlaceLockedArr != null && data.isPlaceLockedArr.Length == isPlaceLockedArr.Length)
                isPlaceLockedArr = data.isPlaceLockedArr;

            upgradeHpLv = data.upgradeHpLv;
            upgradeArmorLv = data.upgradeArmorLv;
            upgradeHealLv = data.upgradeHealLv;
        }

        // 코인 변경 시 MAX 배수 가격 실시간 갱신
        if (GM._ != null)
            GM._.OnCoinChanged += OnCoinChangedUpdateUI;

        panelObj.SetActive(false);

        UpdatePlaceUI();
        UpdateMultiModeUI();
        UpdateUpgradeUI();
        UpdateWallEvolutionUI();
    }

    void OnDestroy()
    {
        if (GM._ != null)
            GM._.OnCoinChanged -= OnCoinChangedUpdateUI;
    }

#region EVENT
    /// <summary>
    /// 코인 변동 시 패널이 열려 있으면 강화 가격 UI 갱신
    /// </summary>
    private void OnCoinChangedUpdateUI(int coin)
    {
        if (panelObj != null && panelObj.activeSelf)
            UpdateUpgradeUI();
    }

    /// <summary>
    /// 배수 강화 모드 변경 버튼 클릭 (0:x1, 1:x10, 2:MAX)
    /// </summary>
    public void OnClickMultiModeBtn(int modeIdx)
    {
        curMultiMode = (MULTI_MODE)Mathf.Clamp(modeIdx, 0, (int)MULTI_MODE.MAX);
        UpdateMultiModeUI();
        UpdateUpgradeUI();
    }

    /// <summary>
    /// 캐릭터 배치 버튼 (현재 캐릭터가 배치되어있는 위치 표시)
    /// </summary>
    /// <param name="idx">CHR_PLACE 인덱스 (0~8)</param>
    public void OnClickPlaceBtn(int idx)
    {
        if (idx < 0 || idx >= charaPlaceBtnArr.Length)
            return;

        // 심연(5~6) / 악몽(7~8) 난이도 해금 조건 검사
        int requiredStage = GetRequiredStageForSlot(idx);
        int reachedStage = DB._ != null ? Mathf.Max(DB._.stage, DB._.maxReachedStage) : 1;
        if (requiredStage > 1 && reachedStage < requiredStage)
        {
            string diffName = requiredStage >= NIGHTMARE_UNLOCK_STAGE ? "악몽" : "심연";
            Util._.ShowErrorMessage($"{diffName} 난이도({requiredStage}스테이지) 도달 시 해금됩니다.");
            return;
        }

        if (charaPlaceBtnArr[idx].isLocked)
        {
            int price = placePriceArr[idx];

            // 좌석 잠금해제
            if (GM._.Coin >= price)
            {
                Util._.ShowConfirmPopup("잠금 해제", $"{FormatCoin(price)}으로 슬롯을 해금하시겠습니까?", "네",
                    () => {
                        GM._.Coin -= price;

                        // 데이터 업데이트
                        isPlaceLockedArr[idx] = false;
                        charaPlaceBtnArr[idx].isLocked = false;
                        charaPlaceBtnArr[idx].lockedFrameObj.SetActive(false);

                        Util._.ShowSuccessMessage("구매 성공!");
                    }
                );
            }
            else
            {
                Util._.ShowErrorMessage("코인이 부족합니다.");
            }
        }
        else
        {
            Util._.ShowInteractionMessage("변경할 캐릭터 카드를 선택해주세요.",
                () => {
                    UI._.charaCltUI.panelObj.SetActive(false);
                }
            );
            UI._.charaCltUI.ShowPanel();

            // 캐릭터 변경 모드 ON
            isChangeCharaMode = true;
            changePlaceIdx = (CHR_PLACE)idx;
        }
    }

    /// <summary>
    /// 타워 체력 증가 업그레이드 버튼
    /// </summary>
    public void OnClickUpgradeHpBtn()
    {
        TryUpgradeStat(UPG_IDX.HP);
    }

    /// <summary>
    /// 타워 방어력 증가 업그레이드 버튼
    /// </summary>
    public void OnClickUpgradeArmorBtn()
    {
        TryUpgradeStat(UPG_IDX.ARMOR);
    }

    /// <summary>
    /// 타워 회복력 증가 업그레이드 버튼
    /// </summary>
    public void OnClickUpgradeHealBtn()
    {
        TryUpgradeStat(UPG_IDX.HEAL);
    }
#endregion

#region FUNC
    /// <summary>
    /// 현재 배수 모드(x1/x10/MAX)에 맞춰 타워 스탯 강화 실행 및 성벽 진화 체크
    /// </summary>
    private void TryUpgradeStat(UPG_IDX upgIdx)
    {
        int curLv = GetStatLv(upgIdx);
        int maxLv = GetStatMaxLv(upgIdx);
        if (curLv >= maxLv)
        {
            Util._.ShowErrorMessage("이미 최대 레벨입니다.");
            return;
        }

        int buyCount = CalcBuyCount(upgIdx, curLv, maxLv);
        int totalCost = CalcTotalCost(upgIdx, curLv, buyCount);

        if (GM._.Coin < totalCost)
        {
            Util._.ShowErrorMessage("코인이 부족합니다.");
            return;
        }

        GM._.Coin -= totalCost;

        switch (upgIdx)
        {
            case UPG_IDX.HP:
                upgradeHpLv += buyCount;
                tower.AddMaxHp(UPGRADE_HP_UNIT * buyCount);
                break;
            case UPG_IDX.ARMOR:
                upgradeArmorLv += buyCount;
                tower.AddArmor(buyCount);
                break;
            case UPG_IDX.HEAL:
                upgradeHealLv += buyCount;
                tower.HealVal = upgradeHealLv;
                break;
        }

        SyncTowerDataAndCheckEvolution();
        UpdateUpgradeUI();
    }

    /// <summary>
    /// 타워 강화 레벨을 DB에 저장하고 누적 레벨 달성 시 자동 성벽 진화 수행
    /// </summary>
    private void SyncTowerDataAndCheckEvolution()
    {
        if (DB._ != null && DB._.userTowerUpgData != null)
        {
            var data = DB._.userTowerUpgData;
            data.upgradeHpLv = upgradeHpLv;
            data.upgradeArmorLv = upgradeArmorLv;
            data.upgradeHealLv = upgradeHealLv;

            int totalLv = data.GetTotalUpgradeLv();
            int nextTier = data.wallTier;
            while (nextTier + 1 < WALL_TIER_REQ_LV.Length && totalLv >= WALL_TIER_REQ_LV[nextTier + 1])
            {
                nextTier++;
            }

            if (nextTier > data.wallTier)
            {
                data.wallTier = nextTier;
                tower.ApplyWallTier(nextTier);
                Util._.ShowSuccessMessage($"성벽 진화! T{nextTier + 1} {WALL_TIER_NAMES[nextTier]} 달성!");
            }
        }

        UpdateWallEvolutionUI();
    }

    /// <summary>
    /// 슬롯 인덱스에 필요한 난이도 해금 스테이지 반환 (보통=1, 심연=9, 악몽=17)
    /// </summary>
    private int GetRequiredStageForSlot(int slotIdx)
    {
        if (slotIdx == (int)CHR_PLACE.TOP_LEFT || slotIdx == (int)CHR_PLACE.TOP_RIGHT)
            return ABYSS_UNLOCK_STAGE;
        if (slotIdx == (int)CHR_PLACE.BOTTOM_LEFT || slotIdx == (int)CHR_PLACE.BOTTOM_RIGHT)
            return NIGHTMARE_UNLOCK_STAGE;
        return 1;
    }

    /// <summary>
    /// 스탯별 현재 레벨 반환
    /// </summary>
    private int GetStatLv(UPG_IDX idx)
    {
        switch (idx)
        {
            case UPG_IDX.HP:    return upgradeHpLv;
            case UPG_IDX.ARMOR: return upgradeArmorLv;
            default:            return upgradeHealLv;
        }
    }

    /// <summary>
    /// 스탯별 최대 레벨 반환
    /// </summary>
    private int GetStatMaxLv(UPG_IDX idx)
    {
        switch (idx)
        {
            case UPG_IDX.HP:    return TowerUpgradeBtn.MAX_UPGRADE_HP_LV;
            case UPG_IDX.ARMOR: return TowerUpgradeBtn.MAX_UPGRADE_ARMOR_LV;
            default:            return TowerUpgradeBtn.MAX_UPGRADE_HEAL_LV;
        }
    }

    /// <summary>
    /// 스탯별 단일 레벨 강화 비용 계산
    /// </summary>
    private int GetSingleUpgradeCost(UPG_IDX idx, int lv)
    {
        switch (idx)
        {
            case UPG_IDX.HP:    return lv * 30;
            case UPG_IDX.ARMOR: return lv * 150;
            default:            return lv * 50;
        }
    }

    /// <summary>
    /// 현재 배수 모드(x1 / x10 / MAX)에서 실제 구매할 레벨 횟수 계산
    /// </summary>
    private int CalcBuyCount(UPG_IDX idx, int curLv, int maxLv)
    {
        int remain = Mathf.Max(0, maxLv - curLv);
        if (remain == 0) return 0;

        if (curMultiMode == MULTI_MODE.X1)
            return 1;

        if (curMultiMode == MULTI_MODE.X10)
            return Mathf.Min(10, remain);

        // MAX 모드: 현재 보유 코인으로 살 수 있는 최대 횟수 (최소 1회 가격 표시)
        int coin = GM._ != null ? GM._.Coin : 0;
        int sum = 0;
        int count = 0;
        for (int i = 0; i < remain; i++)
        {
            int nextCost = GetSingleUpgradeCost(idx, curLv + i);
            if (sum + nextCost > coin)
                break;
            sum += nextCost;
            count++;
        }
        return Mathf.Max(1, count);
    }

    /// <summary>
    /// 지정 횟수만큼 연속 강화 시 총 비용 합산
    /// </summary>
    private int CalcTotalCost(UPG_IDX idx, int curLv, int count)
    {
        int total = 0;
        for (int i = 0; i < count; i++)
            total += GetSingleUpgradeCost(idx, curLv + i);
        return total;
    }

    /// <summary>
    /// 타워 업그레이드 패널 열기 및 전체 UI 동기화
    /// </summary>
    public void ShowPanel()
    {
        panelObj.SetActive(true);
        UpdatePlaceUI();
        UpdateMultiModeUI();
        UpdateUpgradeUI();
        UpdateWallEvolutionUI();
    }

    /// <summary>
    /// 환생 시 성벽 3종 강화 레벨만 1로 초기화하고 전체 UI 동기화 (성벽 진화 티어 및 슬롯 해금 유지)
    /// </summary>
    public void ResetRunUpgradesForRebirth()
    {
        upgradeHpLv = 1;
        upgradeArmorLv = 1;
        upgradeHealLv = 1;

        if (DB._ != null && DB._.userTowerUpgData != null)
        {
            DB._.userTowerUpgData.upgradeHpLv = 1;
            DB._.userTowerUpgData.upgradeArmorLv = 1;
            DB._.userTowerUpgData.upgradeHealLv = 1;
        }

        UpdatePlaceUI();
        UpdateUpgradeUI();
        UpdateWallEvolutionUI();
    }

    /// <summary>
    /// 배수 강화 토글 버튼 비주얼 갱신 (선택된 버튼 골드, 나머지 다크)
    /// </summary>
    public void UpdateMultiModeUI()
    {
        if (multiModeBtnArr == null) return;

        for (int i = 0; i < multiModeBtnArr.Length; i++)
        {
            if (multiModeBtnArr[i] == null) continue;
            Image img = multiModeBtnArr[i].GetComponent<Image>();
            if (img != null && btnActiveGoldSpr != null && btnInactiveDarkSpr != null)
            {
                img.sprite = (i == (int)curMultiMode) ? btnActiveGoldSpr : btnInactiveDarkSpr;
            }
        }
    }

    /// <summary>
    /// 상단 성벽 진화 바 UI 업데이트 (티어 이름, 방어력 보너스, 누적 레벨 게이지)
    /// </summary>
    public void UpdateWallEvolutionUI()
    {
        if (evoTierTitleTxt == null) return;

        int tier = DB._ != null ? DB._.userTowerUpgData.wallTier : 0;
        int totalLv = upgradeHpLv + upgradeArmorLv + upgradeHealLv;
        int maxTier = WALL_TIER_NAMES.Length - 1;

        if (evoTowerIconImg != null && tower != null)
        {
            Sprite spr = tower.GetWallBodySprite(tier);
            if (spr != null) evoTowerIconImg.sprite = spr;
        }

        if (tier >= maxTier)
        {
            evoTierTitleTxt.text = $"T{tier + 1} {WALL_TIER_NAMES[tier]} (MAX)";
            if (evoBonusTxt != null) evoBonusTxt.text = $"+{tier * 5}% 방어력";
            if (evoSlider != null) evoSlider.value = 1f;
            if (evoProgressTxt != null) evoProgressTxt.text = $"누적 Lv.{totalLv:N0} (MAX)";
        }
        else
        {
            int prevReq = WALL_TIER_REQ_LV[tier];
            int nextReq = WALL_TIER_REQ_LV[tier + 1];
            float ratio = Mathf.Clamp01((float)(totalLv - prevReq) / Mathf.Max(1, nextReq - prevReq));

            evoTierTitleTxt.text = $"T{tier + 1} {WALL_TIER_NAMES[tier]} → T{tier + 2} {WALL_TIER_NAMES[tier + 1]}";
            if (evoBonusTxt != null) evoBonusTxt.text = $"+{(tier + 1) * 5}% 방어력";
            if (evoSlider != null) evoSlider.value = ratio;
            if (evoProgressTxt != null) evoProgressTxt.text = $"누적 Lv.{totalLv:N0} / {nextReq:N0}";
        }
    }

    /// <summary>
    /// 캐릭터 배치 UI 업데이트 (3x3 9슬롯, 보통 골드 / 심연·악몽 난이도 표시)
    /// </summary>
    public void UpdatePlaceUI()
    {
        int reachedStage = DB._ != null ? Mathf.Max(DB._.stage, DB._.maxReachedStage) : 1;

        for (int i = 0; i < charaPlaceBtnArr.Length; i++)
        {
            // 1. 잠금여부 및 가격/난이도 태그 설정
            charaPlaceBtnArr[i].isLocked = isPlaceLockedArr[i];
            charaPlaceBtnArr[i].lockedFrameObj.SetActive(charaPlaceBtnArr[i].isLocked);

            int reqStage = GetRequiredStageForSlot(i);
            if (reqStage > 1 && reachedStage < reqStage)
            {
                charaPlaceBtnArr[i].priceTxt.text = reqStage >= NIGHTMARE_UNLOCK_STAGE ? "악몽" : "심연";
            }
            else if (i > 0)
            {
                charaPlaceBtnArr[i].priceTxt.text = FormatCoin(placePriceArr[i]);
            }

            // 2. 해당 자리에 배치된 카드 찾기
            CHR_PLACE currentPlace = (CHR_PLACE)i;
            var foundCard = UI._.charaCltUI.FindCharaCard(currentPlace);

            // 3. 카드가 있을 때만 이미지 표시
            if (foundCard)
            {
                charaPlaceBtnArr[i].charaImg.gameObject.SetActive(true);
                charaPlaceBtnArr[i].charaImg.enabled = true;
                charaPlaceBtnArr[i].charaImg.sprite = foundCard.GetIconSprite();
            }
            else
            {
                charaPlaceBtnArr[i].charaImg.enabled = false;
            }
        }
    }

    /// <summary>
    /// 성벽 3종 강화 카드 UI 업데이트 (현재 배수 기준 총 비용 표시)
    /// </summary>
    public void UpdateUpgradeUI()
    {
        int hpCount = CalcBuyCount(UPG_IDX.HP, upgradeHpLv, TowerUpgradeBtn.MAX_UPGRADE_HP_LV);
        int armorCount = CalcBuyCount(UPG_IDX.ARMOR, upgradeArmorLv, TowerUpgradeBtn.MAX_UPGRADE_ARMOR_LV);
        int healCount = CalcBuyCount(UPG_IDX.HEAL, upgradeHealLv, TowerUpgradeBtn.MAX_UPGRADE_HEAL_LV);

        upgradeBtnArr[(int)UPG_IDX.HP].UpdateHpCardUI(upgradeHpLv, CalcTotalCost(UPG_IDX.HP, upgradeHpLv, hpCount));
        upgradeBtnArr[(int)UPG_IDX.ARMOR].UpdateArmorCardUI(upgradeArmorLv, CalcTotalCost(UPG_IDX.ARMOR, upgradeArmorLv, armorCount));
        upgradeBtnArr[(int)UPG_IDX.HEAL].UpdateHealCardUI(upgradeHealLv, CalcTotalCost(UPG_IDX.HEAL, upgradeHealLv, healCount));
    }
#endregion
}
