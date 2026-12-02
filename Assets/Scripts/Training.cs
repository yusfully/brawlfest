using UnityEngine;

/// Antrenman: seçilen karakterle kum torbasına karşı hareketleri tek tek öğretir.
public static class Training
{
    public class Step { public string Title, Touch, Keys; public System.Func<Fighter, bool> Done; }

    public static int Index; public static float DoneAt = -9f, StartedAt;
    static Vector3 lastPos; static float walked, guardT;
    static bool reeled, punished, sawTired; static float bagHp; // sersemletme, açık vereni cezalandırma, yorulup soluklanma

    static bool Limb(Fighter f, params Move[] ms)
    {
        for (int i = 0; i < 4; i++) { var l = f.Limbs[i]; if (!l.Attacking) continue; foreach (var m in ms) if (l.Move == m) return true; }
        return false;
    }

    static bool AirSpin(Fighter f) { foreach (var l in f.Limbs) if (l.Attacking && l.Air) return true; return false; }

    public static Step[] For(Fighter f)
    {
        var st = f.Style; var sig = SigMove.For(f.Kit);
        return new[]
        {
            new Step { Title = "YÜRÜ", Touch = "Sol başparmakla ekranın solunda kaydır", Keys = "Ok tuşları", Done = p => walked > 4f },
            new Step { Title = "YUMRUK", Touch = "YUMRUK düğmesine dokun", Keys = "A veya S", Done = p => Limb(p, Move.Yumruk) },
            new Step { Title = st.SpinKick ? "DÖNEREK TEKME" : "TEKME", Touch = "TEKME düğmesine dokun", Keys = "D veya F", Done = p => Limb(p, Move.Tekme, Move.DonenTekme) },
            new Step { Title = "AĞIR YUMRUK", Touch = "YUMRUK'u basılı tut, sonra bırak", Keys = "A'yı basılı tut, bırak", Done = p => Limb(p, Move.KocaYumruk) },
            new Step { Title = "ÇELME", Touch = "EĞİL'e dokun, hemen ardından TEKME", Keys = "E", Done = p => Limb(p, Move.Celme) },
            new Step { Title = "KORUN", Touch = "Rakip yumruk sallarken çubuğu geri çek", Keys = "Shift'i basılı tut", Done = p => guardT > .5f },
            new Step { Title = "EĞİL", Touch = "EĞİL'i basılı tut: yumruk üstünden geçer", Keys = "Z", Done = p => p.Ducking },
            new Step { Title = "ZIPLA", Touch = "ZIPLA'ya dokun · havadayken TEKME = uçan tekme", Keys = "Telefonda", Done = p => !TouchPad.Enabled || p.Body.linearVelocity.y > 2.5f },
            new Step { Title = "KAÇ", Touch = "Bir yöne kaydırırken KAÇ'a bas", Keys = "Ok + Boşluk", Done = p => p.Dodging },
            new Step { Title = "DÖNEN YUMRUK", Touch = "Parmağını YUMRUK'tan KAÇ'a kaydır", Keys = "Q", Done = p => Limb(p, Move.DonenYumruk) },
            // kaydırma kombolar: parmağı bir düğmeden komşusuna kaydır
            new Step { Title = "DÖNEN TEKME", Touch = "Parmağını TEKME'den ZIPLA'ya kaydır: yerdekine de vurur", Keys = "W", Done = p => AirSpin(p) },
            new Step { Title = "YUMRUK-TEKME: " + st.Punch, Touch = "Parmağını YUMRUK'tan TEKME'ye kaydır", Keys = "Geri, ileri + A", Done = p => p.StyleMoveNow == 1 },
            new Step { Title = "TEKME-YUMRUK: " + st.Kick, Touch = "Parmağını TEKME'den YUMRUK'a kaydır", Keys = "Geri, ileri + D", Done = p => p.StyleMoveNow == 2 },
            // seri dayak, açık verme, yorgunluk
            new Step { Title = "SERSEMLET", Touch = "Rakibe art arda 3 kez vur: yıldızlar görür, yere düşer", Keys = "A'ya art arda 3 kez bas", Done = p => reeled },
            new Step { Title = "KORUN, SONRA VUR", Touch = "Rakip kombo yaparken geri çek. Açık verince hemen YUMRUK at", Keys = "Kombo gelirken Shift, sonra A", Done = p => punished },
            new Step { Title = "YORUL, SOLUKLAN", Touch = "Durmadan vur: yorulunca kolların düşer. Biraz bekle, nefeslen", Keys = "A'ya durmadan bas, sonra bekle", Done = p => sawTired && !p.Tired },
            new Step { Title = "TUZAK: " + Gear.TrapFor(f.Kit).Name, Touch = "Parmağını EĞİL'den YUMRUK'a kaydır: ayağının dibine kurar", Keys = "B", Done = p => TrapProp.CountFor(p) > 0 },
            new Step { Title = "TUTMA", Touch = "Rakibin dibine kadar yürü, YUMRUK'a bas: yakalar, yere yatırır", Keys = "Rakibin dibinde A", Done = p => p.InDive },
            new Step { Title = "ÖZEL TUTUŞ: " + sig.Name, Touch = "Rakibe yakınken küçük ÖZEL düğmesine dokun", Keys = "X", Done = p => p.InSig && !p.InDive },
            new Step { Title = "ATIŞ: " + Gear.ShotFor(f.Kit).Name, Touch = "Küçük ATIŞ düğmesine dokun", Keys = "V", Done = p => p.StyleMoveNow == 3 },
            new Step { Title = "SÜPER: " + f.Kit.SuperName, Touch = "Halka dolunca SÜPER'e bas", Keys = "R", Done = p => p.SuperUses > 0 || p.match.SuperBusy },
        };
    }

