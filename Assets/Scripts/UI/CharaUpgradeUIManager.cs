using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;
using static Config;
using System.Collections.Generic;

/// <summary>
///* 캐릭터 업그레이드 UI 매니저
/// </summary>
public class CharaUpgradeUIManager : MonoBehaviour
{
    public GameObject panelObj;
    public GameObject placedNoticeIcon; // 배치중 아이콘
    public GameObject arrowBtnGroup;    // 화살표 버튼 그룹

    public Image charaImg; // 캐릭터 이미지

    [Header("상단 미니 초상화 점프바 (6영웅)")]
    public Button[] jumpSlotBtnArr;
    public Sprite jumpSlotActiveSpr;
    public Sprite jumpSlotNormalSpr;

    [Header("태그 배지 · 타겟팅 토글 · 지휘관 오라 · 승급 알림")]
    public Image tagBadgeImg;
    public TextMeshProUGUI tagBadgeTxt;
    public Button targetModeBtn;
    public TextMeshProUGUI targetModeTxt;
    public TextMeshProUGUI commanderAuraTxt;
    public GameObject gradeUpRedDot;

    public TextMeshProUGUI gradeTxt;
    public TextMeshProUGUI dmgTxt;
    public TextMeshProUGUI atkSpdTxt;
    public TextMeshProUGUI rangeTxt;
    public TextMeshProUGUI critPerTxt;
    public TextMeshProUGUI critDmgPerTxt;
    public Button gradeUpBtn;
    public TextMeshProUGUI gradeUpTxt;

    public SkillCard[] skillCardArr;

    CharaManager crm;
    private CHR_CATE curViewingCate = CHR_CATE.ARCHER; // 현재 패널에 표시 중인 영웅 종류

    void Start()
    {
        crm = GM._.crm;

        panelObj.SetActive(false);
        placedNoticeIcon.SetActive(false);
    }

#region EVENT
    /// <summary>
    /// 패널 닫기 버튼 클릭
    /// </summary>
    public void OnClickCloseBtn()
    {
        panelObj.SetActive(false);
        crm.InActiveCharaRangeCircle();
    }

    /// <summary>
    /// 상단 미니 초상화 점프바 슬롯 클릭 시 해당 영웅으로 즉시 전환
    /// </summary>
    public void OnClickJumpSlotBtn(int cateIdx)
    {
        if (cateIdx < 0 || cateIdx >= UI._.charaCltUI.charaCardArr.Length)
            return;

        CHR_CATE cate = (CHR_CATE)cateIdx;
        Chara deployed = FindDeployedChara(cate);
        if (deployed != null)
        {
            crm.SelectChara(deployed);
            arrowBtnGroup.SetActive(true);
            UpdateUI(deployed);
        }
        else
        {
            crm.InActiveCharaRangeCircle();
            arrowBtnGroup.SetActive(false);
            UpdateUI(UI._.charaCltUI.charaCardArr[cateIdx]);
        }
    }

    /// <summary>
    /// 타겟팅 우선순위 토글 버튼 클릭 (가까운적 -> 보스우선 -> 일반우선 순환, 영구 유지)
    /// </summary>
    public void OnClickTargetingModeBtn()
    {
        UserCharaData userData = DB._.GetUserCharaDataAsset(curViewingCate);
        int nextMode = ((int)userData.targetMode + 1) % (int)TARGET_MODE.COUNT;
        userData.targetMode = (TARGET_MODE)nextMode;

        // 배치된 실체 캐릭터가 있으면 즉시 반영
        Chara deployed = FindDeployedChara(curViewingCate);
        if (deployed != null)
            deployed.SetTargetMode(userData.targetMode);

        UpdateTargetModeUI(userData.targetMode);
        Util._.ShowUnderBarMessage($"타겟 우선순위: {GetTargetModeName(userData.targetMode)}");
    }

