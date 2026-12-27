/*
[게임 시작] Start()
    └─ EnterStage(1, 1)  ──→  OnWaveEntered() (UI/스탯 갱신 + 엘리트/보스 소환)
                                    │
                ┌───────────────────┴───────────────────┐
                ▼                                       ▼
        [NORMAL: 1~9웨이브]                     [BOSS_FIGHT: 10웨이브]
        TickNormalWave()                        TickBossWave()
        · 1초마다: 시간 UI 갱신                  · 5분 카운트다운
        · 10초마다: 적 스탯 조금씩 상승           · 잡몹 스폰 중지
        · 60초 되면: NextWave()                  · 보스 처치 → OnBossClear() → EnterStage(stage+1, 1)
                │                                 · 시간 초과 → OnBossFail() → EnterStage(stage, 9, isRestart: true)
                └─ wave == 10이면 BOSS_FIGHT 전환
*/

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.U2D.Animation;
using UnityEngine.UI;
using static Config;

/// <summary>
/// 적 스탯 구조체
/// </summary>
[System.Serializable]
public struct EnemyStat
{
    public int hp, dmg, coin;
}

/// <summary>
/// 스테이지 매니저
/// </summary>
public class StageManager : MonoBehaviour
{
    public enum WAVE_STATE
    {
        NORMAL,     // 1 ~ 9웨이브 진행 중 (1분마다 자동 웨이브 증가)
        BOSS_FIGHT  // 10웨이브 보스전 진행 중 (제한시간 5분, 잡몹 스폰 중지)
    }

    public const int MAX_WAVE = 10;             // 1스테이지당 웨이브 수 (1~9 일반/엘리트, 10 보스)
    const float WAVE_DURATION = 60f;            // 1웨이브 = 1분(60초)
    const float STAT_UPDATE_INTERVAL = 10f;     // 적 스탯 보간 갱신 주기(초)
    const float BOSS_TIME_LIMIT = 300f;         // 보스 제한시간 5분(300초)

    [Header("UI Component")]
    public TextMeshProUGUI stageTxt;            // 스테이지 텍스트
    public Slider progressSlider;               // 현재 웨이브 진행 슬라이더 (Min 0~Max 10, Whole Numbers)
    public Image[] waveIconArr;                 // 웨이브 아이콘 1~10 (인덱스 9가 보스)
    public Sprite[] waveIconSprArr;             // 웨이브 아이콘 스프라이트 배열 : [0] OFF, [1] ON, [2] BOSS

    [Header("스테이지 타일맵")]
    public GameObject[] stageTileMapArr;        // 스테이지 타일맵

    [Header("스테이지1. 몬스터 스프라이트 에셋")]
    public SpriteLibraryAsset[] stage1_MonsterSprLibAstArr;

    [Header("스테이지1. 엘리트몬스터 스프라이트 에셋")]
    public SpriteLibraryAsset[] stage1_EliteSprLibAstArr;

    [Header("스테이지1. 보스 스프라이트 에셋")]
    public SpriteLibraryAsset[] stage1_BossSprLibAstArr;

    [Header("현재 진행 상태")]
    public MAP_TYPE mapType;
    public int stage = 1;                       // 큰 스테이지 (= 테마 단위: 1, 2, 3...)
    public int wave = 1;                        // 스테이지 내 웨이브 (1 ~ 10)
    [SerializeField] WAVE_STATE waveState;
    public WAVE_STATE WaveState => waveState;

    /// <summary> 누적 웨이브 번호 (1-1 = 1, 1-10 = 10, 2-1 = 11 ...) — 밸런스 수식용 </summary>
    public int TotalWave => (stage - 1) * MAX_WAVE + wave;

    /// <summary> 일반 잡몹 스폰 가능 여부 (보스전 중에는 false) </summary>
    public bool CanSpawnNormalMonster => waveState != WAVE_STATE.BOSS_FIGHT;

    [Header("적 스테이지 밸런스 변수")]
    [SerializeField] EnemyStat normal; public EnemyStat Normal => normal;
    [SerializeField] EnemyStat elite; public EnemyStat Elite => elite;
    [SerializeField] EnemyStat boss; public EnemyStat Boss => boss;

