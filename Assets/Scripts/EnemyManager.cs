using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.U2D.Animation;

public class EnemyManager : MonoBehaviour
{
    // 오브젝트 풀링
    public Transform enemyGroupTf;
    IObjectPool<Enemy> pool;    public IObjectPool<Enemy> Pool { get => pool; }

    const int MAX_ENEMY_CNT = 99;            // 필드 최대 몬스터 수 (초과 시 게임오버)

    [SerializeField] float span = 1f;        // 일반 몬스터 소환주기
    [SerializeField] float time;
    [SerializeField] float spawnMargin = 1f; // 카메라 화면 경계 기준 스폰 여백 (양수: 화면 밖)
    [SerializeField] Enemy enemyPref;        // 몬스터 프리팹

    [SerializeField] int killCnt;   public int KillCnt
    {
        get => killCnt;
        set {
            killCnt = value;
            UI._.killCntTxt.text = $"{value}킬";
        }
    }
    [SerializeField] int enemyCnt;   public int EnemyCnt
    {
        get => enemyCnt;
        set {
            enemyCnt = value;
            UI._.EnemyCntTxt.text = $" : {value}";

            // 몬스터 99마리 초과 시 게임오버
            if (enemyCnt > MAX_ENEMY_CNT && GM._.tower.State != Tower.STATE.DEAD)
            {
                Debug.Log($"몬스터 {MAX_ENEMY_CNT}마리 초과 → 게임오버!");
                GM._.tower.OnGameOver();
            }
        }
    }

    StageManager stm;
    Enemy curBoss; // 현재 보스전 중인 보스 참조

    void Awake()
    {
        pool = new ObjectPool<Enemy>(Create, OnGet, OnRelease, OnDelete, maxSize: 100);
    }

    void Start()
    {
        stm = GM._.stm;
        time = span;

        KillCnt = 0;
        EnemyCnt = 0;
    }

    void Update()
    {
        if (GM._.tower.State == Tower.STATE.DEAD)
            return;

        // 보스전 중에는 일반 잡몹 스폰 중지
        if (!stm.CanSpawnNormalMonster)
            return;

        time += Time.deltaTime;

        // 일반 몬스터 소환
        if (time > span)
        {
            time = 0f;
            SpawnNormal();
        }
    }

#region OBJECT POOL
    Enemy Create() => Instantiate(enemyPref, enemyGroupTf);

    void OnGet(Enemy enemy)
    {
        enemy.gameObject.SetActive(true);
    }
ㅣ
    void OnRelease(Enemy enemy)
    {
        enemy.gameObject.SetActive(false);
    }

    void OnDelete(Enemy enemy)
    {
        if (enemy != null)
            Destroy(enemy.gameObject);
    }
#endregion

#region SPAWN
    /// <summary>
    /// 공통 적 생성 (moveSpeed는 Init 전에 적용해 originMoveSpeed가 정상 저장되도록 함)
    /// </summary>
    private Enemy SpawnEnemy(int maxHp, int dmg, int coin, float moveSpeed, float scale, SpriteLibraryAsset[] sprLibAstArr)
    {
        Enemy enemy = pool.Get();
        enemy.transform.position = GetRandomRectPosition();
        enemy.transform.localScale = Vector3.one * scale;
        enemy.moveSpeed = moveSpeed;
        enemy.SetSprLibAst(sprLibAstArr);
        enemy.Init(maxHp, dmg, coin);

        EnemyCnt++;
        return enemy;
    }

    /// <summary>
    /// 일반 몬스터 소환
    /// </summary>
    private void SpawnNormal()
    {
        EnemyStat normal = GM._.stm.Normal;
        Enemy enemy = SpawnEnemy(normal.hp, normal.dmg, normal.coin, moveSpeed: 1f, scale: 1f, GM._.stm.stage1_MonsterSprLibAstArr);
        enemy.OnDeadEvent = (e) => pool.Release(e);
    }

    /// <summary>
    /// 엘리트 몬스터 소환 (StageManager 2, 4, 6, 8웨이브 진입 시 호출)
    /// </summary>
    public void SpawnElite()
    {
        Debug.Log("엘리트 몬스터 소환");
        EnemyStat elite = GM._.stm.Elite;
        Enemy enemy = SpawnEnemy(elite.hp, elite.dmg, elite.coin, moveSpeed: 0.5f, scale: 3f, GM._.stm.stage1_BossSprLibAstArr);
        enemy.OnDeadEvent = (e) => pool.Release(e);
    }

