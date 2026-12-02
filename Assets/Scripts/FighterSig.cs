using System.Collections.Generic;
using UnityEngine;

/// Özel vuruş sahneleri. Her karakterin akışı tamamen farklı.
public partial class Fighter
{
    SigMove sig; Fighter sigTarget; int sigId, sigPhase, sigHits; float sigT, sigNext, sigCd, diveCd, sigWantUntil = -9f, sigSpin;
    public const float SigCdTime = 5f, DiveCdTime = 2.2f;
    public bool InDive => sig != null && sigId == -1; // TUTMA: yakala, yere yatır, üç yumruk
    public const float GrabRange = 1.1f; // gövdeler 0,9 m'de değer; yumrukların ancak %5'i bu kadar yakından atılıyor
    /// TUTMA: rakibin dibindeyken YUMRUK yakalar (bekleme bittiyse). Uzaktaysa düz yumruk.
    public bool CanCloseGrab()
    {
        if (diveCd > 0f || sig != null || styleMove != 0 || KnockedOut || Down || Held || slamming || !Grounded()) return false;
        var e = match.NearestEnemy(this, GrabRange);
        return e != null && !e.Held && !e.Down && e.safeTimer <= 0f;
    }
    public float SigCdFrac => Mathf.Clamp01(sigCd / SigCdTime);
    Move sigWant; Fighter heldBy; Vector3 holdPos; Quaternion holdRot = Quaternion.identity;
    Vector3 sigFrom; SigProp prop; float flatT;
    readonly Dictionary<Fighter, float> sigBump = new Dictionary<Fighter, float>();
    public SigPose Pose { get; private set; }
    public bool SigReady => sigCd <= 0f && sig == null;
    public float SigWait => Mathf.Max(0f, sigCd);
    public bool InSig => sig != null;
    public bool Held => heldBy != null;
    public bool Flat => flatT > 0f;
    /// Tutulurken yalnızca dalış ve tahtta yatık durur, diğer sahnelerde dik.
    public bool LyingDown => Down && !(heldBy != null && heldBy.sigId != -1 && heldBy.sigId != 15);

    // ---- Ortak süper ----
    static readonly SigMove UnionMove = new SigMove { Name = "ORTAK SÜPER", Shout = "", Damage = 0 };
    public bool CanAct => !KnockedOut && !Down && !Dizzy && !Held && sig == null && !slamming;
    public void LockUnion()
    {
        if (sig != null) EndSig(false);
        sig = UnionMove; sigId = 100; sigT = 0f; sigTarget = null; Pose = SigPose.Ucus;
        giantT = whirlT = 0f; slippers = 0; transform.localScale = Vector3.one * Kit.Size;
        safeTimer = 8f; dizzyTimer = stunTimer = downTimer = 0f;
        foreach (var l in Limbs) { l.Timer = 0f; l.Charge = 0f; }
        Release();
    }
    public void FreeUnion() { if (sigId == 100 && sig != null) { sig = null; Pose = SigPose.Yok; safeTimer = .4f; Body.linearVelocity = Vector3.zero; loco = impulse = Vector3.zero; } }
    public void Warp(Vector3 p, Vector3 look)
    {
        Body.linearVelocity = Vector3.zero;
        Body.position = transform.position = p;
        Face(look);
    }
    public void UnionStrike(Fighter t, float dmg, Vector3 push, float down)
    {
        Pose = SigPose.Dalis;
        visual.Swing(Random.Range(0, 2), 1.4f); visual.Impact(0); visual.Impact(1);
        SigHit(t, dmg, push, down);
    }
    public void StaySafe() { safeTimer = .5f; }
    public void FreezeFor(float s) { if (!KnockedOut) { stunTimer = Mathf.Max(stunTimer, s); Release(); loco = impulse = Vector3.zero; } }

    void ResetSig()
    {
        sig = null; sigTarget = null; heldBy = null; Pose = SigPose.Yok; sigCd = diveCd = 0f; sigWantUntil = -9f; flatT = 0f;
        EndStyle(); cdPunch = cdKick = cdThrow = 0f;
        DropProp();
    }

    SigProp ball;
    void DropProp() { if (prop != null) prop.Closing = true; prop = null; if (ball != null) ball.Closing = true; ball = null; }
    void Give(string kind, Vector3 off, float size = 1f) { DropProp(); prop = SigProp.Make(kind, transform, off, match.ArenaRoot, size); }
    static bool Rider(int id) => id == 0 || id == 3 || id == 4;
    public bool RidesSig => Rider(System.Array.IndexOf(CharacterKit.All, Kit)); // özel tutuşu binek mi (boğa, tank, deve)

