using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 本格的な3Dモデル（FBX・Prefab）をゲームに差し込むための読み込み処理。
/// Assets/Resources/Models/ にモデルを置くと、同名のコード生成モデルの代わりに自動で使われる。
/// モデルが無い場合は、これまでのコード生成モデルがそのまま使われる（置かなくても動く）。
///
/// 名前：Player / Enemy_Grunt / Enemy_Runner / Enemy_Shooter / Enemy_Brute / Boss / Arena
/// 詳しくは docs/MODELS.md を参照。
/// </summary>
public static class ModelLibrary
{
    private static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
    private static Shader urpLit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        cache.Clear();
        urpLit = null;
    }

    /// <summary>Resources/Models/名前 のモデルを読み込む。無ければnull。</summary>
    public static GameObject Load(string modelName)
    {
        if (cache.TryGetValue(modelName, out GameObject cached)) return cached;

        GameObject prefab = Resources.Load<GameObject>("Models/" + modelName);
        cache[modelName] = prefab;
        return prefab;
    }

    public static bool Exists(string modelName)
    {
        return Load(modelName) != null;
    }

    /// <summary>
    /// モデルを親の子として配置する。高さを targetHeight に合わせ、足元を groundY に揃え、水平方向は中央に寄せる。
    /// モデルが無ければ false を返す（何も変更しない）。
    /// </summary>
    public static bool TryAttach(Transform parent, string modelName, float targetHeight, float groundY)
    {
        GameObject prefab = Load(modelName);
        if (prefab == null) return false;

        // 原点で一度だけ生成して大きさを測る（親の拡大率に影響されないようにする）。
        GameObject instance = Object.Instantiate(prefab, Vector3.zero, prefab.transform.rotation);
        instance.name = modelName;
        StripNonVisualComponents(instance);
        FixMaterials(instance);

        if (!TryGetBounds(instance, out Bounds bounds) || bounds.size.y < 0.0001f)
        {
            Object.Destroy(instance);
            return false;
        }

        float scale = targetHeight / bounds.size.y;

        instance.transform.SetParent(parent, false);
        instance.transform.localScale = prefab.transform.localScale * scale;
        instance.transform.localRotation = prefab.transform.rotation;
        instance.transform.localPosition = new Vector3(
            -bounds.center.x * scale,
            groundY - bounds.min.y * scale,
            -bounds.center.z * scale);

        return true;
    }

    private static bool TryGetBounds(GameObject instance, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;

        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
        {
            // パーティクルなど、体の大きさに含めたくないものは除く。
            if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer) continue;

            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return found;
    }

    // 当たり判定・物理・カメラなど、見た目に不要なものを取り除く（判定は元のオブジェクトが担当する）。
    private static void StripNonVisualComponents(GameObject instance)
    {
        foreach (Collider collider in instance.GetComponentsInChildren<Collider>()) Object.Destroy(collider);
        foreach (Rigidbody body in instance.GetComponentsInChildren<Rigidbody>()) Object.Destroy(body);
        foreach (Camera camera in instance.GetComponentsInChildren<Camera>()) Object.Destroy(camera);
        foreach (AudioListener listener in instance.GetComponentsInChildren<AudioListener>()) Object.Destroy(listener);
    }

    /// <summary>
    /// URPで表示できないマテリアル（Standardなど。紫色に表示される）を、URP/Litに置き換える。
    /// 色とテクスチャは引き継ぐ。
    /// </summary>
    private static void FixMaterials(GameObject instance)
    {
        if (urpLit == null) urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) return; // URPでない環境では、そのまま使う。

        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;

            for (int i = 0; i < materials.Length; i++)
            {
                Material original = materials[i];
                if (original == null) continue;

                string shaderName = original.shader != null ? original.shader.name : "";
                bool isUrp = shaderName.StartsWith("Universal Render Pipeline") ||
                             shaderName.StartsWith("Sprites") ||
                             shaderName.StartsWith("Shader Graphs");
                if (isUrp && original.shader.isSupported) continue;

                Material converted = new Material(urpLit);
                converted.name = original.name + " (URP)";

                Color color = original.HasProperty("_Color") ? original.GetColor("_Color") : Color.white;
                Texture texture = original.HasProperty("_MainTex") ? original.GetTexture("_MainTex") : null;
                converted.SetColor("_BaseColor", color);
                if (texture != null) converted.SetTexture("_BaseMap", texture);

                materials[i] = converted;
                changed = true;
            }

            if (changed) renderer.sharedMaterials = materials;
        }
    }
}