    /// <summary>
    /// 캐릭터 아이콘 클릭시 캐릭터 변경
    /// </summary>
    public void OnClickCharaIcon()
    {
        Chara deployed = FindDeployedChara(curViewingCate);
        if (deployed == null) return;

        Util._.ShowConfirmPopup(
            "캐릭터 변경", "캐릭터를 변경하시겠습니까?", "네",
            () => {
                int idx = (int)deployed.Place;
                UI._.towerUpgUI.OnClickPlaceBtn(idx);
                UI._.charaUpgUI.panelObj.SetActive(false);
            }
        );
    }

    /// <summary>
    /// 등급업 버튼 클릭
    /// </summary>
    public void OnClickGradeUpBtn()
    {
        var curCard = UI._.charaCltUI.charaCardArr[(int)curViewingCate];

        // 최고등급 예외
        if (curCard.GetGrade() == CHR_GRADE.PRIME)
        {
            Util._.ShowErrorMessage("이미 최고 등급을 달성했습니다.");
            return;
        }

        // 등급업
        bool isSuccess = curCard.GradeUp(curViewingCate);
        if (isSuccess)
        {
            Util._.ShowUnderBarMessage("캐릭터 등급업 완료!");

            // 도감(인벤토리) 및 타워 배치 UI에도 변경된 등급 초상화·아이콘 실시간 반영
            UI._.charaCltUI.UpdateUI();
            UI._.towerUpgUI.UpdatePlaceUI();

            Chara deployed = FindDeployedChara(curViewingCate);
            if (deployed != null)
                UpdateUI(deployed);
            else
                UpdateUI(curCard);
        }
        else
        {
            Util._.ShowErrorMessage("캐릭터카드가 부족합니다.");
        }
    }

    /// <summary>
    /// 현재 배치된 캐릭터 선택 좌우 이동
    /// </summary>
    /// <param name="sign">1 : 오른쪽 방향, -1 : 왼쪽 방향</param>
    public void OnClickArrowBtn(int sign)
    {
        if (crm.curCharaList == null || crm.curCharaList.Count == 0)
            return;

        int curIdx = crm.curCharaList.IndexOf(crm.curSelectedChara);
        int count = crm.curCharaList.Count;
        int nextIdx = (curIdx + sign + count) % count;

        crm.curSelectedChara = crm.curCharaList[nextIdx];
        crm.SelectChara(crm.curSelectedChara);
        UpdateUI(crm.curSelectedChara);
    }

    /// <summary>
    /// 스킬레벨 업그레이드 버튼 클릭
    /// </summary>
    /// <param name="idx">스킬 등급 인덱스</param>
    public void OnClickUpgradeSkillBtn(int idx)
    {
        Chara chara = FindDeployedChara(curViewingCate);
        if (chara == null) return;

        SkillCard skillcard = skillCardArr[idx];
        SkillAsset skillAsset = chara.CharaSkill.skillAssetArr[idx];
        int curLv = chara.SkillLvArr[idx];

        if (curLv >= skillAsset.MaxLv)
        {
            Util._.ShowErrorMessage("이미 최대 레벨입니다.");
            return;
        }
        if (GM._.Coin < skillcard.upgradePrice)
        {
            Util._.ShowErrorMessage("코인이 부족합니다.");
            return;
        }

        GM._.Coin -= skillcard.upgradePrice;
        chara.LevelUpSkill((CHR_GRADE)idx);
        UpdateUI(chara);
        Util._.ShowUnderBarMessage("스킬 업그레이드 성공!");
    }
#endregion

#region FUNC
    /// <summary>
    /// 현재 타워에 배치되어 있는 특정 직업 캐릭터 인스턴스 탐색
    /// </summary>
    private Chara FindDeployedChara(CHR_CATE cate)
    {
        if (crm == null || crm.curCharaList == null)
            return null;

        for (int i = 0; i < crm.curCharaList.Count; i++)
        {
            if (crm.curCharaList[i] != null && crm.curCharaList[i].Cate == cate)
                return crm.curCharaList[i];
        }
        return null;
    }