    /// <summary>
    /// 보스 몬스터 소환 (StageManager 보스전 시작 시 호출)
    /// </summary>
    public void SpawnBoss()
    {
        Debug.Log("보스 몬스터 소환");
        EnemyStat boss = GM._.stm.Boss;
        curBoss = SpawnEnemy(boss.hp, boss.dmg, boss.coin, moveSpeed: 0.4f, scale: 4f, GM._.stm.stage1_BossSprLibAstArr);
        curBoss.OnDeadEvent = (e) =>
        {
            if (curBoss == e)
                curBoss = null;

            pool.Release(e);
            GM._.stm.OnBossClear(); // 보스 격파 → 다음 스테이지(예: 2-1)로 이동
        };
    }

    /// <summary>
    /// 보스전 시간 초과 시 보스 오브젝트 정리
    /// </summary>
    public void ClearBoss()
    {
        if (curBoss == null)
            return;

        Enemy bossToClear = curBoss;
        curBoss = null;

        if (bossToClear.IsAlive)
        {
            EnemyCnt = Mathf.Max(0, EnemyCnt - 1);
            bossToClear.OnDeadEvent = null;
            pool.Release(bossToClear);
        }
    }
#endregion

#region FUNC
    /// <summary>
    /// 현재 필드의 모든 적 리스트 반환
    /// </summary>
    public List<Enemy> GetAllEnemies()
    {
        List<Enemy> enemyList = new List<Enemy>();

        for (int i = enemyGroupTf.childCount - 1; i >= 0; i--)
        {
            Transform child = enemyGroupTf.GetChild(i);
            Enemy enemy = child.GetComponent<Enemy>();

            if (enemy != null && enemy.IsAlive)
            {
                enemyList.Add(enemy);
            }
        }
        return enemyList;
    }

    /// <summary>
    /// 필드 모든 적 풀 회수
    /// </summary>
    public void ClearAllEnemies()
    {
        curBoss = null;

        for (int i = enemyGroupTf.childCount - 1; i >= 0; i--)
        {
            Transform child = enemyGroupTf.GetChild(i);

            // 비활성화된 경우에는 패스
            if (!child.gameObject.activeSelf)
                continue;

            // 적 객체 초기화 및 회수
            Enemy enemy = child.GetComponent<Enemy>();
            enemy.StopAllCoroutines();
            enemy.CancelInvoke();
            enemy.OnDeadEvent = null;
            pool.Release(enemy);
        }

        EnemyCnt = 0;
        time = span;
    }

    /// <summary>
    /// 카메라 참조 변수 세팅
    /// </summary>
    private bool TryGetSpawnRect(out Vector3 center, out float halfW, out float halfH)
    {
        // 카메라 컴포넌트 확인 예외처리
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic)
        {
            center = Vector3.zero;
            halfW = 0f;
            halfH = 0f;
            return false;
        }

        halfH = Mathf.Max(0f, cam.orthographicSize + spawnMargin);
        halfW = Mathf.Max(0f, cam.orthographicSize * cam.aspect + spawnMargin);
        center = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        return true;
    }

    /// <summary>
    /// 현재 카메라 화면 기준 스폰 영역의 랜덤 좌표 반환
    /// </summary>
    private Vector3 GetRandomRectPosition()
    {
        Vector3 center;
        float halfW, halfH;

        if (!TryGetSpawnRect(out center, out halfW, out halfH))
            return Vector3.zero;

        float width = halfW * 2f;
        float height = halfH * 2f;
        float rectOutline = (width + height) * 2f; // 사각형 둘레 길이 (네 변을 쭉 펼쳐서 직선으로 만든다는 개념)
        float t = Random.Range(0f, rectOutline);

        float x, y;
        if (t < width)
        {
            // 상단 변 (좌 -> 우)
            x = -halfW + t;
            y = halfH;
        }
        else if (t < width + height)
        {
            // 우측 변 (상 -> 하)
            x = halfW;
            y = halfH - (t - width);
        }
        else if (t < width * 2f + height)
        {
            // 하단 변 (우 -> 좌)
            x = halfW - (t - width - height);
            y = -halfH;
        }
        else
        {
            // 좌측 변 (하 -> 상)
            x = -halfW;
            y = -halfH + (t - width * 2f - height);
        }

        return center + new Vector3(x, y, 0f);
    }
#endregion

#region GIZMOS
    private void OnDrawGizmosSelected()
    {
        Vector3 center;
        float halfW, halfH;

        if (!TryGetSpawnRect(out center, out halfW, out halfH))
            return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(center, new Vector3(halfW * 2f, halfH * 2f, 0f));
    }
#endregion
}
