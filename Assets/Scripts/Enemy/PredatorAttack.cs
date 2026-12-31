using UnityEngine;

// A strike commits to its heading. Only a jaw still touching the current hull can deal damage.
internal sealed class PredatorAttack
{
    private enum Stage { Pursuit, Gather, Rush, Clamp, Recover }
    private readonly PredatorMotion animal;
    private readonly DamageDealer dealer;
    private readonly PlayerHealth target;
    private readonly Rigidbody2D body;
    private readonly SpriteRenderer skin;
    private readonly WaterContact water;
    private readonly ShipMotion ship;
    private readonly float gather, reach, surge, recovery, strength, mouth;
    private Stage stage;
    private Vector2 heading;
    private bool snapped;
    private float elapsed, turn = 1;

    internal PredatorAttack(PredatorMotion animal, DamageDealer dealer, PlayerHealth target,
        Rigidbody2D body, SpriteRenderer skin)
    {
        this.animal = animal;
        this.dealer = dealer;
        this.target = target;
        this.body = body;
        this.skin = skin;
        water = target.GetComponent<WaterContact>();
        ship = target.GetComponent<ShipMotion>();
        dealer.UsesBite = true;
        (gather, reach, surge, recovery, strength) = animal.Kind switch
        {
            PredatorMotion.Species.Piranha => (.12f,.53f,5.1f,.58f,.39f),
            PredatorMotion.Species.Orca => (.42f,1.58f,5.7f,1.65f,1.18f),
            _ => (.27f,1.32f,6.6f,1.08f,.75f)
        };
        if (animal.IsBoss)
        {
            gather = Mathf.Max(.42f,gather*1.25f);
            reach *= 1.45f;
            recovery = Mathf.Max(1.46f,recovery*1.35f);
            strength = 1.42f;
        }
        mouth = animal.Length*.47f;
    }

    private void Enter(Stage next)
    {
        stage = next;
        elapsed = 0;
    }

    internal void Step(float speed)
    {
        if (!target.rb.simulated || target.HasWon || !dealer || !dealer.isActiveAndEnabled) return;
        Collider2D hull = target.colliderManager.ActiveCollider;
        if (!hull || !hull.isActiveAndEnabled) return;
        Vector2 position = body.position;
        Vector2 toHull = hull.ClosestPoint(position)-position;
        Vector2 center = hull.bounds.center;
        Vector2 waterline = ship ? ship.ContactPoint(Vector2.down*ship.Waterline) : center;
        Vector2 aimPoint = hull.ClosestPoint(new Vector2(
            Mathf.Clamp(position.x,center.x-hull.bounds.extents.x*.6f,center.x+hull.bounds.extents.x*.6f),
            waterline.y));
        Vector2 aim = (aimPoint-position).normalized;
        if (aim == Vector2.zero) aim = (center-position).normalized;
        float gap = toHull.magnitude-mouth;
        float dt = Time.fixedDeltaTime;
        elapsed += dt;
        float drive = speed, jaw = 0, arch = 0, twist = 0, dive = 0, bank = 0;
        if (stage == Stage.Pursuit)
        {
            heading = aim;
            if (gap <= reach && speed > 0) Enter(Stage.Gather);
        }
        if (stage == Stage.Gather)
        {
            float t = Mathf.Clamp01(elapsed/gather);
            heading = aim;
            drive = speed*(.42f-.72f*t);
            jaw = Mathf.SmoothStep(0,1,t);
            arch = -Mathf.Sin(Mathf.PI*t);
            if (t >= 1) Enter(Stage.Rush);
        }
        if (stage == Stage.Rush)
        {
            float t = elapsed*surge/reach;
            drive = Mathf.Lerp(speed,surge,Mathf.SmoothStep(0,1,t*2));
            jaw = 1;
            arch = Mathf.Clamp01(t*1.6f);
            if (Touches(hull,position,out _))
            {
                Enter(Stage.Clamp);
                snapped = false;
            }
            else if (t > 1.72f || Vector2.Dot(heading,aim)<.28f)
                Enter(Stage.Recover);
        }
        if (stage == Stage.Clamp)
        {
            float t = Mathf.Clamp01(elapsed/(.09f+.12f*strength));
            drive = t < .3f ? .8f : 0;
            jaw = Mathf.SmoothStep(1,-.38f,t*3);
            twist = turn*Mathf.Sin(2*Mathf.PI*t);
            arch = 1-t;
            // Recheck after the jaw closes: a passing hull may already have escaped.
            if (!snapped && t >= .26f)
            {
                snapped = true;
                if (Touches(hull,position,out Vector2 contact))
                {
                    if (water) water.BiteSplash(new Vector2(contact.x,waterline.y),heading,strength);
                    int health = target.playerStats.currentHealth;
                    dealer.Bite(contact);
                    if (ship && target.playerStats.currentHealth < health)
                        ship.BiteImpulse(contact,strength);
                }
            }
            if (t >= 1) Enter(Stage.Recover);
        }
        if (stage == Stage.Recover)
        {
            float t = Mathf.Clamp01(elapsed/recovery);
            // Veer off and circle back instead of pushing continuously against the ship.
            float bend = turn*Mathf.Sin(t*Mathf.PI);
            float separation = Mathf.Max(.65f,reach);
            dive = Mathf.SmoothStep(0,1,t*3.4f)*Mathf.SmoothStep(0,1,(1-t)*3.2f);
            bank = turn*360*Mathf.SmoothStep(0,1,t);
            Vector2 arc = Quaternion.Euler(0,0,bank)*heading;
            Vector2 away = arc*(2.15f*bend*bend) - heading*.32f + Vector2.Perpendicular(heading)*bend*.46f;
            drive = 0;
            if (animal.IsBoss)
            {
                // A full pivot would sweep a giant tail through the hull.
                bank = 13*bend;
                away = (-heading*2.7f + Vector2.Perpendicular(heading)*turn*.46f)*bend*bend;
            }
            position += away*(dt*separation/recovery);
            arch = -bend*bend;
            twist = bend;
            if (t >= 1)
            {
                turn = -turn;
                Enter(Stage.Pursuit);
            }
        }
        float angle = Mathf.Atan2(heading.y,heading.x)*Mathf.Rad2Deg+bank;
        body.SetRotation(angle);
        skin.flipY = Mathf.Cos(angle*Mathf.Deg2Rad) < 0;
        animal.BitePose = new Vector4(jaw,arch,twist,dive);
        body.MovePosition(position+heading*(drive*dt*BroadsideStatus.Movement(body)));
    }

    private bool Touches(Collider2D hull, Vector2 position, out Vector2 contact)
    {
        Vector2 nose = position + heading*mouth;
        contact = hull.ClosestPoint(nose);
        float tolerance = .044f + Mathf.Min(.3f,animal.Length*.028f);
        return (nose-contact).sqrMagnitude <= tolerance*tolerance;
    }
}