    public static void Begin() { Analiz.Ilerleme("Start", "antrenman"); Index = 0; DoneAt = -9f; walked = guardT = 0f; reeled = punished = sawTired = false; lastPos = Vector3.zero; StartedAt = Time.unscaledTime; }

    /// Her kare: ilerlemeyi say, adım bitince sıradakine geç.
    public static void Tick(MatchManager m)
    {
        Fighter me = null, bag = null;
        foreach (var f in m.Fighters) if (f != null) { if (f.IsHuman) me = f; else bag = f; }
        if (me == null) return;
        foreach (var f in m.Fighters) if (f != null && f.Hp < f.MaxHp * .4f) f.TrainHeal(); // antrenmanda kimse düşmez
        if (lastPos != Vector3.zero) walked += Vector3.Distance(Flat(me.transform.position), Flat(lastPos));
        lastPos = me.transform.position;
        guardT = me.IsGuarding ? guardT + Time.deltaTime : 0f;
        var steps = For(me);
        string now = Index < steps.Length ? steps[Index].Title : "";
        DummySeat.Swing = now == "KORUN";
        DummySeat.Combo = now == "KORUN, SONRA VUR";
        if (bag != null)
        {
            reeled |= now == "SERSEMLET" && bag.Reeling;
            if (now == "KORUN, SONRA VUR" && bag.Exposed && bag.Hp < bagHp - .01f) punished = true; // açık verene vurdu
            bagHp = bag.Hp;
        }
        sawTired |= now == "YORUL, SOLUKLAN" && me.Tired;
        if (Index >= steps.Length) return;
        if (Index == steps.Length - 1 && me.Super < 100f && !me.SuperSpent) me.GainSuper(1000f); // süper adımında süperi doldur
        if (DoneAt < 0f && steps[Index].Done(me)) { Analiz.Ilerleme("Complete", "antrenman", "adim" + (Index + 1)); if (Index == steps.Length - 1) Analiz.Olay("antrenman:bitti", Mathf.Round(Time.unscaledTime - StartedAt)); DoneAt = Time.unscaledTime; Sfx.Play(Sfx.Kind.Ding, me.transform.position); m.Popup("AFERİN!", me.transform.position + Vector3.up, new Color(.5f, 1f, .5f), 1f); }
        if (DoneAt > 0f && Time.unscaledTime - DoneAt > 1.3f) { Index++; DoneAt = -9f; walked = 0f; reeled = punished = sawTired = false; }
    }
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
}

/// Kum torbası: hiçbir şey yapmaz; KORUN adımında arada bir yumruk sallar (geri çekince korunmayı görmek için),
/// KORUN, SONRA VUR adımında yakındaysan arada bir kombo yapar (gardla karşılayınca açık verir).
public class DummySeat : ISeatInput
{
    public static bool Swing, Combo;
    float comboAt = -9f; int n;
    public SeatIntent Read(Fighter body, Seat seat)
    {
        var i = default(SeatIntent);
        if (Swing && Mathf.Repeat(Time.time, 1.6f) < .12f) i.SetHeld(1, true);
        if (Combo && Time.time - comboAt > 3.6f && !body.InStyle && !body.Exposed && !body.Down && body.match.NearestEnemy(body, 2.6f) != null)
        {
            var m = n % 2 == 0 ? Move.KomboYumruk : Move.KomboTekme;
            if (body.StyleReady(m)) { comboAt = Time.time; n++; i.HasWant = true; i.WantLimb = m == Move.KomboYumruk ? 0 : 2; i.WantMove = m; }
        }
        return i;
    }
}
