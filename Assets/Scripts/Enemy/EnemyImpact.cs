using UnityEngine;

internal struct EnemyImpact
{
    internal static readonly int HitUntil = Shader.PropertyToID("_HitUntil");
    internal const float FlashDuration = .085f;
    private const float Duration = .12f;
    private Vector2 displacement;
    private float remaining;

    internal static void Apply(Component target, Collider2D collider, Vector2 origin, Vector2 velocity, bool stopped)
    {
        if (velocity.sqrMagnitude < .0001f) velocity = -target.transform.right;
        if (target.TryGetComponent(out ShipMotion ship) && ship.IsEnemy)
        {
            ship.RecordHit(velocity);
            VoyageSounds.Current?.HitHull(origin);
            if (CannonballEffects.Current)
                CannonballEffects.Current.HitHull(collider, origin, velocity, stopped);
        }
        else if (target.TryGetComponent(out PredatorMotion predator))
        {
            Vector2 point = collider.ClosestPoint(origin);
            predator.RecordHit(point, velocity);
            if (CannonballEffects.Current)
                CannonballEffects.Current.BloodSpray(point, velocity.normalized);
        }
    }

    internal void Begin(Vector2 velocity, bool boss)
    {
        displacement = velocity.normalized * (boss ? .14f : .32f);
        remaining = Duration;
    }

    // Consume a quadratic ease-out in the same update that normally moves the enemy.
    internal bool Step(float dt, out Vector2 offset)
    {
        float before = remaining;
        remaining = Mathf.Max(0, remaining - dt);
        offset = displacement * ((before * before - remaining * remaining) / (Duration * Duration));
        return before > 0;
    }
}
