using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 操作難易度に応じてエネルギー弾の発射方式を切り替える。
/// EASY: 最も近い敵へ自動照準・自動発射
/// NORMAL: マウス方向へ照準・自動発射（弱い照準補助あり）
/// HARD: マウス方向へ照準・左クリックで発射
/// </summary>
public class PlayerAutoAttack : MonoBehaviour
{
    [Header("Projectile")]
    [SerializeField] private EnergyProjectile projectilePrefab;
    [SerializeField] private Transform muzzlePoint;
    [SerializeField] private float projectileSpeed = 16f;
    [SerializeField] private float projectileLifetime = 1.2f;
    [SerializeField] private float projectileSpawnOffset = 0.8f;

    [Header("Attack Settings")]
    [SerializeField] private float attackRange = 14f;
    [SerializeField] private float attackInterval = 0.8f;
    [SerializeField] private int attackDamage = 1;

    private float nextAttackTime;
    private float initialProjectileSpeed;
    private float initialAttackRange;
    private float initialAttackInterval;
    private int initialAttackDamage;
    private bool branchChosen;
    private bool evolved;

    [Header("Upgrade Levels")]
    [SerializeField] private int damageUpgradeLevel;
    [SerializeField] private int fireRateUpgradeLevel;
    [SerializeField] private int pierceUpgradeLevel;
    [SerializeField] private int multiShotUpgradeLevel;

    private void Awake()
    {
        initialProjectileSpeed = projectileSpeed;
        initialAttackRange = attackRange;
        initialAttackInterval = attackInterval;
        initialAttackDamage = attackDamage;
    }

    public int DamageUpgradeLevel => damageUpgradeLevel;
    public int FireRateUpgradeLevel => fireRateUpgradeLevel;
    public int PierceUpgradeLevel => pierceUpgradeLevel;
    public int MultiShotUpgradeLevel => multiShotUpgradeLevel;

    public int CurrentDamage => attackDamage;
    public float CurrentAttackInterval => attackInterval;
    public float CurrentProjectileSpeed => projectileSpeed;
    public float CurrentAttackRange => attackRange;
    public bool BranchChosen => branchChosen;
    public bool IsEvolved => evolved;
    public int TotalUpgradeLevel => damageUpgradeLevel + fireRateUpgradeLevel + pierceUpgradeLevel + multiShotUpgradeLevel;

    /// <summary>
    /// レベルアップなどから呼び出し、エネルギー弾を強化する。
    /// ダメージ・連射は最大5段階、貫通・弾数は最大3段階。
    /// </summary>
    public bool ApplyUpgrade(EnergyAttackUpgradeType upgradeType)
    {
        switch (upgradeType)
        {
            case EnergyAttackUpgradeType.Damage:
                if (damageUpgradeLevel >= 5) return false;
                attackDamage += 1;
                damageUpgradeLevel++;
                break;

            case EnergyAttackUpgradeType.FireRate:
                if (fireRateUpgradeLevel >= 5) return false;
                attackInterval = Mathf.Max(0.15f, attackInterval * 0.85f);
                fireRateUpgradeLevel++;
                break;

            case EnergyAttackUpgradeType.Pierce:
                if (pierceUpgradeLevel >= 3) return false;
                pierceUpgradeLevel++;
                break;

            case EnergyAttackUpgradeType.MultiShot:
                if (multiShotUpgradeLevel >= 3) return false;
                multiShotUpgradeLevel++;
                break;

            default:
                return false;
        }

        return true;
    }

    public void ResetUpgrades()
    {
        projectileSpeed = initialProjectileSpeed;
        attackRange = initialAttackRange;
        attackInterval = initialAttackInterval;
        attackDamage = initialAttackDamage;
        damageUpgradeLevel = 0;
        fireRateUpgradeLevel = 0;
        pierceUpgradeLevel = 0;
        multiShotUpgradeLevel = 0;
        branchChosen = false;
        evolved = false;
        nextAttackTime = 0f;
    }