    void TryStartSig()
    {
        if (Time.time > sigWantUntil || sig != null || slamming || whirlT > 0f || !Grounded() || dodgeTimer > 0f) return;
        bool dive = sigWant == Move.Dalis;
        if (dive ? diveCd > 0f : sigCd > 0f) { sigWantUntil = -9f; match.Popup("DAHA HAZIR DEĞİL", transform.position, Color.gray, .6f); return; }
        foreach (var l in Limbs) if (l.Attacking && l.Progress < .4f) return;
        sigWantUntil = -9f;
        sig = dive ? SigMove.Dive : SigMove.For(Kit);
        sigId = dive ? -1 : System.Array.IndexOf(CharacterKit.All, Kit);
        if (dive) diveCd = DiveCdTime; else sigCd = SigCdTime;
        sigPhase = 0; sigT = sigNext = sigSpin = 0f; sigHits = 0; sigTarget = null; sigBump.Clear();
        foreach (var l in Limbs) { l.Timer = 0f; l.Charge = 0f; l.Cooldown = .2f; }
        Release();
        loco = impulse = Vector3.zero;
        var e = match.NearestEnemy(this, 7f);
        if (e != null) Face(e.transform.position);
        match.Popup(sig.Name + "!", transform.position + Vector3.up * .8f, new Color(1f, .55f, 1f), 1.1f);
        Sfx.Jingle(sigId, transform.position);
        Pose = SigPose.Dalis;
        switch (sigId)
        {
            case 0: Pose = SigPose.Binis; Give("boga", new Vector3(0, -.9f, 0)); break;
            case 3: Pose = SigPose.Binis; Give("tank", new Vector3(0, -.9f, 0), 1.15f); break;
            case 4: Pose = SigPose.Binis; Give("deve", new Vector3(0, -.9f, 0), 1.05f); prop.Bob = .35f; break;
            case 5: Pose = SigPose.Tut; Give("tava", new Vector3(.2f, .9f, -.9f)); break;
            case 7: Give("boynuz", new Vector3(0, .35f, .1f), 1.15f); break;
            case 8: case 9: case 15: Pose = SigPose.Tut; break;
            case 10: Pose = SigPose.Ucus; Give("disko", new Vector3(0, 3f, 0)); prop.Spin = 200f; break;
            case 11: Pose = SigPose.Dalis; Give("sok", new Vector3(0, .15f, 1.1f)); break;
            case 12: Pose = SigPose.Tut; Give("eldiven", new Vector3(0, .2f, 1f), 1.1f); break;
            case 13: Pose = SigPose.Dalis; Give("terlik", new Vector3(.6f, .7f, .4f), .8f); break;
            case 16: Pose = SigPose.Dalis; Give("gitar", new Vector3(.55f, .55f, .35f), .9f); prop.Turn = Quaternion.Euler(0, 0, -40); break;
            case 17: Pose = SigPose.Dalis; break;
            case 18: Pose = SigPose.Tut; Give("asa", new Vector3(.55f, .9f, .3f), 1f); break;
            case 19: Pose = SigPose.Tut; Give("raket", new Vector3(.6f, .9f, .35f), .9f); prop.Turn = Quaternion.Euler(-20, 0, -30); break;
            case 20: Pose = SigPose.Dalis; break;
            case 21: Pose = SigPose.Dalis; break;
            case 22: Pose = SigPose.Dalis; break;
        }
    }

    void Face(Vector3 p)
    {
        Vector3 d = p - transform.position; d.y = 0;
        if (d.sqrMagnitude < .01f) return;
        Body.rotation = Quaternion.LookRotation(d); transform.rotation = Body.rotation;
    }

    void EndSig(bool missed)
    {
        VerGrow(1f);
        Pose = SigPose.Yok;
        if (sigTarget != null && sigTarget.heldBy == this) { sigTarget.heldBy = null; sigTarget.downTimer = Mathf.Min(sigTarget.downTimer, .8f); }
        DropProp();
        bool was = sig != null;
        sig = null; sigTarget = null;
        if (missed && was && !KnockedOut) FallDown(.5f, "ISKA!");
    }

    Fighter Catch(float range, float facing = .15f)
    {
        Fighter best = null; float bd = range;
        foreach (var f in match.Fighters)
        {
            if (f == this || f.KnockedOut || f.Held || f.safeTimer > 0f) continue;
            Vector3 d = f.transform.position - transform.position; d.y = 0;
            if (d.magnitude > bd || Vector3.Dot(d.normalized, transform.forward) < facing) continue;
            if (f.Evades(this)) continue;
            bd = d.magnitude; best = f;
        }
        return best;
    }

    void Grab(Fighter t)
    {
        sigTarget = t; sigPhase = 1; sigT = sigNext = 0f; sigHits = 0;
        if (t.sig != null) t.EndSig(false);
        t.heldBy = this; t.downTimer = Mathf.Max(t.downTimer, 4f); t.Release(); t.loco = t.impulse = Vector3.zero;
        // yakalama anı belli olsun: halka, parlama, kısa yakın plan, elde darbe
        {
            Vector3 gp = (transform.position + t.transform.position) * .5f + Vector3.up * 1.1f;
            Fx.Ring(gp, 2.6f, SideColor); Fx.Ring(gp, 1.4f, Color.white); Fx.Puff(gp, Color.white, 8, .3f, 5f);
            t.visual.Tint(Color.white, .2f); t.visual.Freeze(.25f, .6f);
            Sfx.Play(Sfx.Kind.Heavy, gp, .8f, 1.4f);
            match.Shake(.25f);
            if (IsHuman || t.IsHuman) Feel.Tap(2); // zoom ve donma yok
        }
        t.holdPos = t.transform.position; t.holdRot = t.transform.rotation;
        Body.linearVelocity = Vector3.zero;
        match.Popup(sig.Shout, t.transform.position + Vector3.up * .6f, Color.white, 1.1f);
        match.Slow(this, t, .55f, .22f);
        Sfx.Play(Sfx.Kind.Splat, t.transform.position);
    }

    /// Hasar + itme; down = yerde kalma süresi (tutuş biterken kesin değer).
    void SigHit(Fighter t, float dmg, Vector3 push, float down, bool release = false)
    {
        if (release && t.heldBy == this) t.heldBy = null;
        CountHit(t);
        int sv = V(Upgrades.Up.OzelTutus);
        if (sv >= 4) push *= 1.6f;
        VerHitFx(sv, t.transform.position + Vector3.up * 1f, dmg >= 6f ? 1f : .5f);
        t.SuperHit(this, dmg * Power * Kit.Power * U(Upgrades.Up.OzelTutus) * (sv >= 2 ? 1.08f : 1f), push, 0f);
        if (!t.SameTeam(this)) GainSuper(dmg * .5f * match.SuperRate);
        if (release && Mine && !t.SameTeam(this)) Goals.Count(Goals.Kind.Ozel);
        if (release && !t.SameTeam(this)) SigFlavor(sigId, t); // karaktere has komik etki
        if (!t.KnockedOut && !t.Held) { t.downTimer = down; if (down > 0f) t.Release(); }
        if ((release || dmg >= 6f) && !t.SameTeam(this)) VerExtra(sv, t);
        if ((release || dmg >= 6f) && SigTargets > 1 && !t.SameTeam(this)) Chain(t, dmg, push, down);
        Sfx.Play(dmg > 7f ? Sfx.Kind.Heavy : Sfx.Kind.Punch, t.transform.position, 1f, 1f + sigHits * .07f);
        match.Shake(IsHuman || t.IsHuman ? Mathf.Clamp(dmg * .025f, .06f, .4f) : .05f);
    }

    bool Holding()
    {
        if (sigTarget != null && !sigTarget.KnockedOut && sigTarget.heldBy == this && sigT < 3.4f) return true;
        EndSig(false);
        return false;
    }

