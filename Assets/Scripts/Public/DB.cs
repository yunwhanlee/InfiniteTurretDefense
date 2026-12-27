using UnityEngine;
using static Config;

/// <summary>유저 타워 저장 데이터</summary>
[System.Serializable]
public class UserTowerUpgData
{
    public bool[] isPlaceLockedArr; // 캐릭터 배치 잠김여부 배열 (총 9슬롯)
    public int upgradeHpLv = 1;
    public int upgradeArmorLv = 1;
    public int upgradeHealLv = 1;
    public int wallTier = 0;        // 성벽 진화 티어 (0~9, 환생 시 영구 유지)

    public UserTowerUpgData(bool[] isPlaceLockedArr, int upgradeHpLv, int upgradeArmorLv, int upgradeHealLv, int wallTier = 0)
    {
        this.isPlaceLockedArr = isPlaceLockedArr;
        this.upgradeHpLv = upgradeHpLv;
        this.upgradeArmorLv = upgradeArmorLv;
        this.upgradeHealLv = upgradeHealLv;
        this.wallTier = wallTier;
    }

    /// <summary>
    /// 성벽 3종 강화 누적 레벨 합계 반환
    /// </summary>
    public int GetTotalUpgradeLv()
    {
        return upgradeHpLv + upgradeArmorLv + upgradeHealLv;
    }
}

/// <summary>유저 캐릭터 저장 데이터</summary>
[System.Serializable]
public class UserCharaData
{
    public CHR_CATE cate;            // 캐릭터 종류
    public CHR_GRADE grade;          // 등급
    public int cardCnt;              // 카드보유 수량
    public CHR_PLACE place;          // 배치위치
    public int[] skillLvArr;         // 스킬 레벨 배열
    public TARGET_MODE targetMode;   // 개별 타겟팅 우선순위 (환생 시 영구 유지)

    public UserCharaData(CHR_CATE cate, CHR_GRADE grade, int cardCnt, CHR_PLACE place, int[] skillLvArr, TARGET_MODE targetMode = TARGET_MODE.NEAREST)
    {
        this.cate = cate;
        this.grade = grade;
        this.cardCnt = cardCnt;
        this.place = place;
        this.skillLvArr = skillLvArr;
        this.targetMode = targetMode;
    }

    public bool IsLocked => cardCnt <= 0; // 잠김여부

    public void Reset()
    {
        
    }
}

/// <summary>
///* 저장 데이터 베이스
/// </summary>
public class DB : MonoBehaviour
{
    public static DB _; // 싱글톤

    public int stage; // 현재 스테이지
    public int maxReachedStage; // 역대 최고 도달 스테이지 (심연·악몽 슬롯 해금 기준)

    [Header("메타 재화 (영구 유지)")]
    public int rebirthStone;  // 환생석
    public int rebirthCnt;    // 누적 환생 횟수
    public int fastLightning; // 쾌속의 번개
    public int bossToken;     // 보스 토큰
    public int omniShard;     // 만능 조각

    [Header("마력 코어 보유 수량 (0:일반 ~ 4:신화, 5등급)")]
    public int[] magicCoreCntArr = new int[5];

    [Header("고대 비석 27노드 레벨 (파괴 9 · 수호 8 · 탐욕 10, 영구 유지)")]
    public int[] monolithLvArr = new int[MonolithTreeData.TOTAL_NODE_CNT];

    [Header("유물 40종 보유 및 강화 데이터 (영구 유지)")]
    public UserRelicData[] userRelicArr = new UserRelicData[RelicData.TOTAL_RELIC_CNT];

    [Header("유저 타워 데이터")]
    public UserTowerUpgData userTowerUpgData;
    [Header("유저 캐릭터 데이터")]
    public UserCharaData[] userCharaDataArr;

