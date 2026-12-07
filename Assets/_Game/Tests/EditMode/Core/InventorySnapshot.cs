using System.Linq;
using System.Text;
using DoggoToss.Core;

namespace DoggoToss.Tests.Core
{
    /// <summary>Canonical text dump of a run's inventory + coins, for "state unchanged" assertions.</summary>
    static class InventorySnapshot
    {
        public static string Of(RunState run)
        {
            var sb = new StringBuilder();
            sb.Append("coins=").Append(run.Coins).Append(';');
            foreach (var i in run.Bag.Items.OrderBy(i => i.Uid))
            {
                run.Bag.TryGetAnchor(i.Uid, out var a);
                sb.Append($"bag:{i.Uid}:{i.Def.Id}:L{i.Level}:I{i.Invested}@{a};");
            }
            for (int s = 0; s < Stash.Capacity; s++)
            {
                var i = run.Stash.Get(s);
                sb.Append(i == null ? $"s{s}:-;" : $"s{s}:{i.Uid}:{i.Def.Id}:L{i.Level}:I{i.Invested};");
            }
            return sb.ToString();
        }
    }
}
