using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// プレイヤー・通常敵・ボスの仮ビジュアルをランタイム生成する。
/// 後から3Dモデルへ差し替えやすいよう、当たり判定を持つルートとは分離している。
/// </summary>
public class NeonCharacterVisuals : MonoBehaviour
{
    // Shader.Findは遅いため、敵の生成ごとに呼ばず1回だけ検索する。
    private static Shader cachedShader;

    private readonly List<Material> ownedMaterials = new List<Material>();
    private Transform visualRoot;
    private NeonCharacterAnimator motion;

    // 当たり判定カプセル（高さ2）の底の位置。3Dモデルの足元をここに合わせる。
    private const float GroundY = -1f;

    /// <summary>Resources/Models に3Dモデルがあれば、それを表示に使う（docs/MODELS.md）。</summary>
    private bool TryUseModel(string modelName, float height)
    {
        return ModelLibrary.TryAttach(visualRoot, modelName, height, GroundY);
    }

    public void BuildPlayer()
    {
        if (visualRoot != null) return;
        CreateRoot();
        HideRootRenderers();
        if (TryUseModel("Player", 2.0f)) return;

        Material armor = MakeMaterial(new Color(0.055f, 0.10f, 0.18f), new Color(0.02f, 0.28f, 0.48f), 0.8f);
        Material bright = MakeMaterial(new Color(0.12f, 0.78f, 1f), new Color(0.05f, 0.65f, 1f), 3.2f);
        Material dark = MakeMaterial(new Color(0.018f, 0.035f, 0.07f), Color.black, 0f);
        Material visor = MakeMaterial(new Color(0.3f, 0.95f, 1f), new Color(0.1f, 0.8f, 1f), 4f);

        Part(PrimitiveType.Capsule, "ArmoredBody", new Vector3(0f, 0.05f, 0f), new Vector3(0.72f, 0.92f, 0.48f), armor);
        Part(PrimitiveType.Sphere, "EnergyCore", new Vector3(0f, 0.18f, 0.255f), new Vector3(0.28f, 0.3f, 0.12f), bright);
        Part(PrimitiveType.Sphere, "Helmet", new Vector3(0f, 0.88f, 0.02f), new Vector3(0.48f, 0.48f, 0.43f), dark);
        Part(PrimitiveType.Cube, "Visor", new Vector3(0f, 0.91f, 0.225f), new Vector3(0.34f, 0.095f, 0.045f), visor);
        Part(PrimitiveType.Cube, "LeftShoulder", new Vector3(-0.48f, 0.42f, 0f), new Vector3(0.32f, 0.34f, 0.42f), armor);
        Part(PrimitiveType.Cube, "RightShoulder", new Vector3(0.48f, 0.42f, 0f), new Vector3(0.32f, 0.34f, 0.42f), armor);
        Part(PrimitiveType.Cube, "LeftArmGlow", new Vector3(-0.49f, 0.25f, 0.19f), new Vector3(0.07f, 0.32f, 0.055f), bright);
        Part(PrimitiveType.Cube, "RightArmGlow", new Vector3(0.49f, 0.25f, 0.19f), new Vector3(0.07f, 0.32f, 0.055f), bright);
        Part(PrimitiveType.Cube, "ChestPlate", new Vector3(0f, 0.48f, 0.245f), new Vector3(0.43f, 0.28f, 0.09f), dark);
        Part(PrimitiveType.Cube, "ChestLine", new Vector3(0f, 0.49f, 0.298f), new Vector3(0.28f, 0.035f, 0.025f), bright);
    }

