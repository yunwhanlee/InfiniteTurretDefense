using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static RelicData;

/// <summary>
/// 도감(COLLECTION) 3번째 탭 — 유물 도감 40종 UI 매니저
/// </summary>
public class RelicCollectionUI : MonoBehaviour
{
    [Header("루트 콘텐츠 및 상단 누적 효과 바")]
    public GameObject rootObj;
    public TextMeshProUGUI totalBonusTxt; // 보유 유물 누적 패시브 요약

    [Header("등급 필터 버튼 (0:전체, 1:일반, 2:희귀, 3:영웅, 4:전설)")]
    public Button[] filterBtnArr;
    public Image[] filterBtnImgArr;
    public TextMeshProUGUI[] filterBtnTxtArr;
    public Sprite filterActiveSpr;
    public Sprite filterInactiveSpr;

    [Header("좌측 유물 그리드 (40슬롯 풀)")]
    public Button[] slotBtnArr;
    public Image[] slotFrameImgArr;
    public Image[] slotIconImgArr;
    public TextMeshProUGUI[] slotLvTxtArr;
    public GameObject[] slotUnknownObjArr;
    public Sprite slotSelectedSpr;
    public Sprite slotNormalSpr;
    public Sprite slotLockedSpr;

    [Header("우측 선택 유물 상세 카드")]
    public Image detailFrameImg;
    public Image detailIconImg;
    public TextMeshProUGUI detailNameTxt;
    public Image detailGradePillImg;
    public TextMeshProUGUI detailGradeTxt;
    public Slider detailShardSlider;
    public TextMeshProUGUI detailShardTxt;
    public TextMeshProUGUI detailEffectTxt;
    public Button upgradeBtn;
    public TextMeshProUGUI upgradeBtnTxt;

    [Header("유물 40종 스프라이트 시트 (등급별)")]
    public Sprite[] commonSprArr;
    public Sprite[] rareSprArr;
    public Sprite[] epicSprArr;
    public Sprite[] legendarySprArr;

    private int curFilter = 0;       // 0:전체, 1:일반, 2:희귀, 3:영웅, 4:전설
    private int selectedRelicId = 32; // 기본 선택: 전설 성광의 대검
    private readonly List<int> filteredIds = new List<int>();

    void Start()
    {
        LoadDefaultSpritesIfEmpty();
    }

#region EVENT
    /// <summary>
    /// 상단 등급 필터 버튼 클릭 (0:전체 ~ 4:전설)
    /// </summary>
    public void OnClickFilterBtn(int filterIdx)
    {
        if (filterIdx < 0 || filterIdx > 4) return;
        curFilter = filterIdx;
        UpdateUI();
    }

    /// <summary>
    /// 좌측 그리드 슬롯 클릭 시 우측 상세 카드에 해당 유물 표시
    /// </summary>
    public void OnClickRelicSlot(int poolIdx)
    {
        if (poolIdx < 0 || poolIdx >= filteredIds.Count) return;
        selectedRelicId = filteredIds[poolIdx];
        UpdateUI();
    }

