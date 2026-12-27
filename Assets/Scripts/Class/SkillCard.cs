using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Config;

/// <summary>
///* 캐릭터 업그레이드UI의 스킬카드
/// </summary>
public class SkillCard : MonoBehaviour
{
    // UI
    public Image cardBgImg;
    public Sprite unlockedCardSpr;
    public Sprite lockedCardSpr;
    public GameObject lockFrame;
    public TextMeshProUGUI lockedTxt;
    public TextMeshProUGUI titleTxt;
    public TextMeshProUGUI descTxt;
    public Button UpgradeBtn;
    public TextMeshProUGUI priceTxt;
    public TextMeshProUGUI lvTxt;
    public Image iconImg;

    // Data
    public int upgradePrice {get; private set;}

#region FUNC
    /// <summary>
    /// 스킬레벨에 따른 강화비용 계산
    /// </summary>
    /// <param name="priceUnit">가격 계수 단위</param>
    /// <param name="skillLv">스킬 레벨</param>
    private int CalcPrice(int priceUnit, int skillLv)
    {
        upgradePrice = priceUnit + skillLv * (skillLv - 1) * priceUnit / 2;
        return upgradePrice;
    }

    /// <summary>
    /// 스킬 업그레이드 카드(프레임) UI 최신화
    /// </summary>
    /// <param name="idx">스킬카드 프리팹 인덱스</param>
    /// <param name="charaSkill">캐릭터 스킬 에셋</param>
    /// <param name="skillLv">현재 스킬 레벨</param>
    /// <param name="curGrade">현재 캐릭터 등급</param>
    public void UpdateUI(int idx, CharaSkillAsset charaSkill, int skillLv, CHR_GRADE curGrade)
    {
        SkillAsset skillAsset = charaSkill.skillAssetArr[idx];
        bool isLvMax = skillLv >= skillAsset.MaxLv;

        // 잠김상태 여부
        bool isOverGrade = idx > (int)curGrade;
        lockFrame.SetActive(isOverGrade);

        // 카드 배경 & 텍스트 색상 전환 (잠금해제: 흰 카드 / 잠김: 다크 카드)
        if (cardBgImg != null && unlockedCardSpr != null && lockedCardSpr != null)
            cardBgImg.sprite = isOverGrade ? lockedCardSpr : unlockedCardSpr;

        titleTxt.color = isOverGrade ? new Color(0.47f, 0.53f, 0.66f, 1f) : new Color(0.086f, 0.114f, 0.18f, 1f);
        descTxt.color  = isOverGrade ? new Color(0.30f, 0.35f, 0.50f, 0.25f) : new Color(0.149f, 0.200f, 0.306f, 1f);

        // UI 업데이트 (<sprite name=coin> 인라인 가격 표기)
        lockedTxt.text = $"{(CHR_GRADE)idx} 등급 해금";
        titleTxt.text = skillAsset.Name;
        priceTxt.gameObject.SetActive(!isOverGrade);
        priceTxt.text = isLvMax ? "MAX" : FormatCoin(CalcPrice(skillAsset.PriceUnit, skillLv));
        lvTxt.text = isOverGrade ? "" : (isLvMax ? "Lv.MAX" : $"Lv.{skillLv}/{skillAsset.MaxLv}");
        iconImg.sprite = skillAsset.Img;
    }

    /// <summary>
    /// (캐릭터카드) 스킬1 상세내용 업그레이드 최신화 (고정 : 업그레이드시 공격력 증가)
    /// </summary>
    /// <param name="skillLv">스킬레벨</param>
    /// <param name="msg">스킬내용</param>
    /// <param name="dmg">등급별 초기데미지</param>
    /// <param name="unit">등급별 업그레이드 단위 증가량</param>
    public void UpdateDescUI_Normal(int skillLv, string msg, int dmg, float unit)
    {
        descTxt.text = string.Format(msg, dmg + skillLv * Mathf.Round(dmg * unit));
    }
    /// <summary>
    /// (인게임 캐릭터 클릭) 스킬 1 상세내용 업그레이드 최신화
    /// </summary>
    public void UpdateDescUI_Normal(string msg, int dmg)
    {
        descTxt.text = string.Format(msg, dmg);
    }

    /// <summary>
    /// 스킬 상세내용 업데이트 (데이터 기반 만능 함수)
    /// </summary>
    public void UpdateDescUI(int skillLv, CHR_GRADE curGrade, SkillAsset skillAsset)
    {
        try
        {
            // 스킬 값의 개수만큼 배열 생성 (string.Format에 넣을 용도)
            object[] args = new object[skillAsset.ValueList.Count];

            for (int i = 0; i < skillAsset.ValueList.Count; i++)
            {
                SkillValue val = skillAsset.ValueList[i];
                float finalValue = 0;

                if (val.type == SkillValue.Type.SkillLv)
                {
                    // 1. 스킬 레벨 비례 수치
                    finalValue = val.def + (skillLv * val.unit);
                }
                else if (val.type == SkillValue.Type.GradeLv)
                {
                    // 2. 캐릭터 등급 비례 수치 (현재 등급 - 스킬 해금 등급)
                    int gradeDiff = Mathf.Max(0, (int)curGrade - (int)skillAsset.Grade);
                    finalValue = val.def + (gradeDiff * val.unit);
                }

                args[i] = finalValue;
            }

            // {0}, {1}, {2} ... 등 데이터 개수에 상관없이 알아서 텍스트 매핑
            descTxt.text = string.Format(skillAsset.Desc, args);
        }
        catch(System.Exception err)
        {
            Debug.LogError(err);
        }
    }
#endregion
}