using System.Text.RegularExpressions;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.Presentation
{
    public class OverflowReportTests
    {
        [Test]
        public void BattleView_LogsError_WhenSimOverflows()
        {
            var b = GdV1.Build();
            var sim = new CombatSim(b, new RunState(b), new WaveDef(1, ""), 1);
            for (int i = 0; i < 65; i++) sim.DebugPlaceEnemy('B', 0.1f, i % 3);
            var root = new GameObject("root", typeof(RectTransform));
            var view = BattleView.Create(root.transform);
            view.Begin(sim);
            LogAssert.Expect(LogType.Error, new Regex("overflow", RegexOptions.IgnoreCase));
            view.Consume(sim);
            Object.DestroyImmediate(root);
        }
    }
}