    /// <summary>
    /// 우측 상세 카드 [유물 강화] 버튼 클릭
    /// </summary>
    public void OnClickUpgradeRelicBtn()
    {
        UserRelicData data = DB._.GetUserRelic(selectedRelicId);
        if (data == null || !data.IsOwned)
        {
            Util._.ShowErrorMessage("아직 보유하지 않은 유물입니다. 마력 코어를 열어 획득하세요!");
            return;
        }
        if (data.lv >= MAX_RELIC_LV)
        {
            Util._.ShowErrorMessage("이미 최대 레벨을 달성한 유물입니다.");
            return;
        }

        int req = GetRequiredShards(data.lv);
        if (data.shardCnt < req)
        {
            Util._.ShowErrorMessage($"유물 조각이 부족합니다. ({data.shardCnt}/{req})");
            return;
        }

        data.shardCnt -= req;
        data.lv++;

        // 성벽 체력/방어 유물 강화 시 타워 스탯 즉시 반영
        RelicDef def = RELICS[selectedRelicId];
        if ((def.stat == STAT.WALL_HP || def.stat == STAT.WALL_ARMOR) && GM._.tower != null)
            GM._.tower.InitData();

        UpdateUI();
        Util._.ShowUnderBarMessage($"[{def.name}] Lv.{data.lv} 강화 완료!");
    }
#endregion

#region FUNC
    /// <summary>
    /// 유물 도감 탭 전체 갱신 (누적 효과 바 · 필터 카운트 · 그리드 · 우측 상세 카드)
    /// </summary>
    public void UpdateUI()
    {
        if (DB._ == null) return;
        LoadDefaultSpritesIfEmpty();

        UpdateTotalBonusBar();
        UpdateFilterButtons();
        UpdateRelicGrid();
        UpdateDetailCard();
    }

    /// <summary>
    /// 상단 보유 유물 누적 패시브 총합 텍스트 갱신
    /// </summary>
    private void UpdateTotalBonusBar()
    {
        if (totalBonusTxt == null) return;

        float atk = GetTotalStatBonus(STAT.ATK);
        float hp  = GetTotalStatBonus(STAT.WALL_HP);
        float gld = GetTotalStatBonus(STAT.GOLD);
        float spd = GetTotalStatBonus(STAT.ATK_SPD);
        float arm = GetTotalStatBonus(STAT.WALL_ARMOR);
        float crt = GetTotalStatBonus(STAT.CRIT_PER);

        totalBonusTxt.text = $"공격력 +{atk:0.#}%   |   성벽 HP +{hp:0.#}%   |   방어 +{arm:0.#}%   |   골드 +{gld:0.#}%   |   공속 +{spd:0.#}%   |   치명 +{crt:0.#}%";
    }

    /// <summary>
    /// 등급 필터 버튼 활성 표시 및 등급별 보유 수량 갱신
    /// </summary>
    private void UpdateFilterButtons()
    {
        int totalOwned = DB._.GetOwnedRelicCount();
        int[] gradeOwned = new int[4];
        for (int i = 0; i < TOTAL_RELIC_CNT; i++)
        {
            UserRelicData d = DB._.GetUserRelic(i);
            if (d != null && d.IsOwned)
                gradeOwned[(int)RELICS[i].grade]++;
        }

        for (int i = 0; i < 5; i++)
        {
            bool active = (i == curFilter);
            if (filterBtnImgArr != null && i < filterBtnImgArr.Length && filterBtnImgArr[i] != null)
            {
                if (filterActiveSpr != null && filterInactiveSpr != null)
                    filterBtnImgArr[i].sprite = active ? filterActiveSpr : filterInactiveSpr;
                filterBtnImgArr[i].color = active ? new Color(0.24f, 0.58f, 0.96f, 1f) : Color.white;
            }
            if (filterBtnTxtArr != null && i < filterBtnTxtArr.Length && filterBtnTxtArr[i] != null)
            {
                filterBtnTxtArr[i].text = (i == 0)
                    ? $"전체 {totalOwned}/{TOTAL_RELIC_CNT}"
                    : $"{GRADE_NAMES[i - 1]} {gradeOwned[i - 1]}/{GRADE_TOTALS[i - 1]}";
            }
        }
    }

