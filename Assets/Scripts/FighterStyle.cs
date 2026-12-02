using UnityEngine;

/// Stil hareketleri: kombo yumruk, kombo tekme, fırlatma. Kademe (karakter seviyesi) arttıkça vuruş sayısı ve gücü artar.
public partial class Fighter
{
    Move styleWant; float styleWantUntil = -9f;
    int styleMove; // 0 yok, 1 kombo yumruk, 2 kombo tekme, 3 fırlatma
    float styleT, styleNext, cdPunch, cdKick, cdThrow;
    int styleHits, styleLimb; Fighter styleTarget;
    public bool InStyle => styleMove != 0;
    public int StyleMoveNow => styleMove;
    public FightStyle Style => FightStyle.For(Kit);
    public float ThrowCdFrac => Mathf.Clamp01(cdThrow / 5f);
    public bool StyleReady(Move m) => m == Move.KomboYumruk ? cdPunch <= 0f : m == Move.KomboTekme ? cdKick <= 0f : cdThrow <= 0f;
    /// Yerel oyuncunun isabetleri hedeflere sayılır.
    public bool Mine => match.net.IsClient ? NetOwner == match.net.MyId : IsHuman;

    static bool IsStyle(Move m) => m == Move.KomboYumruk || m == Move.KomboTekme || m == Move.Firlat;
    float TierMul => 1f;
    Upgrades.Up StyleUp => styleMove == 1 ? Upgrades.Up.KomboYumruk : styleMove == 2 ? Upgrades.Up.KomboTekme : Upgrades.Up.Firlat;
    int ThrowCount => 1 + (V(Upgrades.Up.Firlat) >= 2 ? 1 : 0) + (V(Upgrades.Up.Firlat) >= 4 ? 1 : 0);

    void StyleCooldowns(float dt) { cdPunch -= dt; cdKick -= dt; cdThrow -= dt; }

    /// Basılan stil hareketini başlatmaya çalışır.
    bool TryStartStyle()
    {
        if (Time.time > styleWantUntil || styleMove != 0 || sig != null || !Grounded()) return false;
        var m = styleWant; styleWantUntil = -9f;
        if (!StyleReady(m)) { match.Popup("DAHA HAZIR DEĞİL", transform.position, Color.gray, .6f); return false; }
        styleMove = m == Move.KomboYumruk ? 1 : m == Move.KomboTekme ? 2 : 3;
        styleT = 0f; styleNext = .05f; styleHits = 0;
        // ilk vuruş boştaki koldan/bacaktan çıksın: az önce başlayan düz vuruşla aynı uzva binip görünmez olmasın
        if (styleMove == 1) styleLimb = Limbs[1].Attacking && !Limbs[0].Attacking ? 1 : 0;
        else if (styleMove == 2) styleLimb = Limbs[3].Attacking && !Limbs[2].Attacking ? 3 : 2;
        styleTarget = match.NearestEnemy(this, styleMove == 3 ? 14f : 3.4f);
        if (styleMove == 1) cdPunch = 6f; else if (styleMove == 2) cdKick = 7f; else cdThrow = 5f;
        if (styleMove != 3) Spend(tune.staminaCombo); // art arda kombo yoran
        var st = Style;
        string name = styleMove == 1 ? st.Punch : styleMove == 2 ? st.Kick : st.Throw;
        match.Popup(Upgrades.PrefixFor(KitIdx, V(StyleUp)) + name, transform.position + Vector3.up * 1.2f, styleMove == 3 ? new Color(1f, .85f, .3f) : new Color(1f, .5f, 1f), 1f);
        if (styleTarget != null && styleMove != 3)
        {
            Vector3 d = styleTarget.transform.position - transform.position; d.y = 0;
            if (d.sqrMagnitude > .01f) Body.MoveRotation(Quaternion.LookRotation(d.normalized));
            Push(d.normalized * Mathf.Clamp(d.magnitude * 3f, 2f, 7f));
        }
        Sfx.Play(Sfx.Kind.Whoosh, transform.position, 1f, 1.1f);
        return true;
    }