    // 내부 타이머 & 캐시
    float waveTime = 0f;
    float statUpdateTimer = 0f;
    float bossRemainTime = 0f;
    int lastDisplayedSec = -1;
    readonly Dictionary<int, int> hpCacheDic = new Dictionary<int, int>();

#region 적 HP
    const int DEF_HP = 3;                       // 기본 적 HP
    public const float ELITE_INC_HP_RATE = 5f;  // 엘리트 체력 배율
    public const float BOSS_INC_HP_RATE = 20f;  // 보스 체력 배율
    const float MIN_HP_RATE = 1.04f;            // 웨이브당 HP 증가율 최소값
    public const float INC_HP_RATE = 1.5f;      // 웨이브당 HP 증가량
    public const float HP_DECAY = 0.005f;       // 웨이브당 HP 배율 감소폭
#endregion
#region 적 공격력
    const int DEF_DMG = 1;                      // 기본 적 공격력
    public const float ELITE_INC_DMG_RATE = 1.75f;
    const float BOSS_INC_DMG_RATE = 3.5f;
    public const int INC_DMG_VAL = 2;           // 공격력 증가량 (정수)
#endregion
#region 적 처치시 획득 골드량
    const int DEF_COIN = 1;                     // 기본 코인
    const float ELITE_INC_COIN_RATE = 2.0f;     // 엘리트 코인 배율
    const float BOSS_INC_COIN_RATE = 4.0f;      // 보스 코인 배율
    const float COIN_MULT = 2.0f;               // 코인 배율
    const float WAVE_COIN_RATE = 0.01f;         // 누적 웨이브당 추가 코인 증가량
#endregion

    void Start()
    {
        Time.timeScale = 1f;
        if (progressSlider != null)
        {
            progressSlider.minValue = 0;
            progressSlider.maxValue = MAX_WAVE - 1; // 10개 아이콘 사이 구간 = 9칸 (0 ~ 9)
        }
        int stage = Mathf.Max(1, DB._.stage);
        EnterStage(stage, 1);
    }

    void Update()
    {
        if (GM._.tower.State == Tower.STATE.DEAD)
            return;

        switch (waveState)
        {
            case WAVE_STATE.NORMAL:
                TickNormalWave(Time.deltaTime);
                break;

            case WAVE_STATE.BOSS_FIGHT:
                TickBossWave(Time.deltaTime);
                break;
        }
    }

#region STAGE / WAVE FLOW
    /// <summary>
    /// 특정 스테이지-웨이브로 진입 (시작 / 다음 스테이지 / 게임오버 재시작 공용)
    /// </summary>
    public void EnterStage(int targetStage, int targetWave, bool isRestart = false)
    {
        stage = Mathf.Max(1, targetStage);
        wave = Mathf.Clamp(targetWave, 1, MAX_WAVE);
        mapType = (MAP_TYPE)((stage - 1) % (int)MAP_TYPE.MAX);

        if (DB._ != null)
        {
            DB._.stage = stage;
            DB._.UpdateMaxStage(stage);
        }

        waveTime = 0f;
        statUpdateTimer = 0f;
        lastDisplayedSec = -1;
        waveState = (wave >= MAX_WAVE) ? WAVE_STATE.BOSS_FIGHT : WAVE_STATE.NORMAL;

        OnWaveEntered(isRestart);
    }

    /// <summary>
    /// 환생 실행 시 필드 적 정리 후 시작 스테이지(기본 1스테이지) 1웨이브로 즉시 복귀
    /// </summary>
    public void ResetForRebirth(int startStage = 1)
    {
        GM._.emm.ClearAllEnemies();
        EnterStage(Mathf.Max(1, startStage), 1, isRestart: true);
    }

    /// <summary>
    /// 일반 웨이브(1~9) 타이머 진행
    /// </summary>
    void TickNormalWave(float time)
    {
        waveTime += time;
        statUpdateTimer += time;

        // 10초마다 웨이브 내 적 스탯 부드럽게 보간 갱신
        if (statUpdateTimer >= STAT_UPDATE_INTERVAL)
        {
            statUpdateTimer -= STAT_UPDATE_INTERVAL;
            UpdateEnemyStats(Mathf.Clamp01(waveTime / WAVE_DURATION));
        }

        // 1초마다 시간/진행도 UI 갱신
        int curSec = Mathf.FloorToInt(waveTime);
        if (curSec != lastDisplayedSec)
        {
            lastDisplayedSec = curSec;
            UpdateTimeAndProgressUI();
        }

        // 1분(60초) 경과 시 다음 웨이브로 이동
        if (waveTime >= WAVE_DURATION)
        {
            NextWave();
        }
    }

    /// <summary>
    /// 다음 웨이브로 진행 (1-1 → 1-2 → ... → 1-10)
    /// </summary>
    void NextWave()
    {
        wave = Mathf.Min(wave + 1, MAX_WAVE);
        waveTime = 0f;
        statUpdateTimer = 0f;
        lastDisplayedSec = -1;

        if (wave >= MAX_WAVE)
        {
            waveState = WAVE_STATE.BOSS_FIGHT;
        }

        OnWaveEntered();
    }

