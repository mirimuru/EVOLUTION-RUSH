using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// NEON ARENAの床・発光リング・外周ライトを自動生成する。
/// シーンファイルを編集せず、プレイ開始時に表示用オブジェクトだけを追加する。
/// </summary>
public class NeonArenaVisuals : MonoBehaviour
{
    [SerializeField] private float arenaRadius = 24f;
    [SerializeField] private int ringSegments = 96;

    private readonly List<Material> materials = new List<Material>();
    private readonly List<Renderer> pulseRenderers = new List<Renderer>();
    private float pulseTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateForScene()
    {
        if (FindFirstObjectByType<NeonArenaVisuals>() != null) return;
        new GameObject("NEON ARENA VISUALS").AddComponent<NeonArenaVisuals>();
    }

    private void Awake()
    {
        BuildArena();
    }

    private void Update()
    {
        GameSessionManager session = GameSessionManager.Instance;
        float progress = session != null ? session.Progress : 0f;
        pulseTime += Time.deltaTime * (1.5f + progress * 3f);
        float pulse = 0.75f + Mathf.Sin(pulseTime) * 0.2f + progress * 0.25f;

        foreach (Renderer renderer in pulseRenderers)
        {
            if (renderer == null) continue;
            Material material = renderer.sharedMaterial;
            if (material != null && material.HasProperty("_EmissionColor"))
                material.SetColor("_EmissionColor", new Color(0.02f, 0.55f, 1f) * pulse * 2.2f);
        }
    }

    private void BuildArena()
    {
        Material floor = CreateFloorMaterial();
        Material cyan = CreateMaterial(new Color(0.02f, 0.45f, 0.75f), new Color(0.02f, 0.55f, 1f), 2.2f);
        Material violet = CreateMaterial(new Color(0.28f, 0.035f, 0.48f), new Color(0.5f, 0.025f, 1f), 2.4f);

        GameObject disk = new GameObject("NeonArenaFloor");
        disk.transform.SetParent(transform, false);
        MeshFilter filter = disk.AddComponent<MeshFilter>();
        MeshRenderer renderer = disk.AddComponent<MeshRenderer>();
        filter.sharedMesh = CreateDiskMesh(arenaRadius, ringSegments);
        renderer.sharedMaterial = floor;

        // Resources/Models/Arena に3Dモデルがあれば、それを背景として追加する（docs/MODELS.md）。
        GameObject arenaModel = ModelLibrary.Load("Arena");
        if (arenaModel != null)
        {
            GameObject arenaInstance = Instantiate(arenaModel, transform);
            arenaInstance.name = "ArenaModel";
            foreach (Collider modelCollider in arenaInstance.GetComponentsInChildren<Collider>()) Destroy(modelCollider);
        }

        ApplyAtmosphere();
        BuildSkyline();

        CreateRing("ArenaInnerRing", 7f, cyan, 0.055f);
        CreateRing("ArenaMidRing", 15f, violet, 0.075f);
        CreateRing("ArenaOuterRing", arenaRadius - 1.2f, cyan, 0.13f);
        CreateRing("ArenaBoundaryRing", arenaRadius, violet, 0.18f);

        for (int i = 0; i < 16; i++)
        {
            float angle = i * Mathf.PI * 2f / 16f;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            CreateLine("FloorRadialLine", direction * 7.5f, direction * (arenaRadius - 1.5f), cyan, 0.025f);

            Vector3 pillarPosition = direction * (arenaRadius - 0.6f);
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "NeonBoundaryPillar";
            pillar.transform.SetParent(transform, false);
            pillar.transform.localPosition = pillarPosition + Vector3.up * 1.5f;
            pillar.transform.localScale = new Vector3(0.22f, 1.5f, 0.22f);
            Collider collider = pillar.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Renderer pillarRenderer = pillar.GetComponent<Renderer>();
            pillarRenderer.sharedMaterial = i % 2 == 0 ? cyan : violet;
            pulseRenderers.Add(pillarRenderer);

            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.name = "NeonBoundaryLight";
            cap.transform.SetParent(transform, false);
            cap.transform.localPosition = pillarPosition + Vector3.up * 3.1f;
            cap.transform.localScale = Vector3.one * 0.34f;
            Collider capCollider = cap.GetComponent<Collider>();
            if (capCollider != null) Destroy(capCollider);
            cap.GetComponent<Renderer>().sharedMaterial = cyan;
        }
    }

