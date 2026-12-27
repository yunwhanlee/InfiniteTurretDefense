using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Config;

/// <summary>
///* 캐릭터 카드 UI
/// </summary>
public class CharaCard : MonoBehaviour
{
    // UI
    public GameObject lockFrame; // 잠김 표시 프레임 => 해금은 카드 획득으로만 가능! 직접 돈으로 사는거 안됨
    public GameObject placedFrame; // 배치중 표시 프레임 (우상단 황금 리본)
    public TextMeshProUGUI nameTxt; // 등급에 따른 캐릭터 이름 텍스트
    public TextMeshProUGUI placedTxt; // 배치 상태 텍스트 (지휘관 / 배치)
    public TextMeshProUGUI cardCntTxt; // 카드 보유 수량 텍스트
    public Slider cardCntGaugeSlider; // 카드 카운트 게이지 슬라이더
    public Image iconImg; // 좌상단 미니 픽셀 캐릭터 이미지
    public Image portraitImg; // 중앙 대형 초상화 이미지

    [Header("리디자인 등급 프레임 · 승급 알림 UI")]
    public Image cardFrameImg;
    public Sprite frameNormalSpr;
    public Sprite frameRareSpr;
    public Sprite frameEpicSpr;
    public Image sliderFillImg;
    public Sprite barGreenSpr;
    public Sprite barGraySpr;
    public GameObject upgradeUpIcon;
    public GameObject upgradeRedDot;

    // Data
    [SerializeField] private UserCharaData userData; // 유저 캐릭터 데이터
    [SerializeField] private CharaDataAsset charaDataAsset; // 캐릭터 데이터 에셋

    #region FUNC
    /// <summary>
    /// 캐릭터에셋 변경
    /// </summary>
    /// <param name="cate">캐릭터 카테고리</param>
    private void SetCharaDataAsset(CHR_CATE cate)
    {
        CharaDataAsset[] arr = null;
        switch (cate)
        {
            case CHR_CATE.ARCHER:     arr = GM._.crm.archerDataAssetArr; break;
            case CHR_CATE.WARRIOR:    arr = GM._.crm.warriorDataAssetArr; break;
            case CHR_CATE.MAGICIAN:   arr = GM._.crm.magicianDataAssetArr; break;
            case CHR_CATE.HOLYKNIGHT: arr = GM._.crm.holyKnightDataAssetArr; break;
            case CHR_CATE.NINZA:      arr = GM._.crm.ninzaDataAssetArr; break;
            case CHR_CATE.ENGINEER:   arr = GM._.crm.engineerDataAssetArr; break;
        }

        if (arr != null && arr.Length > 0)
        {
            int idx = Mathf.Clamp((int)userData.grade, 0, arr.Length - 1);
            // 비어 있는 등급 에셋 슬롯이 있을 경우 가장 가까운 유효 에셋으로 안전 보정
            while (idx > 0 && arr[idx] == null) idx--;
            charaDataAsset = arr[idx];
        }
    }

    /// <summary>
    /// 다음 등급업에 필요한 카드 수량 반환
    /// </summary>
    public int GetNextGradeCardCnt()
    {
        const int DEF = 10;
        return DEF << (int)userData.grade; // grade가 0이면 10, 1이면 20, 2면 40, 3이면 80...
    }

    /// <summary>
    /// 데이터 세팅 (초기화)
    /// </summary>
    /// <param name="cate">캐릭터 카테고리</param>
    public void SetUp(CHR_CATE cate)
    {
        userData = DB._.GetUserCharaDataAsset(cate);

        // 카테고리별 현재 캐릭터 등급별 에셋 설정
        SetCharaDataAsset(cate);
    }