    void Hold(Vector3 local, Quaternion rot) { sigTarget.holdPos = transform.TransformPoint(local); sigTarget.holdRot = transform.rotation * rot; }

    void FollowHolder()
    {
        if (heldBy.KnockedOut || !heldBy.InSig || heldBy.sigTarget != this) { heldBy = null; downTimer = Mathf.Min(downTimer, .8f); return; }
        Vector3 p = holdPos, flat = new Vector3(p.x, 0, p.z);
        float lim = match.ArenaHalf - .4f;
        if (flat.magnitude > lim) flat = flat.normalized * lim;
        Body.linearVelocity = Vector3.zero;
        Body.MovePosition(new Vector3(flat.x, Mathf.Max(.55f, p.y), flat.z));
        Body.MoveRotation(holdRot);
    }

    void Stop() { Body.linearVelocity = new Vector3(0, Body.linearVelocity.y, 0); }
    void Run(float v) { Vector3 f = transform.forward * v; Body.linearVelocity = new Vector3(f.x, Body.linearVelocity.y, f.z); }

    /// Koşup yakala; yakalayamazsa yere kapaklan.
    bool Dash(float speed, float range, float time)
    {
        Run(speed);
        var t = Catch(range);
        if (t != null) { Grab(t); return true; }
        if (sigT > time) EndSig(true);
        return false;
    }

