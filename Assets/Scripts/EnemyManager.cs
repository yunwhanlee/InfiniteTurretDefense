using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.U2D.Animation;

public class EnemyManager : MonoBehaviour
{
    // 오브젝트 풀링
    public Transform enemyGroupTf;
    IObjectPool<Enemy> pool;    public IObjectPool<Enemy> Pool { get => pool; }

    const int MAX_ENEMY_CNT = 99;           // 필드 최대 몬스터 수 (초과 시 게임오버)

    [SerializeField] float span = 1f;       // 일반 몬스터 소환주기
    [SerializeField] float time;
    [SerializeField] float spawnRadius;     // 몬스터 생성 원 크기
    [SerializeField] Enemy enemyPref;       // 몬스터 프리팹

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

    void OnRelease(Enemy enemy)
    {
        enemy.gameObject.SetActive(false);
    }

    void OnDelete(Enemy enemy)
    {
        if (enemy != null)
            Destroy(enemy.gameObject);
    }

    /// <summary>
    /// 공통 적 생성 (moveSpeed는 Init 전에 적용해 originMoveSpeed가 정상 저장되도록 함)
    /// </summary>
    public Enemy SpawnEnemy(int maxHp, int dmg, int coin, float moveSpeed, float scale, SpriteLibraryAsset[] sprLibAstArr)
    {
        Enemy enemy = pool.Get();
        enemy.transform.position = GetRandomCirclePosition(spawnRadius);
        enemy.transform.localScale = Vector3.one * scale;
        enemy.moveSpeed = moveSpeed;
        enemy.SetSprLibAst(sprLibAstArr);
        enemy.Init(maxHp, dmg, coin);

        EnemyCnt++;
        return enemy;
    }
#endregion

#region SPAWN
    /// <summary> 일반 몬스터 소환 </summary>
    void SpawnNormal()
    {
        var curStm = GM._.stm;
        EnemyStat normal = curStm.Normal;
        Enemy enemy = SpawnEnemy(normal.hp, normal.dmg, normal.coin, moveSpeed: 1f, scale: 1f, curStm.stage1_MonsterSprLibAstArr);
        enemy.OnDeadEvent = (e) => pool.Release(e);
    }

    /// <summary> 엘리트 몬스터 소환 (StageManager 2, 4, 6, 8웨이브 진입 시 호출) </summary>
    public void SpawnElite()
    {
        Debug.Log("엘리트 몬스터 소환");
        var curStm = GM._.stm;
        EnemyStat elite = curStm.Elite;
        Enemy enemy = SpawnEnemy(elite.hp, elite.dmg, elite.coin, moveSpeed: 0.5f, scale: 3f, curStm.stage1_BossSprLibAstArr);
        enemy.OnDeadEvent = (e) => pool.Release(e);
    }

    /// <summary> 보스 몬스터 소환 (StageManager 보스전 시작 시 호출) </summary>
    public void SpawnBoss()
    {
        Debug.Log("보스 몬스터 소환");
        var curStm = GM._.stm;
        EnemyStat boss = curStm.Boss;
        curBoss = SpawnEnemy(boss.hp, boss.dmg, boss.coin, moveSpeed: 0.4f, scale: 4f, curStm.stage1_BossSprLibAstArr);
        curBoss.OnDeadEvent = (e) =>
        {
            if (curBoss == e)
                curBoss = null;

            pool.Release(e);
            GM._.stm.OnBossClear(); // 보스 격파 → 다음 스테이지(예: 2-1)로 이동
        };
    }

    /// <summary> 보스전 시간 초과 시 보스 오브젝트 정리 </summary>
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
    
    Vector3 GetRandomCirclePosition(float radius)
    {
        float angle = Random.Range(0f, 360f);
        float rad = angle * Mathf.Deg2Rad;

        Vector3 dir = new Vector3(
            Mathf.Cos(rad),
            Mathf.Sin(rad),
            0
        );

        return Vector3.zero + dir * radius;
    }
#endregion

#region GIZMOS
    void OnDrawGizmosSelected()
    {
        const int SEGMENTS = 64;
        Gizmos.color = Color.green;
        Vector2 prev = new Vector2(spawnRadius, 0f);

        for (int i = 1; i <= SEGMENTS; i++)
        {
            float angle = (360f / SEGMENTS) * i;
            float rad = angle * Mathf.Deg2Rad;

            Vector2 next = new Vector2(
                Mathf.Cos(rad) * spawnRadius,
                Mathf.Sin(rad) * spawnRadius
            );

            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
#endregion
}
