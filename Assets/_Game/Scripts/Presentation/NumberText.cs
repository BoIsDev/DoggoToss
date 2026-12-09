namespace DoggoToss.Presentation
{
    /// <summary>
    /// Cached number strings for damage/heal/leak popups, so a busy battle frame builds no strings (prompt §11:
    /// 0 B GC per frame). Built once, lazily; values past the table fall back to allocating.
    /// </summary>
    public static class NumberText
    {
        const int Size = 4000;
        static string[] _plain, _crit, _plus, _minus;

        static string[] Table(ref string[] table, string prefix)
        {
            if (table != null) return table;
            table = new string[Size];
            for (int i = 0; i < Size; i++) table[i] = prefix + i;
            return table;
        }

        static string Get(ref string[] table, string prefix, int n) =>
            n >= 0 && n < Size ? Table(ref table, prefix)[n] : prefix + n;

        public static string Plain(int n) => Get(ref _plain, "", n);
        public static string Crit(int n) => Get(ref _crit, "CRIT ", n);
        public static string Plus(int n) => Get(ref _plus, "+", n);
        public static string Minus(int n) => Get(ref _minus, "-", n);

        static readonly string[] _levels = new string[Core.Levels.Count + 1];
        /// <summary>"LEVEL n" for the HUD (rendered every HUD refresh, so cached).</summary>
        public static string Level(int n) =>
            n >= 0 && n < _levels.Length ? _levels[n] ??= "LEVEL " + n : "LEVEL " + n;

        /// <summary>Builds the tables now (scene load) instead of on the first hit.</summary>
        public static void Prewarm()
        {
            Table(ref _plain, "");
            Table(ref _crit, "CRIT ");
            Table(ref _plus, "+");
            Table(ref _minus, "-");
        }
    }
}