    public void BuildEnemy()
    {
        if (visualRoot != null) return;
        CreateRoot();
        HideRootRenderers();
        if (TryUseModel("Enemy_Grunt", 1.8f)) return;

        Material shell = MakeMaterial(new Color(0.16f, 0.035f, 0.20f), new Color(0.35f, 0.015f, 0.5f), 0.9f);
        Material core = MakeMaterial(new Color(1f, 0.12f, 0.28f), new Color(1f, 0.015f, 0.08f), 3f);
        Material dark = MakeMaterial(new Color(0.035f, 0.025f, 0.07f), Color.black, 0f);

        Part(PrimitiveType.Sphere, "EnemyShell", new Vector3(0f, 0f, 0f), new Vector3(0.82f, 0.9f, 0.78f), shell);
        Part(PrimitiveType.Sphere, "EnemyCore", new Vector3(0f, 0.04f, 0.39f), new Vector3(0.3f, 0.3f, 0.16f), core);
        Part(PrimitiveType.Cube, "EnemyFront", new Vector3(0f, 0.28f, 0.36f), new Vector3(0.52f, 0.12f, 0.18f), dark);
        Part(PrimitiveType.Cylinder, "LeftHorn", new Vector3(-0.28f, 0.48f, 0f), new Vector3(0.22f, 0.42f, 0.22f), shell);
        Part(PrimitiveType.Cylinder, "RightHorn", new Vector3(0.28f, 0.48f, 0f), new Vector3(0.22f, 0.42f, 0.22f), shell);
    }

    /// <summary>敵の種類に合わせたモデルを作る。</summary>
    public void BuildEnemy(EnemyType type)
    {
        switch (type)
        {
            case EnemyType.Runner: BuildRunner(); break;
            case EnemyType.Shooter: BuildShooter(); break;
            case EnemyType.Brute: BuildBrute(); break;
            default: BuildEnemy(); break;
        }
    }

    // ランナー：細長い緑色の体と、後ろに流れるヒレ。
    private void BuildRunner()
    {
        if (visualRoot != null) return;
        CreateRoot();
        HideRootRenderers();
        motion.Configure(0.05f, 16f);
        if (TryUseModel("Enemy_Runner", 1.8f)) return;

        Material shell = MakeMaterial(new Color(0.02f, 0.2f, 0.16f), new Color(0.0f, 0.8f, 0.55f), 1.2f);
        Material core = MakeMaterial(new Color(0.6f, 1f, 0.3f), new Color(0.4f, 1f, 0.1f), 3.5f);

        Part(PrimitiveType.Sphere, "RunnerBody", Vector3.zero, new Vector3(0.55f, 0.6f, 1.0f), shell);
        Part(PrimitiveType.Sphere, "RunnerCore", new Vector3(0f, 0.05f, 0.45f), new Vector3(0.25f, 0.25f, 0.14f), core);
        Part(PrimitiveType.Cube, "RunnerFinL", new Vector3(-0.3f, 0.12f, -0.4f), new Vector3(0.08f, 0.4f, 0.5f), core);
        Part(PrimitiveType.Cube, "RunnerFinR", new Vector3(0.3f, 0.12f, -0.4f), new Vector3(0.08f, 0.4f, 0.5f), core);
    }

    // シューター：琥珀色の体と、前に突き出た砲身。
    private void BuildShooter()
    {
        if (visualRoot != null) return;
        CreateRoot();
        HideRootRenderers();
        motion.Configure(0.14f, 4f);
        if (TryUseModel("Enemy_Shooter", 1.8f)) return;

        Material shell = MakeMaterial(new Color(0.22f, 0.12f, 0.02f), new Color(0.9f, 0.45f, 0.02f), 1.0f);
        Material core = MakeMaterial(new Color(1f, 0.8f, 0.2f), new Color(1f, 0.6f, 0.05f), 3.5f);
        Material dark = MakeMaterial(new Color(0.035f, 0.025f, 0.07f), Color.black, 0f);

        Part(PrimitiveType.Sphere, "ShooterBody", Vector3.zero, new Vector3(0.8f, 0.8f, 0.8f), shell);
        GameObject barrel = Part(PrimitiveType.Cylinder, "ShooterBarrel", new Vector3(0f, 0.05f, 0.5f), new Vector3(0.22f, 0.35f, 0.22f), dark);
        barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(PrimitiveType.Sphere, "ShooterCore", new Vector3(0f, 0.05f, 0.88f), new Vector3(0.2f, 0.2f, 0.2f), core);
        Part(PrimitiveType.Cube, "ShooterRing", new Vector3(0f, 0.4f, 0f), new Vector3(0.7f, 0.08f, 0.7f), core);
    }

