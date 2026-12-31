public interface IFlatDamageTarget
{
    bool Alive { get; }
    void TakeDamage(float amount, bool isCriticalHit);
    void TakeFlatDamage(float amount);
}