    private void CreateRing(string name, float radius, Material material, float width)
    {
        GameObject ring = new GameObject(name);
        ring.transform.SetParent(transform, false);
        LineRenderer line = ring.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = ringSegments;
        line.widthMultiplier = width;
        line.sharedMaterial = material;
        line.startColor = line.endColor = Color.white;

        for (int i = 0; i < ringSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / ringSegments;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0.045f, Mathf.Sin(angle) * radius));
        }
    }

    private void CreateLine(string name, Vector3 start, Vector3 end, Material material, float width)
    {
        GameObject lineObject = new GameObject(name);
        lineObject.transform.SetParent(transform, false);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = 2;
        line.widthMultiplier = width;
        line.sharedMaterial = material;
        line.startColor = line.endColor = Color.white;
        line.SetPosition(0, new Vector3(start.x, 0.035f, start.z));
        line.SetPosition(1, new Vector3(end.x, 0.035f, end.z));
    }

    private Mesh CreateDiskMesh(float radius, int segments)
    {
        Mesh mesh = new Mesh { name = "NeonArenaDiskMesh" };
        Vector3[] vertices = new Vector3[segments + 1];
        int[] triangles = new int[segments * 3];
        Vector2[] uvs = new Vector2[segments + 1];
        vertices[0] = new Vector3(0f, -0.035f, 0f);
        uvs[0] = Vector2.zero;

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, -0.035f, Mathf.Sin(angle) * radius);
            // 床のタイル（1枚=4m四方）が繰り返されるようにUVを割り当てる。
            uvs[i + 1] = new Vector2(vertices[i + 1].x, vertices[i + 1].z) / TileSize;
            int next = (i + 1) % segments;
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = next + 1;
            triangles[i * 3 + 2] = i + 1;
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }

    private const float TileSize = 4f;
    private readonly List<Texture2D> textures = new List<Texture2D>();

    /// <summary>金属パネルと発光ラインのある、SF風の床マテリアルを作る。</summary>
    private Material CreateFloorMaterial()
    {
        const int size = 256;
        const int cell = 128;   // 1タイル=128px。タイルの境目に溝と発光ラインを描く。

        Texture2D baseTexture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        Texture2D glowTexture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        baseTexture.wrapMode = glowTexture.wrapMode = TextureWrapMode.Repeat;
        baseTexture.anisoLevel = glowTexture.anisoLevel = 4;
        baseTexture.hideFlags = glowTexture.hideFlags = HideFlags.HideAndDontSave;

        Color[] basePixels = new Color[size * size];
        Color[] glowPixels = new Color[size * size];
        System.Random random = new System.Random(7);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int cx = x % cell;
                int cy = y % cell;
                int edge = Mathf.Min(Mathf.Min(cx, cell - 1 - cx), Mathf.Min(cy, cell - 1 - cy));

                // パネルの質感（ごく弱いざらつき）と、面ごとの明るさの差
                float noise = (float)random.NextDouble() * 0.012f;
                float panel = 0.030f + noise + ((x / cell + y / cell) % 2 == 0 ? 0.008f : 0f);
                Color color = new Color(panel * 0.7f, panel * 0.95f, panel * 1.9f, 1f);
                Color glow = Color.black;

                if (edge < 2)
                {
                    // 溝：暗く、中心に細い発光ライン
                    color = new Color(0.004f, 0.008f, 0.02f, 1f);
                    glow = edge == 0 ? new Color(0.02f, 0.30f, 0.62f, 1f) : Color.black;
                }
                else if (edge < 4)
                {
                    color *= 1.5f; // 溝の縁のハイライト
                }

                // タイルの四隅に小さな発光マーク
                bool corner = (cx < 12 || cx > cell - 13) && (cy < 12 || cy > cell - 13) && edge > 5 && edge < 9;
                if (corner) glow = new Color(0.03f, 0.2f, 0.5f, 1f);

                basePixels[y * size + x] = color;
                glowPixels[y * size + x] = glow;
            }
        }

        baseTexture.SetPixels(basePixels);
        glowTexture.SetPixels(glowPixels);
        baseTexture.Apply(true);
        glowTexture.Apply(true);
        textures.Add(baseTexture);
        textures.Add(glowTexture);

        Material material = CreateMaterial(Color.white, Color.white, 1.6f);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", baseTexture);
        material.mainTexture = baseTexture;
        if (material.HasProperty("_EmissionMap")) material.SetTexture("_EmissionMap", glowTexture);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.55f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.35f);
        return material;
    }

    /// <summary>暗い空と霧で、アリーナの外側を夜のSF都市らしくする。</summary>
    private void ApplyAtmosphere()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.012f, 0.025f, 0.06f);
        RenderSettings.fogDensity = 0.011f;

        Camera main = Camera.main;
        if (main != null)
        {
            main.clearFlags = CameraClearFlags.SolidColor;
            main.backgroundColor = new Color(0.008f, 0.015f, 0.04f);
        }
    }

    /// <summary>アリーナの外側に、発光する窓のある高層ビル群を並べて奥行きを出す。</summary>
    private void BuildSkyline()
    {
        Material body = CreateMaterial(new Color(0.02f, 0.035f, 0.08f), Color.black, 0f);
        Material cyanGlow = CreateMaterial(new Color(0.02f, 0.4f, 0.7f), new Color(0.02f, 0.6f, 1f), 2.4f);
        Material violetGlow = CreateMaterial(new Color(0.3f, 0.04f, 0.5f), new Color(0.55f, 0.05f, 1f), 2.4f);

        GameObject root = new GameObject("NeonSkyline");
        root.transform.SetParent(transform, false);
        System.Random random = new System.Random(2027);

        const int count = 56;
        for (int i = 0; i < count; i++)
        {
            float angle = (i + (float)random.NextDouble() * 0.7f) * Mathf.PI * 2f / count;
            float distance = arenaRadius + 8f + (float)random.NextDouble() * 22f;
            float height = 5f + (float)random.NextDouble() * 20f;
            float width = 2f + (float)random.NextDouble() * 3.5f;

            GameObject tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tower.name = "SkylineTower";
            tower.transform.SetParent(root.transform, false);
            tower.transform.localPosition = new Vector3(Mathf.Cos(angle) * distance, height * 0.5f - 0.1f, Mathf.Sin(angle) * distance);
            tower.transform.localScale = new Vector3(width, height, width);
            // 内側の面（ローカル-Z）がアリーナ中心を向くように回す。
            tower.transform.localRotation = Quaternion.Euler(0f, 90f - angle * Mathf.Rad2Deg, 0f);
            Collider towerCollider = tower.GetComponent<Collider>();
            if (towerCollider != null) Destroy(towerCollider);
            tower.GetComponent<Renderer>().sharedMaterial = body;

            // 内側（アリーナ側）の面に縦の発光ラインを2本入れる。
            Material glow = i % 3 == 0 ? violetGlow : cyanGlow;
            for (int line = -1; line <= 1; line += 2)
            {
                GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "SkylineStrip";
                strip.transform.SetParent(tower.transform, false);
                strip.transform.localPosition = new Vector3(line * 0.22f, 0f, -0.505f);
                strip.transform.localScale = new Vector3(0.06f, 0.92f, 0.02f);
                Collider stripCollider = strip.GetComponent<Collider>();
                if (stripCollider != null) Destroy(stripCollider);
                strip.GetComponent<Renderer>().sharedMaterial = glow;
            }
        }
    }

    private Material CreateMaterial(Color baseColor, Color emission, float intensity)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.color = baseColor;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", baseColor);
        if (intensity > 0f && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission * intensity);
        }
        materials.Add(material);
        return material;
    }

    private void OnDestroy()
    {
        foreach (Texture2D texture in textures)
        {
            if (texture == null) continue;
            if (Application.isPlaying) Destroy(texture);
            else DestroyImmediate(texture);
        }

        foreach (Material material in materials)
        {
            if (material == null) continue;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
        MeshFilter filter = GetComponentInChildren<MeshFilter>();
        if (filter != null && filter.sharedMesh != null)
        {
            if (Application.isPlaying) Destroy(filter.sharedMesh);
            else DestroyImmediate(filter.sharedMesh);
        }
    }
}