    /// Stil hareketi kare kare.
    void UpdateStyle(float dt)
    {
        styleT += dt;
        int sv = V(StyleUp);
        VerAura(sv, dt); VerGrow(styleMove == 3 ? 1f : VerSize(sv));
        var st = Style;
        var t = styleTarget;
        if (t != null && (t.KnockedOut || t.Held)) t = styleTarget = null;
        Vector3 fwd = transform.forward;
        if (t != null) { Vector3 d = t.transform.position - transform.position; d.y = 0; if (d.sqrMagnitude > .01f) { fwd = d.normalized; Body.MoveRotation(Quaternion.Slerp(Body.rotation, Quaternion.LookRotation(fwd), dt * 12f)); } }

        if (styleMove == 3) // fırlatma: kademe kadar eşya, her biri ayrı rakibe
        {
            if (styleT >= styleNext && styleHits < ThrowCount)
            {
                styleNext = styleT + .22f;
                int arm = styleHits % 2;
                Animate(arm, Move.KocaYumruk, .3f);
                var target = PickThrowTarget(styleHits);
                if (styleHits == 0) VerExtra(V(Upgrades.Up.Firlat), target);
                VerHitFx(V(Upgrades.Up.Firlat), visual.End(arm).position, .6f);
                Thrown.Spawn(this, target, st, 7f * Power * Kit.Power * U(Upgrades.Up.Firlat) * (V(Upgrades.Up.Firlat) >= 5 ? 1.6f : 1f), match.ArenaRoot, styleHits * .1f);
                Sfx.Play(Sfx.Kind.Whoosh, transform.position, 1f, 1.3f);
                styleHits++;
            }
            if (styleT > .25f + ThrowCount * .22f) { styleMove = 0; VerGrow(1f); }
            return;
        }

        // Sıraya göre karışık kombo: VUR→TEKME önce yumruklar sonra tekmeler, TEKME→VUR önce tekmeler sonra yumruklar.
        bool kickFirst = styleMove == 2;
        var up = kickFirst ? Upgrades.Up.KomboTekme : Upgrades.Up.KomboYumruk;
        int ver = V(up);
        int hits = 2 + ver; // ilk halinde 2 vuruş; her gelişim +1
        if (styleT < styleNext) return;
        bool last = styleHits >= hits;
        bool kick = last ? !kickFirst : ComboKickAt(kickFirst, styleHits, hits); // bitiriş hep ikinci tuşun hareketi
        float gap = kick ? .17f : .12f;
        styleNext = styleT + gap;
        Move anim = kick ? Move.Tekme : Move.Yumruk;
        if (last) anim = kick ? (ver >= 3 ? Move.UcanTekme : ver >= 2 ? Move.DonenTekme : st.KickEnd == FightStyle.Finish.Launch ? Move.UcanTekme : Move.Tekme) : Move.KocaYumruk;
        else if (ver >= 5 && styleHits == hits - 1) anim = kick ? Move.DonenTekme : Move.KocaYumruk;
        bool legMove = anim == Move.UcanTekme || anim == Move.DonenTekme || anim == Move.Tekme;
        styleLimb = legMove ? (styleLimb == 2 ? 3 : 2) : (styleLimb == 0 ? 1 : 0);
        if (legMove && anim != Move.Tekme) styleLimb = 3;
        Animate(styleLimb, anim, last ? .34f : gap * 1.5f);
        if (last && !kick && ver >= 2) Animate(1 - styleLimb, Move.KocaYumruk, .34f); // çift yumruk bitirişi
        if (t != null && (t.transform.position - transform.position).magnitude < (kick ? 2.3f : 2f) * Kit.Reach)
        {
            if (t.BlocksFrom(this)) // kombo gardda kaldı: karşılayan az yer, kombocu açık verir
            {
                t.Guard = Mathf.Max(1f, t.Guard - 6f);
                Sfx.Play(Sfx.Kind.Block, t.transform.position);
                Fx.Block(t.transform.position + t.transform.forward * .6f + Vector3.up * .35f);
                match.Popup("KORUNDU!", t.transform.position + Vector3.up * .7f, new Color(.45f, .75f, 1f), .9f);
                Expose();
                return;
            }
            if (!last)
            {
                t.SuperHit(this, (kick ? 2.6f : 2.1f) * Power * Kit.Power * TierMul * U(up), fwd * .6f, 0f);
                t.stunTimer = Mathf.Max(t.stunTimer, gap + .12f); t.HitFreeze(.04f);
                VerHitFx(ver, t.transform.position + Vector3.up, .5f);
                Sfx.Play(kick ? Sfx.Kind.Kick : Sfx.Kind.Punch, t.transform.position, 1f, 1f + styleHits * .06f);
                match.Popup(kick ? "TEKME!" : "YUMRUK!", t.transform.position + Vector3.up * (1.1f + styleHits * .12f), kick ? new Color(1f, .75f, .3f) : new Color(1f, .5f, 1f), .5f);
            }
            else
            {
                var end = kick ? st.KickEnd : (ver >= 3 ? FightStyle.Finish.Launch : st.PunchEnd); // 3. gelişimde yumruk bitirişi havaya uçurur
                Vector3 push = end == FightStyle.Finish.Launch ? fwd * 3f + Vector3.up * 10f
                             : end == FightStyle.Finish.Blast ? fwd * 12f + Vector3.up * 3f
                             : end == FightStyle.Finish.Sweep ? fwd * 2.5f + Vector3.up * 2f
                             : -fwd * 4f + Vector3.up * 9f; // atış: omuz üstünden arkaya
                if (ver >= 4) push *= 1.5f;
                float fin = 8f * Power * Kit.Power * U(up);
                Vector3 tp = t.transform.position + Vector3.up * 1f;
                if (ver >= 2) fin *= 1.1f;
                VerHitFx(ver, tp);
                if (ver >= 5) AreaHit(t.transform.position, 2.6f, fin * .4f, 6f, 3f, 0f);
                t.SuperHit(this, fin, push, .5f);
                VerExtra(ver, t);
                if (ver >= 3 && !t.KnockedOut) t.stunTimer = Mathf.Max(t.stunTimer, .5f);
                if (end == FightStyle.Finish.Sweep || end == FightStyle.Finish.Slam) { t.downTimer = Mathf.Max(t.downTimer, 1f); t.Release(); }
                match.Popup(end == FightStyle.Finish.Slam ? "İPPON!" : "KOMBO x" + (hits + 1) + "!", t.transform.position + Vector3.up * .7f, new Color(1f, .6f, 1f), 1.1f);
                match.Shake(.25f);
                Sfx.Play(Sfx.Kind.Heavy, t.transform.position);
                if (Mine) Goals.Count(Goals.Kind.Kombo);
            }
            CountHit(t);
        }
        styleHits++;
        if (last) { styleMove = 0; VerGrow(1f); }
    }

