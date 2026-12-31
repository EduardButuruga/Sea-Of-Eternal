public interface IFlatDamageTarget
{
    float CurrentHealth { get; }
    float HealthFraction { get; }
    bool Alive { get; }
    void TakeDamage(float amount, bool isCriticalHit);
    void TakeFlatDamage(float amount);
}