    void UpdateSig(float dt)
    {
        VerAura(V(Upgrades.Up.OzelTutus), dt); VerGrow(VerSize(V(Upgrades.Up.OzelTutus)));
        sigT += dt;
        Vector3 fwd = transform.forward;
        var tr = sigTarget;
        switch (sigId)
        {
            case 100: if (sigT > 7f) FreeUnion(); else Body.linearVelocity = Vector3.zero; break;
            // Genel dalış: yatır, üç yumruk
            case -1:
                if (sigPhase == 0) { if (Dash(11.5f, 1.35f, .42f)) Pose = SigPose.Yumrukla; break; }
                if (!Holding()) break;
                Stop(); Hold(new Vector3(0, -.2f, .75f), Quaternion.Euler(0, 180, 0));
                if (sigT < sigNext + .18f) break;
                sigNext += .24f; sigHits++;
                visual.Swing(sigHits % 2, .9f); visual.Impact(sigHits % 2);
                if (sigHits >= 3) { SigHit(tr, 5.5f, fwd * 5f + Vector3.up * 2.5f, .6f, true); EndSig(false); } else SigHit(tr, 3.5f, Vector3.zero, 1f);
                break;

            // Boğa / tank / deve: yönlendirilen binek, önüne geleni ezer
            case 0: case 3: case 4:
            {
                float speed = sigId == 0 ? 10.5f : sigId == 3 ? 6.2f : 8.6f, time = sigId == 3 ? 2.2f : 1.8f;
                Vector3 st = Vector3.zero; foreach (var s in Seats) st += s.Intent.Stick;
                if (st.sqrMagnitude > .05f) { Body.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(st), (sigId == 3 ? 130f : 210f) * dt); transform.rotation = Body.rotation; }
                Run(speed);
                if (Random.value < dt * 20f) Fx.Dust(transform.position + Vector3.down * .85f, 2, .8f);
                if (sigId == 0 && sigT > sigNext) { sigNext += .3f; visual.Swing(sigHits % 2, 1.2f); } // boğa hoplatır
                foreach (var f in match.Fighters.ToArray())
                {
                    if (f == this || f.KnockedOut || f.Held || sigBump.TryGetValue(f, out float nt) && Time.time < nt) continue;
                    Vector3 d = f.transform.position - transform.position; d.y = 0;
                    if (d.magnitude > (sigId == 3 ? 1.75f : 1.5f) || f.Evades(this)) continue;
                    sigBump[f] = Time.time + .9f; sigHits++;
                    match.Popup(sig.Shout, f.transform.position + Vector3.up * .5f, Color.white, 1f);
                    match.Slow(this, f, .55f, .15f);
                    if (sigId == 3) { f.flatT = 1.2f; SigHit(f, 10f, fwd * 2f, 1.1f); } // tank pide gibi ezer
                    else SigHit(f, 9f, (d.normalized + fwd) * (sigId == 0 ? 7.5f : 5f) + Vector3.up * (sigId == 0 ? 7f : 4f), .7f);
                }
                if (transform.position.magnitude > match.ArenaHalf - 1.1f && sigId == 0 && sigT > .4f) { match.Popup("DAAAN!", transform.position, Color.white, .8f); EndSig(false); GoDizzy(.6f); break; }
                if (sigT > time) EndSig(false);
                break;
            }

            // Pinyata: havada sallanır, her sopada konfeti, sonunda patlar
            case 1:
                if (sigPhase == 0) { if (Dash(11f, 1.4f, .42f)) { Pose = SigPose.Yumrukla; Give("sopa", new Vector3(.45f, .5f, .8f)); } break; }
                if (!Holding()) break;
                Stop();
                Hold(new Vector3(Mathf.Sin(sigT * 7f) * .55f, .75f, 1.5f), Quaternion.Euler(0, sigT * 260f, Mathf.Sin(sigT * 7f) * 30f));
                if (sigT < sigNext + .25f) break;
                sigNext += .28f; sigHits++;
                visual.Swing(1, 1.2f); visual.Impact(1);
                for (int i = 0; i < 10; i++) Fx.Puff(tr.transform.position, Color.HSVToRGB(Random.value, .75f, 1f), 1, .4f, 5f);
                if (sigHits >= 5)
                {
                    for (int i = 0; i < 36; i++) Fx.Puff(tr.transform.position, Color.HSVToRGB(Random.value, .8f, 1f), 1, .5f, 8f);
                    match.Popup("PAAAT!", tr.transform.position, Color.yellow, 1.1f);
                    SigHit(tr, 6f, fwd * 9f + Vector3.up * 6f, .8f, true); EndSig(false);
                }
                else SigHit(tr, 3f, Vector3.zero, 1f);
                break;

            // Basketçi: rakibi top gibi sektirir, zıplayıp smaçlar
            case 2:
                if (sigPhase == 0) { if (Dash(11f, 1.4f, .42f)) Pose = SigPose.Tut; break; }
                if (!Holding()) break;
                if (sigPhase == 1)
                {
                    Run(3.5f);
                    float bounce = Mathf.Abs(Mathf.Cos(sigT * 7.5f));
                    Hold(new Vector3(.35f, -.35f + bounce * 1.1f, 1.05f), Quaternion.Euler(sigT * 500f, 0, 0));
                    if (bounce < .15f && sigT > sigNext) { sigNext = sigT + .25f; sigHits++; SigHit(tr, 2.2f, Vector3.zero, 1f); Sfx.Play(Sfx.Kind.Boing, tr.transform.position); Fx.Dust(tr.transform.position + Vector3.down * .4f, 4, .7f); tr.visual.Hit(Vector3.down, .8f, 0); }
                    if (sigHits >= 4) { sigPhase = 2; sigT = 0f; Pose = SigPose.Ucus; Body.linearVelocity = fwd * 3f + Vector3.up * 9.5f; }
                }
                else
                {
                    Hold(new Vector3(0, 1.1f, .4f), Quaternion.Euler(sigT * 700f, 0, 0));
                    if (Body.linearVelocity.y < -2f || sigT > 1f)
                    {
                        tr.holdPos = transform.position + fwd; tr.Body.position = new Vector3(tr.Body.position.x, 1f, tr.Body.position.z);
                        tr.flatT = .7f; Fx.Ring(tr.transform.position, 4f, SideColor); Fx.Dust(tr.transform.position + Vector3.down * .5f, 14, 1.1f);
                        Body.linearVelocity = Vector3.down * 10f;
                        SigHit(tr, 9.5f, fwd * 4f, 1.1f, true); EndSig(false);
                    }
                }
                break;

            // Aşçı: koca tava, rakip pide olur
            case 5:
                Stop();
                if (sigPhase == 0)
                {
                    if (prop != null) prop.transform.Rotate(0, 0, 0);
                    Run(sigT < .18f ? 0f : 7f);
                    if (sigT > .18f && prop != null) { DropProp(); Give("tava", new Vector3(0, .1f, 1.5f), 1.15f); sigPhase = 1; sigT = 0f; visual.Swing(1, 1.8f); }
                }
                else
                {
                    Run(sigT < .16f ? 7f : 0f);
                    if (sigHits == 0)
                    {
                        var t = Catch(2.5f);
                        if (t != null)
                        {
                            sigHits = 1; t.flatT = 1.5f; Grabless(t);
                            Fx.Ring(t.transform.position + Vector3.down * .5f, 4.5f, new Color(1f, .9f, .4f)); HitFreeze(.14f);
                            Sfx.Play(Sfx.Kind.Ding, t.transform.position, 1f, .5f); Sfx.Play(Sfx.Kind.Bell, t.transform.position, 1f, .8f);
                            SigHit(t, 17f, Vector3.zero, 1.4f);
                        }
                    }
                    if (sigT > .55f) EndSig(sigHits == 0);
                }
                break;

            // Astronot: uzaya çıkar, asılı kal, çak
            case 6:
                if (sigPhase == 0) { if (Dash(10f, 1.4f, .42f)) { Pose = SigPose.Ucus; sigFrom = transform.position; } break; }
                if (!Holding()) break;
                if (sigPhase == 1)
                {
                    float up = sigT < .75f ? 5.6f : .6f;
                    Body.linearVelocity = Vector3.up * up;
                    Hold(new Vector3(0, .2f, 1f), Quaternion.Euler(0, sigT * 420f, 0));
                    if (Random.value < dt * 40f) Fx.Puff(transform.position + Vector3.down, new Color(1f, .6f, .15f, .85f), 1, 1f, 2f);
                    if (sigT > 1.15f) { sigPhase = 2; sigT = 0f; match.Slow(this, tr, .4f, .3f); }
                }
                else
                {
                    Body.linearVelocity = Vector3.down * 19f;
                    Hold(new Vector3(0, -.7f, .3f), Quaternion.Euler(90, 0, 0));
                    if (Grounded() && sigT > .05f || sigT > .8f)
                    {
                        Fx.Ring(transform.position + Vector3.down * .7f, 6f, new Color(.5f, .8f, 1f)); Fx.Dust(transform.position + Vector3.down * .8f, 18, 1.4f);
                        tr.flatT = .9f; match.Shake(.7f);
                        SigHit(tr, 17f, fwd * 3f, 1.1f, true); EndSig(false);
                    }
                }
                break;

            // Viking: boynuza takar, çite kadar taşır, havaya fırlatır
            case 7:
                if (sigPhase == 0) { Dash(12.5f, 1.45f, .55f); break; }
                if (!Holding()) break;
                Run(12f);
                Hold(new Vector3(0, .85f, 1.3f), Quaternion.Euler(70, 0, 0));
                if (Random.value < dt * 25f) Fx.Dust(transform.position + Vector3.down * .85f, 2, .9f);
                if (sigT > .75f || transform.position.magnitude > match.ArenaHalf - 1.6f)
                {
                    Stop(); visual.Swing(0, 1.6f); HitFreeze(.12f);
                    SigHit(tr, 18f, -fwd * 4f + Vector3.up * 11f, 1f, true); EndSig(false);
                }
                break;

            // Ninja: yedi yönden yedi vuruş
            case 8:
                if (sigPhase == 0)
                {
                    var t = match.NearestEnemy(this, 5.5f);
                    if (t == null || t.Held || t.Evades(this)) { if (sigT > .25f) EndSig(true); break; }
                    Grab(t); sigFrom = t.transform.position; Pose = SigPose.Yumrukla;
                    break;
                }
                if (!Holding()) break;
                Stop();
                tr.holdPos = new Vector3(sigFrom.x, .9f, sigFrom.z); tr.holdRot = tr.transform.rotation;
                if (sigT < sigNext) break;
                sigNext += sigHits < 6 ? .13f : .3f; sigHits++;
                Ghost.Spawn(transform.position, Vector3.zero, match.ArenaRoot);
                {
                    Vector3 o = Quaternion.Euler(0, sigHits * 154f, 0) * Vector3.forward * 1.2f;
                    Body.position = transform.position = new Vector3(sigFrom.x + o.x, sigHits == 7 ? 2.4f : .95f, sigFrom.z + o.z);
                    Face(sigFrom); fwd = transform.forward;
                    visual.Swing(sigHits % 2, 1f); visual.Impact(sigHits % 2);
                    match.Popup(sigHits.ToString(), tr.transform.position + Vector3.up * .3f, Color.white, .5f);
                    if (sigHits >= 7) { match.Slow(this, tr, .45f, .2f); SigHit(tr, 6f, fwd * 10f + Vector3.up * 4f, .9f, true); EndSig(false); } else SigHit(tr, 2.2f, Vector3.zero, 1f);
                }
                break;

            // Korsan: uzaktan kancayla çeker, iki tur savurup başkasına fırlatır
            case 9:
                if (sigPhase == 0)
                {
                    Stop();
                    if (sigT < .15f) break;
                    var t = Catch(7.5f, .6f);
                    if (t == null) { EndSig(true); break; }
                    Grab(t); Lasso.Show(transform, t.transform); Pose = SigPose.Tut; Give("kanca", new Vector3(.3f, .2f, 1f));
                    break;
                }
                if (!Holding()) break;
                Stop();
                if (sigPhase == 1)
                {
                    tr.holdPos = Vector3.MoveTowards(tr.holdPos, transform.position + fwd * 1.3f, 17f * dt);
                    tr.holdRot = Quaternion.LookRotation(-fwd);
                    if ((tr.holdPos - transform.position).magnitude < 1.5f) { sigPhase = 2; sigT = 0f; SigHit(tr, 4f, Vector3.zero, 1f); }
                    break;
                }
                sigSpin += 820f * dt;
                Body.MoveRotation(Body.rotation * Quaternion.Euler(0, 820f * dt, 0));
                Hold(new Vector3(0, .35f, 1.4f), Quaternion.Euler(80, 0, 0));
                if (sigSpin > 800f) { var e = OtherEnemy(tr); Vector3 dir = e != null ? e.transform.position - transform.position : fwd; dir.y = 0; SigHit(tr, 13f, dir.normalized * 15f + Vector3.up * 4f, .9f, true); EndSig(false); }
                break;

            // DJ: disko topu, kafasının üstünde döner, herkes dans eder
            case 10:
                Run(2.2f);
                whirlT = .12f; whirlTick = 1f;
                if (sigT < sigNext) break;
                sigNext += .3f; sigHits++;
                Fx.Ring(transform.position, 2f + sigHits, Color.HSVToRGB(sigHits * .17f % 1f, .75f, 1f));
                for (int i = 0; i < 5; i++) Fx.Puff(transform.position + Random.insideUnitSphere * 1.5f, Color.HSVToRGB(Random.value, .7f, 1f), 1, .7f, 2f);
                foreach (var f in match.Fighters.ToArray())
                {
                    if (f == this || f.KnockedOut || f.Held) continue;
                    Vector3 d = f.transform.position - transform.position; d.y = 0;
                    if (d.magnitude > 2.3f || f.Evades(this)) continue;
                    if (sigHits < 5) { SigHit(f, 3f, d.normalized * -1.5f, 0f); f.MakeDance(.5f); }
                    else { match.Popup(sig.Shout, f.transform.position, Color.magenta, 1f); SigHit(f, 6f, d.normalized * 11f + Vector3.up * 4f, .8f); }
                }
                if (sigHits >= 5) { whirlT = 0f; EndSig(false); }
                break;

            // Doktor: elektroşok
            case 11:
                if (sigPhase == 0) { if (Dash(11f, 1.45f, .42f)) Pose = SigPose.Tut; break; }
                if (!Holding()) break;
                Stop();
                Hold(new Vector3(Random.Range(-.06f, .06f), -.1f, 1.35f), Quaternion.Euler(0, 180, Random.Range(-9f, 9f)));
                if (sigT < sigNext + .22f) break;
                sigNext += .42f; sigHits++;
                for (int i = 0; i < 12; i++) Fx.Puff(tr.transform.position + Random.insideUnitSphere * .5f, new Color(1f, 1f, .3f), 1, .3f, 6f);
                Fx.Ring(tr.transform.position, 2.5f, new Color(.5f, .9f, 1f));
                match.Popup(sigHits == 1 ? "BZZT!" : sigHits == 2 ? "BZZZZT!" : "YAŞIYOOOR!", tr.transform.position, new Color(1f, 1f, .4f), .8f);
                Sfx.Play(Sfx.Kind.Block, tr.transform.position, 1f, 2f);
                tr.visual.Hit(Vector3.up, 1.3f, 0); tr.visual.Freeze(.35f, .2f);
                if (sigHits >= 3) { SigHit(tr, 8f, fwd * 4f + Vector3.up * 11f, .9f, true); EndSig(false); } else SigHit(tr, 5f, Vector3.zero, 1f);
                break;

            // Sumo: avuçla çite kadar iter, yapıştırır
            case 12:
                if (sigPhase == 0) { Dash(8.5f, 1.7f, .6f); break; }
                if (!Holding()) break;
                Run(9.5f);
                Hold(new Vector3(0, 0, 1.5f), Quaternion.Euler(-12, 180, 0));
                if (sigT > sigNext) { sigNext += .16f; visual.Swing(sigHits++ % 2, .8f); Fx.Dust(tr.transform.position + Vector3.down * .8f, 3, .9f); SigHit(tr, 1.1f, Vector3.zero, 1f); }
                if (sigT > 1.1f || tr.holdPos.magnitude > match.ArenaHalf - .7f)
                {
                    tr.flatT = 1f; Sfx.Play(Sfx.Kind.Splat, tr.transform.position); match.Popup("ŞLAAAP!", tr.transform.position, Color.cyan, 1f);
                    HitFreeze(.14f); match.Shake(.5f);
                    SigHit(tr, 12f, -fwd * 3f, 1.1f, true); EndSig(false);
                }
                break;

            // Çikolata: yanına çeker, selfie çeker; flaş göz alır, kalpler uçuşur, sonunda "ENGELLE"
            case 22:
                if (sigPhase == 0) { if (Dash(10f, 1.4f, .45f)) Pose = SigPose.Tut; break; }
                if (!Holding()) break;
                {
                    Stop();
                    Hold(new Vector3(.75f, 0f, .15f), Quaternion.Euler(0, -20, 0)); // yan yana poz
                    if (Random.value < dt * 8f) Fx.Puff(transform.position + Vector3.up * 2f + Random.insideUnitSphere * .5f, new Color(1f, .3f, .5f, .9f), 1, .2f, 1.5f); // kalpler
                    if (sigT < sigNext + .38f) break;
                    sigNext += .4f; sigHits++;
                    Vector3 fp = transform.position + transform.forward * 1.1f + Vector3.up * 1.4f;
                    Fx.Ring(fp, 2.2f, Color.white); Fx.Puff(fp, Color.white, 8, .4f, 6f); Sfx.Play(Sfx.Kind.Bell, fp, .7f, 2f); // flaş!
                    tr.TintBody(new Color(1f, 1f, .85f), .3f);
                    if (sigHits >= 4)
                    {
                        match.Shake(.5f); Fx.Puff(tr.transform.position + Vector3.up, new Color(1f, .3f, .5f, 1f), 14, .35f, 6f);
                        SigHit(tr, 7f, transform.forward * 10f + Vector3.up * 5f, .8f, true); tr.GoDizzy(1.4f); EndSig(false);
                    }
                    else SigHit(tr, 3.3f, Vector3.zero, 1f);
                }
                break;

            // Şişko Nohut: kafasını tutar, arkasını döner, yüzüne osurur; sonunda dev gaz uçurur
            case 21:
                if (sigPhase == 0) { if (Dash(8.5f, 1.4f, .45f)) Pose = SigPose.Tut; break; }
                if (!Holding()) break;
                {
                    Stop();
                    Hold(new Vector3(0, -.2f, -1.05f), Quaternion.Euler(0, 0, 0)); // kafası popo hizasında, arkada
                    if (sigT < sigNext + .4f) break;
                    sigNext += .42f; sigHits++;
                    Vector3 gp = transform.position - transform.forward * .8f + Vector3.up * .7f;
                    visual.Swing(sigHits % 2, .6f);
                    if (sigHits >= 4)
                    {
                        Fart(gp, 2.2f); match.Shake(.6f);
                        tr.visual.Tint(new Color(.5f, .85f, .2f), 3f);
                        SigHit(tr, 7f, -transform.forward * 12f + Vector3.up * 6f, .8f, true); tr.GoDizzy(1.5f); EndSig(false);
                    }
                    else { Fart(gp, 1f); tr.visual.Tint(new Color(.5f, .85f, .2f), 1.5f); SigHit(tr, 3.4f, Vector3.zero, 1f); }
                }
                break;

            // Sersem Üzüm: sarılır, sallanarak gezdirir, hıçkırır, sonunda kafa atar
            case 20:
                if (sigPhase == 0) { if (Dash(8f, 1.4f, .5f)) Pose = SigPose.Tut; break; }
                if (!Holding()) break;
                {
                    float sway = Mathf.Sin(sigT * 7f);
                    Body.rotation = Quaternion.Euler(0, transform.eulerAngles.y + sway * 90f * dt * 3f, 0); transform.rotation = Body.rotation;
                    Run(2.2f + sway);
                    Hold(new Vector3(sway * .25f, .1f, .8f), Quaternion.Euler(0, 180, sway * 25f));
                    if (Random.value < dt * 6f) Fx.Puff(transform.position + Vector3.up * 1.7f, new Color(1f, .6f, .9f, .8f), 1, .25f, 1.2f); // hıçkırık baloncuğu
                    if (sigT < sigNext + .35f) break;
                    sigNext += .38f; sigHits++;
                    visual.Swing(sigHits % 2, 1f);
                    if (sigHits >= 4)
                    {
                        Fx.Ring(tr.transform.position + Vector3.up, 1.8f, new Color(.6f, .25f, .75f)); match.Shake(.5f); Sfx.Play(Sfx.Kind.Heavy, tr.transform.position, 1f, .8f);
                        SigHit(tr, 7f, fwd * 10f + Vector3.up * 5f, .9f, true); tr.GoDizzy(1.2f); EndSig(false);
                    }
                    else { Sfx.Play(Sfx.Kind.Boing, tr.transform.position, .7f, .7f + sigHits * .1f); SigHit(tr, 3.2f, Vector3.zero, 1f); }
                }
                break;

            // Teyze: kulaktan tutup gezdirir, terlikler, tekmeler
            case 13:
                if (sigPhase == 0) { if (Dash(10f, 1.4f, .45f)) Pose = SigPose.Tut; break; }
                if (!Holding()) break;
                {
                    Vector3 st = Vector3.zero; foreach (var s in Seats) st += s.Intent.Stick;
                    if (st.sqrMagnitude > .05f) { Body.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(st), 260f * dt); transform.rotation = Body.rotation; }
                    Run(4.5f);
                    Hold(new Vector3(-.75f, -.15f + Mathf.Abs(Mathf.Sin(sigT * 12f)) * .3f, .35f), Quaternion.Euler(0, 20, 38));
                    if (sigT < sigNext + .3f) break;
                    sigNext += .33f; sigHits++;
                    visual.Swing(1, 1.1f); visual.Impact(1);
                    match.Popup(sigHits < 4 ? "ŞAP!" : "HADİ EVE!", tr.transform.position, Color.white, .6f);
                    if (sigHits == 2) // ağzına acı biber sürer
                    {
                        var pp = SigProp.Make("biber", tr.transform, new Vector3(0, 1.1f, .45f), match.ArenaRoot, .6f); pp.Life(.9f);
                        tr.Pepper(4f);
                    }
                    if (sigHits >= 4) { SigHit(tr, 6f, fwd * 12f + Vector3.up * 5f, .8f, true); EndSig(false); } else SigHit(tr, 3.4f, Vector3.zero, 1f);
                }
                break;

