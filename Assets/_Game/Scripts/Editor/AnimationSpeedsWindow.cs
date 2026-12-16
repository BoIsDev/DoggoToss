using DoggoToss.Presentation;
using UnityEditor;
using UnityEngine;

namespace DoggoToss.Editor
{
    /// <summary>
    /// M49 (user): DoggoToss ▸ Animation Speeds. Every animation with a live preview (as it plays in a 2x battle) and a
    /// speed multiplier: 1 = as tuned in code. Changes play at once (also in Play mode); Save writes
    /// Resources/Tuning/AnimationSpeeds.asset, which the game reads.
    /// </summary>
    public sealed class AnimationSpeedsWindow : EditorWindow
    {
        const string AssetPath = "Assets/_Game/Resources/" + AnimationSpeeds.ResourcePath + ".asset";
        const float BattleSpeed = 2f, Preview = 72f;
        static readonly float[] Presets = { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f };

        AnimationSpeeds _asset;
        Vector2 _scroll;
        bool _dirty;
        double _start;

        [MenuItem("DoggoToss/Animation Speeds")]
        public static void Open()
        {
            var w = GetWindow<AnimationSpeedsWindow>("Animation Speeds");
            w.minSize = new Vector2(520f, 400f);
        }

        void OnEnable()
        {
            _start = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            Find();
        }

        void OnDisable() => EditorApplication.update -= Tick;

        void Tick() => Repaint(); // the previews animate

        void Find()
        {
            _asset = AssetDatabase.LoadAssetAtPath<AnimationSpeeds>(AssetPath);
        }

        void OnGUI()
        {
            if (_asset == null)
            {
                EditorGUILayout.HelpBox("No speed asset yet: every animation plays at 1x.", MessageType.Info);
                if (GUILayout.Button("Create " + AssetPath)) Create();
                return;
            }

            EditorGUILayout.LabelField("Speed multiplier per animation (1 = as tuned). Previews play as in a 2x battle.", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_dirty ? "Save *" : "Save", GUILayout.Height(24f))) Save();
                if (GUILayout.Button("Reset all to 1", GUILayout.Height(24f)))
                {
                    Undo.RecordObject(_asset, "Reset animation speeds");
                    foreach (var (key, _) in AnimationSpeeds.Known) _asset.Set(key, 1f);
                    Changed();
                }
                if (GUILayout.Button("Select asset", GUILayout.Height(24f))) Selection.activeObject = _asset;
            }
            EditorGUILayout.Space(4f);

            float t = (float)(EditorApplication.timeSinceStartup - _start);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var (key, label) in AnimationSpeeds.Known) Row(key, label, t);
            EditorGUILayout.EndScrollView();
        }

        void Row(string key, string label, float t)
        {
            float speed = _asset.Get(key);
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                var box = GUILayoutUtility.GetRect(Preview, Preview, GUILayout.Width(Preview), GUILayout.Height(Preview));
                EditorGUI.DrawRect(box, new Color(0.62f, 0.78f, 0.45f));
                var (sprite, fps) = Frame(key, t, speed);
                if (sprite != null) Draw(box, sprite);

                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
                    EditorGUI.BeginChangeCheck();
                    float s = EditorGUILayout.Slider("Speed", speed, AnimationSpeeds.Min, AnimationSpeeds.Max);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        foreach (var p in Presets)
                            if (GUILayout.Button(p + "x", EditorStyles.miniButton)) s = p;
                    }
                    if (EditorGUI.EndChangeCheck() || !Mathf.Approximately(s, speed))
                    {
                        Undo.RecordObject(_asset, "Animation speed");
                        _asset.Set(key, s);
                        Changed();
                    }
                    EditorGUILayout.LabelField(fps > 0f ? $"{fps:0.#} frames/s in a 2x battle" : "no frames found", EditorStyles.miniLabel);
                }
            }
        }

        /// <summary>The frame this animation shows <paramref name="t"/> s into a 2x battle, and its frames per second.</summary>
        static (Sprite, float) Frame(string key, float t, float speed)
        {
            if (key.StartsWith("walk:"))
            {
                char code = key[5];
                int frames = KitArt.WalkFrameCount(code);
                if (frames <= 0) return (null, 0f);
                int steps = KitArt.WalkSteps(code);
                float rate = EnemyGait.Rate(EnemyGait.KindOf(code));
                // The game's own clock: gait time runs at the battle speed; WalkFrame applies the multiplier itself.
                int i = EnemyGait.WalkFrame(code, t * BattleSpeed, frames, steps);
                return (KitArt.EnemyFrame(code, i), BattleSpeed * rate * speed * frames / Mathf.Max(1, steps));
            }
            if (key == "bat:fly")
            {
                if (!KitArt.HasBatFrames) return (null, 0f);
                int i = KitArt.BatFrameIndex(DoggoToss.Core.DashPhase.None, t * BattleSpeed, 0f, 0);
                return (KitArt.BatFrame(i), KitArt.BatFps * BattleSpeed * speed);
            }
            if (key == "bat:dash")
            {
                if (!KitArt.HasBatFrames) return (null, 0f);
                float u = (t * BattleSpeed) % 1.2f; // the launch, then the dash loop, over and over
                int i = KitArt.BatFrameIndex(DoggoToss.Core.DashPhase.Dash, u, 0f, 0);
                return (KitArt.BatFrame(i), BattleSpeed * speed / KitArt.BatDashFrameTime);
            }
            if (key == "doggo:idle")
            {
                var s = KitArt.DoggoIdle(KitArt.IdleFrame(t));
                return (s, s != null ? 24f * speed : 0f); // the idle runs on real time, not battle time
            }
            return (null, 0f);
        }

        static void Draw(Rect box, Sprite s)
        {
            var tex = s.texture;
            var r = s.textureRect;
            float k = Mathf.Min(box.width / r.width, box.height / r.height);
            var dst = new Rect(box.center.x - r.width * k / 2f, box.center.y - r.height * k / 2f, r.width * k, r.height * k);
            var uv = new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height);
            GUI.DrawTextureWithTexCoords(dst, tex, uv, true);
        }

        void Changed()
        {
            _dirty = true;
            EditorUtility.SetDirty(_asset);
            AnimationSpeeds.Apply(_asset); // live, in Play mode too
        }

        void Save()
        {
            EditorUtility.SetDirty(_asset);
            AssetDatabase.SaveAssetIfDirty(_asset);
            _dirty = false;
        }

        void Create()
        {
            var a = CreateInstance<AnimationSpeeds>();
            foreach (var (key, _) in AnimationSpeeds.Known) a.entries.Add(new AnimationSpeeds.Entry { key = key, speed = 1f });
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(AssetPath));
            AssetDatabase.CreateAsset(a, AssetPath);
            AssetDatabase.SaveAssets();
            Find();
            AnimationSpeeds.Apply(_asset);
        }
    }
}
