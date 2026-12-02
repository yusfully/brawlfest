using UnityEngine;

public enum SuperMove { Kement, AciBiber, Smac, Bomba, KumFirtinasi, EriyenPeynir, Yercekimsiz, Nara, GolgeBaskini, TopAtisi, ZorlaDans, DevIgne, GobekBombasi, TerlikYagmuru, DonerFirtinasi, VergiMemuru, GitarSolosu, Rovesata, Simsek, AsServis, SarhosYumruk, GazBombasi, CanliYayin }

/// Karakterin görünüşü, avantajı ve süper hareketi. Yeni karakter = bu listeye yeni satır + Costume.Dress içinde kostüm.
public class CharacterKit
{
    public string Name, Perk, SuperName;
    public Color Skin;
    public Vector3 Scale;
    public PrimitiveType Shape;
    public SuperMove Super;
    public float Size = 1f, Power = 1f, Speed = 1f, Reach = 1f, Jump = 1f, Guard = 1f, Hp = 1f, Heavy = 1f, Weight = 1f, SuperGain = 1f, DodgeCd = 1f, Parry = 1f, Thorns, Regen, SpinReach = 1f;
    public bool Peel;

    public static readonly CharacterKit[] All =
    {
        new CharacterKit { Name = "Kovboy Patates", Perk = "Uzun kol: menzil +%12", SuperName = "KEMENT", Super = SuperMove.Kement, Reach = 1.12f,
            Skin = new Color(.80f,.60f,.34f), Scale = new Vector3(.95f,1.15f,.85f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Meksikalı Turşu", Perk = "Minik ve çok hızlı: hız +%40, can -%25", SuperName = "EJDER NEFESİ", Super = SuperMove.AciBiber, Size = .7f, Hp = .75f, Power = .85f, Speed = 1.4f, Weight = 1.3f,
            Skin = new Color(.38f,.64f,.22f), Scale = new Vector3(.66f,.66f,.66f), Shape = PrimitiveType.Capsule },
        new CharacterKit { Name = "Basketçi Domates", Perk = "Yüksek zıplama, menzil +%6", SuperName = "SMAÇ", Super = SuperMove.Smac, Jump = 1.4f, Reach = 1.06f,
            Skin = new Color(.93f,.26f,.18f), Scale = new Vector3(1.05f,1f,1.02f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Asker Limon", Perk = "Sağlam gard +%45", SuperName = "BOMBA YAĞMURU", Super = SuperMove.Bomba, Guard = 1.45f,
            Skin = new Color(.97f,.90f,.30f), Scale = new Vector3(.85f,1.18f,.85f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Çöl Beyi Yumurta", Perk = "İri ve dayanıklı: can +%25, yavaş", SuperName = "KUM HORTUMU", Super = SuperMove.KumFirtinasi, Size = 1.15f, Speed = .88f, Hp = 1.25f, Weight = .8f,
            Skin = new Color(.96f,.86f,.70f), Scale = new Vector3(.90f,1.22f,.90f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Aşçı Kaşar", Perk = "Cam top: vuruş +%40, can -%30", SuperName = "DEV TOST", Super = SuperMove.EriyenPeynir, Power = 1.4f, Hp = .7f, Heavy = 1.2f,
            Skin = new Color(1f,.79f,.22f), Scale = new Vector3(.92f,1f,.62f), Shape = PrimitiveType.Cube },
        new CharacterKit { Name = "Astronot Patlıcan", Perk = "Ufak ve uçarı: hız +%22, süzülür ama kolay savrulur", SuperName = "UFO KAÇIRMASI", Super = SuperMove.Yercekimsiz, Jump = 1.2f, Size = .8f, Speed = 1.22f, Hp = .82f, Weight = 1.4f,
            Skin = new Color(.45f,.2f,.56f), Scale = new Vector3(.72f,.7f,.72f), Shape = PrimitiveType.Capsule },
        new CharacterKit { Name = "Viking Tofu", Perk = "İri ve güçlü: vuruş +%25, can +%30, yavaş", SuperName = "VİKİNG GEMİSİ", Super = SuperMove.Nara, Size = 1.3f, Power = 1.25f, Hp = 1.3f, Weight = .65f, Speed = .8f,
            Skin = new Color(.86f,.80f,.64f), Scale = new Vector3(0.99f,1.05f,0.85f), Shape = PrimitiveType.Cube },
        new CharacterKit { Name = "Ninja Zeytin", Perk = "Küçük gölge: hız +%30, iki kat kaçar, can -%22", SuperName = "BİN KESİK", Super = SuperMove.GolgeBaskini, Size = .84f, Hp = .78f, Power = .95f, DodgeCd = .5f, Speed = 1.3f,
            Skin = new Color(.22f,.27f,.12f), Scale = new Vector3(.82f,1.08f,.82f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Korsan Muz", Perk = "Minik ve hızlı: hız +%28, can -%20, muz kabuğu bırakır", SuperName = "İNSAN TOPU", Super = SuperMove.TopAtisi, Peel = true, Size = .74f, Speed = 1.28f, Hp = .8f, Weight = 1.25f,
            Skin = new Color(1f,.85f,.22f), Scale = new Vector3(.62f,.74f,.62f), Shape = PrimitiveType.Capsule },
        new CharacterKit { Name = "DJ Mantar", Perk = "Süperi %45 hızlı dolar", SuperName = "ZORLA DANS", Super = SuperMove.ZorlaDans, SuperGain = 1.45f,
            Skin = new Color(.93f,.86f,.76f), Scale = new Vector3(.72f,1f,.72f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Doktor Brokoli", Perk = "Yavaş yavaş iyileşir, vuruşu biraz zayıf", SuperName = "DEV İĞNE", Power = .92f, Super = SuperMove.DevIgne, Regen = 1.1f,
            Skin = new Color(.55f,.75f,.3f), Scale = new Vector3(.7f,.95f,.7f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Sumo Karpuz", Perk = "DEV: can +%60, vuruş +%20, çok yavaş, savrulmaz", SuperName = "GÖBEK BOMBASI", Super = SuperMove.GobekBombasi, Size = 1.45f, Power = 1.2f, Hp = 1.6f, Weight = .45f, Speed = .7f,
            Skin = new Color(.2f,.55f,.22f), Scale = new Vector3(1.4f,1.25f,1.34f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Terlikli Teyze Lahana", Perk = "Terlik sert: vuruş +%15, parry iki kat", SuperName = "TERLİK YAĞMURU", Super = SuperMove.TerlikYagmuru, Size = 1.1f, Power = 1.15f, Speed = .92f, Parry = 2f,
            Skin = new Color(.66f,.82f,.48f), Scale = new Vector3(1f,1.05f,1f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Dönerci Biber", Perk = "Dönen vuruşları uzun: +%22", SuperName = "DEV DÖNER", Super = SuperMove.DonerFirtinasi, SpinReach = 1.22f,
            Skin = new Color(.85f,.14f,.1f), Scale = new Vector3(.8f,1.2f,.8f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Kral Ananas", Perk = "Dikenli: hasarın %15'i vurana döner, can +%8", SuperName = "KRAL MÜHRÜ", Hp = 1.08f, Speed = .95f, Super = SuperMove.VergiMemuru, Thorns = .15f,
            Skin = new Color(.9f,.66f,.18f), Scale = new Vector3(.82f,1.12f,.82f), Shape = PrimitiveType.Sphere },
        // Oynadıkça açılanlar (Progress.cs)
        new CharacterKit { Name = "Rockçı Havuç", Perk = "Cam top: vuruş +%35, can -%25", SuperName = "GİTAR SOLOSU", Super = SuperMove.GitarSolosu, Size = .86f, Power = 1.35f, Hp = .75f, Heavy = 1.1f, Speed = 1.08f,
            Skin = new Color(1f,.52f,.12f), Scale = new Vector3(.7f,.8f,.7f), Shape = PrimitiveType.Capsule },
        new CharacterKit { Name = "Futbolcu Köfte", Perk = "Hızlı ayak: hız +%14, çabuk kaçar", SuperName = "RÖVEŞATA", Power = .95f, Super = SuperMove.Rovesata, DodgeCd = .7f, SpinReach = 1.12f, Speed = 1.14f,
            Skin = new Color(.5f,.28f,.16f), Scale = new Vector3(.96f,.96f,.96f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Büyücü Sarımsak", Perk = "Büyülü: gard +%20, süper %25 hızlı, can -%8", SuperName = "ŞİMŞEK BÜYÜSÜ", Hp = .92f, Super = SuperMove.Simsek, Guard = 1.2f, SuperGain = 1.25f,
            Skin = new Color(.95f,.92f,.84f), Scale = new Vector3(.95f,1.02f,.95f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Tenisçi Turp", Perk = "Çevik: hız +%10, menzil +%8, can -%10", SuperName = "AS SERVİSİ", Hp = .9f, Super = SuperMove.AsServis, Reach = 1.08f, Speed = 1.1f,
            Skin = new Color(.9f,.2f,.42f), Scale = new Vector3(.92f,.98f,.92f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Sersem Üzüm", Perk = "Sallanır: kaçışı 2 kat hızlı, can +%10, hız -%8", SuperName = "SERSEM YUMRUK", Hp = 1.1f, Super = SuperMove.SarhosYumruk, DodgeCd = .5f, Speed = .92f,
            Skin = new Color(.45f,.18f,.55f), Scale = new Vector3(1f,1f,1f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Şişko Nohut", Perk = "Tombul: can +%25, ağır vurur +%10, hız -%15", SuperName = "GAZ BOMBASI", Hp = 1.25f, Power = 1.1f, Speed = .85f, Weight = 1.3f, Super = SuperMove.GazBombasi,
            Skin = new Color(.93f,.8f,.5f), Scale = new Vector3(1.28f,1.08f,1.28f), Shape = PrimitiveType.Sphere },
        new CharacterKit { Name = "Gen Z Çikolata", Perk = "Viral: süper %30 hızlı dolar, hız +%8, can -%12", SuperName = "CANLI YAYIN", Hp = .88f, Speed = 1.08f, SuperGain = 1.3f, Super = SuperMove.CanliYayin,
            Skin = new Color(.36f,.2f,.12f), Scale = new Vector3(1.05f,1.12f,.62f), Shape = PrimitiveType.Cube },
    };
    public static int Count => All.Length;

    /// Menüdeki kıyas çubukları (0..1).
    public float PowerStat => Mathf.Clamp01((Power * (1f + (Heavy - 1f) * .5f) - .8f) / .5f);
    public float HpStat => Mathf.Clamp01((Hp - .75f) / .65f);
    public float SpeedStat => Mathf.Clamp01((Speed - .75f) / .5f);
    public float SizeStat => Mathf.Clamp01((Size - .65f) / .85f);
    public string Role => Power >= 1.18f && Hp < 1f ? "CAM TOP" : Hp >= 1.15f && Speed < .95f ? "DEV" : Speed >= 1.12f ? "HIZLI" : Guard > 1.15f || Parry > 1f || Thorns > 0f ? "SAVUNMACI" : "DENGELİ";
    public static CharacterKit Get(int i) => All[((i % All.Length) + All.Length) % All.Length];
}

/// Primitif parçalardan kostümler. r = boksörün görsel kökü, y=0 ayak altı.
public static class Costume
{
    static Transform r;
    static float top, front, wide;

    static Color C(float a, float b, float c) => new Color(a, b, c);
    static Transform P(PrimitiveType t, float x, float y, float z, float sx, float sy, float sz, Color c, float rx = 0, float ry = 0, float rz = 0, float gloss = .25f)
    {
        var p = Make.Part(t, r, new Vector3(x, y, z), new Vector3(sx, sy, sz), Make.Mat(c, gloss, .02f), "Kostum");
        p.localRotation = Quaternion.Euler(rx, ry, rz);
        return p;
    }
    static Transform Cone(float x, float y, float z, float r0, float r1, float h, Color c, float rx = 0, float rz = 0, float sz = 1f)
    {
        var g = new GameObject("Koni").transform;
        g.SetParent(r, false);
        g.localPosition = new Vector3(x, y, z);
        g.localRotation = Quaternion.Euler(rx, 0, rz);
        g.localScale = new Vector3(1, 1, sz);
        g.gameObject.AddComponent<MeshFilter>().sharedMesh = Make.ConeMesh(r0, r1, h);
        g.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Make.Mat(c, .25f, .02f);
        return g;
    }
    const PrimitiveType Sp = PrimitiveType.Sphere, Cu = PrimitiveType.Cube, Cy = PrimitiveType.Cylinder, Ca = PrimitiveType.Capsule;

    static void Moustache(Color c, float w, float y)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            P(Ca, .09f * s * w, y, front * .98f, .1f, .12f * w, .1f, c, 0, 0, 62 * s);
            P(Ca, .24f * s * w, y + .02f, front * .9f, .07f, .09f * w, .07f, c, 0, 0, -50 * s);
        }
    }

    public static void Dress(int index, Transform root, CharacterKit k, Color side)
    {
        r = root;
        top = 1.1f + (k.Shape == Ca ? k.Scale.y : k.Scale.y * .5f);
        front = k.Scale.z * .5f;
        wide = k.Scale.x * .5f;
        Color ink = C(.1f, .08f, .1f), gold = C(1f, .76f, .18f), brown = C(.42f, .24f, .12f), white = C(.84f, .82f, .78f);
        switch (((index % CharacterKit.Count) + CharacterKit.Count) % CharacterKit.Count)
        {
            case 0: // Kovboy
                P(Cy, 0, top - .12f, 0, 1.25f, .025f, 1.05f, brown, 0, 0, 0);
                for (int s = -1; s <= 1; s += 2) P(Ca, .56f * s, top - .06f, 0, .12f, .42f, .12f, brown, 90, 0, 0); // kıvrık kenar
                Cone(0, top - .1f, 0, .4f, .31f, .36f, brown);
                P(Cu, 0, top + .27f, 0, .1f, .06f, .5f, C(.3f, .16f, .08f));
                P(Cy, 0, top - .04f, 0, .83f, .04f, .83f, C(.75f, .15f, .12f));
                P(Cu, 0, top - .03f, .42f, .13f, .12f, .05f, gold, 0, 0, 45, .9f);
                Cone(0, .98f, front * .55f, .03f, .36f, .22f, C(.82f, .16f, .14f), 0, 0, .7f); // boyun fuları
                P(Cu, -wide * .6f, .86f, front * .62f, .26f, .4f, .08f, C(.5f, .3f, .15f), 0, -30, 8);
                P(Cu, wide * .6f, .86f, front * .62f, .26f, .4f, .08f, C(.5f, .3f, .15f), 0, 30, -8);
                P(Cy, wide * .58f, .95f, front * .78f, .17f, .02f, .17f, gold, 90, 0, 0, .9f); // şerif rozeti
                P(Ca, .16f, 1.0f, front * 1.05f, .03f, .16f, .03f, C(.9f, .8f, .4f), 65, 0, 40); // buğday sapı
                break;
            case 1: // Meksikalı: sombrero, bıyık, panço
                P(Cy, 0, top - .1f, 0, 1.75f, .03f, 1.75f, C(.95f, .74f, .3f));
                P(Cy, 0, top - .065f, 0, 1.55f, .01f, 1.55f, C(.85f, .2f, .2f));
                P(Cy, 0, top - .05f, 0, 1.35f, .012f, 1.35f, C(.95f, .74f, .3f));
                Cone(0, top - .08f, 0, .36f, .12f, .55f, C(.95f, .74f, .3f));
                P(Cy, 0, top + .02f, 0, .7f, .05f, .7f, C(.15f, .6f, .35f));
                for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5f; P(Sp, Mathf.Sin(a) * .86f, top - .13f, Mathf.Cos(a) * .86f, .09f, .09f, .09f, i % 2 == 0 ? C(.9f, .2f, .25f) : C(.2f, .65f, .35f)); }
                Moustache(ink, 1.25f, 1.04f);
                Cone(0, .52f, 0, .56f, .28f, .42f, C(.85f, .22f, .2f));
                Cone(0, .56f, 0, .57f, .5f, .07f, gold); Cone(0, .68f, 0, .5f, .43f, .06f, C(.15f, .55f, .4f)); Cone(0, .79f, 0, .43f, .37f, .05f, white);
                break;
            case 2: // Basketçi
                P(Cy, 0, 1.4f, 0, .99f, .07f, .97f, white);
                P(Cu, 0, 1.4f, front * .95f, .16f, .09f, .06f, side);
                Cone(0, .62f, 0, .5f, .54f, .36f, side); // forma
                P(Cu, -.07f, .84f, front * 1.06f, .05f, .22f, .04f, white); P(Cu, -.12f, .92f, front * 1.04f, .08f, .05f, .04f, white, 0, 0, 40);
                P(Cu, .1f, .84f, front * 1.06f, .05f, .22f, .04f, white); P(Cu, .05f, .92f, front * 1.05f, .08f, .05f, .04f, white, 0, 0, 40);
                for (int i = 0; i < 5; i++) { float a = i * 72f * Mathf.Deg2Rad; P(Ca, Mathf.Sin(a) * .16f, top + .02f, Mathf.Cos(a) * .16f, .1f, .16f, .1f, C(.2f, .6f, .25f), Mathf.Cos(a) * 65f, 0, -Mathf.Sin(a) * 65f); } // domates sapı saç
                P(Ca, 0, top + .1f, 0, .08f, .12f, .08f, C(.2f, .5f, .2f));
                { // omuzda basket topu
                    P(Sp, wide * .75f, 1.5f, -.12f, .4f, .4f, .4f, C(.95f, .48f, .12f));
                    P(Cy, wide * .75f, 1.5f, -.12f, .41f, .008f, .41f, ink); P(Cy, wide * .75f, 1.5f, -.12f, .41f, .008f, .41f, ink, 0, 0, 90);
                }
                break;
            case 3: // Asker
                P(Sp, 0, top - .16f, 0, .98f, .62f, .98f, C(.3f, .38f, .2f));
                P(Cy, 0, top - .2f, 0, 1.04f, .035f, 1.04f, C(.25f, .32f, .17f));
                foreach (var v in new[] { new Vector3(.25f, .06f, .3f), new Vector3(-.3f, .02f, .25f), new Vector3(.1f, .12f, -.2f), new Vector3(-.12f, .13f, .12f), new Vector3(.36f, 0, -.1f) })
                    P(Sp, v.x, top - .02f + v.y * .4f, v.z, .24f, .1f, .2f, C(.45f, .42f, .22f));
                P(Cu, 0, 1.06f, front * .55f, wide * 1.7f, .05f, .5f, ink, 14, 0, 0); // çene kayışı
                Cone(0, .56f, 0, .48f, .44f, .38f, C(.36f, .42f, .24f)); // yelek
                for (int i = -2; i <= 2; i++) P(Ca, i * .13f, .84f + i * .05f, front * 1.0f - Mathf.Abs(i) * .03f, .06f, .08f, .06f, gold, 0, 0, 20, .9f); // fişeklik
                P(Cu, -.22f, .68f, front * 1.0f, .17f, .16f, .08f, C(.28f, .32f, .18f)); P(Cu, .24f, .68f, front * .98f, .17f, .16f, .08f, C(.28f, .32f, .18f));
                for (int s = -1; s <= 1; s += 2) P(Cu, .2f * s, 1.16f, front * .93f, .15f, .035f, .05f, ink, 0, 0, 6 * s); // yüz boyası
                break;
            case 4: // Çöl Beyi: kefiye + agal, kaftan
                P(Sp, 0, top - .18f, -.03f, 1.02f, .66f, 1.02f, white);
                P(Cu, 0, 1.12f, -front * .88f, .92f, .95f, .1f, white, -10, 0, 0);
                for (int s = -1; s <= 1; s += 2)
                {
                    P(Cu, (wide + .03f) * s, 1.14f, -.04f, .1f, .82f, .56f, white, 0, 0, 7 * s);
                    P(Cu, (wide + .06f) * s, .76f, -.04f, .1f, .05f, .57f, C(.8f, .25f, .25f), 0, 0, 7 * s);
                    for (int i = 0; i < 3; i++) P(Cu, (wide + .035f) * s, .9f + i * .17f, -.04f, .102f, .03f, .565f, C(.82f, .32f, .32f), 0, 0, 7 * s);
                }
                P(Cy, 0, top - .06f, -.03f, 1.04f, .04f, 1.04f, ink); P(Cy, 0, top + .03f, -.03f, .92f, .04f, .92f, ink);
                Cone(0, .2f, 0, .6f, .44f, .72f, C(.82f, .78f, .68f)); // kaftan
                P(Cu, 0, .6f, front * 1.12f, .05f, .6f, .04f, gold, -10, 0, 0, .9f);
                Cone(0, .24f, 0, .605f, .59f, .06f, gold);
                P(Cu, 0, .72f, 0, 1.02f, .09f, 1.0f, side);
                Moustache(ink, .8f, 1.06f);
                Cone(0, .9f, front * .86f, .04f, .15f, .13f, ink, 12, 0, .7f); // keçi sakalı
                break;
            case 5: // Aşçı
                P(Cy, 0, top + .08f, 0, .74f, .13f, .6f, white);
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; P(Sp, Mathf.Sin(a) * .25f, top + .36f, Mathf.Cos(a) * .2f, .42f, .4f, .38f, white); }
                P(Sp, 0, top + .48f, 0, .5f, .36f, .42f, white);
                Cone(0, 1.0f, front * .4f, .04f, .3f, .16f, C(.9f, .2f, .2f), 0, 0, .9f);
                P(Cu, 0, .72f, front * 1.04f, .66f, .56f, .05f, white); // önlük
                P(Cu, 0, .6f, front * 1.1f, .3f, .18f, .04f, side);
                for (int i = 0; i < 2; i++) for (int s = -1; s <= 1; s += 2) P(Sp, .12f * s, .82f + i * .1f, front * 1.1f, .06f, .06f, .04f, gold, 0, 0, 0, .9f);
                foreach (var v in new[] { new Vector3(-.36f, 1.4f, 0), new Vector3(.38f, .95f, .02f), new Vector3(-.3f, .86f, .02f) }) P(Sp, v.x, v.y, front * .96f, .16f, .16f, .1f, C(.85f, .6f, .1f)); // peynir delikleri
                Moustache(C(.35f, .2f, .1f), .9f, 1.06f);
                break;
            case 6: // Astronot
                P(Sp, 0, 1.38f, 0, 1.12f, 1.0f, 1.08f, C(.8f, .82f, .88f), 0, 0, 0, .5f).localPosition = new Vector3(0, 1.36f, -.2f);
                P(Cy, 0, .98f, 0, .9f, .06f, .9f, C(.8f, .82f, .86f), 0, 0, 0, .8f);
                for (int s = -1; s <= 1; s += 2) P(Cy, .55f * s, 1.4f, -.1f, .24f, .06f, .24f, C(1f, .45f, .1f), 0, 0, 90);
                P(Ca, .4f, 1.9f, -.2f, .03f, .18f, .03f, C(.7f, .7f, .75f), 0, 0, -14); P(Sp, .45f, 2.08f, -.2f, .11f, .11f, .11f, C(1f, .25f, .2f));
                Cone(0, .3f, 0, .46f, .43f, .64f, C(.8f, .82f, .88f));
                P(Cu, 0, .78f, front * 1.14f, .36f, .24f, .08f, C(.6f, .64f, .7f));
                P(Sp, -.1f, .8f, front * 1.27f, .08f, .08f, .05f, C(1f, .2f, .2f)); P(Sp, .02f, .8f, front * 1.27f, .08f, .08f, .05f, C(.2f, 1f, .4f)); P(Sp, .13f, .8f, front * 1.27f, .08f, .08f, .05f, C(.3f, .6f, 1f));
                P(Cu, 0, .85f, -front * 1.25f, .6f, .7f, .26f, C(.85f, .87f, .9f)); // sırt tüpü
                for (int s = -1; s <= 1; s += 2) P(Ca, .17f * s, .85f, -front * 1.7f, .2f, .34f, .2f, C(1f, .55f, .15f));
                Cone(0, .34f, 0, .47f, .46f, .08f, side);
                break;
            case 7: // Viking
                P(Sp, 0, top - .02f, 0, .98f, .6f, .9f, C(.38f, .41f, .47f), 0, 0, 0, .6f);
                P(Cy, 0, top + .0f, 0, 1.03f, .05f, .95f, gold, 0, 0, 0, .9f);
                P(Cu, 0, top + .14f, .1f, .1f, .34f, .72f, gold, 0, 0, 0, .9f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Cone(.46f * s, top + .08f, 0, .13f, .1f, .24f, C(.95f, .9f, .75f), 0, -62 * s);
                    Cone(.65f * s, top + .17f, 0, .1f, .015f, .36f, C(.95f, .9f, .75f), 0, -8 * s);
                    P(Ca, .34f * s, .78f, front * .95f, .12f, .24f, .12f, C(.9f, .5f, .15f), 0, 0, 12 * s); // örgüler
                    P(Cy, .39f * s, .6f, front * .97f, .13f, .03f, .13f, gold);
                }
                Cone(0, .52f, front * .74f, .05f, .34f, .42f, C(.93f, .53f, .16f), 0, 0, .6f); // sakal
                Moustache(C(.93f, .53f, .16f), 1.1f, 1.04f);
                for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2f / 9f; P(Sp, Mathf.Sin(a) * .46f, 1.0f, Mathf.Cos(a) * .4f - .08f, .3f, .24f, .28f, C(.5f, .36f, .24f)).gameObject.SetActive(Mathf.Cos(a) < .4f); } // kürk
                break;
            case 8: // Ninja
                P(Sp, 0, 1.22f, 0, .9f, .92f, .9f, C(.12f, .11f, .16f));
                P(Cu, 0, 1.28f, front * .86f, .62f, .24f, .12f, k.Skin); // göz açıklığı
                P(Cy, 0, 1.46f, 0, .86f, .04f, .86f, side);
                for (int s = -1; s <= 1; s += 2) P(Cu, .1f * s, 1.36f, -front * 1.25f, .1f, .5f, .05f, side, 35, 0, 18 * s);
                P(Cu, .1f, 1.15f, -front * 1.05f, .07f, 1.25f, .05f, C(.6f, .63f, .7f), 0, 0, 42, .9f); // sırt kılıcı
                P(Cu, -.3f, 1.6f, -front * 1.05f, .12f, .3f, .1f, C(.5f, .1f, .12f), 0, 0, 42);
                P(Cy, .25f, .82f, front * .95f, .22f, .02f, .22f, C(.6f, .62f, .66f), 90, 0, 0, .9f); P(Cu, .25f, .82f, front * .97f, .26f, .07f, .02f, C(.6f, .62f, .66f), 0, 0, 45, .9f);
                break;
            case 9: // Korsan
                Cone(0, top - .12f, 0, .42f, .3f, .22f, C(.12f, .1f, .13f));
                for (int s = -1; s <= 1; s += 2) P(Cu, .34f * s, top + .02f, .05f, .5f, .3f, .1f, C(.12f, .1f, .13f), -8, 0, 24 * s);
                P(Cu, 0, top + .02f, .33f, .56f, .28f, .08f, C(.12f, .1f, .13f), -10);
                P(Sp, 0, top + .04f, .38f, .18f, .17f, .06f, white); for (int s = -1; s <= 1; s += 2) P(Cu, 0, top - .06f, .385f, .24f, .03f, .03f, white, 0, 0, 30 * s);
                P(Sp, .12f, 1.27f, front * 1.35f, .24f, .24f, .08f, ink); P(Cu, 0, 1.34f, front * .55f, .7f, .045f, .4f, ink, 0, 0, -14); // göz bandı
                for (int i = 0; i < 4; i++) P(Cy, 0, .5f + i * .12f, 0, .68f, .035f, .68f, i % 2 == 0 ? C(.85f, .15f, .15f) : white);
                P(Ca, -wide * 1.15f, 1.5f, 0, .2f, .17f, .2f, C(.2f, .75f, .35f)); P(Cu, -wide * 1.15f, 1.56f, .13f, .07f, .06f, .12f, gold); P(Ca, -wide * 1.15f, 1.38f, -.16f, .08f, .16f, .05f, C(.9f, .2f, .2f), 50); // papağan
                P(Ca, 0, top - .04f, 0, .1f, .16f, .1f, C(.35f, .25f, .1f));
                break;
            case 10: // DJ Mantar
                P(Sp, 0, top + .02f, 0, 1.5f, .78f, 1.5f, C(.88f, .15f, .2f));
                foreach (var v in new[] { new Vector3(.3f, .28f, .42f), new Vector3(-.38f, .25f, .3f), new Vector3(0, .36f, -.2f), new Vector3(.5f, .12f, -.2f), new Vector3(-.5f, .1f, -.25f), new Vector3(-.02f, .16f, .68f) }) P(Sp, v.x, top + v.y, v.z, .28f, .14f, .28f, white);
                Cone(0, top + .34f, 0, .02f, .02f, .02f, white);
                for (int s = -1; s <= 1; s += 2) { P(Cy, (wide + .06f) * s, 1.26f, .02f, .34f, .1f, .34f, ink, 0, 0, 90); P(Cy, (wide + .13f) * s, 1.26f, .02f, .22f, .05f, .22f, C(.2f, 1f, .9f), 0, 0, 90, .8f); }
                P(Cu, 0, 1.28f, front * 1.06f, .66f, .2f, .08f, C(.1f, .1f, .2f), 0, 0, 0, .95f); // gözlük
                P(Cu, -.16f, 1.28f, front * 1.14f, .24f, .13f, .04f, C(1f, .2f, .8f), 0, 0, 0, .9f); P(Cu, .16f, 1.28f, front * 1.14f, .24f, .13f, .04f, C(.2f, .9f, 1f), 0, 0, 0, .9f);
                P(Cy, 0, .84f, front * .85f, .36f, .03f, .36f, gold, 90, 0, 0, .95f); P(Cy, 0, .84f, front * .9f, .2f, .035f, .2f, side, 90);
                break;
            case 11: // Doktor
                foreach (var v in new[] { new Vector3(0, .24f, 0), new Vector3(.34f, .1f, .1f), new Vector3(-.34f, .1f, .1f), new Vector3(.2f, .14f, -.28f), new Vector3(-.2f, .14f, -.28f), new Vector3(0, .12f, .3f) }) P(Sp, v.x, top + v.y, v.z, .5f, .46f, .5f, C(.16f, .5f, .18f));
                Cone(0, .26f, 0, .52f, .4f, .62f, white); P(Cu, 0, .6f, front * 1.15f, .04f, .56f, .04f, C(.6f, .65f, .7f));
                P(Cy, .16f, 1.52f, front * .9f, .22f, .03f, .22f, C(.8f, .85f, .9f), 80, 0, 0, .95f); P(Cu, 0, 1.5f, front * .5f, .74f, .05f, .42f, ink);
                for (int s = -1; s <= 1; s += 2) P(Ca, .17f * s, .92f, front * .9f, .05f, .2f, .05f, C(.15f, .15f, .2f), -10, 0, 22 * s); P(Cy, .1f, .72f, front * 1.18f, .16f, .03f, .16f, C(.75f, .78f, .82f), 90, 0, 0, .95f); // steteskop
                P(Cu, -.24f, .66f, front * 1.22f, .2f, .06f, .03f, C(.9f, .1f, .1f)); P(Cu, -.24f, .66f, front * 1.22f, .06f, .2f, .035f, C(.9f, .1f, .1f));
                P(Cu, 0, 1.03f, front * .98f, .42f, .22f, .1f, C(.6f, .85f, .95f)); // maske
                break;
            case 12: // Sumo
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f + .39f; P(Ca, Mathf.Sin(a) * wide * .86f, 1.1f, Mathf.Cos(a) * front * .87f, .13f, .42f, .08f, C(.08f, .32f, .12f), 0, a * Mathf.Rad2Deg); }
                P(Sp, 0, 1.0f, front * .55f, .85f, .8f, .62f, C(.96f, .42f, .42f)); for (int i = 0; i < 6; i++) { float a = i * 1.05f; P(Sp, Mathf.Sin(a) * .26f, .9f + Mathf.Cos(a) * .16f, front * 1.06f, .05f, .08f, .03f, ink); } // kesik karpuz göbek
                P(Sp, 0, top - .02f, -.04f, .62f, .24f, .62f, ink); P(Sp, 0, top + .14f, -.04f, .24f, .24f, .24f, ink); // topuz
                P(Cy, 0, .56f, 0, 1.18f, .1f, 1.14f, side); P(Cu, 0, .42f, front * .95f, .3f, .42f, .1f, side);
                for (int i = -2; i <= 2; i++) P(Cu, i * .13f, .36f, front * 1.0f, .04f, .3f, .04f, gold);
                break;
            case 13: // Terlikli teyze
                P(Sp, 0, top - .16f, -.06f, 1.12f, .7f, 1.08f, C(.8f, .25f, .45f)); // başörtü
                foreach (var v in new[] { new Vector3(.3f, .1f, .36f), new Vector3(-.28f, .12f, .36f), new Vector3(.46f, 0, 0), new Vector3(-.46f, 0, 0), new Vector3(0, .17f, .1f) }) P(Sp, v.x, top - .12f + v.y, v.z, .14f, .09f, .14f, C(1f, .9f, .4f));
                for (int s = -1; s <= 1; s += 2) P(Ca, .14f * s, .96f, front * .92f, .12f, .16f, .08f, C(.8f, .25f, .45f), 0, 0, 55 * s);
                for (int s = -1; s <= 1; s += 2) P(Cy, .16f * s, 1.27f, front * 1.06f, .3f, .015f, .3f, C(.7f, .5f, .2f), 90, 0, 0, .9f); P(Cu, 0, 1.28f, front * 1.06f, .1f, .03f, .03f, C(.7f, .5f, .2f));
                Cone(0, .22f, 0, .62f, .46f, .6f, C(.35f, .3f, .65f)); for (int i = 0; i < 7; i++) { float a = i * .9f; P(Sp, Mathf.Sin(a) * .5f, .5f + (i % 2) * .16f, Mathf.Cos(a) * .5f, .1f, .1f, .1f, C(1f, .6f, .75f)); }
                P(Cu, wide + .1f, 1.1f, .12f, .2f, .5f, .08f, C(.2f, .55f, .9f), 0, 20, -18); P(Cu, wide + .1f, 1.2f, .18f, .22f, .16f, .12f, C(1f, .85f, .2f), 0, 20, -18); // terlik
                break;
            case 14: // Dönerci
                P(Cy, 0, top - .06f, 0, .78f, .08f, .78f, white); Cone(0, top, 0, .39f, .34f, .16f, white); P(Cy, 0, top - .12f, 0, .8f, .03f, .8f, side);
                P(Ca, 0, top + .24f, 0, .12f, .14f, .12f, C(.2f, .5f, .15f), 0, 0, 18);
                Moustache(ink, 1.35f, 1.05f);
                P(Cu, 0, .7f, front * 1.0f, .62f, .6f, .06f, white); P(Cu, 0, .78f, front * 1.06f, .3f, .07f, .04f, C(.85f, .15f, .12f));
                Cone(0, .72f, -front * 1.35f, .1f, .3f, .85f, C(.6f, .32f, .16f)); for (int i = 0; i < 4; i++) P(Cy, 0, .86f + i * .18f, -front * 1.35f, .34f + i * .08f, .03f, .34f + i * .08f, i % 2 == 0 ? C(.78f, .48f, .25f) : C(.45f, .22f, .1f)); P(Ca, 0, 1.1f, -front * 1.35f, .06f, .72f, .06f, C(.7f, .7f, .75f), 0, 0, 0, .9f); // sırtında döner
                P(Cu, wide * 1.1f, .95f, .25f, .05f, .6f, .16f, C(.8f, .82f, .86f), 20, 0, -30, .95f); P(Cu, wide * .92f, .64f, .16f, .07f, .16f, .1f, ink, 20, 0, -30);
                break;
            case 15: // Kral Ananas
                for (int row = 0; row < 4; row++) for (int i = 0; i < 8; i++) { float a = (i + row * .5f) * Mathf.PI / 4f, y = .8f + row * .2f, rr = Mathf.Sin(Mathf.Clamp01((y - .5f) / 1.2f) * Mathf.PI) * .42f; if (Mathf.Cos(a) < .45f) Cone(Mathf.Sin(a) * rr, y, Mathf.Cos(a) * rr, .07f, .01f, .13f, C(.7f, .42f, .1f), Mathf.Cos(a) * 80f, -Mathf.Sin(a) * 80f); }
                for (int i = 0; i < 7; i++) { float a = i * .9f; Cone(Mathf.Sin(a) * .13f, top + .1f, Mathf.Cos(a) * .13f, .09f, .01f, .5f, C(.2f, .6f, .25f), Mathf.Cos(a) * 28f, -Mathf.Sin(a) * 28f); }
                P(Cy, 0, top - .02f, 0, .72f, .08f, .72f, gold, 0, 0, 0, .95f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; Cone(Mathf.Sin(a) * .34f, top + .04f, Mathf.Cos(a) * .34f, .1f, .01f, .24f, gold); P(Sp, Mathf.Sin(a) * .37f, top - .02f, Mathf.Cos(a) * .37f, .09f, .09f, .09f, i % 2 == 0 ? C(.9f, .1f, .2f) : C(.2f, .4f, 1f), 0, 0, 0, .95f); }
                P(Cu, 0, .82f, -front * 1.1f, .95f, 1.1f, .07f, C(.7f, .08f, .14f), 10); P(Cu, 0, .3f, -front * 1.35f, 1.0f, .12f, .1f, white, 10);
                for (int i = 0; i < 9; i++) { float a = i * .7f; P(Sp, Mathf.Sin(a) * .42f, 1.0f, Mathf.Cos(a) * .4f - .06f, .2f, .16f, .2f, white).gameObject.SetActive(Mathf.Cos(a) < .5f); }
                Moustache(C(.5f, .25f, .08f), .85f, 1.05f);
                break;
            case 16: // Rockçı Havuç: yaprak mohikan, güneş gözlüğü, deri ceket, sırtta gitar
                for (int i = 0; i < 6; i++) Cone(0, top - .08f + i * .02f, .22f - i * .09f, .08f, .01f, .42f - Mathf.Abs(i - 2.5f) * .05f, C(.18f, .62f, .2f), -12 + i * 6, 0);
                for (int s = -1; s <= 1; s += 2) P(Cu, .15f * s, 1.3f, front * .97f, .24f, .13f, .05f, ink, 0, 0, 0, .9f);
                P(Cu, 0, 1.32f, front * .98f, .1f, .03f, .04f, ink);
                Cone(0, .5f, 0, .5f, .4f, .5f, C(.12f, .1f, .12f)); // deri ceket
                for (int s = -1; s <= 1; s += 2) { P(Cu, .2f * s, .82f, front * 1.08f, .12f, .45f, .05f, C(.2f, .18f, .2f), 0, 0, -12 * s); for (int i = 0; i < 3; i++) Cone(wide * 1.05f * s, 1.02f, -.1f + i * .12f, .05f, .005f, .14f, C(.85f, .85f, .9f), 0, -70 * s); }
                P(Cu, 0, .95f, -front * 1.2f, .5f, .62f, .1f, C(.85f, .12f, .15f), 0, 0, 25); P(Cu, -.28f, 1.45f, -front * 1.2f, .08f, .8f, .06f, C(.35f, .2f, .1f), 0, 0, 25); // gitar
                P(Cu, -.48f, 1.82f, -front * 1.2f, .14f, .16f, .07f, ink, 0, 0, 25);
                break;
            case 17: // Futbolcu Köfte: forma, 10 numara, saç bandı, kaptan pazubandı
                Cone(0, .5f, 0, .58f, .5f, .45f, side);
                P(Cu, 0, .72f, -front * 1.02f, .06f, .3f, .04f, white); P(Cu, .16f, .72f, -front * 1.02f, .16f, .3f, .04f, white); P(Cu, .16f, .72f, -front * 1.04f, .07f, .2f, .04f, side); // 10
                P(Cy, 0, 1.42f, 0, .98f, .06f, .98f, white); P(Cu, 0, 1.42f, front * .97f, .22f, .07f, .05f, side);
                for (int i = 0; i < 7; i++) { float a = i * .9f; Cone(Mathf.Sin(a) * .2f, top - .06f, Mathf.Cos(a) * .2f - .05f, .07f, .01f, .16f, C(.15f, .08f, .04f), Mathf.Cos(a) * 30f, -Mathf.Sin(a) * 30f); }
                P(Cy, wide * 1.02f, .95f, 0, .2f, .06f, .2f, gold, 0, 0, 90);
                P(Sp, -wide * .9f, .3f, front * .9f, .42f, .42f, .42f, white); P(Sp, -wide * .9f, .3f, front * .9f + .16f, .16f, .16f, .1f, ink); P(Sp, -wide * .9f + .17f, .38f, front * .9f, .12f, .12f, .12f, ink); // ayağında top
                break;
            case 20: // Sersem Üzüm: kafada üzüm salkımı, yaprak, kıvrık sap, mor burun, belde su kabağı
            {
                Color grape = C(.5f, .2f, .62f), dk = C(.36f, .12f, .45f);
                for (int i = 0; i < 9; i++) { float a = i * 2.4f, rr = i < 3 ? .12f : .26f; P(Sp, Mathf.Sin(a) * rr, top - .02f + (i < 3 ? .22f : .05f), Mathf.Cos(a) * rr - .05f, .24f, .24f, .24f, i % 2 == 0 ? grape : dk, 0, 0, 0, .7f); }
                P(Cu, .12f, top + .38f, -.05f, .42f, .03f, .3f, C(.25f, .6f, .2f), 10, 25, 20); // asma yaprağı
                P(Ca, -.05f, top + .4f, -.05f, .03f, .14f, .03f, C(.35f, .22f, .1f), 0, 0, 30); // sap
                P(Sp, 0, 1.17f, front * 1.02f, .17f, .15f, .15f, C(.7f, .35f, .8f), 0, 0, 0, .6f); // mor burun
                for (int s = -1; s <= 1; s += 2) P(Sp, .3f * s, 1.12f, front * .9f, .16f, .1f, .06f, C(1f, .45f, .5f)); // pembe yanaklar
                P(Sp, wide * .95f, .7f, .25f, .3f, .38f, .3f, C(.8f, .55f, .2f), 0, 0, 0, .5f); P(Sp, wide * .95f, .98f, .25f, .2f, .22f, .2f, C(.8f, .55f, .2f), 0, 0, 0, .5f); // su kabağı
                P(Cy, wide * .95f, 1.1f, .25f, .08f, .05f, .08f, brown);
                P(Cy, 0, .86f, 0, wide * 2.06f, .05f, front * 2.06f, C(.85f, .7f, .2f)); // kuşak
                break;
            }
            case 22: // Çikolata (Z kuşağı): fıstıklı kadayıf dolgu, ters kep, kulaklık, elde telefon, sırtta halka ışık
            {
                Color pist = C(.55f, .78f, .3f), dk = C(.25f, .13f, .07f);
                for (int i = -1; i <= 1; i++) P(Cu, i * .33f, .7f, front * 1.01f, .3f, .03f, .02f, dk); // çikolata kareleri
                for (int i = -1; i <= 1; i++) P(Cu, i * .33f, .38f, front * 1.01f, .3f, .03f, .02f, dk);
                P(Cu, 0, .55f, front * .95f, wide * 1.6f, .12f, .05f, pist); // ısırılmış yerden fıstık dolgu
                for (int i = 0; i < 6; i++) P(Ca, -.35f + i * .14f, .55f, front * 1.0f, .02f, .07f, .02f, C(.95f, .8f, .45f), 0, 0, 60 + i * 15); // kadayıf telleri
                P(Cy, 0, top + .02f, 0, .9f, .1f, .8f, C(.95f, .95f, .95f)); P(Cu, 0, top - .02f, -.48f, .55f, .04f, .3f, C(.95f, .95f, .95f)); // ters kep
                for (int s = -1; s <= 1; s += 2) P(Sp, (wide + .02f) * s, 1.3f, 0, .14f, .2f, .12f, Color.white); // kablosuz kulaklık
                P(Cu, wide * 1.12f, .95f, front * .6f, .26f, .46f, .04f, C(.12f, .12f, .14f), 0, 0, 0); P(Cu, wide * 1.12f, .95f, front * .6f + .025f, .22f, .4f, .01f, C(.4f, .8f, 1f)); // telefon
                P(Cy, 0, 1.2f, -front - .25f, .9f, .02f, .9f, C(1f, 1f, .92f), 90, 0, 0, .95f); P(Cy, 0, 1.2f, -front - .24f, .62f, .03f, .62f, dk, 90, 0, 0); // halka ışık
                break;
            }
            case 21: // Şişko Nohut: tepede filiz, askılı pantolon, kocaman göbek
            {
                Color pants = C(.25f, .4f, .8f);
                P(Ca, 0, top + .05f, 0, .05f, .14f, .05f, C(.35f, .6f, .2f), 0, 0, 10); P(Sp, .08f, top + .18f, 0, .16f, .06f, .1f, C(.35f, .7f, .25f), 0, 0, -30); // filiz
                P(Ca, -.02f, top - .12f, front * .55f, .04f, .14f, .04f, C(.8f, .65f, .35f), 0, 0, 80); // nohut çizgisi
                P(Sp, 0, .78f, front * .82f, .7f, .55f, .3f, C(.96f, .85f, .58f)); P(Sp, 0, .78f, front * 1.0f, .07f, .07f, .04f, C(.6f, .45f, .25f)); // göbek ve göbek deliği
                P(Cy, 0, .45f, 0, wide * 2.06f, .28f, front * 2.06f, pants); // pantolon
                for (int s = -1; s <= 1; s += 2) P(Cu, .3f * s, .95f, front * .93f, .08f, .9f, .05f, C(.85f, .2f, .2f), -18, 0, 0); // askılar
                Moustache(C(.4f, .25f, .1f), .9f, 1.06f);
                break;
            }
            case 19: // Tenisçi Turp: yaprak, siperlik, polo tişört, bileklik, sırtta raket
                for (int i = 0; i < 5; i++) { float a = (i - 2) * 22f; Cone(Mathf.Sin(a * Mathf.Deg2Rad) * .08f, top - .05f, -.05f, .1f, .01f, .5f, C(.22f, .65f, .25f), -10, a); }
                P(Cy, 0, 1.43f, 0, .97f, .07f, .95f, white); P(Cu, 0, 1.42f, front * .98f + .08f, .48f, .025f, .26f, C(.15f, .55f, .3f), 8, 0, 0);
                P(Sp, 0, .22f, 0, .5f, .3f, .5f, white); // turpun beyaz ucu
                Cone(0, .5f, 0, .56f, .5f, .42f, white); P(Cu, 0, .88f, front * .9f, .3f, .14f, .05f, C(.15f, .55f, .3f)); P(Cu, 0, .78f, front * 1.0f, .04f, .2f, .04f, side);
                for (int s = -1; s <= 1; s += 2) P(Cy, wide * 1.12f * s, .95f, .1f, .22f, .08f, .22f, side, 0, 0, 90);
                P(Ca, 0, 1.0f, -front * 1.15f, .07f, .45f, .07f, ink, 0, 0, 20); P(Cy, -.2f, 1.62f, -front * 1.15f, .7f, .03f, .85f, C(.9f, .35f, .1f), 90, 0, 20); P(Cy, -.2f, 1.62f, -front * 1.17f, .62f, .01f, .77f, C(.95f, .95f, .85f), 90, 0, 20); // raket
                break;
            case 18: // Büyücü Sarımsak: sivri yıldızlı şapka, uzun sakal, cüppe, asa
            default:
            {
                Color robe = C(.38f, .18f, .62f);
                P(Cy, 0, top - .14f, 0, 1.25f, .03f, 1.25f, robe);
                Cone(0, top - .14f, 0, .45f, .03f, 1.05f, robe);
                for (int i = 0; i < 4; i++) { float a = i * 1.6f; P(Cu, Mathf.Sin(a) * .28f, top + .1f + i * .17f, Mathf.Cos(a) * .28f - i * .05f, .11f, .11f, .03f, gold, 0, a * 57f, 45, .9f); }
                Cone(0, .58f, front * .8f, .03f, .3f, .5f, C(.96f, .96f, .98f), 10, 0, .6f); // sakal
                Moustache(C(.96f, .96f, .98f), 1.1f, 1.05f);
                Cone(0, .16f, 0, .62f, .46f, .74f, robe); Cone(0, .2f, 0, .625f, .6f, .06f, gold);
                P(Ca, wide * 1.1f, .95f, .2f, .07f, .85f, .07f, brown, 0, 0, -8); P(Sp, wide * 1.18f, 1.85f, .2f, .22f, .22f, .22f, C(.4f, .9f, 1f), 0, 0, 0, .95f); // asa
                for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 3; i++) P(Sp, .12f * s + i * .03f * s, top - .3f + i * .05f, i * .04f - .1f, .12f, .2f, .12f, C(1f, .98f, .92f)); // sarımsak dişleri
                break;
            }
        }
    }
}

/// Havada dönen el bombası.
public class Grenade : MonoBehaviour
{
    Fighter owner; MatchManager match; Vector3 from, to; float t;
    public static void Throw(Fighter o, MatchManager m, Vector3 target)
    {
        var g = new GameObject("Bomba").AddComponent<Grenade>();
        NetProp.Attach(g.gameObject);
        if (m.ArenaRoot != null) g.transform.SetParent(m.ArenaRoot);
        g.owner = o; g.match = m; g.from = o.transform.position + Vector3.up * .6f; g.to = new Vector3(target.x, .25f, target.z);
        Make.Part(PrimitiveType.Sphere, g.transform, Vector3.zero, Vector3.one * .42f, Make.Mat(new Color(.25f, .36f, .18f)), "Govde");
        Make.Part(PrimitiveType.Cylinder, g.transform, new Vector3(0, .24f, 0), new Vector3(.14f, .07f, .14f), Make.Mat(new Color(.7f, .7f, .7f), .8f), "Kapak");
    }
    void Update()
    {
        t += Time.deltaTime / .75f;
        transform.position = Vector3.Lerp(from, to, Mathf.Min(t, 1f)) + Vector3.up * Mathf.Sin(Mathf.Min(t, 1f) * Mathf.PI) * 3f;
        transform.Rotate(400 * Time.deltaTime, 250 * Time.deltaTime, 0);
        if (t < 1.35f) return;
        match.Popup("GÜMMM!", to, new Color(1f, .6f, .1f), 1f);
        Fx.Impact(to + Vector3.up * .5f, Vector3.up, 1f, new Color(1f, .4f, .1f));
        Fx.Puff(to + Vector3.up * .4f, new Color(1f, .55f, .15f, .8f), 22, 1.6f, 4f);
        Sfx.Play(Sfx.Kind.Heavy, to);
        match.Shake(.7f);
        owner.AreaHit(to, 2.3f, 17f, 11f, 6f, 0f);
        Destroy(gameObject);
    }
}

/// Basanı kaydıran peynir birikintisi.
public class Puddle : MonoBehaviour
{
    Fighter owner; MatchManager match; float life = 6f;
    public static void Spill(Fighter o, MatchManager m, Vector3 at)
    {
        var p = new GameObject("Peynir").AddComponent<Puddle>();
        NetProp.Attach(p.gameObject);
        if (m.ArenaRoot != null) p.transform.SetParent(m.ArenaRoot);
        p.owner = o; p.match = m; p.transform.position = new Vector3(at.x, .03f, at.z);
        var mat = Make.Mat(new Color(1f, .78f, .15f), .8f, 0f);
        Make.Part(PrimitiveType.Cylinder, p.transform, Vector3.zero, new Vector3(2.8f, .015f, 2.8f), mat, "Govde");
        for (int i = 0; i < 6; i++) { float a = i * 1.05f; Make.Part(PrimitiveType.Cylinder, p.transform, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 1.25f, new Vector3(1.1f, .014f, 1.1f), mat, "Sicrama"); }
    }
    void Update()
    {
        life -= Time.deltaTime;
        float s = Mathf.Min(1f, (6f - life) * 5f) * Mathf.Clamp01(life * 2f);
        transform.localScale = new Vector3(s, 1, s);
        if (life <= 0f) { Destroy(gameObject); return; }
        foreach (var f in match.Fighters)
            if (f != owner && !f.KnockedOut) { Vector3 d = f.transform.position - transform.position; d.y = 0; if (d.magnitude < 1.5f) f.Slip(); }
    }
}