    /// <summary>
    /// 필터링된 유물 목록을 좌측 40슬롯 풀에 반영 (보유 유물 우선 정렬)
    /// </summary>
    private void UpdateRelicGrid()
    {
        filteredIds.Clear();
        for (int i = 0; i < TOTAL_RELIC_CNT; i++)
        {
            if (curFilter == 0 || (int)RELICS[i].grade == (curFilter - 1))
                filteredIds.Add(i);
        }

        // 보유 유물 먼저, 그 다음 높은 등급 순 정렬
        filteredIds.Sort((a, b) => {
            bool oa = DB._.GetUserRelic(a).IsOwned;
            bool ob = DB._.GetUserRelic(b).IsOwned;
            if (oa != ob) return ob.CompareTo(oa);
            int gc = ((int)RELICS[b].grade).CompareTo((int)RELICS[a].grade);
            return gc != 0 ? gc : a.CompareTo(b);
        });

        if (filteredIds.Count > 0 && !filteredIds.Contains(selectedRelicId))
            selectedRelicId = filteredIds[0];

        for (int p = 0; p < slotBtnArr.Length; p++)
        {
            if (slotBtnArr[p] == null) continue;
            bool visible = p < filteredIds.Count;
            slotBtnArr[p].gameObject.SetActive(visible);
            if (!visible) continue;

            int id = filteredIds[p];
            RelicDef def = RELICS[id];
            UserRelicData data = DB._.GetUserRelic(id);
            bool owned = data != null && data.IsOwned;
            bool sel = (id == selectedRelicId);

            if (slotFrameImgArr != null && p < slotFrameImgArr.Length && slotFrameImgArr[p] != null)
            {
                if (sel && slotSelectedSpr != null)
                    slotFrameImgArr[p].sprite = slotSelectedSpr;
                else if (owned && slotNormalSpr != null)
                    slotFrameImgArr[p].sprite = slotNormalSpr;
                else if (slotLockedSpr != null)
                    slotFrameImgArr[p].sprite = slotLockedSpr;

                slotFrameImgArr[p].color = sel ? Color.white : (owned ? GRADE_COLORS[(int)def.grade] : new Color(0.55f, 0.58f, 0.68f, 1f));
            }

            if (slotIconImgArr != null && p < slotIconImgArr.Length && slotIconImgArr[p] != null)
            {
                slotIconImgArr[p].sprite = GetRelicSprite(def);
                slotIconImgArr[p].color = owned ? Color.white : new Color(0.18f, 0.20f, 0.26f, 0.92f);
            }

            if (slotUnknownObjArr != null && p < slotUnknownObjArr.Length && slotUnknownObjArr[p] != null)
                slotUnknownObjArr[p].SetActive(!owned);

            if (slotLvTxtArr != null && p < slotLvTxtArr.Length && slotLvTxtArr[p] != null)
            {
                slotLvTxtArr[p].text = owned ? $"Lv.{data.lv}" : "미보유";
                slotLvTxtArr[p].color = owned ? Color.white : new Color(0.6f, 0.65f, 0.75f, 1f);
            }
        }
    }

