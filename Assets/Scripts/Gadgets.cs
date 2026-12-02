using UnityEngine;

/// Süperlerde fırlatılan komik cisimler (gülle, iğne, terlik).
public class Projectile : MonoBehaviour
{
    Fighter owner, target; MatchManager match;
    Vector3 vel; float life = 3f, radius, dmg, knock, up, dizzy, homing, spin; string shout; bool pierce;
    readonly System.Collections.Generic.HashSet<Fighter> hit = new System.Collections.Generic.HashSet<Fighter>();

    public static Projectile Launch(Fighter o, MatchManager m, Fighter target, Vector3 vel, float radius, float dmg, float knock, float up, float dizzy, float homing, string shout)
    {
        var p = new GameObject("Firlatma").AddComponent<Projectile>();
        NetProp.Attach(p.gameObject);
        if (m.ArenaRoot != null) p.transform.SetParent(m.ArenaRoot);
        p.transform.position = o.transform.position + Vector3.up * .35f + vel.normalized * .6f;
        p.owner = o; p.match = m; p.target = target; p.vel = vel; p.radius = radius; p.dmg = dmg; p.knock = knock; p.up = up; p.dizzy = dizzy; p.homing = homing; p.shout = shout;
        return p;
    }
    public Projectile Spin(float s) { spin = s; return this; }
    public void Aim(Vector3 v) { vel = v; }
    public Projectile Pierce() { pierce = true; return this; }
    public Transform Part(PrimitiveType t, Vector3 pos, Vector3 scale, Color c, Vector3 rot = default)
    {
        var x = Make.Part(t, transform, pos, scale, Make.Mat(c, .4f), "Parca");
        x.localRotation = Quaternion.Euler(rot);
        return x;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        life -= dt;
        if (homing > 0f && target != null && !target.KnockedOut)
        {
            Vector3 d = target.transform.position + Vector3.up * .2f - transform.position;
            vel = Vector3.RotateTowards(vel, d.normalized * vel.magnitude, homing * dt, 0f);
        }
        transform.position += vel * dt;
        if (spin != 0f) transform.Rotate(0, spin * dt, 0, Space.World); else transform.rotation = Quaternion.LookRotation(vel);
        foreach (var f in match.Fighters.ToArray())
        {
            if (f == owner || f.KnockedOut || hit.Contains(f)) continue;
            if ((f.transform.position - transform.position).magnitude > radius + .5f) continue;
            hit.Add(f);
            Vector3 dir = vel; dir.y = 0;
            f.SuperHit(owner, dmg, dir.normalized * knock + Vector3.up * up, dizzy);
            match.Popup(shout, f.transform.position, Color.white, 1f);
            Sfx.Play(Sfx.Kind.Kick, transform.position);
            if (!pierce) { End(); return; }
        }
        Vector3 flat = transform.position; flat.y = 0;
        if (life <= 0f || flat.magnitude > match.ArenaHalf * 1.06f) End();
    }

    void End()
    {
        Fx.Puff(transform.position, new Color(1, 1, 1, .6f), 6, .8f, 2f);
        Destroy(gameObject);
    }
}

/// Muzun kaçarken bıraktığı kabuk.
public class Peel : MonoBehaviour
{
    Fighter owner; MatchManager match; float life = 9f;
    public static void Drop(Fighter o, MatchManager m)
    {
        var p = new GameObject("MuzKabugu").AddComponent<Peel>();
        NetProp.Attach(p.gameObject);
        if (m.ArenaRoot != null) p.transform.SetParent(m.ArenaRoot);
        p.owner = o; p.match = m;
        p.transform.position = new Vector3(o.transform.position.x, .06f, o.transform.position.z);
        for (int i = 0; i < 4; i++)
            Make.Part(PrimitiveType.Capsule, p.transform, Quaternion.Euler(0, i * 90, 0) * new Vector3(0, 0, .2f), new Vector3(.14f, .2f, .07f), Make.Mat(new Color(1f, .85f, .2f)), "Dilim").localRotation = Quaternion.Euler(80, i * 90, 0);
    }
    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Destroy(gameObject); return; }
        foreach (var f in match.Fighters)
        {
            if (f == owner || f.KnockedOut) continue;
            Vector3 d = f.transform.position - transform.position; d.y = 0;
            if (d.magnitude > .65f || !f.Slip()) continue;
            Destroy(gameObject);
            return;
        }
    }
}

/// Ninjanın kaybolan gölgeleri.
public class Ghost : MonoBehaviour
{
    float life = .7f; Vector3 vel;
    public static void Spawn(Vector3 p, Vector3 v, Transform parent)
    {
        var g = new GameObject("Golge").AddComponent<Ghost>();
        NetProp.Attach(g.gameObject);
        g.transform.SetParent(parent); g.transform.position = p; g.vel = v;
        Make.Part(PrimitiveType.Sphere, g.transform, new Vector3(0, .2f, 0), new Vector3(.8f, 1.1f, .8f), Make.Mat(new Color(.12f, .1f, .16f)), "Govde");
        Make.Part(PrimitiveType.Cube, g.transform, new Vector3(0, .4f, .3f), new Vector3(.5f, .12f, .2f), Make.Mat(new Color(.95f, .85f, .7f)), "Bant");
    }
    void Update()
    {
        life -= Time.deltaTime;
        transform.position += vel * Time.deltaTime;
        transform.localScale = Vector3.one * Mathf.Clamp01(life * 2f);
        if (life <= 0f) Destroy(gameObject);
    }
}


