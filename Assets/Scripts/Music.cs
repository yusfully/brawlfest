using UnityEngine;

/// Arka plan müziği: menüde Menu, maçta Mac, maç sonu kutlamada Kutlama (Resources/Muzik). Parçalar arasında yumuşak geçiş.
public class Music : MonoBehaviour
{
    const float Fade = .8f;
    static float Level => Muted ? 0f : .32f;
    public static bool Muted { get => PlayerPrefs.GetInt("boksMuzikKapali", 0) == 1; set { PlayerPrefs.SetInt("boksMuzikKapali", value ? 1 : 0); PlayerPrefs.Save(); } }
    MatchManager m;
    AudioSource a, b; // a: çalan, b: geçişte gelen
    AudioClip menu, fight, win, want;

    public void Setup(MatchManager mm)
    {
        m = mm;
        menu = Resources.Load<AudioClip>("Muzik/Menu");
        fight = Resources.Load<AudioClip>("Muzik/Mac");
        win = Resources.Load<AudioClip>("Muzik/Kutlama");
        a = Make(); b = Make();
    }

    AudioSource Make()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = true; s.playOnAwake = false; s.volume = 0f; s.ignoreListenerPause = true; s.priority = 0;
        return s;
    }

    void Update()
    {
        if (m == null) return;
        want = m.State == MatchManager.Phase.Menu || m.State == MatchManager.Phase.Intro ? menu
             : m.State == MatchManager.Phase.MatchEnd ? win : fight;
        if (want != null && a.clip != want)
        {
            if (b.clip != want) { b.clip = want; b.volume = 0f; b.Play(); }
            b.volume = Mathf.MoveTowards(b.volume, Level, Time.unscaledDeltaTime / Fade * .32f);
            a.volume = Mathf.MoveTowards(a.volume, 0f, Time.unscaledDeltaTime / Fade * .32f);
            if (b.volume >= Level && a.volume <= 0f) { a.Stop(); var t = a; a = b; b = t; }
        }
        else if (a.clip != null) a.volume = Mathf.MoveTowards(a.volume, Level, Time.unscaledDeltaTime / Fade * .32f);
    }
}
