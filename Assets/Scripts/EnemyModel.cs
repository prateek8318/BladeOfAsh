using UnityEngine;

// Realistic enemy body (Mixamo model + Humanoid clips). Mirrors HeroModel: the primitive rig is hidden,
// weapons go on sockets in the model's real hands, and Enemy drives clips by state name:
//  Locomotion (Speed 0..1), Attack, Slam, Cast, Hit, Stunned, Roar, Death.
public class EnemyModel : MonoBehaviour
{
    Animator anim;
    string current = "Locomotion";
    float pendingImpact;      // seconds until the attack should connect -> sets clip playback speed
    string pendingState;
    static readonly int SpeedId = Animator.StringToHash("Speed");

    public static int ModelIndex(EnemyType t, int bossKind) => t switch
    {
        EnemyType.Grunt => 0, EnemyType.Brute => 1, EnemyType.Caster => 2, EnemyType.Stalker => 3,
        _ => bossKind == 3 ? 4 : bossKind == 4 ? 6 : 4 + Mathf.Clamp(bossKind, 0, 2) // Morvain/Aurelion reuse bodies, retinted and rescaled
    };

    public static EnemyModel TryAttach(Rig rig, int index, float scale)
    {
        var A = GameAssets.I;
        if (A == null || A.enemyModels == null || index >= A.enemyModels.Length) return null;
        var prefab = A.enemyModels[index];
        var ctrl = A.enemyControllers != null && index < A.enemyControllers.Length ? A.enemyControllers[index] : null;
        if (prefab == null || ctrl == null) return null;

        var go = Instantiate(prefab, rig.visual);
        go.name = "EnemyModel";
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        var animator = go.GetComponentInChildren<Animator>();
        if (animator == null) animator = go.AddComponent<Animator>();
        if (animator.avatar == null || !animator.avatar.isHuman) { Destroy(go); return null; }
        animator.runtimeAnimatorController = ctrl;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var rends = go.GetComponentsInChildren<Renderer>();
        if (rends.Length > 0)
        {
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            float h = Mathf.Max(0.1f, b.size.y);
            go.transform.localScale *= 2.1f * scale / h;
        }

        foreach (var r in rig.renderers) if (r != null) r.enabled = false;
        foreach (var r in rig.glowRenderers) if (r != null) r.enabled = false;
        rig.renderers.Clear(); rig.glowRenderers.Clear();
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            rig.renderers.Add(r); // so hit-flash / telegraph tint still works
        }

        var em = go.AddComponent<EnemyModel>();
        em.anim = animator;
        var right = em.Socket(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightThumbProximal, "SocketR", scale);
        var left = em.Socket(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftThumbProximal, "SocketL", scale);
        if (right != null) rig.handR = right;
        if (left != null) rig.handL = left;
        var head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head != null) rig.head = head;
        // random phase so a crowd doesn't move in lock-step
        animator.Play("Locomotion", 0, Random.value);
        return em;
    }

    Transform Socket(HumanBodyBones handBone, HumanBodyBones midBone, HumanBodyBones thumbBone, string name, float scale)
    {
        var hand = anim.GetBoneTransform(handBone);
        if (hand == null) return null;
        var mid = anim.GetBoneTransform(midBone);
        var thumb = anim.GetBoneTransform(thumbBone);
        Vector3 fingers = mid != null ? (mid.position - hand.position) : hand.up * 0.1f;
        if (fingers.sqrMagnitude < 1e-6f) fingers = hand.up;
        fingers.Normalize();
        Vector3 th = thumb != null ? thumb.position - hand.position : transform.forward;
        Vector3 blade = Vector3.ProjectOnPlane(th, fingers);
        if (blade.sqrMagnitude < 1e-6f) blade = Vector3.ProjectOnPlane(transform.forward, fingers);
        blade.Normalize();
        var s = new GameObject(name).transform;
        s.SetParent(hand, false);
        s.position = hand.position + fingers * Vector3.Distance(hand.position, mid != null ? mid.position : hand.position) * 0.55f;
        s.rotation = Quaternion.LookRotation(blade, Vector3.Cross(fingers, blade));
        s.localScale = Vector3.one;
        var ls = s.lossyScale;
        s.localScale = new Vector3(1f / Mathf.Max(1e-4f, ls.x), 1f / Mathf.Max(1e-4f, ls.y), 1f / Mathf.Max(1e-4f, ls.z)) * scale * 0.72f;
        return s;
    }

    public string Current => current;
    bool Has(string state) => anim != null && anim.HasState(0, Animator.StringToHash(state));

    // impactIn > 0: time the clip so its strike (~45% in) lands when the enemy's windup ends.
    public void Play(string state, float fade = 0.1f, float impactIn = 0f)
    {
        if (anim == null) return;
        if (!Has(state))
        {
            string alt = state switch { "Slam" => "Attack", "Cast" => "Attack", "Roar" => "Cast", "Stunned" => "Hit", _ => null };
            if (alt == null || !Has(alt)) return;
            state = alt;
        }
        current = state;
        anim.speed = 1f;
        anim.CrossFadeInFixedTime(state, fade, 0, 0f);
        pendingImpact = impactIn; pendingState = state;
    }

    public void Locomotion(float speed01)
    {
        if (anim == null) return;
        anim.SetFloat(SpeedId, speed01, 0.1f, Time.deltaTime);
        if (current == "Locomotion" || current == "Death") return;
        var st = anim.GetCurrentAnimatorStateInfo(0);
        bool loop = current == "Stunned";
        if (loop || (!anim.IsInTransition(0) && st.normalizedTime >= 0.9f)) ToLocomotion();
    }

    public void ToLocomotion()
    {
        if (anim == null || current == "Locomotion" || current == "Death") return;
        current = "Locomotion";
        anim.speed = 1f;
        anim.CrossFadeInFixedTime("Locomotion", 0.2f, 0, 0f);
    }

    void Update()
    {
        if (pendingImpact <= 0f || anim == null) return;
        var info = anim.IsInTransition(0) ? anim.GetNextAnimatorStateInfo(0) : anim.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash != Animator.StringToHash(pendingState)) return;
        anim.speed = Mathf.Clamp(info.length * 0.45f / pendingImpact, 0.7f, 2.2f);
        pendingImpact = 0f;
    }
}