    /// <summary>
    /// 우측 선택 유물 상세 카드 갱신
    /// </summary>
    private void UpdateDetailCard()
    {
        RelicDef def = RELICS[selectedRelicId];
        UserRelicData data = DB._.GetUserRelic(selectedRelicId);
        bool owned = data != null && data.IsOwned;
        bool isMax = owned && data.lv >= MAX_RELIC_LV;
        int req = owned ? GetRequiredShards(data.lv) : 1;

        if (detailIconImg != null)
        {
            detailIconImg.sprite = GetRelicSprite(def);
            detailIconImg.color = owned ? Color.white : new Color(0.22f, 0.24f, 0.30f, 0.95f);
        }
        if (detailNameTxt != null)
        {
            detailNameTxt.text = def.name;
            detailNameTxt.color = GRADE_COLORS[(int)def.grade];
        }
        if (detailGradePillImg != null)
            detailGradePillImg.color = GRADE_COLORS[(int)def.grade];
        if (detailGradeTxt != null)
            detailGradeTxt.text = $"{GRADE_NAMES[(int)def.grade]} 유물";

        if (detailShardSlider != null)
            detailShardSlider.value = isMax ? 1f : (owned ? Mathf.Clamp01((float)data.shardCnt / req) : 0f);
        if (detailShardTxt != null)
        {
            if (!owned) detailShardTxt.text = "미보유 (마력 코어에서 획득)";
            else if (isMax) detailShardTxt.text = $"Lv.{data.lv} (MAX)";
            else detailShardTxt.text = $"Lv.{data.lv}   (조각 {data.shardCnt} / {req})";
        }

        if (detailEffectTxt != null)
        {
            string sName = GetStatName(def.stat);
            if (!owned)
                detailEffectTxt.text = $"획득 시 {sName} <color=#48D880>+{def.baseVal:0.#}%</color>";
            else if (isMax)
                detailEffectTxt.text = $"{sName} +{GetRelicValue(def, data.lv):0.#}% <color=#FACC48>(MAX)</color>";
            else
                detailEffectTxt.text = $"{sName} +{GetRelicValue(def, data.lv):0.#}%  <color=#48D880>→  +{GetRelicValue(def, data.lv + 1):0.#}%</color>";
        }

        bool canUpg = owned && !isMax && data.shardCnt >= req;
        if (upgradeBtn != null)
            upgradeBtn.interactable = canUpg;
        if (upgradeBtnTxt != null)
        {
            if (!owned) upgradeBtnTxt.text = "미보유 유물";
            else if (isMax) upgradeBtnTxt.text = "최대 레벨 (MAX)";
            else if (canUpg) upgradeBtnTxt.text = $"유물 강화 (조각 {req}개)";
            else upgradeBtnTxt.text = $"조각 {req - data.shardCnt}개 부족";
        }
    }

    /// <summary>
    /// 보유 중인 전체 유물의 특정 스탯 합산 보너스(%) 반환
    /// </summary>
    public float GetTotalStatBonus(STAT stat)
    {
        if (DB._ == null || DB._.userRelicArr == null) return 0f;
        float sum = 0f;
        for (int i = 0; i < TOTAL_RELIC_CNT; i++)
        {
            if (RELICS[i].stat != stat) continue;
            UserRelicData d = DB._.GetUserRelic(i);
            if (d != null && d.IsOwned)
                sum += GetRelicValue(RELICS[i], d.lv);
        }
        return sum;
    }

    /// <summary>
    /// 유물 정의에 해당하는 스프라이트 반환
    /// </summary>
    public Sprite GetRelicSprite(RelicDef def)
    {
        Sprite[] arr = null;
        switch (def.grade)
        {
            case GRADE.COMMON:    arr = commonSprArr; break;
            case GRADE.RARE:      arr = rareSprArr; break;
            case GRADE.EPIC:      arr = epicSprArr; break;
            case GRADE.LEGENDARY: arr = legendarySprArr; break;
        }
        if (arr != null && def.sheetIdx >= 0 && def.sheetIdx < arr.Length)
            return arr[def.sheetIdx];
        return null;
    }

    /// <summary>
    /// 인스펙터 미연결 시 Resources/Relic에서 40종 스프라이트 자동 로드
    /// </summary>
    private void LoadDefaultSpritesIfEmpty()
    {
        if (commonSprArr == null || commonSprArr.Length < 11 || commonSprArr[0] == null)
            commonSprArr = Resources.LoadAll<Sprite>("Relic/Relics_01_Common_11");
        if (rareSprArr == null || rareSprArr.Length < 11 || rareSprArr[0] == null)
            rareSprArr = Resources.LoadAll<Sprite>("Relic/Relics_02_Rare_11");
        if (epicSprArr == null || epicSprArr.Length < 10 || epicSprArr[0] == null)
            epicSprArr = Resources.LoadAll<Sprite>("Relic/Relics_03_Epic_10");
        if (legendarySprArr == null || legendarySprArr.Length < 8 || legendarySprArr[0] == null)
            legendarySprArr = Resources.LoadAll<Sprite>("Relic/Relics_04_Legendary_8");
    }
#endregion
}