    /// Kombonun i. vuruşu tekme mi: ilk yarısı ilk tuşun hareketi, ikinci yarısı ikinci tuşun.
    public static bool ComboKickAt(bool kickFirst, int i, int hits) => i < (hits + 1) / 2 ? kickFirst : !kickFirst;
    /// Kombonun hareket sırası (test ve önizleme için): Y = yumruk, T = tekme, son harf bitiriş.
    public static string ComboOrder(bool kickFirst, int hits) { var sb = new System.Text.StringBuilder(); for (int i = 0; i < hits; i++) sb.Append(ComboKickAt(kickFirst, i, hits) ? 'T' : 'Y'); sb.Append(kickFirst ? 'Y' : 'T'); return sb.ToString(); }

    /// Uzuv salınımı (hasarı stil hareketi verir; normal çarpışma vurmasın).
    void Animate(int limb, Move mv, float len)
    {
        freeSwing = true;
        StartAttack(limb, mv == Move.KocaYumruk || mv == Move.DonenTekme ? 1f : 0f, false, mv);
        freeSwing = false;
        var l = Limbs[limb];
        foreach (var f in match.Fighters) if (f != null) l.Hit.Add(f);
        l.Length = l.Timer = len;
        visual.Swing(limb, (mv == Move.Yumruk || mv == Move.Tekme) && len < .3f ? .5f : .9f); // bitiriş tekmesi geniş savrulur
    }

    Fighter PickThrowTarget(int n)
    {
        var list = new System.Collections.Generic.List<Fighter>();
        foreach (var f in match.Fighters) if (f != null && f != this && !f.KnockedOut && !SameTeam(f)) list.Add(f);
        if (list.Count == 0) return null;
        list.Sort((a, b) => (a.transform.position - transform.position).sqrMagnitude.CompareTo((b.transform.position - transform.position).sqrMagnitude));
        return list[n % list.Count];
    }

    public void ThrowLanded(Fighter t) { CountHit(t); GainSuper(4f * match.SuperRate); if (Mine) Goals.Count(Goals.Kind.Firlat); }
    void EndStyle() { styleMove = 0; styleWantUntil = -9f; VerGrow(1f); }
}