    /// <summary>
    /// 웨이브 진입 시 이벤트 처리 (스탯/UI 먼저 갱신 후 엘리트/보스 트리거)
    /// </summary>
    void OnWaveEntered(bool isRestart = false)
    {
        if (wave >= MAX_WAVE)
        {
            bossRemainTime = BOSS_TIME_LIMIT;
        }

        stageTxt.text = $"{mapType} : {stage}-{wave}";
        UpdateEnemyStats(0f);
        UpdateTimeAndProgressUI();
        UpdateWaveIconUI();

        switch (wave)
        {
            case >= 2 and < MAX_WAVE:
                // 재시작 직후 0초에는 엘리트 소환 스킵 (다음 웨이브 진입 시 정상 소환)
                if (!isRestart)
                {
                    Debug.Log($"[{stage}-{wave}] 엘리트 몬스터 소환!");
                    GM._.emm.SpawnElite();
                }
                break;

            case MAX_WAVE:
                Debug.Log($"[{stage}-{wave}] 보스전 자동 시작! (제한시간 5분)");
                GM._.emm.SpawnBoss();
                break;
        }
    }

    /// <summary>
    /// 보스전 제한시간(5분) 카운트다운
    /// </summary>
    void TickBossWave(float time)
    {
        bossRemainTime -= time;

        int remainSec = Mathf.CeilToInt(Mathf.Max(0f, bossRemainTime));
        if (remainSec != lastDisplayedSec)
        {
            lastDisplayedSec = remainSec;
            UpdateTimeAndProgressUI();
        }

        if (bossRemainTime <= 0f)
        {
            OnBossFail();
        }
    }

    /// <summary>
    /// 보스 격파 시 호출 → 다음 스테이지 1웨이브(예: 1-10 → 2-1)로 이동
    /// </summary>
    public void OnBossClear()
    {
        // 이미 게임오버 상태라면 보스 클리어 무시
        if (GM._.tower.State == Tower.STATE.DEAD)
            return;

        int nextStage = stage + 1;
        DB._.stage = nextStage;

        Debug.Log($"[{stage} 스테이지 보스 클리어!] → {nextStage}-1 진입");
        EnterStage(nextStage, 1);
    }

    /// <summary>
    /// 보스전 실패(시간 초과) 시 호출 → 9웨이브로 1웨이브 후퇴 (파밍 후 자동 재도전 루프)
    /// </summary>
    public void OnBossFail()
    {
        Debug.Log($"[{stage}-{wave}] 보스전 시간 초과! {stage}-{MAX_WAVE - 1}로 후퇴");
        GM._.emm.ClearBoss();
        EnterStage(stage, MAX_WAVE - 1, isRestart: true);
    }

    /// <summary>
    /// 게임오버 시 재시작 (일반 웨이브는 현재 웨이브 처음부터, 보스 웨이브는 9웨이브로 후퇴)
    /// </summary>
    public void RestartCurrentWave()
    {
        if (wave >= MAX_WAVE)
        {
            GM._.emm.ClearBoss();
            EnterStage(stage, MAX_WAVE - 1, isRestart: true);
        }
        else
        {
            EnterStage(stage, wave, isRestart: true);
        }
    }
#endregion

#region UI
    /// <summary>
    /// 시간 텍스트 및 스테이지 진행도 슬라이더 갱신
    /// </summary>
    void UpdateTimeAndProgressUI()
    {
        if (waveState == WAVE_STATE.BOSS_FIGHT)
        {
            int remain = Mathf.CeilToInt(Mathf.Max(0f, bossRemainTime));
            int min = remain / 60;
            int sec = remain % 60;
            UI._.timeTxt.text = $"{min:D2} : {sec:D2}";
        }
        else
        {
            int min = wave - 1;
            int sec = Mathf.FloorToInt(waveTime) % 60;
            UI._.timeTxt.text = $"{min:D2} : {sec:D2}";
        }

        // 진행도 슬라이더 (0 ~ 9, 10개 아이콘 사이 9칸 구간에 wave - 1 매칭)
        if (progressSlider != null)
        {
            progressSlider.value = wave - 1;
        }
    }

