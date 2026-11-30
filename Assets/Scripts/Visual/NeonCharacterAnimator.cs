using UnityEngine;

/// <summary>
/// キャラクターの見た目を、移動速度に合わせて揺らす簡易アニメーション（コードだけで動く）。
/// 停止中はゆっくり浮き沈みし、移動中は前に傾き、左右に揺れる。
/// コード生成モデルにも、読み込んだ3Dモデルにも使える。
/// </summary>
public class NeonCharacterAnimator : MonoBehaviour
{
    [SerializeField] private float bobHeight = 0.06f;
    [SerializeField] private float leanDegrees = 10f;
    [SerializeField] private float swayDegrees = 5f;
    [SerializeField] private float referenceSpeed = 6f;

    private Rigidbody body;
    private float phase;
    private float smoothedSpeed;

    public void Configure(float newBobHeight, float newLeanDegrees)
    {
        bobHeight = newBobHeight;
        leanDegrees = newLeanDegrees;
    }

    private void Awake()
    {
        body = GetComponentInParent<Rigidbody>();
        phase = Random.value * Mathf.PI * 2f; // 敵が全員同じ動きにならないようにずらす
    }

    private void Update()
    {
        float speed = 0f;
        if (body != null)
        {
            Vector3 velocity = body.linearVelocity;
            velocity.y = 0f;
            speed = velocity.magnitude;
        }

        smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime));
        float moveFactor = Mathf.Clamp01(smoothedSpeed / referenceSpeed);

        phase += Time.deltaTime * (2.5f + moveFactor * 9f);

        float bob = Mathf.Sin(phase * 2f) * bobHeight * (0.4f + moveFactor);
        float lean = leanDegrees * moveFactor;
        float sway = Mathf.Sin(phase) * swayDegrees * moveFactor;

        transform.localPosition = new Vector3(0f, bob, 0f);
        transform.localRotation = Quaternion.Euler(lean, 0f, sway);
    }
}