            // Dönerci: şişe geçirir, döndürür, dilimler
            case 14:
                if (sigPhase == 0) { if (Dash(11f, 1.4f, .42f)) { Pose = SigPose.Tut; Give("sis", new Vector3(0, .35f, 1.2f)); } break; }
                if (!Holding()) break;
                Stop();
                Hold(new Vector3(0, .35f, 1.2f), Quaternion.Euler(sigT * 760f, 0, 0) * Quaternion.Euler(0, 0, 90));
                if (Random.value < dt * 18f) Fx.Puff(tr.transform.position + Vector3.down * .7f, new Color(1f, .5f, .12f, .8f), 1, .8f, 1.5f);
                if (sigT < sigNext + .25f) break;
                sigNext += .24f; sigHits++;
                visual.Swing(1, .8f); Fx.Puff(tr.transform.position, new Color(.72f, .42f, .2f), 5, .4f, 4f);
                if (sigHits >= 5) { match.Popup("AFİYET OLSUN!", tr.transform.position, new Color(1f, .8f, .4f), 1f); SigHit(tr, 6f, fwd * 9f + Vector3.up * 4f, .8f, true); EndSig(false); } else SigHit(tr, 3f, Vector3.zero, 1f);
                break;

            // Kral: gökten taht iner, üstüne oturur
            case 15:
                if (sigPhase == 0)
                {
                    Stop();
                    var t = match.NearestEnemy(this, 6f);
                    if (t == null || t.Held) { if (sigT > .25f) EndSig(true); break; }
                    sigTarget = t; sigPhase = 1; sigT = 0f;
                    DropProp();
                    prop = SigProp.Make("taht", null, Vector3.zero, match.ArenaRoot, 1.15f);
                    Vector3 g = t.transform.position; g.y = 0;
                    prop.FallTo(g + Vector3.up * 8f, g);
                    break;
                }
                if (sigPhase == 1)
                {
                    Stop();
                    if (prop == null) { EndSig(false); break; }
                    if (!prop.Landed && sigT < 1f) break;
                    Vector3 at = prop.transform.position;
                    Fx.Dust(at + Vector3.up * .1f, 18, 1.3f); Fx.Ring(at + Vector3.up * .3f, 5f, new Color(1f, .8f, .2f)); match.Shake(.6f); Sfx.Play(Sfx.Kind.Heavy, at);
                    Vector3 d = tr.transform.position - at; d.y = 0;
                    if (tr.KnockedOut || tr.Held || d.magnitude > 1.2f || tr.Evades(this)) { sigTarget = null; EndSig(true); break; } // kaçabilir
                    var keep = prop; Grab(tr); sigPhase = 2; prop = keep;
                    tr.flatT = 1.6f; sigFrom = at; Pose = SigPose.Otur;
                    SigHit(tr, 8f, Vector3.zero, 1f);
                    break;
                }
                if (!Holding()) break;
                Body.linearVelocity = Vector3.zero; Body.position = transform.position = sigFrom + Vector3.up * 1.75f;
                tr.holdPos = sigFrom + Vector3.up * .5f; tr.flatT = Mathf.Max(tr.flatT, .3f);
                if (sigT < sigNext + .3f) break;
                sigNext += .32f; sigHits++;
                Fx.Puff(sigFrom, new Color(1f, .8f, .15f), 8, .5f, 3f); visual.Hit(Vector3.up, .5f, 0);
                if (sigHits >= 3) { SigHit(tr, 5f, fwd * 6f + Vector3.up * 3f, .9f, true); Body.AddForce(-fwd * 3f + Vector3.up * 3f, ForceMode.VelocityChange); EndSig(false); } else SigHit(tr, 3f, Vector3.zero, 1f);
                break;
            // Rockçı: koşup yakalar, gitarla üç kez çalar
            case 16:
                if (sigPhase == 0) { Dash(11f, 1.4f, .45f); break; }
                if (!Holding()) break;
                Stop();
                Hold(new Vector3(0, -.1f, 1.05f), Quaternion.Euler(0, 180, 0));
                if (prop != null) prop.Turn = Quaternion.Euler(Mathf.Sin(sigT * 14f) * 70f, 0, -40);
                if (sigT < sigNext + .3f) break;
                sigNext += .3f; sigHits++;
                visual.Swing(1, 1.2f); Fx.Ring(tr.transform.position + Vector3.up * .4f, 2.5f, new Color(1f, .35f, .9f)); Sfx.Play(Sfx.Kind.Ding, tr.transform.position, .8f, .6f + sigHits * .2f);
                match.Popup(sigHits < 3 ? "DIRIIİNG!" : "SAHNEDEN İN!", tr.transform.position, new Color(1f, .5f, 1f), .7f);
                if (sigHits >= 3) { SigHit(tr, 6.5f, fwd * 11f + Vector3.up * 5f, .8f, true); EndSig(false); } else SigHit(tr, 3.6f, Vector3.zero, 1f);
                break;