    public bool ApplyBranchUpgrade(bool rapidFire)
    {
        if (branchChosen) return false;
        if (rapidFire) attackInterval = Mathf.Max(0.12f, attackInterval * 0.72f);
        else { attackDamage += 3; projectileSpeed = Mathf.Min(45f, projectileSpeed * 1.1f); }
        branchChosen = true;
        return true;
    }

    public bool ApplyEvolution()
    {
        if (!branchChosen || evolved) return false;
        attackDamage += 3;
        projectileSpeed = Mathf.Min(50f, projectileSpeed * 1.25f);
        attackInterval = Mathf.Max(0.1f, attackInterval * 0.85f);
        evolved = true;
        return true;
    }

    public void ApplyPlasmaFusionBonus()
    {
        if (!evolved) return;
        attackDamage += 4;
        attackInterval = Mathf.Max(0.08f, attackInterval * 0.9f);
    }

    private void Update()
    {
        // レベルアップ選択中など時間が止まっている間は発射しない（HARDでボタン操作の左クリックが弾になるのを防ぐ）。
        if (Time.timeScale <= 0f)
        {
            return;
        }

        GameSettings.OperationDifficulty mode = GameSettings.Instance != null
            ? GameSettings.Instance.OperationMode
            : GameSettings.OperationDifficulty.Normal;

        if (mode == GameSettings.OperationDifficulty.Hard)
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            {
                return;
            }
        }

        if (Time.time < nextAttackTime)
        {
            return;
        }

        Vector3 attackDirection;

        if (mode == GameSettings.OperationDifficulty.Easy)
        {
            EnemyHealth target = FindNearestEnemy();
            if (target == null)
            {
                return;
            }

            attackDirection = GetDirectionTo(target.transform.position);
        }
        else
        {
            attackDirection = GetMouseAimDirection();

            // NORMAL/HARDは照準方向に敵がいれば、少しだけ敵側へ補正する。
            EnemyHealth assistedTarget = FindAimedEnemy(attackDirection);
            if (assistedTarget != null)
            {
                attackDirection = GetDirectionTo(assistedTarget.transform.position);
            }
        }

        if (attackDirection.sqrMagnitude < 0.001f)
        {
            return;
        }