    void Awake()
    {
        _ = this;

        //TODO 나중에 PlayerPref으로 클래스 저장하기
        //TODO 나중에 Load함수에서 호출하기
        //TODO 나중에 클래스에서 Init과 Reset함수를 따로 만들기

        stage = 1;
        maxReachedStage = 1;
        rebirthStone = 1000; // 테스트용 초기 환생석 (실제 서비스 시 0으로 초기화)
        if (magicCoreCntArr == null || magicCoreCntArr.Length != 5)
            magicCoreCntArr = new int[5];
        if (monolithLvArr == null || monolithLvArr.Length != MonolithTreeData.TOTAL_NODE_CNT)
            monolithLvArr = new int[MonolithTreeData.TOTAL_NODE_CNT];
        // 초기 테스트 확인용 샘플 코어 (실제 서비스 시 0으로 초기화)
        magicCoreCntArr[0] = 5;
        magicCoreCntArr[1] = 2;
        magicCoreCntArr[2] = 1;

        // 유물 40종 초기화 (테스트 확인용 샘플 유물 4종 기본 보유)
        if (userRelicArr == null || userRelicArr.Length != RelicData.TOTAL_RELIC_CNT)
            userRelicArr = new UserRelicData[RelicData.TOTAL_RELIC_CNT];
        for (int i = 0; i < userRelicArr.Length; i++)
            if (userRelicArr[i] == null) userRelicArr[i] = new UserRelicData(0, 0);
        userRelicArr[0]  = new UserRelicData(2, 4); // 일반: 가시 나무 방패
        userRelicArr[11] = new UserRelicData(1, 3); // 희귀: 황금 오리 인형 (강화 가능)
        userRelicArr[22] = new UserRelicData(1, 2); // 영웅: 자수정 룬 대검
        userRelicArr[32] = new UserRelicData(2, 5); // 전설: 성광의 대검 (강화 가능)

        // 타워 업그레이드 데이터 로드 (3x3 총 9슬롯, 0번 중앙만 기본 오픈)
        userTowerUpgData = new UserTowerUpgData(
            new bool[] { false, true, true, true, true, true, true, true, true },
            upgradeHpLv : 1,
            upgradeArmorLv : 1,
            upgradeHealLv : 1,
            wallTier : 0
        );

        const int SKILL_CNT = (int)CHR_GRADE.COUNT; // 스킬 개수 (등급 수와 동일)

        // 캐릭터 데이터 로드
        userCharaDataArr = new UserCharaData[] {
            new (CHR_CATE.ARCHER, CHR_GRADE.NORMAL, 999, CHR_PLACE.CENTER, new int[SKILL_CNT] {1,0,0,0,0,0,0}),
            new (CHR_CATE.WARRIOR, CHR_GRADE.NORMAL, 999, CHR_PLACE.NONE, new int[SKILL_CNT] {1,0,0,0,0,0,0}),
            new (CHR_CATE.MAGICIAN, CHR_GRADE.NORMAL, 999, CHR_PLACE.NONE, new int[SKILL_CNT] {1,0,0,0,0,0,0}),
            new (CHR_CATE.HOLYKNIGHT, CHR_GRADE.NORMAL, 999, CHR_PLACE.NONE, new int[SKILL_CNT] {1,0,0,0,0,0,0}),
            new (CHR_CATE.NINZA, CHR_GRADE.NORMAL, 999, CHR_PLACE.NONE, new int[SKILL_CNT] {1,0,0,0,0,0,0}),
            new (CHR_CATE.ENGINEER, CHR_GRADE.NORMAL, 999, CHR_PLACE.NONE, new int[SKILL_CNT] {1,0,0,0,0,0,0}),
            new (CHR_CATE.DRUID, CHR_GRADE.NORMAL, 0, CHR_PLACE.NONE, new int[SKILL_CNT] {1,0,0,0,0,0,0}),
            new (CHR_CATE.MONK, CHR_GRADE.NORMAL, 0, CHR_PLACE.NONE, new int[SKILL_CNT] {1,0,0,0,0,0,0}),
            new (CHR_CATE.DARKMAGE, CHR_GRADE.NORMAL, 0, CHR_PLACE.NONE, new int[SKILL_CNT] {1,0,0,0,0,0,0}),
            // 여기에 추가
        };
    }

#region FUNC
    /// <summary> 유저 캐릭터 데이터 로드 </summary>
    public UserCharaData GetUserCharaDataAsset(CHR_CATE cate)
    {
        return userCharaDataArr[(int)cate];
    }

    /// <summary>
    /// 역대 최고 도달 스테이지 갱신 (난이도 슬롯 해금 판정용)
    /// </summary>
    public void UpdateMaxStage(int reachedStage)
    {
        if (reachedStage > maxReachedStage)
            maxReachedStage = reachedStage;
    }

    /// <summary>
    /// 특정 등급 마력 코어 수량 증감 (0:일반 ~ 4:신화)
    /// </summary>
    public void AddMagicCore(int gradeIdx, int delta)
    {
        if (magicCoreCntArr == null || magicCoreCntArr.Length != 5)
            magicCoreCntArr = new int[5];
        if (gradeIdx < 0 || gradeIdx >= magicCoreCntArr.Length)
            return;

        magicCoreCntArr[gradeIdx] = Mathf.Max(0, magicCoreCntArr[gradeIdx] + delta);
    }