            // Futbolcu: yerden kayarak girer, ilk değdiğini havaya uçurur
            case 17:
            {
                Run(13.5f);
                if (Random.value < dt * 30f) Fx.Dust(transform.position + Vector3.down * .85f, 2, .7f);
                var t = Catch(1.55f, .1f);
                if (t != null)
                {
                    Grabless(t); Fx.Ring(t.transform.position, 3f, Color.white);
                    SigHit(t, 10f, fwd * 5f + Vector3.up * 9f, 1.1f);
                    Body.linearVelocity = Vector3.zero; EndSig(false);
                }
                else if (sigT > .5f) EndSig(true);
                break;
            }

            // Büyücü: rakibin üstüne bulut çağırır, bulut yavaşça izler, üç şimşek; kaçan kurtulur
            case 18:
                Stop();
                if (sigPhase == 0)
                {
                    if (sigT < .3f) break;
                    var t = match.NearestEnemy(this, 7.5f);
                    if (t == null) { EndSig(true); break; }
                    sigTarget = t; sigPhase = 1; sigT = 0f; sigNext = .45f;
                    sigFrom = t.transform.position; sigFrom.y = 0;
                    var cl = SigProp.Make("bulut", null, Vector3.zero, match.ArenaRoot, 1.1f); cl.transform.position = sigFrom + Vector3.up * 4.2f; cl.Life(2.2f);
                    match.Popup(sig.Shout, transform.position + Vector3.up * .8f, new Color(.6f, .9f, 1f), 1f); Sfx.Play(Sfx.Kind.Whoosh, sigFrom, 2f, .6f);
                    break;
                }
                if (tr == null || tr.KnockedOut) { EndSig(false); break; }
                {
                    Vector3 want = tr.transform.position; want.y = 0;
                    sigFrom = Vector3.MoveTowards(sigFrom, want, dt * 2.6f);
                    if (Random.value < dt * 12f) Fx.Puff(sigFrom + Vector3.up * 3.8f + Random.insideUnitSphere * .6f, new Color(.3f, .3f, .38f, .8f), 1, .8f, 1f);
                    if (sigT < sigNext) break;
                    sigNext += .38f; sigHits++;
                    var bolt = SigProp.Make("simsek", null, Vector3.zero, match.ArenaRoot, 1f); bolt.transform.position = sigFrom; bolt.Life(.16f);
                    Fx.Puff(sigFrom + Vector3.up * .3f, new Color(1f, .95f, .5f), 8, .4f, 5f); Sfx.Play(Sfx.Kind.Heavy, sigFrom, .8f, 1.5f); match.Shake(.2f);
                    Vector3 d = tr.transform.position - sigFrom; d.y = 0;
                    if (d.magnitude < 1.25f && !tr.Evades(this))
                    {
                        match.Popup(sigHits < 3 ? "ÇAT!" : "KAPUT!", tr.transform.position + Vector3.up * .6f, new Color(1f, 1f, .5f), .7f);
                        if (sigHits >= 3) { SigHit(tr, 7f, Vector3.up * 6f + d.normalized * 3f, .9f); EndSig(false); } else SigHit(tr, 4f, Vector3.zero, .35f);
                    }
                    else if (sigHits >= 3) { match.Popup("KAÇTI!", tr.transform.position, Color.gray, .7f); EndSig(false); }
                }
                break;
            // Tenisçi: hedefe üç güdümlü servis; son top yere yatırır, kaçan kurtulur
            case 19:
                Stop();
                if (sigPhase == 0)
                {
                    if (sigT < .25f) break;
                    var t = match.NearestEnemy(this, 9f);
                    if (t == null) { EndSig(true); break; }
                    sigTarget = t; sigPhase = 1; sigT = 0f; sigNext = 0f;
                    match.Popup(sig.Shout, transform.position + Vector3.up * .8f, new Color(.85f, 1f, .3f), .9f);
                    break;
                }
                if (tr == null || tr.KnockedOut || sigT > 3.2f) { EndSig(false); break; }
                Face(tr.transform.position);
                if (prop != null) prop.Turn = Quaternion.Euler(-20 + Mathf.Max(0f, .2f - (sigT - sigNext)) * 400f, 0, -30);
                if (ball == null)
                {
                    if (sigT < sigNext) break;
                    visual.Swing(1, 1.2f); Sfx.Play(Sfx.Kind.Kick, transform.position, 1f, 1.7f);
                    ball = SigProp.Make("tenistop", null, Vector3.zero, match.ArenaRoot, .45f);
                    ball.transform.position = transform.position + Vector3.up * .9f + fwd * .7f;
                    break;
                }
                {
                    Vector3 aim = tr.transform.position + Vector3.up * .25f;
                    ball.transform.position = Vector3.MoveTowards(ball.transform.position, aim, dt * 21f);
                    if (Random.value < dt * 25f) Fx.Puff(ball.transform.position, new Color(.85f, 1f, .3f, .7f), 1, .2f, .5f);
                    if ((ball.transform.position - aim).magnitude > .5f) break;
                    ball.Closing = true; ball = null; sigHits++; sigNext = sigT + .22f;
                    if (tr.Evades(this)) { match.Popup("OUT!", tr.transform.position, Color.gray, .6f); if (sigHits >= 3) EndSig(false); break; }
                    Fx.Ring(tr.transform.position, 2f, new Color(.85f, 1f, .3f));
                    match.Popup(sigHits < 3 ? "POK!" : "AAAS!", tr.transform.position + Vector3.up * .6f, new Color(.85f, 1f, .3f), .7f);
                    if (sigHits >= 3) { SigHit(tr, 7f, fwd * 8f + Vector3.up * 4f, .8f); EndSig(false); } else SigHit(tr, 4.5f, fwd * 1.5f, .3f);
                }
                break;
            default: EndSig(false); break;
        }
    }

    void Grabless(Fighter t)
    {
        match.Popup(sig.Shout, t.transform.position + Vector3.up * .6f, Color.white, 1.1f);
        match.Slow(this, t, .45f, .25f);
    }

    /// İlerledikçe özel vuruş 2-3 kişiye sıçrar: büyük darbe yakındaki diğer rakiplere de gider.
    public int SigTargets = 1;
    void Chain(Fighter first, float dmg, Vector3 push, float down)
    {
        var hit = new System.Collections.Generic.List<Fighter> { first };
        for (int n = 1; n < SigTargets; n++)
        {
            Fighter best = null; float bd = 4.5f;
            foreach (var f in match.Fighters)
            {
                if (f == null || f == this || hit.Contains(f) || f.KnockedOut || f.Held || SameTeam(f)) continue;
                float d = (f.transform.position - first.transform.position).magnitude;
                if (d < bd) { bd = d; best = f; }
            }
            if (best == null) break;
            hit.Add(best);
            Vector3 dir = best.transform.position - first.transform.position; dir.y = 0f;
            dir = dir.sqrMagnitude > .01f ? dir.normalized : transform.forward;
            CountHit(best);
            best.SuperHit(this, dmg * Power * .8f, dir * Mathf.Max(4f, push.magnitude * .7f) + Vector3.up * 3f, 0f);
            if (!best.KnockedOut) { best.downTimer = Mathf.Max(down, .6f); best.Release(); }
            Vector3 a = first.transform.position + Vector3.up, b = best.transform.position + Vector3.up;
            for (int i = 0; i <= 6; i++) Fx.Puff(Vector3.Lerp(a, b, i / 6f) + Random.insideUnitSphere * .15f, new Color(1f, .85f, .3f, .95f), 1, .3f, .6f);
            Fx.Ring(best.transform.position + Vector3.up * .3f, 1.4f, new Color(1f, .8f, .3f));
            match.Popup("ZİNCİR x" + (n + 1) + "!", best.transform.position + Vector3.up * .6f, new Color(1f, .85f, .3f), 1f);
        }
    }

    Fighter OtherEnemy(Fighter not)
    {
        Fighter best = null; float bd = 99f;
        foreach (var f in match.Fighters)
        {
            if (f == this || f == not || f.KnockedOut || SameTeam(f)) continue;
            float d = (f.transform.position - transform.position).magnitude;
            if (d < bd) { bd = d; best = f; }
        }
        return best;
    }
}
