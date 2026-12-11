using System;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Text;

namespace DoggoToss.Core
{
    /// <summary>
    /// M15: a run in Prepare as one line of text, so the app can resume it after the OS closes it. Battles are not saved:
    /// a run closed mid-battle comes back to that wave's Prepare with the bag it fought with (the battle replays, same seed).
    /// Format v2: <c>v2|level|wave|hp|coins|seed|nextUid|shopWave|rerolls|shopRng|bag|stash|shop|kills|leaks|summary</c>
    /// (v1 = the first 13 fields), summary = <c>wave,reward,penalty</c> or empty, where
    /// bag = <c>uid,id,level,invested,x,y;…</c>, stash = <c>slot,uid,id,level,invested;…</c>, shop = <c>id,sold;…</c>.
    /// A trailing <c>|B</c> (<see cref="MarkBattle"/>) means the app closed during that wave's battle: it resumes into the same
    /// battle with the same bag — closing the app is no undo (review M15).
    /// Bad data makes <see cref="Restore"/> return null (the game starts fresh); real bugs still throw.
    /// </summary>
    public static class RunSnapshot
    {
        const string Version = "v3"; // v2 (no revive / free reroll) and v1 (no kills/leaks/summary) still load
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>The run as text, or null when it is not preparing (battle, victory, defeat).</summary>
        public static string Capture(RunFlow flow, int level)
        {
            if (flow == null || flow.Phase != RunPhase.Prepare) return null;
            var run = flow.Run;
            var sb = new StringBuilder(256);
            sb.Append(Version).Append('|').Append(level).Append('|').Append(flow.Wave).Append('|').Append(run.Hp).Append('|')
              .Append(run.Coins).Append('|').Append(flow.RunSeed.ToString(Inv)).Append('|').Append(run.NextUid).Append('|')
              .Append(flow.Shop.Wave).Append('|').Append(flow.Shop.RerollCount).Append('|').Append(flow.Shop.RngState.ToString(Inv)).Append('|');
            sb.Append(string.Join(";", run.Bag.Items.OrderBy(i => i.Uid).Select(i =>
            {
                run.Bag.TryGetAnchor(i.Uid, out var a);
                return $"{i.Uid},{i.Def.Id},{i.Level},{i.Invested},{a.X},{a.Y}";
            })));
            sb.Append('|');
            sb.Append(string.Join(";", Enumerable.Range(0, Stash.Capacity).Where(s => !run.Stash.IsEmpty(s)).Select(s =>
            {
                var i = run.Stash.Get(s);
                return $"{s},{i.Uid},{i.Def.Id},{i.Level},{i.Invested}";
            })));
            sb.Append('|');
            sb.Append(string.Join(";", flow.Shop.Cards.Select(c => $"{c.Item?.Id},{(c.Sold ? 1 : 0)}")));
            sb.Append('|').Append(flow.Kills).Append('|').Append(flow.Leaks).Append('|');
            if (flow.LastSummary is WaveSummary w) sb.Append(w.Wave).Append(',').Append(w.Reward).Append(',').Append(w.Penalty);
            sb.Append('|').Append(flow.Revived ? 1 : 0).Append('|').Append(flow.Shop.FreeRerollUsed ? 1 : 0);
            return sb.ToString();
        }

        /// <summary>
        /// M37 (review): the Prepare save of a battle that was lost and may still be revived. It comes back as that Defeat
        /// (not a free retry): the revive offer survives the app being closed, or killed while the ad plays.
        /// </summary>
        public static string MarkDefeat(string prepare)
        {
            if (prepare == null) return null;
            if (prepare.EndsWith("|B", StringComparison.Ordinal)) prepare = prepare.Substring(0, prepare.Length - 2);
            return prepare.EndsWith("|D", StringComparison.Ordinal) ? prepare : prepare + "|D";
        }

        /// <summary>The Prepare save of a battle that has started (resumes into that battle). Null stays null.</summary>
        public static string MarkBattle(string prepare) =>
            prepare == null || prepare.EndsWith("|B", StringComparison.Ordinal) ? prepare : prepare + "|B";

        /// <summary>The saved run, or null for a missing, corrupt, foreign or not-yet-opened-level save.</summary>
        /// <param name="balanceFor">The balance of a level (Levels.Build).</param>
        /// <param name="inBattle">The app closed during the battle: start it again at once.</param>
        public static RunFlow Restore(string data, Func<int, BalanceDef> balanceFor, int unlockedLevel, out int level, out bool inBattle)
        {
            level = 0;
            inBattle = false;
            try { return Parse(data, balanceFor, unlockedLevel, out level, out inBattle); }
            catch (Exception e) when (e is FormatException || e is OverflowException || e is KeyNotFoundException
                                      || e is ArgumentException || e is InvalidOperationException)
            {
                level = 0; // corrupt numbers, unknown ids, bad places: start fresh
                inBattle = false;
                return null;
            }
        }