    /// <summary>
    /// 보유 중인 전체 마력 코어 총 개수 반환
    /// </summary>
    public int GetTotalMagicCoreCnt()
    {
        if (magicCoreCntArr == null) return 0;
        int total = 0;
        for (int i = 0; i < magicCoreCntArr.Length; i++)
            total += Mathf.Max(0, magicCoreCntArr[i]);
        return total;
    }

    /// <summary>
    /// 비석 특정 노드 레벨 반환
    /// </summary>
    public int GetMonolithLv(int nodeIdx)
    {
        if (monolithLvArr == null || nodeIdx < 0 || nodeIdx >= monolithLvArr.Length)
            return 0;
        return monolithLvArr[nodeIdx];
    }

    /// <summary>
    /// 비석 특정 노드 레벨 설정
    /// </summary>
    public void SetMonolithLv(int nodeIdx, int lv)
    {
        if (monolithLvArr == null || monolithLvArr.Length != MonolithTreeData.TOTAL_NODE_CNT)
            monolithLvArr = new int[MonolithTreeData.TOTAL_NODE_CNT];
        if (nodeIdx < 0 || nodeIdx >= monolithLvArr.Length) return;
        monolithLvArr[nodeIdx] = Mathf.Max(0, lv);
    }

    /// <summary>
    /// 비석 전체 노드 누적 강화 레벨 합계 반환
    /// </summary>
    public int GetTotalMonolithLv()
    {
        if (monolithLvArr == null) return 0;
        int sum = 0;
        for (int i = 0; i < monolithLvArr.Length; i++)
            sum += monolithLvArr[i];
        return sum;
    }

    /// <summary>
    /// 비석 전체 노드 레벨 0으로 초기화
    /// </summary>
    public void ResetMonolithLevels()
    {
        if (monolithLvArr == null || monolithLvArr.Length != MonolithTreeData.TOTAL_NODE_CNT)
            monolithLvArr = new int[MonolithTreeData.TOTAL_NODE_CNT];
        for (int i = 0; i < monolithLvArr.Length; i++)
            monolithLvArr[i] = 0;
    }

    /// <summary>
    /// 특정 ID의 유저 유물 데이터 반환
    /// </summary>
    public UserRelicData GetUserRelic(int relicId)
    {
        if (userRelicArr == null || relicId < 0 || relicId >= userRelicArr.Length)
            return null;
        if (userRelicArr[relicId] == null)
            userRelicArr[relicId] = new UserRelicData(0, 0);
        return userRelicArr[relicId];
    }

    /// <summary>
    /// 유물 획득 또는 중복 조각 지급 (최초 획득 시 Lv.1 자동 해금, 신규 획득 여부 반환)
    /// </summary>
    public bool GrantRelic(int relicId, int shardAmount = 1)
    {
        UserRelicData data = GetUserRelic(relicId);
        if (data == null) return false;

        if (!data.IsOwned)
        {
            data.lv = 1;
            data.shardCnt += Mathf.Max(0, shardAmount - 1);
            return true; // NEW 유물 최초 획득
        }

        data.shardCnt += Mathf.Max(1, shardAmount);
        return false;
    }

    /// <summary>
    /// 현재 보유 중인 고유 유물 개수 반환 (0~40)
    /// </summary>
    public int GetOwnedRelicCount()
    {
        if (userRelicArr == null) return 0;
        int cnt = 0;
        for (int i = 0; i < userRelicArr.Length; i++)
            if (userRelicArr[i] != null && userRelicArr[i].IsOwned) cnt++;
        return cnt;
    }

    /// <summary>
    /// 환생 시 회차 데이터만 초기화 (성벽 티어·영웅 등급/카드·메타 재화·타겟팅은 영구 유지)
    /// </summary>
    public void ResetRunDataForRebirth(int startStage = 1)
    {
        stage = Mathf.Max(1, startStage);

        // 성벽 강화 Lv 초기화 (wallTier 및 슬롯 해금 상태는 영구 유지)
        if (userTowerUpgData != null)
        {
            userTowerUpgData.upgradeHpLv = 1;
            userTowerUpgData.upgradeArmorLv = 1;
            userTowerUpgData.upgradeHealLv = 1;
        }

        // 영웅 인게임 스킬 Lv만 초기화 (grade, cardCnt, place, targetMode는 영구 유지)
        if (userCharaDataArr != null)
        {
            for (int i = 0; i < userCharaDataArr.Length; i++)
            {
                if (userCharaDataArr[i] == null || userCharaDataArr[i].skillLvArr == null)
                    continue;
                for (int s = 0; s < userCharaDataArr[i].skillLvArr.Length; s++)
                    userCharaDataArr[i].skillLvArr[s] = (s == 0) ? 1 : 0;
            }
        }
    }
#endregion
}
