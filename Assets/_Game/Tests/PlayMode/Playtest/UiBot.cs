using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>
    /// Plays the real scene like a finger: raycasts through the EventSystem at screen points and sends the same
    /// pointer/drag events the input module would. Renders to a phone-sized RenderTexture and saves screenshots.
    /// </summary>
    public sealed class UiBot
    {
        readonly Camera _cam;
        readonly RenderTexture _rt;
        readonly string _dir;
        readonly StringBuilder _log = new StringBuilder();
        int _shot;

        public UiBot(int width, int height, string dir)
        {
            _cam = Camera.main;
            _rt = new RenderTexture(width, height, 24);
            _cam.targetTexture = _rt;
            _dir = dir;
            Directory.CreateDirectory(dir);
            // A fresh run starts from an empty folder: stale screenshots from older runs misled reviews.
            foreach (var old in Directory.GetFiles(dir, "*.png")) File.Delete(old);
        }

        public Camera Cam => _cam;

        public void Note(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[Playtest] " + line);
        }

        public void SaveLog() => File.WriteAllText(Path.Combine(_dir, "playtest-log.txt"), _log.ToString());

        public Vector2 ScreenOf(RectTransform rt) =>
            RectTransformUtility.WorldToScreenPoint(_cam, rt.TransformPoint(rt.rect.center));

        public string Screenshot(string name)
        {
            _cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(_rt.width, _rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, _rt.width, _rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            var path = Path.Combine(_dir, $"{++_shot:00}-{name}.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            Note($"screenshot {path}");
            return path;
        }

        PointerEventData Event(Vector2 pos)
        {
            var e = new PointerEventData(EventSystem.current) { position = pos, pointerId = 0, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            e.pointerCurrentRaycast = hits.Count > 0 ? hits[0] : default;
            e.pointerPressRaycast = e.pointerCurrentRaycast;
            return e;
        }

        /// <summary>What a finger at pos would touch (null = nothing raycastable).</summary>
        public GameObject HitAt(Vector2 pos) => Event(pos).pointerCurrentRaycast.gameObject;

        public void Tap(Vector2 pos)
        {
            var e = Event(pos);
            var go = e.pointerCurrentRaycast.gameObject;
            Note($"tap {pos} -> {(go ? go.name : "nothing")}");
            if (go == null) return;
            var press = ExecuteEvents.ExecuteHierarchy(go, e, ExecuteEvents.pointerDownHandler) ?? ExecuteEvents.GetEventHandler<IPointerClickHandler>(go);
            e.pointerPress = press;
            e.rawPointerPress = go;
            ExecuteEvents.Execute(press, e, ExecuteEvents.pointerUpHandler);
            var click = ExecuteEvents.GetEventHandler<IPointerClickHandler>(go);
            if (click != null) ExecuteEvents.Execute(click, e, ExecuteEvents.pointerClickHandler);
        }

        /// <summary>Press at from, move in steps (one frame each), release at to.</summary>
        public IEnumerator Drag(Vector2 from, Vector2 to, int steps = 8)
        {
            var e = Event(from);
            var go = e.pointerCurrentRaycast.gameObject;
            Note($"drag {from} -> {to} starting on {(go ? go.name : "nothing")}");
            if (go == null) yield break;
            ExecuteEvents.ExecuteHierarchy(go, e, ExecuteEvents.pointerDownHandler);
            var dragTarget = ExecuteEvents.GetEventHandler<IDragHandler>(go);
            e.pointerDrag = dragTarget;
            ExecuteEvents.Execute(dragTarget, e, ExecuteEvents.initializePotentialDrag);
            e.dragging = true;
            ExecuteEvents.Execute(dragTarget, e, ExecuteEvents.beginDragHandler);
            for (int i = 1; i <= steps; i++)
            {
                e.position = Vector2.Lerp(from, to, i / (float)steps);
                ExecuteEvents.Execute(dragTarget, e, ExecuteEvents.dragHandler);
                yield return null;
            }
            ExecuteEvents.Execute(dragTarget, e, ExecuteEvents.endDragHandler);
            ExecuteEvents.Execute(go, e, ExecuteEvents.pointerUpHandler);
            e.dragging = false;
            yield return null;
        }

        public void Release()
        {
            _cam.targetTexture = null;
            _rt.Release();
        }
    }
}
