using System.Collections.Generic;
using UnityEngine;

// The equipped weapon in flight (T throws it, T again calls it back). Each weapon flies its own way:
// Ashbrand tumbles and buries itself in the first enemy that survives, the Emberfangs wheel through
// everything and come back on their own, and Thunderjaw drops in an arc and lands like a thunderbolt.
public class ThrownWeapon : MonoBehaviour
{
    enum State { Flying, Stuck, Returning }
    State state;
    PlayerController owner;
    WeaponKind kind;
    Transform spinner;
    Vector3 velocity;
    float travelled, whoosh;
    Enemy stuckIn;
    readonly HashSet<Enemy> struck = new HashSet<Enemy>();

    Vector3 from, bend;
    float returnT, returnTime;

    const float MaxRange = 55f, FangRange = 17f;

    public void Launch(PlayerController p, WeaponKind k, Vector3 dir, Transform spin)
    {
        owner = p; kind = k; spinner = spin;
        velocity = dir * (k == WeaponKind.Thunderjaw ? 27f : k == WeaponKind.Emberfangs ? 34f : 38f);
        if (k == WeaponKind.Thunderjaw) velocity += Vector3.up * 2.5f;
        transform.rotation = Quaternion.LookRotation(dir);
    }

    void Update()
    {
        if (owner == null) { Destroy(gameObject); return; }
        if (state != State.Stuck) Spin();
        switch (state)
        {
            case State.Flying: Fly(); break;
            case State.Returning: Return(); break;
            case State.Stuck:
                if (stuckIn != null && stuckIn.health.IsDead) { transform.SetParent(null, true); stuckIn = null; }
                if (Vector3.Distance(transform.position, owner.transform.position) > MaxRange * 1.3f) Recall(); // never left behind
                break;
        }
    }

    void Spin()
    {
        var axis = kind == WeaponKind.Emberfangs ? Vector3.up : Vector3.right; // wheel flat, or end over end
        spinner.Rotate(axis, (kind == WeaponKind.Thunderjaw ? 780f : 1250f) * Time.deltaTime, Space.Self);
        whoosh -= Time.deltaTime;
        if (whoosh <= 0f) { whoosh = kind == WeaponKind.Thunderjaw ? 0.26f : 0.17f; SFX.Play(SFX.S.Swing, 0.28f, kind == WeaponKind.Thunderjaw ? 0.6f : 1f); }
    }

    float Damage(float amount) => amount * owner.OutgoingMul * Upgrades.WeaponMul(kind) * Upgrades.ThrowMul;

    void Strike(Enemy e, float amount, float knockback, bool heavy, Vector3 dir)
    {
        float dmg = Damage(amount);
        if (!e.health.TakeDamage(new DamageInfo { amount = dmg, source = e.transform.position - dir, knockback = knockback, heavy = heavy, fromPlayer = true, stunScale = 0.3f })) return;
        owner.RegisterHit(dmg);
        FX.Shards(transform.position, kind == WeaponKind.Thunderjaw ? GameAssets.I.lightning : GameAssets.I.blade, heavy ? 12 : 7, 6f, 0.08f);
        FX.HitStop(heavy ? 0.07f : 0.035f);
        FX.Shake(heavy ? 0.4f : 0.2f);
        SFX.Play(heavy ? SFX.S.HeavyHit : SFX.S.Hit, 0.85f, 0.95f);
    }

