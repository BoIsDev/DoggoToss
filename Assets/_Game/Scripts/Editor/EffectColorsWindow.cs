using DoggoToss.Presentation;
using UnityEditor;
using UnityEngine;

namespace DoggoToss.Editor
{
    /// <summary>
    /// M51 (user): DoggoToss ▸ Effect Colours. The status glows (stun, weaken, burn, slow), hit flashes, sparks and toy
    /// rings, with a preview of each glow behind a slime on the grass. Changes play at once (also in Play mode); Save
    /// writes Resources/Tuning/EffectColors.asset, which the game reads.
    /// </summary>
    public sealed class EffectColorsWindow : EditorWindow
    {
        const string AssetPath = "Assets/_Game/Resources/" + EffectColors.ResourcePath + ".asset";
        EffectColors _asset;
        SerializedObject _so;
        Vector2 _scroll;
        bool _dirty;

        [MenuItem("DoggoToss/Effect Colours")]
        public static void Open()
        {
            var w = GetWindow<EffectColorsWindow>("Effect Colours");
            w.minSize = new Vector2(480f, 520f);
        }

        void OnEnable()
        {
            _asset = AssetDatabase.LoadAssetAtPath<EffectColors>(AssetPath);
            if (_asset == null)
            {
                // First open: start from the defaults the game uses without an asset.
                _asset = CreateInstance<EffectColors>();
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(AssetPath));
                AssetDatabase.CreateAsset(_asset, AssetPath);
                AssetDatabase.SaveAssets();
            }
            _so = new SerializedObject(_asset);
            EffectColors.Apply(_asset);
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_dirty ? "Save *" : "Save", GUILayout.Height(24f))) Save();
                if (GUILayout.Button("Reset to defaults", GUILayout.Height(24f)))
                {
                    Undo.RecordObject(_asset, "Reset effect colours");
                    var d = CreateInstance<EffectColors>();
                    EditorUtility.CopySerialized(d, _asset);
                    _asset.name = "EffectColors";
                    DestroyImmediate(d);
                    _so.Update();
                    Changed();
                }
                if (GUILayout.Button("Select asset", GUILayout.Height(24f))) Selection.activeObject = _asset;
            }
            EditorGUILayout.Space(4f);
            Previews();
            EditorGUILayout.Space(6f);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            _so.Update();
            EditorGUI.BeginChangeCheck();
            var it = _so.GetIterator();
            for (bool enter = true; it.NextVisible(enter); enter = false)
                if (it.name != "m_Script") EditorGUILayout.PropertyField(it, true);
            if (EditorGUI.EndChangeCheck())
            {
                _so.ApplyModifiedProperties();
                Changed();
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.HelpBox("The badges over the heads take the new colours the next time the game starts.", MessageType.None);
        }

        /// <summary>Each status glow as the game draws it: a soft disc behind a slime, on the field's green.</summary>
        void Previews()
        {
            var slime = KitArt.Enemy('B');
            var glow = ProceduralArt.Particle;
            (string, Color)[] rows =
            {
                ("Stun", _asset.control), ("Weaken", _asset.weaken), ("Burn", _asset.dot), ("Slow", _asset.slow),
            };
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (var (label, c) in rows)
                {
                    using (new EditorGUILayout.VerticalScope(GUILayout.Width(100f)))
                    {
                        var box = GUILayoutUtility.GetRect(96f, 96f, GUILayout.Width(96f), GUILayout.Height(96f));
                        EditorGUI.DrawRect(box, new Color32(0xA6, 0xD8, 0x4E, 0xFF));
                        var inner = new Rect(box.x + 14f, box.y + 14f, box.width - 28f, box.height - 28f);
                        var g = new Color(c.r, c.g, c.b, c.a * _asset.glowStrength);
                        if (glow != null) Draw(new Rect(inner.x - 15f, inner.y - 15f, inner.width + 30f, inner.height + 30f), glow, g);
                        if (slime != null) Draw(inner, slime, Color.white);
                        GUILayout.Label(label, EditorStyles.centeredGreyMiniLabel);
                    }
                }
            }
        }

        static void Draw(Rect box, Sprite s, Color tint)
        {
            var tex = s.texture;
            var r = s.textureRect;
            float k = Mathf.Min(box.width / r.width, box.height / r.height);
            var dst = new Rect(box.center.x - r.width * k / 2f, box.center.y - r.height * k / 2f, r.width * k, r.height * k);
            var uv = new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height);
            var was = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(dst, tex, uv, true);
            GUI.color = was;
        }

        void Changed()
        {
            _dirty = true;
            EditorUtility.SetDirty(_asset);
            EffectColors.Apply(_asset); // live, in Play mode too
            Repaint();
        }

        void Save()
        {
            EditorUtility.SetDirty(_asset);
            AssetDatabase.SaveAssetIfDirty(_asset);
            _dirty = false;
        }
    }
}
