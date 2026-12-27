using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 홈화면 UI
/// </summary>
public class UI : MonoBehaviour
{
    public static UI _;

    [Header("메뉴 패널")]
    public GameObject menuPanel;

    //* TOP
    public TextMeshProUGUI coinTxt;
    public TextMeshProUGUI diamondTxt;

    [Space(10)]
    public TextMeshProUGUI timeTxt;
    public TextMeshProUGUI killCntTxt;  // TODO 지금은 안씀
    public TextMeshProUGUI EnemyCntTxt; // 몬스터 수
    public TextMeshProUGUI EnemyHpTxt;  // 몬스터 체력
    public TextMeshProUGUI EnemyDmgTxt; // 몬스터 공격력

    //* BOTTOM
    public Slider towerHpSlider;
    public Slider towerSheildSlider;
    public TextMeshProUGUI towerHpTxt;
    public TextMeshProUGUI towerArmorTxt;
    public TextMeshProUGUI towerSheildTxt;

    //* 게임오버 팝업
    public GameObject gameoverPopUp;
    public TextMeshProUGUI restartTxt;
    private Coroutine waitRestartTimerCorId;

    //* 외부 컴포넌트
    [HideInInspector] public TowerUpgradeUIManager towerUpgUI; // 타워 업그레이드 UI 매니저
    [HideInInspector] public CharaUpgradeUIManager charaUpgUI; // 캐릭터 업그레이드 UI 매니저
    [HideInInspector] public CharaCollectionUIManager charaCltUI; // 캐릭터 카드콜레션 UI 매니저
    [HideInInspector] public RebirthUIManager rebirthUI; // 환생 UI 매니저
    [HideInInspector] public MagicCoreUIManager magicCoreUI; // 마력 코어 UI 매니저
    [HideInInspector] public MonolithUIManager monolithUI; // 고대 비석 UI 매니저

    void Awake()
    {
        _ = this;
        towerUpgUI = GameObject.Find("TowerUpgradeUIManager").GetComponent<TowerUpgradeUIManager>();
        charaUpgUI = GameObject.Find("CharaUpgradeUIManager").GetComponent<CharaUpgradeUIManager>();
        charaCltUI = GameObject.Find("CharaCollectionUIManager").GetComponent<CharaCollectionUIManager>();

        GameObject rbObj = GameObject.Find("RebirthUIManager");
        if (rbObj != null) rebirthUI = rbObj.GetComponent<RebirthUIManager>();

        GameObject mcObj = GameObject.Find("MagicCoreUIManager");
        if (mcObj != null) magicCoreUI = mcObj.GetComponent<MagicCoreUIManager>();

        GameObject moObj = GameObject.Find("MonolithUIManager");
        if (moObj != null) monolithUI = moObj.GetComponent<MonolithUIManager>();
    }

    void Start()
    {
        gameoverPopUp.SetActive(false);
        menuPanel.SetActive(false);
        towerSheildSlider.gameObject.SetActive(false);
    }

    void Update() {
        //# 단축키
        if(Input.GetKeyDown(KeyCode.Space))
        {
            Time.timeScale = Time.timeScale == 1? 5 : 1;
        }
    }

#region EVENT
    public void OnClickMenuBtn()
    {
        menuPanel.SetActive(true);
    }