    /// <summary>
    /// 상단 6영웅 점프바 하이라이트, 태그 배지, 지휘관 오라, 타겟팅 텍스트 공통 갱신
    /// </summary>
    private void UpdateCommonMetaUI(CHR_CATE cate, CHR_GRADE grade, CharaCard card)
    {
        curViewingCate = cate;

        // 1. 상단 점프바 선택 테두리 강조 & 현재 등급 미니 픽셀 아이콘 실시간 동기화
        if (jumpSlotBtnArr != null)
        {
            for (int i = 0; i < jumpSlotBtnArr.Length; i++)
            {
                if (jumpSlotBtnArr[i] == null) continue;
                Image slotImg = jumpSlotBtnArr[i].GetComponent<Image>();
                if (slotImg != null && jumpSlotActiveSpr != null && jumpSlotNormalSpr != null)
                    slotImg.sprite = (i == (int)cate) ? jumpSlotActiveSpr : jumpSlotNormalSpr;

                // 미니 픽셀 아이콘을 현재 등급 스프라이트로 갱신
                if (i < UI._.charaCltUI.charaCardArr.Length && UI._.charaCltUI.charaCardArr[i] != null)
                {
                    Transform heroTr = jumpSlotBtnArr[i].transform.Find("InnerBg/HeroImg");
                    if (heroTr != null)
                    {
                        Image heroImg = heroTr.GetComponent<Image>();
                        Sprite iconSpr = UI._.charaCltUI.charaCardArr[i].GetIconSprite();
                        if (heroImg != null && iconSpr != null)
                            heroImg.sprite = iconSpr;
                    }
                }
            }
        }

        // 2. 3색 조합 태그 배지
        CHR_TAG tag = GetCharaTag(cate);
        if (tagBadgeImg != null) tagBadgeImg.color = GetTagColor(tag);
        if (tagBadgeTxt != null) tagBadgeTxt.text = GetTagName(tag);

        // 3. 타겟팅 우선순위 텍스트
        UserCharaData userData = DB._.GetUserCharaDataAsset(cate);
        UpdateTargetModeUI(userData.targetMode);

        // 4. 지휘관 오라 설명 바
        if (commanderAuraTxt != null)
            commanderAuraTxt.text = GetCommanderAuraDesc(cate, grade);

        // 5. 등급업 가능 빨간 점 표시
        bool canGradeUp = card != null && grade < CHR_GRADE.PRIME && card.GetCardCnt() >= card.GetNextGradeCardCnt();
        if (gradeUpRedDot != null)
            gradeUpRedDot.SetActive(canGradeUp);
    }

    /// <summary>
    /// 타겟팅 우선순위 버튼 라벨 텍스트 갱신
    /// </summary>
    private void UpdateTargetModeUI(TARGET_MODE mode)
    {
        if (targetModeTxt != null)
            targetModeTxt.text = $"타겟: {GetTargetModeName(mode)}";
    }

    /// <summary>
    /// 🎮인게임에서 캐릭터카드 클릭 또는 메뉴 > 캐릭터 버튼 클릭시, 패널 표시 (배치된 캐릭터만 표시)
    /// </summary>
    public void ShowPanel()
    {
        panelObj.SetActive(true);
        arrowBtnGroup.SetActive(true); // 화살표 이동 활성화
        UpdateUI(crm.curSelectedChara);
    }

    /// <summary>
    /// 👜콜랙션에서 캐릭터카드 클릭시, 패널 표시 (모든 캐릭터 표시)
    /// </summary>
    public void ShowPanel(CharaCard card)
    {
        panelObj.SetActive(true);
        arrowBtnGroup.SetActive(false); // 화살표 이동 비활성화
        UpdateUI(card);
    }