    void Fly()
    {
        if (kind == WeaponKind.Thunderjaw) velocity += Vector3.down * 17f * Time.deltaTime;
        var dir = velocity.normalized;
        float step = velocity.magnitude * Time.deltaTime;
        var hits = Physics.SphereCastAll(transform.position, 0.35f, dir, step, ~(1 << 2), QueryTriggerInteraction.Ignore); // layer 2: invisible walls
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
            var point = h.point == Vector3.zero ? transform.position : h.point; // already touching it when the cast began
            var e = h.collider.GetComponentInParent<Enemy>();
            if (e != null)
            {
                if (e.health.IsDead || !struck.Add(e)) continue;
                transform.position = point;
                if (kind == WeaponKind.Emberfangs) { Strike(e, 24f, 4f, false, dir); continue; }
                Strike(e, kind == WeaponKind.Thunderjaw ? 34f : 46f, 9f, true, dir);
                if (kind == WeaponKind.Thunderjaw) { Land(point, dir, null); return; }
                if (e.health.IsDead) continue; // cut down: the blade carries on
                Land(point, dir, e);
                return;
            }
            if (kind == WeaponKind.Emberfangs)
            {
                FX.Shards(point, GameAssets.I.shard, 6, 4f, 0.08f);
                SFX.Play(SFX.S.Parry, 0.4f, 1.3f);
                Recall();
                return;
            }
            Land(point, dir, null);
            return;
        }
        transform.position += velocity * Time.deltaTime;
        transform.rotation = Quaternion.LookRotation(dir);
        travelled += step;
        if (travelled > (kind == WeaponKind.Emberfangs ? FangRange : MaxRange)) Recall();
    }

    void Land(Vector3 point, Vector3 dir, Enemy e)
    {
        state = State.Stuck;
        spinner.localRotation = Quaternion.identity;
        transform.SetPositionAndRotation(point - dir * 0.45f, Quaternion.LookRotation(dir));
        if (e != null) { stuckIn = e; transform.SetParent(e.transform, true); }
        FX.Shards(point, GameAssets.I.shard, 8, 5f, 0.09f);
        if (kind != WeaponKind.Thunderjaw)
        {
            if (e == null) { SFX.Play(SFX.S.Parry, 0.5f, 0.6f); FX.Shake(0.15f); }
            return;
        }
        var A = GameAssets.I;
        LightningBolt.Create(point + Vector3.up * 25f, point, A.lightning, 0.5f, 0.3f);
        FX.Ring(point, A.lightning, 4.5f, 0.4f);
        FX.Shake(0.9f);
        SFX.Play(SFX.S.Boom, 0.9f, 0.8f);
        SFX.Play(SFX.S.Thunder, 0.6f);
        foreach (var o in Enemy.All.ToArray()) // a copy: a kill takes the enemy out of the list
            if (!struck.Contains(o) && Vector3.Distance(o.transform.position, point) < 4.5f + o.Scale * 0.5f)
            {
                Strike(o, 26f, 10f, true, (o.transform.position - point).normalized);
                o.Stagger(0.8f, true);
            }
    }

    public void Recall()
    {
        if (state == State.Returning) return;
        transform.SetParent(null, true);
        stuckIn = null;
        state = State.Returning;
        struck.Clear();
        from = transform.position;
        var to = owner.HandRPosition;
        float dist = Vector3.Distance(from, to);
        returnTime = Mathf.Clamp(dist / (34f * Upgrades.ReturnSpeed), 0.18f, 1f);
        bend = (from + to) * 0.5f - Vector3.Cross(Vector3.up, (to - from).normalized) * dist * 0.2f + Vector3.up * 1.2f;
        returnT = 0f;
        SFX.Play(SFX.S.Blink, 0.45f, 0.5f);
    }

    void Return()
    {
        returnT += Time.deltaTime / returnTime;
        float t = Mathf.Clamp01(returnT);
        t = t * t * (2f - t); // slow to pull free, then rushing home
        var prev = transform.position;
        var to = owner.HandRPosition;
        transform.position = Vector3.Lerp(Vector3.Lerp(from, bend, t), Vector3.Lerp(bend, to, t), t);
        var move = transform.position - prev;
        if (move.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.LookRotation(move);
        foreach (var e in Enemy.All.ToArray())
        {
            if (e.health.IsDead || struck.Contains(e)) continue;
            if (Vector3.Distance(e.transform.position + Vector3.up * e.Scale, transform.position) > 1.1f + e.Scale * 0.5f) continue;
            struck.Add(e);
            bool heavy = Upgrades.Perk(Upgrades.Throw);
            Strike(e, 20f, 5f, heavy, move.normalized);
            if (heavy) e.Stagger(0.9f, true);
        }
        if (returnT >= 1f) owner.CatchWeapon();
    }
}
