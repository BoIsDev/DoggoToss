using System.Collections;
using System.Linq;
using DoggoToss.Core;
using DoggoToss.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>Drives DragController with real screen points in the Prepare scene.</summary>
    public class PrepareDragTests
    {
        PrepareScreen _screen;
        DragController _drag;
        Camera _cam;
        Canvas _canvas;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SettingsTests.ResetPrefs(tutorialDone: true); // never inherit the developer's saved settings
            SceneManager.LoadScene("Prepare");
            yield return null;
            yield return null;
            _screen = Object.FindFirstObjectByType<PrepareScreen>();
            _drag = _screen.GetComponent<DragController>();
            _canvas = _screen.GetComponentInParent<Canvas>().rootCanvas;
            _cam = _canvas.worldCamera;
        }

        RunState Run => _screen.Run;
        int Uid(string id) => Run.Bag.Items.Concat(Run.Stash.Items).First(i => i.Def.Id == id).Uid;

        Vector2 ScreenCenter(RectTransform rt) =>
            RectTransformUtility.WorldToScreenPoint(_cam, rt.TransformPoint(rt.rect.center));

        Vector2 BagCellScreen(int x, int y) =>
            ScreenCenter((RectTransform)_screen.Backpack.transform.Find($"Cell{x}{y}"));

        /// <summary>Finger position that puts the grabbed cell (floating above the finger) over bag cell (x,y).</summary>
        Vector2 FingerForBagCell(int x, int y) =>
            BagCellScreen(x, y) - new Vector2(0f, DragController.LiftCells * _screen.Backpack.Cell * _canvas.scaleFactor);

        Vector2 ItemFirstCellScreen(int uid) =>
            ScreenCenter(_screen.ViewOf(uid).FirstTile);

        void DragTo(int uid, Vector2 finger)
        {
            _drag.Begin(uid, 0, ItemFirstCellScreen(uid));
            _drag.Move(0, finger);
            _drag.End(0, finger);
        }

        [UnityTest]
        public IEnumerator Drag_WaterFromStash_ToEmptyBagCell()
        {
            int water = Uid("water-balloon");
            DragTo(water, FingerForBagCell(3, 3));
            yield return null;
            Assert.That(Run.Bag.UidAt(new Cell(3, 3)), Is.EqualTo(water));
            Assert.That(Run.Stash.IsEmpty(0), Is.True);
        }

        [UnityTest]
        public IEnumerator Drag_BagItem_IntoEmptyStashSlot()
        {
            int tennis = Uid("tennis-ball");
            var slot = (RectTransform)_screen.StashRow.transform.Find("Slot3");
            DragTo(tennis, ScreenCenter(slot));
            yield return null;
            Assert.That(Run.Stash.Get(3)?.Uid, Is.EqualTo(tennis));
        }

        [UnityTest]
        public IEnumerator Drag_OntoOtherItem_ReturnsAndKeepsState()
        {
            int tennis = Uid("tennis-ball");
            DragTo(tennis, FingerForBagCell(0, 0));
            yield return null;
            Assert.That(Run.Bag.TryGetAnchor(tennis, out var a) && a == new Cell(2, 0), Is.True);
            Assert.That(Run.Coins, Is.EqualTo(18));
        }

        [UnityTest]
        public IEnumerator Drag_BoneOntoOwnPosition_Stays()
        {
            int bone = Uid("bone-boomerang");
            DragTo(bone, FingerForBagCell(0, 0));
            yield return null;
            Assert.That(Run.Bag.TryGetAnchor(bone, out var a) && a == new Cell(0, 0), Is.True);
        }

        [UnityTest]
        public IEnumerator Drag_ToSupplies_Sells()
        {
            int tennis = Uid("tennis-ball");
            DragTo(tennis, ScreenCenter(_screen.Supplies.Rect));
            yield return null;
            Assert.That(Run.Bag.Get(tennis), Is.Null);
            Assert.That(Run.Coins, Is.EqualTo(18 + 4));
        }

        [UnityTest]
        public IEnumerator Drag_SameItemOnto_Merges()
        {
            var extra = _screen.Service.AddToStash(Run.Balance.Item("tennis-ball"));
            yield return null;
            DragTo(extra.Uid, FingerForBagCell(2, 0));
            yield return null;
            Assert.That(Run.Bag.Get(Uid("tennis-ball")).Level, Is.EqualTo(2));
            Assert.That(Run.Stash.TryFind(extra.Uid, out _), Is.False);
        }

        [UnityTest]
        public IEnumerator CancelMidDrag_ChangesNothing()
        {
            int water = Uid("water-balloon");
            _drag.Begin(water, 0, ItemFirstCellScreen(water));
            _drag.Move(0, FingerForBagCell(3, 3));
            _drag.Cancel();
            _drag.End(0, FingerForBagCell(3, 3)); // release after cancel must be ignored
            yield return null;
            Assert.That(Run.Stash.Get(0).Uid, Is.EqualTo(water));
            Assert.That(Run.Bag.UidAt(new Cell(3, 3)), Is.EqualTo(-1));
            Assert.That(_drag.IsDragging, Is.False);
        }

        [UnityTest]
        public IEnumerator OsCancelledTouch_OverSupplies_DoesNotSell()
        {
            int tennis = Uid("tennis-ball");
            var supplies = ScreenCenter(_screen.Supplies.Rect);
            _drag.Begin(tennis, 0, ItemFirstCellScreen(tennis));
            _drag.Move(0, supplies);
            _drag.End(0, supplies, cancelled: true);
            yield return null;
            Assert.That(Run.Bag.Get(tennis), Is.Not.Null);
            Assert.That(Run.Coins, Is.EqualTo(18));
            Assert.That(_drag.IsDragging, Is.False);
        }

        [UnityTest]
        public IEnumerator ResetRunDuringDrag_CancelsDrag_AndInputStillWorks()
        {
            int tennis = Uid("tennis-ball");
            _drag.Begin(tennis, 0, ItemFirstCellScreen(tennis));
            _drag.Move(0, ScreenCenter(_screen.Supplies.Rect));
            Object.FindFirstObjectByType<Bootstrap>().NewRun(); // Debug "Reset" while a finger is still down
            yield return null;
            Assert.That(_drag.IsDragging, Is.False);
            _drag.End(0, ScreenCenter(_screen.Supplies.Rect)); // late release from the old drag is ignored
            Assert.That(Run.Coins, Is.EqualTo(18));

            int water = Uid("water-balloon");
            DragTo(water, FingerForBagCell(3, 3));
            yield return null;
            Assert.That(Run.Bag.UidAt(new Cell(3, 3)), Is.EqualTo(water));
        }

        [UnityTest]
        public IEnumerator SecondFinger_IsIgnoredWhileDragging()
        {
            int water = Uid("water-balloon");
            int tennis = Uid("tennis-ball");
            _drag.Begin(water, 0, ItemFirstCellScreen(water));
            _drag.Begin(tennis, 1, ItemFirstCellScreen(tennis));
            _drag.Move(1, ScreenCenter(_screen.Supplies.Rect));
            _drag.End(1, ScreenCenter(_screen.Supplies.Rect));
            _drag.Move(0, FingerForBagCell(3, 3));
            _drag.End(0, FingerForBagCell(3, 3));
            yield return null;
            Assert.That(Run.Bag.Get(tennis), Is.Not.Null);
            Assert.That(Run.Bag.UidAt(new Cell(3, 3)), Is.EqualTo(water));
        }

        [UnityTest]
        public IEnumerator Tap_OpensAndClosesDetail()
        {
            int bone = Uid("bone-boomerang");
            _drag.Tap(bone);
            Assert.That(_screen.Detail.ShownUid, Is.EqualTo(bone));
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.True);
            _drag.Tap(bone);
            yield return null;
            Assert.That(_screen.Detail.gameObject.activeSelf, Is.False);
        }
    }
}