    /// <summary>
    /// 🎮인게임에서 캐릭터 선택시 업데이트
    /// </summary>
    public void UpdateUI(Chara chara)
    {
        if (chara == null) return;

        placedNoticeIcon.SetActive(true);
        CharaCard curCard = UI._.charaCltUI.charaCardArr[(int)chara.Cate];
        charaImg.sprite = (curCard != null && curCard.GetPortraitSprite() != null) ? curCard.GetPortraitSprite() : chara.defaultSpr;

        gradeTxt.text = $"{chara.Grade}";
        dmgTxt.text = $"{chara.Dmg}";
        atkSpdTxt.text = $"{chara.AttackSpeed}";
        rangeTxt.text = $"{chara.Range}";
        critPerTxt.text = $"{chara.CritPer}%";
        critDmgPerTxt.text = $"{chara.CritDmgPer * 100f:0}%";

        gradeUpTxt.text = (chara.Grade == CHR_GRADE.PRIME)
            ? "등급 MAX"
            : $"등급업 ({curCard.GetUserData().cardCnt} / {curCard.GetNextGradeCardCnt()})";
        gradeUpBtn.interactable = true;

        UpdateCommonMetaUI(chara.Cate, chara.Grade, curCard);

        for (int i = 0; i < skillCardArr.Length; i++)
        {
            SkillCard skillcard = skillCardArr[i];
            skillcard.UpdateUI(i, chara.CharaSkill, chara.SkillLvArr[i], chara.Grade);
            skillcard.UpgradeBtn.interactable = true;

            int lv = chara.SkillLvArr[i];
            var skillAst = chara.CharaSkill.skillAssetArr[i];

            if (i == (int)CHR_GRADE.NORMAL)
                skillcard.UpdateDescUI_Normal(skillAst.Desc, chara.Dmg);
            else
                skillcard.UpdateDescUI(lv, chara.Grade, skillAst);
        }
    }

    /// <summary>
    /// 👜콜렉션에서 캐릭터카드 선택시 업데이트
    /// </summary>
    public void UpdateUI(CharaCard card)
    {
        if (card == null) return;

        CharaDataAsset data = card.GetCharaDataAsset();
        bool isPlaced = card.GetPlace() != CHR_PLACE.NONE;
        placedNoticeIcon.SetActive(isPlaced);

        charaImg.sprite = card.GetPortraitSprite();

        gradeTxt.text = $"{card.GetGrade()}";
        dmgTxt.text = $"{data.baseDmg}";
        atkSpdTxt.text = $"{data.baseAttackSpeed}";
        rangeTxt.text = $"{data.baseRange}";
        critPerTxt.text = $"{Chara.DEF_CRIT}%";
        critDmgPerTxt.text = $"{Chara.DEF_CRITDMG * 100f:0}%";

        gradeUpTxt.text = (card.GetGrade() == CHR_GRADE.PRIME)
            ? "등급 MAX"
            : $"등급업 ({card.GetUserData().cardCnt} / {card.GetNextGradeCardCnt()})";
        gradeUpBtn.interactable = !card.IsLocked();

        UpdateCommonMetaUI(card.GetCate(), card.GetGrade(), card);

        for (int i = 0; i < skillCardArr.Length; i++)
        {
            SkillCard skillcard = skillCardArr[i];
            skillcard.UpdateUI(i, data.charaSkillAsset, card.GetSkillLv(i), card.GetGrade());
            skillcard.UpgradeBtn.interactable = false;

            int lv = card.GetSkillLv(i);
            var skillAst = data.charaSkillAsset.skillAssetArr[i];

            if (i == (int)CHR_GRADE.NORMAL)
                skillcard.UpdateDescUI_Normal(lv, skillAst.Desc, data.baseDmg, data.dmgUpgUnit);
            else
                skillcard.UpdateDescUI(lv, card.GetGrade(), skillAst);
        }
    }
#endregion
}
