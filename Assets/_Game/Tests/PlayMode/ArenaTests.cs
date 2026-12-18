using System.Collections;
using System.Collections.Generic;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    public class ArenaTests
    {
        RunScreen _run;
        Bootstrap _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true);
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _run = Object.FindFirstObjectByType<RunScreen>();
            _boot = Object.FindFirstObjectByType<Bootstrap>();
        }

        [TearDown]
        public void TearDown() => SettingsTests.ClearPrefs();

        IEnumerator BattleWithEnemies(int count)
        {
            _run.BattleButton.onClick.Invoke();
            yield return null;
            _run.Paused = true;
            for (int i = 0; i < 4000 && _run.Battle.VisibleEnemyCount < count; i++) _run.StepTicks(1);
            _run.Battle.Sync(_boot.Flow.Battle);
        }

        [UnityTest]
        public IEnumerator Arena_UsesTheBattleField()
        {
            yield return null;
            Assert.That(_run.Arena.Sprite, Is.SameAs(KitArt.BattleField)); // M51: the side-view field
        }

        [UnityTest]
        public IEnumerator Field_GrassEdgeBehindTheStatsRow_NoBlankBottom()
        {
            // M51 (user): enemies walk on the grass; the bag's stats row stands on the soil; the soil reaches the bottom.
            yield return BattleWithEnemies(1);
            var canvas = (RectTransform)_run.Arena.transform.parent;
            var art = (RectTransform)_run.Arena.transform;
            float Y(RectTransform r, float v) => canvas.rect.yMax - canvas.InverseTransformPoint(r.TransformPoint(new Vector3(0f, v))).y;
            float top = Y(art, art.rect.yMax), bottom = Y(art, art.rect.yMin);
            float edge = top + (bottom - top) * ArenaBackground.SourceGround;
            Assert.That(top, Is.LessThanOrEqualTo(0.5f), "no blank top");
            Assert.That(bottom + _run.Arena.SoilHeight, Is.GreaterThanOrEqualTo(canvas.rect.height - 0.5f), "soil to the bottom");
            foreach (var v in _run.Battle.ActorLayer.GetComponentsInChildren<EnemyView>())
            {
                var rt = (RectTransform)v.transform;
                Assert.That(Y(rt, rt.rect.yMin), Is.LessThan(edge), "a walker's feet are on the grass, above the edge");
            }
        }

        [UnityTest]
        public IEnumerator Enemies_FaceDoggo()
        {
            yield return BattleWithEnemies(2);
            int faced = 0;
            foreach (var v in _run.Battle.ActorLayer.GetComponentsInChildren<EnemyView>())
            {
                Assert.That(v.FacingLeft, Is.True, "mirrored like the demo: looking at Doggo");
                faced++;
            }
            Assert.That(faced, Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest]
        public IEnumerator Actors_SortedByFeetY_Stable()
        {
            yield return BattleWithEnemies(5);
            var feet = new List<float>();
            foreach (Transform child in _run.Battle.ActorLayer)
            {
                if (!child.gameObject.activeSelf) continue;
                var feetY = _run.Battle.FeetOf((RectTransform)child);
                if (feetY.HasValue) feet.Add(feetY.Value);
            }
            Assert.That(feet.Count, Is.GreaterThanOrEqualTo(6), "Doggo + enemies are sorted together");
            for (int i = 1; i < feet.Count; i++)
                Assert.That(feet[i], Is.GreaterThanOrEqualTo(feet[i - 1] - 0.01f), "nearer (lower) actors draw on top");
        }
    }
}