    public void OnClickTowerBtn()
    {
        towerUpgUI.ShowPanel();
    }
    public void OnClickCharaBtn()
    {
        GM._.crm.SelectChara(GM._.crm.curSelectedChara); // 캐릭터 선택
        charaUpgUI.ShowPanel();
    }
    public void OnClickCollectionBtn()
    {
        charaCltUI.ShowPanel();
    }
    /// <summary>
    /// 햄버거 메뉴 > 환생 버튼 클릭
    /// </summary>
    public void OnClickRebirthBtn()
    {
        menuPanel.SetActive(false);
        if (rebirthUI != null)
            rebirthUI.ShowPanel();
    }
    /// <summary>
    /// 좌상단 마력 코어 HUD 패널 클릭
    /// </summary>
    public void OnClickMagicCoreHudBtn()
    {
        if (magicCoreUI != null)
            magicCoreUI.ShowPanel();
    }
    /// <summary>
    /// 햄버거 메뉴 > 고대 비석 버튼 클릭
    /// </summary>
    public void OnClickMonolithBtn()
    {
        menuPanel.SetActive(false);
        if (monolithUI != null)
            monolithUI.ShowPanel();
    }
    public void OnClickGameoverPopUpScreen()
    {
        // 실행 중인 5초 자동 재시작 타이머 중단!
        if (waitRestartTimerCorId != null)
        {
            StopCoroutine(waitRestartTimerCorId);
            waitRestartTimerCorId = null;
        }

        // 게임오버 팝업 스크린 클릭시 즉시 재시작
        GM._.emm.ClearAllEnemies();
        ResetData();
    }
#endregion
#region FUNC
    /// <summary>
    /// 타워 체력 슬라이더 UI 업데이트
    /// </summary>
    public void SetTowerHpSlider(int hp, int maxHp)
    {
        towerHpTxt.text = $"{hp} / {maxHp}";
        towerHpSlider.value = (float)hp / maxHp;
    }

    /// <summary>
    /// 타워 쉴드 슬라이더 UI 업데이트
    /// </summary>
    public void SetSheildHpSlider(int shield, int maxShield)
    {
        if(shield > 0)
        {
            towerSheildSlider.gameObject.SetActive(true);
            GM._.epm.ActiveObject(EffectPoolManager.EF_IDX.HolyGuardEF_Object, true);
        }
        else
        {
            towerSheildSlider.gameObject.SetActive(false);
            GM._.epm.ActiveObject(EffectPoolManager.EF_IDX.HolyGuardEF_Object, false);
            return;
        }

        towerSheildTxt.text = $"{shield} / {maxShield}";
        towerSheildSlider.value = (float)shield / maxShield;
    }

    /// <summary>
    /// 방어력 업데이트
    /// </summary>
    public void SetTowerArmorTxt(int armor)
    {
        towerArmorTxt.text = armor.ToString();
    }

    /// <summary>
    /// 게임오버 팝업 표시
    /// </summary>
    public void ShowGameoverPopUp()
    {
        // 활성화
        gameoverPopUp.SetActive(true);

        // 애니메이션 재생
        DOTweenAnimation[] gameoverDOTAnims = gameoverPopUp.GetComponentsInChildren<DOTweenAnimation>(true);
        foreach (DOTweenAnimation anim in gameoverDOTAnims)
        {
            anim.DORestart();
        }

        // 코루틴 재시작 타이머
        restartTxt.text = "잠시후 게임이 재시작됩니다... 5";
        if(waitRestartTimerCorId != null)
        {
            StopCoroutine(waitRestartTimerCorId);
            waitRestartTimerCorId = null;
        }
        waitRestartTimerCorId = StartCoroutine(CorWaitRestartTimer());
    }

    private IEnumerator CorWaitRestartTimer()
    {
        GM._.emm.ClearAllEnemies(); // 필드 적 전체 풀 회수 + EnemyCnt = 0

        yield return Config.WFS_RT_1;
        restartTxt.text = "잠시후 게임이 재시작됩니다... 4";
        yield return Config.WFS_RT_1;
        restartTxt.text = "잠시후 게임이 재시작됩니다... 3";
        yield return Config.WFS_RT_1;
        restartTxt.text = "잠시후 게임이 재시작됩니다... 2";
        yield return Config.WFS_RT_1;
        restartTxt.text = "잠시후 게임이 재시작됩니다... 1";
        yield return Config.WFS_RT_1;

        ResetData();
    }

    private void ResetData()
    {
        GM._.tower.InitData(); // TOWER 데이터 초기화
        GM._.stm.RestartCurrentWave(); // 일반=현재 웨이브 재시작

        gameoverPopUp.SetActive(false);
        waitRestartTimerCorId = null;
    }
#endregion
}