        FireProjectile(attackDirection);
        nextAttackTime = Time.time + attackInterval;
    }

    private void FireProjectile(Vector3 direction)
    {
        // 弾数強化の分だけ、扇状に同時発射する。
        int shots = 1 + multiShotUpgradeLevel;
        const float spreadStep = 9f;
        float startAngle = -spreadStep * (shots - 1) * 0.5f;

        for (int i = 0; i < shots; i++)
        {
            Vector3 shotDirection = Quaternion.AngleAxis(startAngle + spreadStep * i, Vector3.up) * direction;
            SpawnProjectile(shotDirection, pierceUpgradeLevel);
        }

        SoundManager.Play(SoundManager.Effect.PlayerShoot);
    }

    private void SpawnProjectile(Vector3 direction, int pierce)
    {
        Vector3 spawnPosition;

        if (muzzlePoint != null)
        {
            spawnPosition = muzzlePoint.position;
        }
        else
        {
            spawnPosition = transform.position + Vector3.up * 0.7f + direction * projectileSpawnOffset;
        }

        EnergyProjectile projectile;

        if (projectilePrefab != null)
        {
            projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.LookRotation(direction));
        }
        else
        {
            // Prefab未設定でも動作確認できるよう、青い球体をその場で生成する。
            GameObject projectileObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectileObject.name = "EnergyProjectile_Runtime";
            projectileObject.transform.position = spawnPosition;
            projectileObject.transform.localScale = Vector3.one * 0.35f;

            Renderer projectileRenderer = projectileObject.GetComponent<Renderer>();
            Material sharedMaterial = GetProjectileMaterial();
            if (projectileRenderer != null && sharedMaterial != null)
            {
                projectileRenderer.sharedMaterial = sharedMaterial;
            }

            SphereCollider sphereCollider = projectileObject.GetComponent<SphereCollider>();
            sphereCollider.isTrigger = true;
            projectileObject.AddComponent<Rigidbody>();
            projectile = projectileObject.AddComponent<EnergyProjectile>();
        }

        // 自分自身に弾が当たらないようにする。
        Collider[] playerColliders = GetComponentsInChildren<Collider>();
        Collider[] projectileColliders = projectile.GetComponents<Collider>();

        foreach (Collider playerCollider in playerColliders)
        {
            foreach (Collider projectileCollider in projectileColliders)
            {
                Physics.IgnoreCollision(playerCollider, projectileCollider);
            }
        }

        projectile.Initialize(direction, projectileSpeed, attackDamage, projectileLifetime);
        projectile.SetPierce(pierce);
    }

    // 発射のたびにMaterialを作らず、1つを使い回す。
    private static Material projectileMaterial;

    private static Material GetProjectileMaterial()
    {
        if (projectileMaterial != null) return projectileMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return null;

        projectileMaterial = new Material(shader);
        projectileMaterial.color = new Color(0.1f, 0.65f, 1f);

        if (projectileMaterial.HasProperty("_EmissionColor"))
        {
            projectileMaterial.EnableKeyword("_EMISSION");
            projectileMaterial.SetColor("_EmissionColor", new Color(0.05f, 0.35f, 1f) * 2f);
        }

        return projectileMaterial;
    }

    private Vector3 GetDirectionTo(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;
        return direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
    }

    private EnemyHealth FindNearestEnemy()
    {
        List<EnemyHealth> enemies = EnemyHealth.ActiveEnemies;
        EnemyHealth nearestEnemy = null;
        float nearestDistanceSqr = attackRange * attackRange;

        foreach (EnemyHealth enemy in enemies)
        {
            if (enemy == null || !enemy.IsAlive)
            {
                continue;
            }

            Vector3 offset = enemy.transform.position - transform.position;
            offset.y = 0f;
            float distanceSqr = offset.sqrMagnitude;

            if (distanceSqr <= nearestDistanceSqr)
            {
                nearestDistanceSqr = distanceSqr;
                nearestEnemy = enemy;
            }
        }

        return nearestEnemy;
    }

    private EnemyHealth FindAimedEnemy(Vector3 aimDirection)
    {
        if (aimDirection.sqrMagnitude < 0.001f)
        {
            return null;
        }

        float assistAngle = GameSettings.Instance != null
            ? GameSettings.Instance.AimAssistAngle
            : 14f;

        float minimumDot = Mathf.Cos(assistAngle * Mathf.Deg2Rad);
        float nearestDistanceSqr = attackRange * attackRange;
        EnemyHealth nearestEnemy = null;

        List<EnemyHealth> enemies = EnemyHealth.ActiveEnemies;

        foreach (EnemyHealth enemy in enemies)
        {
            if (enemy == null || !enemy.IsAlive)
            {
                continue;
            }

            Vector3 offset = enemy.transform.position - transform.position;
            offset.y = 0f;

            float distanceSqr = offset.sqrMagnitude;
            if (distanceSqr > nearestDistanceSqr || distanceSqr < 0.001f)
            {
                continue;
            }

            float dot = Vector3.Dot(aimDirection, offset.normalized);
            if (dot >= minimumDot && distanceSqr < nearestDistanceSqr)
            {
                nearestDistanceSqr = distanceSqr;
                nearestEnemy = enemy;
            }
        }

        return nearestEnemy;
    }

    private Vector3 GetMouseAimDirection()
    {
        if (Mouse.current == null || Camera.main == null)
        {
            return transform.forward;
        }

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePosition);
        Plane aimPlane = new Plane(Vector3.up, transform.position);

        if (!aimPlane.Raycast(ray, out float enter))
        {
            return transform.forward;
        }

        Vector3 aimPoint = ray.GetPoint(enter);
        Vector3 direction = aimPoint - transform.position;
        direction.y = 0f;

        return direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (muzzlePoint != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawSphere(muzzlePoint.position, 0.12f);
        }
    }
}
