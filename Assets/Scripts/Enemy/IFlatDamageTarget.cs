public interface IFlatDamageTarget
{
    float HealthFraction { get; }
    bool Alive { get; }
    void TakeDamage(float amount, bool isCriticalHit);
    void TakeFlatDamage(float amount);
}