    // ブルート：大きく重そうな赤橙の体と、肩のトゲ。
    private void BuildBrute()
    {
        if (visualRoot != null) return;
        CreateRoot();
        HideRootRenderers();
        motion.Configure(0.03f, 6f);
        if (TryUseModel("Enemy_Brute", 1.8f)) return;

        Material shell = MakeMaterial(new Color(0.22f, 0.04f, 0.02f), new Color(0.9f, 0.15f, 0.02f), 1.3f);
        Material core = MakeMaterial(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.35f, 0.02f), 3.5f);
        Material dark = MakeMaterial(new Color(0.05f, 0.02f, 0.02f), Color.black, 0f);

        Part(PrimitiveType.Sphere, "BruteBody", Vector3.zero, new Vector3(1.0f, 1.0f, 0.95f), shell);
        Part(PrimitiveType.Sphere, "BruteCore", new Vector3(0f, 0.05f, 0.47f), new Vector3(0.38f, 0.38f, 0.2f), core);
        Part(PrimitiveType.Cube, "BruteBrow", new Vector3(0f, 0.32f, 0.44f), new Vector3(0.7f, 0.14f, 0.22f), dark);
        Part(PrimitiveType.Cylinder, "BruteSpikeL", new Vector3(-0.5f, 0.45f, 0f), new Vector3(0.22f, 0.4f, 0.22f), core);
        Part(PrimitiveType.Cylinder, "BruteSpikeR", new Vector3(0.5f, 0.45f, 0f), new Vector3(0.22f, 0.4f, 0.22f), core);
    }

    public void BuildBoss()
    {
        if (visualRoot != null) return;
        CreateRoot();
        HideRootRenderers();
        if (TryUseModel("Boss", 2.6f)) return;

        Material shell = MakeMaterial(new Color(0.10f, 0.035f, 0.22f), new Color(0.42f, 0.04f, 0.9f), 1.8f);
        Material core = MakeMaterial(new Color(0.2f, 0.9f, 1f), new Color(0.1f, 0.7f, 1f), 4f);
        Material trim = MakeMaterial(new Color(0.9f, 0.12f, 0.65f), new Color(0.8f, 0.02f, 0.5f), 2.5f);

        Part(PrimitiveType.Sphere, "BossCore", new Vector3(0f, 0.05f, 0.35f), new Vector3(0.72f, 0.72f, 0.25f), core);
        Part(PrimitiveType.Cube, "BossChest", new Vector3(0f, 0.25f, 0.2f), new Vector3(1.25f, 0.65f, 0.42f), shell);
        Part(PrimitiveType.Sphere, "BossShoulderL", new Vector3(-0.78f, 0.35f, 0f), new Vector3(0.62f, 0.62f, 0.62f), trim);
        Part(PrimitiveType.Sphere, "BossShoulderR", new Vector3(0.78f, 0.35f, 0f), new Vector3(0.62f, 0.62f, 0.62f), trim);
        Part(PrimitiveType.Sphere, "BossHead", new Vector3(0f, 0.9f, 0f), new Vector3(0.72f, 0.65f, 0.65f), shell);
        Part(PrimitiveType.Cube, "BossVisor", new Vector3(0f, 0.93f, 0.32f), new Vector3(0.48f, 0.12f, 0.06f), core);
    }

    private void CreateRoot()
    {
        GameObject root = new GameObject("NeonVisualRoot");
        visualRoot = root.transform;
        visualRoot.SetParent(transform, false);
        motion = root.AddComponent<NeonCharacterAnimator>();
    }

    private void HideRootRenderers()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer renderer in renderers)
        {
            if (renderer.transform != visualRoot) renderer.enabled = false;
        }
    }

    private GameObject Part(PrimitiveType type, string partName, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(visualRoot, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;

        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        return part;
    }

    private Material MakeMaterial(Color baseColor, Color emission, float intensity)
    {
        if (cachedShader == null)
        {
            cachedShader = Shader.Find("Universal Render Pipeline/Lit");
            if (cachedShader == null) cachedShader = Shader.Find("Standard");
            if (cachedShader == null) cachedShader = Shader.Find("Sprites/Default");
        }

        Material material = new Material(cachedShader);
        material.color = baseColor;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", baseColor);
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission * intensity);
        }
        ownedMaterials.Add(material);
        return material;
    }

    private void OnDestroy()
    {
        foreach (Material material in ownedMaterials)
        {
            if (material == null) continue;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
        ownedMaterials.Clear();
    }
}