        static RunFlow Parse(string data, Func<int, BalanceDef> balanceFor, int unlockedLevel, out int level, out bool inBattle)
        {
            level = 0;
            inBattle = false;
            if (string.IsNullOrEmpty(data)) return null;
            var f = data.Split('|');
            int fields = f[0] == Version ? 18 : f[0] == "v2" ? 16 : f[0] == "v1" ? 13 : -1;
            if (fields < 0) return null;
            bool lost = false;
            if (f.Length == fields + 1 && f[fields] == "B") inBattle = true;
            else if (f.Length == fields + 1 && f[fields] == "D") lost = true;
            else if (f.Length != fields) return null;
            int lv = int.Parse(f[1], Inv);
            if (lv < 1 || lv > Levels.Count || lv > unlockedLevel) return null;
            var b = balanceFor(lv);
            int wave = int.Parse(f[2], Inv), hp = int.Parse(f[3], Inv), coins = int.Parse(f[4], Inv);
            uint seed = uint.Parse(f[5], Inv);
            int nextUid = int.Parse(f[6], Inv), shopWave = int.Parse(f[7], Inv), rerolls = int.Parse(f[8], Inv);
            uint rng = uint.Parse(f[9], Inv);
            if (wave < 1 || wave > b.Combat.RunWaveCount || hp < 1 || coins < 0 || rerolls < 0 || shopWave != wave) return null;

            var run = new RunState(b) { Coins = coins };
            if (hp > run.MaxHp) return null;
            run.Hp = hp;
            int maxUid = 0;
            foreach (var e in Entries(f[10]))
            {
                if (e.Length != 6) return null;
                var item = Item(b, e[0], e[1], e[2], e[3]);
                var at = new Cell(int.Parse(e[4], Inv), int.Parse(e[5], Inv));
                if (!run.Bag.CanPlace(item.Def, at) || run.Bag.Get(item.Uid) != null) return null;
                run.Bag.Place(item, at);
                maxUid = Math.Max(maxUid, item.Uid);
            }
            foreach (var e in Entries(f[11]))
            {
                if (e.Length != 5) return null;
                int slot = int.Parse(e[0], Inv);
                if (slot < 0 || slot >= Stash.Capacity || !run.Stash.IsEmpty(slot)) return null;
                var item = Item(b, e[1], e[2], e[3], e[4]);
                if (run.Bag.Get(item.Uid) != null || run.Stash.TryFind(item.Uid, out _)) return null;
                run.Stash.Put(slot, item);
                maxUid = Math.Max(maxUid, item.Uid);
            }
            if (nextUid <= maxUid) return null;
            run.NextUid = nextUid;

            var cards = Entries(f[12]).ToArray();
            if (cards.Length != b.Shop.CardCount) return null;
            var items = new ItemDef[cards.Length];
            var sold = new bool[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i].Length != 2) return null;
                items[i] = b.Item(cards[i][0]);
                sold[i] = cards[i][1] == "1";
            }

            var flow = RunFlow.Resume(b, seed, run, wave);
            flow.Shop.Restore(wave, rerolls, items, sold, rng);
            if (fields == 18)
            {
                if (f[16] != "0" && f[16] != "1" || f[17] != "0" && f[17] != "1") return null;
                flow.Revived = f[16] == "1";
                flow.Shop.RestoreFreeReroll(f[17] == "1");
            }
            if (fields >= 16)
            {
                flow.Kills = int.Parse(f[13], Inv);
                flow.Leaks = int.Parse(f[14], Inv);
                if (flow.Kills < 0 || flow.Leaks < 0) return null;
                if (f[15].Length > 0)
                {
                    var w = f[15].Split(',');
                    if (w.Length != 3) return null;
                    flow.LastSummary = new WaveSummary(int.Parse(w[0], Inv), int.Parse(w[1], Inv), int.Parse(w[2], Inv));
                }
            }
            level = lv;
            if (lost)
            {
                if (flow.Revived) return null; // a defeat with nothing left to offer is not saved: never comes back
                flow.RestoreDefeat();
            }
            return flow;
        }

        static System.Collections.Generic.IEnumerable<string[]> Entries(string field) =>
            field.Length == 0 ? Enumerable.Empty<string[]>() : field.Split(';').Select(e => e.Split(','));

        static ItemInstance Item(BalanceDef b, string uid, string id, string level, string invested)
        {
            int u = int.Parse(uid, Inv), l = int.Parse(level, Inv), inv = int.Parse(invested, Inv);
            if (u < 1 || l < 1 || l > ItemInstance.MaxLevel || inv < 0) throw new FormatException("item");
            return new ItemInstance(u, b.Item(id), l, inv);
        }
    }
}
