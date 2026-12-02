/// Test parametreleri: komut satırı + BOKS_ARGS ortam değişkeni (simülatörde komut satırı oyuna ulaşmıyor).
public static class BoksArgs
{
    static string[] all;
    public static string[] All
    {
        get
        {
            if (all == null)
                all = (string.Join(" ", System.Environment.GetCommandLineArgs()) + " " + System.Environment.GetEnvironmentVariable("BOKS_ARGS")).Split(' ');
            return all;
        }
    }
}