    /// <summary>
    /// 도감 카드 전체 비주얼 갱신 (초상화, 미니 아이콘, 지휘관 리본, 등급 프레임, 승급 바)
    /// </summary>
    public void UpdateUI()
    {
        if (userData == null || charaDataAsset == null)
            return;

        // 프레임 (비)표시
        lockFrame.SetActive(userData.IsLocked);
        placedFrame.SetActive(userData.place != CHR_PLACE.NONE);

        // 카드 이름 (뒤 숫자 정리: 예 "궁수1" -> "궁수")
        nameTxt.text = charaDataAsset.charaName.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        placedTxt.text = (userData.place == CHR_PLACE.CENTER) ? "지휘관" : "배치";

        // 조각 게이지 & 승급 가능 표시
        int nextCnt = GetNextGradeCardCnt();
        bool isMaxGrade = userData.grade >= CHR_GRADE.PRIME;
        bool canGradeUp = !isMaxGrade && userData.cardCnt >= nextCnt;

        cardCntTxt.text = isMaxGrade ? "MAX" : $"{userData.cardCnt} / {nextCnt}";
        cardCntGaugeSlider.value = isMaxGrade ? 1f : Mathf.Clamp01((float)userData.cardCnt / nextCnt);

        if (sliderFillImg != null && barGreenSpr != null && barGraySpr != null)
            sliderFillImg.sprite = canGradeUp ? barGreenSpr : barGraySpr;

        if (upgradeUpIcon != null) upgradeUpIcon.SetActive(canGradeUp);
        if (upgradeRedDot != null) upgradeRedDot.SetActive(canGradeUp);

        // 등급별 카드 발광 프레임 갱신
        if (cardFrameImg != null)
        {
            if (userData.grade >= CHR_GRADE.EPIC && frameEpicSpr != null)
                cardFrameImg.sprite = frameEpicSpr;
            else if (userData.grade == CHR_GRADE.RARE && frameRareSpr != null)
                cardFrameImg.sprite = frameRareSpr;
            else if (frameNormalSpr != null)
                cardFrameImg.sprite = frameNormalSpr;
        }

        // 미니 픽셀 아이콘 & 초상화 이미지 갱신 (등급별 실시간 반영)
        iconImg.sprite = charaDataAsset.icon;
        if (portraitImg != null)
            portraitImg.sprite = GetPortraitSprite();
    }

    /// <summary>
    /// 등급 업 (카드 차감 후 배치 중이면 인게임 오브젝트까지 즉시 교체)
    /// </summary>
    public bool GradeUp(CHR_CATE cate)
    {
        if (userData.grade >= CHR_GRADE.PRIME)
            return false;

        int reqCnt = GetNextGradeCardCnt();
        if (GetCardCnt() >= reqCnt)
        {
            userData.cardCnt -= reqCnt;
            userData.grade++;

            // 카테고리별 현재 캐릭터 등급별 에셋 설정
            SetCharaDataAsset(cate);

            // 배치된 캐릭터만 인게임 오브젝트 교체
            if (userData.place != CHR_PLACE.NONE)
            {
                GM._.crm.RemoveChara(this);
                GM._.crm.PlaceChara(this);
                GM._.crm.SelectChara(GM._.crm.curSelectedChara);
            }

            UpdateUI();
            return true;
        }
        else
        {
            return false;
        }
    }

    public CharaDataAsset GetCharaDataAsset() => charaDataAsset;
    public UserCharaData GetUserData() => userData;
    public CHR_CATE GetCate() => userData.cate;
    public CHR_GRADE GetGrade() => userData.grade;
    public CHR_PLACE GetPlace() => userData.place;
    public CHR_PLACE SetPlace(CHR_PLACE place) => userData.place = place;
    public GameObject GetCharaPref() => charaDataAsset.charaPrefab;
    public Sprite GetIconSprite() => charaDataAsset != null ? charaDataAsset.icon : null;
    /// <summary>
    /// 현재 등급의 256x256 초상화 스프라이트 반환 (미지정 시 미니 아이콘으로 대체)
    /// </summary>
    public Sprite GetPortraitSprite() => (charaDataAsset != null && charaDataAsset.portrait != null) ? charaDataAsset.portrait : GetIconSprite();
    public int GetCardCnt() => userData.cardCnt;
    public int GetSkillLv(int idx) => userData.skillLvArr[idx];
    public bool IsLocked() => userData.IsLocked;
#endregion
}