    /// <summary>
    /// 현재 wave에 맞춰 웨이브 아이콘 스프라이트 갱신 ([0] OFF, [1] ON, [2] BOSS)
    /// </summary>
    void UpdateWaveIconUI()
    {
        if (waveIconArr == null || waveIconArr.Length == 0)
            return;
        if (waveIconSprArr == null || waveIconSprArr.Length < 3)
            return;

        int bossIdx = waveIconArr.Length - 1;

        for (int i = 0; i < waveIconArr.Length; i++)
        {
            bool isReached = (i + 1) <= wave;

            if (i == bossIdx)
            {
                // 마지막 보스 아이콘: 10웨이브 도달 시 [2] BOSS, 미도달 시 [0] OFF
                waveIconArr[i].sprite = isReached ? waveIconSprArr[2] : waveIconSprArr[0];
            }
            else
            {
                // 1~9 일반/엘리트 아이콘: 현재 wave 이하 [1] ON, 초과 [0] OFF
                waveIconArr[i].sprite = isReached ? waveIconSprArr[1] : waveIconSprArr[0];
            }
        }
    }
#endregion

#region STAT CALC
    /// <summary>
    /// 현재 누적 웨이브(TotalWave) 기준 적 스탯 갱신
    /// </summary>
    void UpdateEnemyStats(float waveProgress)
    {
        int curTotalWave = TotalWave; // (stage - 1) * 10 + wave

        // 보스 웨이브(10)에서는 다음 스테이지 스탯으로 넘어가지 않고 고정
        float lerpT = (wave >= MAX_WAVE) ? 0f : Mathf.Clamp01(waveProgress);

        // 적 HP
        float curWaveHp = GetWaveHp(curTotalWave); // 현재 웨이브 기준 HP
        float nextWaveHp = GetWaveHp(curTotalWave + 1); // 다음 웨이브 기준 HP (10초 보간용)
        normal.hp = Mathf.RoundToInt(Mathf.Lerp(curWaveHp, nextWaveHp, lerpT));
        elite.hp = Mathf.RoundToInt(normal.hp * ELITE_INC_HP_RATE);
        boss.hp = Mathf.RoundToInt(normal.hp * BOSS_INC_HP_RATE);

        // 적 공격력
        int curWaveDmg = DEF_DMG + (curTotalWave - 1) * INC_DMG_VAL;
        int nextWaveDmg = DEF_DMG + curTotalWave * INC_DMG_VAL;
        normal.dmg = Mathf.RoundToInt(Mathf.Lerp(curWaveDmg, nextWaveDmg, lerpT));
        elite.dmg = Mathf.RoundToInt(normal.dmg * ELITE_INC_DMG_RATE);
        boss.dmg = Mathf.RoundToInt(normal.dmg * BOSS_INC_DMG_RATE);

        // 적 처치 시 코인 획득량
        normal.coin = GetWaveCoin(normal.hp, ENEMY_TYPE.NORMAL);
        elite.coin = GetWaveCoin(normal.hp, ENEMY_TYPE.ELITE);
        boss.coin = GetWaveCoin(normal.hp, ENEMY_TYPE.BOSS);

        // 스탯 UI 갱신
        UI._.EnemyHpTxt.text = $"체력 : {normal.hp}";
        UI._.EnemyDmgTxt.text = $"데미지 : {normal.dmg}";
    }

    /// <summary>
    /// 기획표와 일치하는 누적 웨이브별 HP 계산 함수
    /// </summary>
    int GetWaveHp(int targetTotalWave)
    {
        if (hpCacheDic.Count == 0)
            hpCacheDic[1] = DEF_HP; // [1] 은 KEY값

        if (hpCacheDic.ContainsKey(targetTotalWave))
            return hpCacheDic[targetTotalWave];

        int lastCachedWave = hpCacheDic.Count;
        int hp = hpCacheDic[lastCachedWave];

        for (int i = lastCachedWave; i < targetTotalWave; i++)
        {
            float rate = CalcIncHpRate(i);
            hp = Mathf.RoundToInt(hp * rate);
            hpCacheDic[i + 1] = hp;
        }

        return hpCacheDic[targetTotalWave];
    }

    /// <summary>
    /// HP 증가 배율 계산
    /// </summary>
    float CalcIncHpRate(int totalWave) => Mathf.Max(MIN_HP_RATE, INC_HP_RATE - (totalWave - 1) * HP_DECAY);

    /// <summary>
    /// 적 처치 시 획득 골드량
    /// </summary>
    int GetWaveCoin(int normalHp, ENEMY_TYPE enemyType)
    {
        int eliteHp = Mathf.RoundToInt(normalHp * ELITE_INC_HP_RATE);
        int bossHp = Mathf.RoundToInt(normalHp * BOSS_INC_HP_RATE);

        float resultHp = enemyType == ENEMY_TYPE.NORMAL ? normalHp
                       : enemyType == ENEMY_TYPE.ELITE ? eliteHp
                       : bossHp;

        float extraMulti = enemyType == ENEMY_TYPE.NORMAL ? 1f
                         : enemyType == ENEMY_TYPE.ELITE ? ELITE_INC_COIN_RATE
                         : BOSS_INC_COIN_RATE;

        int coin = DEF_COIN + Mathf.RoundToInt(Mathf.Sqrt(resultHp) * COIN_MULT * (1f + (TotalWave - 1) * WAVE_COIN_RATE));
        return Mathf.RoundToInt(coin * extraMulti);
    }
#endregion
}
