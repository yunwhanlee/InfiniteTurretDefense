using System;
using UnityEngine;
using UnityEngine.UI;
using static Config;

/// <summary>
/// 도감(COLLECTION) 팝업 UI 매니저 (영웅 카드 / 캐릭터 링크 / 유물 도감 3탭 관리)
/// </summary>
public class CharaCollectionUIManager : MonoBehaviour
{
    public enum TAB_IDX { HERO_CARD, CHARA_LINK, RELIC }

    public GameObject panelObj;

    [Header("좌측 3탭 버튼 (0:영웅 카드, 1:캐릭터 링크, 2:유물 도감)")]
    public Button[] tabBtnArr;
    public Sprite tabActiveSpr;
    public Sprite tabInactiveSpr;
    public GameObject heroCardScrollObj; // 0번 탭 콘텐츠 (영웅 카드 목록)
    public GameObject relicTabContentObj; // 2번 탭 콘텐츠 (유물 도감 40종)
    public RelicCollectionUI relicUI;     // 유물 도감 탭 UI 컨트롤러
    public TMPro.TextMeshProUGUI relicTabCountTxt; // 좌측 유물 탭 N/40 텍스트

    [Header("캐릭터 카드 배열 ※캐릭터 추가시 여기에 카드도 추가")]
    public CharaCard[] charaCardArr;

    private TAB_IDX curTab = TAB_IDX.HERO_CARD;

    void Awake()
    {
        // DB 캐릭터 데이터 에셋 적용
        for(int i = 0; i < charaCardArr.Length; i++)
        {
            charaCardArr[i].SetUp((CHR_CATE)i);
        }
    }

    void Start()
    {
        panelObj.SetActive(false);

        // 캐릭터 콜렉션 카드 UI 업데이트
        SelectTab(TAB_IDX.HERO_CARD);
        UpdateUI();
    }

    #region EVENT
    /// <summary>
    /// 좌측 도감 카테고리 탭 클릭 (0:영웅 카드, 1:캐릭터 링크, 2:유물 도감)
    /// </summary>
    public void OnClickTabBtn(int tabIdx)
    {
        TAB_IDX next = (TAB_IDX)Mathf.Clamp(tabIdx, 0, (int)TAB_IDX.RELIC);
        SelectTab(next);

        if (next == TAB_IDX.CHARA_LINK)
            Util._.ShowUnderBarMessage("캐릭터 링크 시너지 화면 준비 중입니다.");
        else if (next == TAB_IDX.RELIC && relicUI != null)
            relicUI.UpdateUI();
    }

    /// <summary>
    /// 영웅 카드 프레임 클릭 (배치 변경 모드면 배치 실행, 일반 모드면 영웅 상세창 표시)
    /// </summary>
    public void OnClickCharaCardFrameBtn(int cardIdx)
    {
        if(charaCardArr[cardIdx].IsLocked())
            return;

        // 캐릭터 배치변경 모드
        if (UI._.towerUpgUI.isChangeCharaMode)
        {
            var targetPlace = UI._.towerUpgUI.changePlaceIdx; // 배치하려는 위치
            var selectedCard = charaCardArr[cardIdx]; // 선택한 캐릭터카드

            if(selectedCard.GetPlace() == targetPlace) {
                Util._.ShowUnderBarMessage("같은 캐릭터입니다. 다른걸 선택해주세요.");
                return;
            }

            UI._.towerUpgUI.isChangeCharaMode = false;

            // 배치하려는 위치에 이미 캐릭터가 존재한다면
            var targetCard = FindCharaCard(targetPlace);
            if(targetCard != null) {
                // 다른캐릭으로 대체되기때문에 제거
                GM._.crm.RemoveChara(targetCard);
                targetCard.SetPlace(CHR_PLACE.NONE);
            }

            // 선택한 캐릭터카드가 이미 존재한다면
            if(selectedCard.GetPlace() != CHR_PLACE.NONE) {
                // 다른곳으로 배치될거기때문에 제거
                GM._.crm.RemoveChara(selectedCard);
            }

            // 캐릭터카드 배치데이터 변경
            charaCardArr[cardIdx].SetPlace(targetPlace);

            // 캐릭터 생성 배치
            GM._.crm.PlaceChara(charaCardArr[cardIdx]);

            // 타워 업그레이드 UI 업데이트
            UI._.towerUpgUI.UpdatePlaceUI();

            // 불필요한 패널 닫기
            panelObj.SetActive(false);
            Util._.CloseInteractionMsgPopup();

            // 메시지 표시
            Util._.ShowUnderBarMessage("캐릭터 위치변경 완료");
        }
        else
        {
            // 캐릭터카드 콜랙션에서 카드 클릭시 전용 업그레이드 창 표시
            UI._.charaUpgUI.ShowPanel(charaCardArr[cardIdx]);
        }
    }
    #endregion

    #region FUNC
    /// <summary>
    /// 도감 패널 열기 (항상 영웅 카드 탭으로 초기화)
    /// </summary>
    public void ShowPanel()
    {
        panelObj.SetActive(true);
        SelectTab(TAB_IDX.HERO_CARD);
        UpdateUI();
    }

    /// <summary>
    /// 좌측 카테고리 탭 선택 및 버튼 비주얼·콘텐츠 전환
    /// </summary>
    public void SelectTab(TAB_IDX tab)
    {
        curTab = tab;

        if (tabBtnArr != null)
        {
            for (int i = 0; i < tabBtnArr.Length; i++)
            {
                if (tabBtnArr[i] == null) continue;
                Image img = tabBtnArr[i].GetComponent<Image>();
                if (img != null && tabActiveSpr != null && tabInactiveSpr != null)
                    img.sprite = (i == (int)curTab) ? tabActiveSpr : tabInactiveSpr;
            }
        }

        if (heroCardScrollObj != null)
            heroCardScrollObj.SetActive(curTab == TAB_IDX.HERO_CARD);
        if (relicTabContentObj != null)
            relicTabContentObj.SetActive(curTab == TAB_IDX.RELIC);
    }

    /// <summary>
    /// 캐릭터 콜렉션 카드 및 유물 도감 카운트 UI 업데이트
    /// </summary>
    public void UpdateUI()
    {
        for(int i = 0; i < charaCardArr.Length; i++)
        {
            charaCardArr[i].UpdateUI();
        }
        if (relicTabCountTxt != null && DB._ != null)
            relicTabCountTxt.text = $"{DB._.GetOwnedRelicCount()}/{RelicData.TOTAL_RELIC_CNT}";
        if (relicUI != null && curTab == TAB_IDX.RELIC)
            relicUI.UpdateUI();
    }

    /// <summary>
    /// 배치된 정보로 캐릭터카드 찾기
    /// </summary>
    /// <param name="place">찾고싶은 배치 인덱스</param>
    /// <returns>배치정보로 찾은 캐릭터카드</returns>
    public CharaCard FindCharaCard(CHR_PLACE place)
    {
        var findCard = Array.Find(charaCardArr, card => place == card.GetPlace());

        if(findCard != null)
            return findCard;
        else
            return null;
    }
    #endregion
}