using UnityEngine;
using static Config;
using System;

/// <summary>
/// 사거리 내 적 탐색 및 타겟팅 우선순위(가까운적 / 보스우선 / 일반우선) 처리
/// </summary>
public class TargetFinder : MonoBehaviour
{
    const float PRIORITY_RECHECK_INTERVAL = 0.4f; // 보스우선 모드 즉시 전환 감지 주기(초)

    [Header("Search Settings")]
    public float radius;
    public TARGET_MODE targetMode = TARGET_MODE.NEAREST;
    public Enemy CurrentTarget;
    public Action OnTargetChanged; // 타겟이 바뀌었을때 호출되는 이벤트 액션

    private float recheckTimer = 0f;

    void Awake()
    {
        OnTargetChanged = () => {};
    }

    void Update()
    {
        bool needFind = IsNeedToFindTarget(CurrentTarget);

        // 보스우선 모드일 때 일반 몹을 치는 중이라도 보스/엘리트 진입 시 0.4초 주기로 즉시 전환
        if (!needFind && targetMode == TARGET_MODE.BOSS_FIRST && CurrentTarget.Type != ENEMY_TYPE.BOSS)
        {
            recheckTimer += Time.deltaTime;
            if (recheckTimer >= PRIORITY_RECHECK_INTERVAL)
            {
                recheckTimer = 0f;
                needFind = true;
            }
        }

        if (needFind)
        {
            Enemy newTarget = FindBestTarget();

            if (newTarget != CurrentTarget && newTarget != null)
                OnTargetChanged?.Invoke();

            CurrentTarget = newTarget;
        }
    }

#region FUNC
    /// <summary>
    /// 타겟팅 우선순위 모드 변경 및 즉시 재탐색 예약
    /// </summary>
    public void SetTargetMode(TARGET_MODE mode)
    {
        targetMode = mode;
        recheckTimer = PRIORITY_RECHECK_INTERVAL;
        CurrentTarget = null;
    }

    /// <summary>
    /// 현재 타겟을 새로 찾아야 하는지 판정 (없음 / 사망 / 사거리 이탈)
    /// </summary>
    private bool IsNeedToFindTarget(Enemy enemy)
    {
        return enemy == null
            || enemy.State == Enemy.STATE.DEAD
            || !IsInRange(enemy);
    }

    /// <summary>
    /// 현재 targetMode 규칙에 따라 사거리 내 최우선 적 탐색
    /// </summary>
    private Enemy FindBestTarget()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            radius,
            Layer.ENEMY
        );

        Enemy best = null;
        int bestPriority = int.MinValue;
        float bestSqrDist = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            Enemy enemy = hit.GetComponent<Enemy>();
            if (IsNeedToFindTarget(enemy))
                continue;

            int priority = GetEnemyPriority(enemy.Type);
            float sqrDist = ((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude;

            // 우선순위가 높거나, 같은 우선순위면 더 가까운 적 선택
            if (priority > bestPriority || (priority == bestPriority && sqrDist < bestSqrDist))
            {
                bestPriority = priority;
                bestSqrDist = sqrDist;
                best = enemy;
            }
        }

        return best;
    }

    /// <summary>
    /// 현재 타겟팅 모드에 따른 적 타입별 우선순위 점수 반환
    /// </summary>
    private int GetEnemyPriority(ENEMY_TYPE enemyType)
    {
        switch (targetMode)
        {
            case TARGET_MODE.BOSS_FIRST:
                if (enemyType == ENEMY_TYPE.BOSS)  return 3;
                if (enemyType == ENEMY_TYPE.ELITE) return 2;
                return 1;

            case TARGET_MODE.NORMAL_FIRST:
                if (enemyType == ENEMY_TYPE.NORMAL) return 3;
                if (enemyType == ENEMY_TYPE.ELITE)  return 2;
                return 1;

            default: // NEAREST (타입 구분 없이 거리순)
                return 0;
        }
    }

    /// <summary>
    /// 적이 사거리 안에 있는지 확인
    /// </summary>
    private bool IsInRange(Enemy enemy)
    {
        float sqrDist = ((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude;
        return sqrDist <= radius * radius;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
#endregion
}
