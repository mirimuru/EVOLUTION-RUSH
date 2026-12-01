/// <summary>
/// エネルギー弾に適用できる強化の種類。
/// </summary>
public enum EnergyAttackUpgradeType
{
    Damage,
    FireRate,
    Pierce,      // 弾が敵を貫通する（最大3段階）
    MultiShot    // 同時に撃つ弾が増える（最大3段階）
}
