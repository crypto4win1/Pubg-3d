using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace IronFront.UI
{
    /// <summary>
    /// Runtime UI construction (no .unity YAML plumbing): canvas, panels,
    /// text, buttons with a consistent military HUD theme. Everything is
    /// screen-space overlay with a 1920x1080 reference and safe margins, so
    /// the same layout works on a 6.3" phone in landscape.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color Panel = new Color(0.05f, 0.07f, 0.08f, 0.92f);
        public static readonly Color PanelSoft = new Color(0.08f, 0.11f, 0.12f, 0.72f);
        public static readonly Color Accent = new Color(0.95f, 0.55f, 0.15f, 1f);
        public static readonly Color AccentDim = new Color(0.55f, 0.32f, 0.1f, 1f);
        public static readonly Color Text = new Color(0.92f, 0.95f, 0.93f, 1f);
        public static readonly Color TextDim = new Color(0.65f, 0.7f, 0.68f, 1f);
        public static readonly Color Danger = new Color(0.85f, 0.22f, 0.18f, 1f);
        public static readonly Color Success = new Color(0.3f, 0.75f, 0.4f, 1f);
        public static readonly Color Info = new Color(0.25f, 0.6f, 0.9f, 1f);
        public static readonly Color Transparent = new Color(0f, 0f, 0f, 0f);
    }

    public static class UIFactory
    {
        static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _font;
            }
        }

        public static Canvas CreateCanvas(string name, int sortOrder = 0)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            // The project's active input handler is the Input System; the
            // legacy StandaloneInputModule throws in that mode and would take
            // every button, slider and the touch stick down with it.
            es.AddComponent<InputSystemUIInputModule>();
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static Image Panel(Transform parent, string name, Color color, bool raycast = true)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Stretch a rect to fill its parent with margins.</summary>
        public static void Fill(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Anchor at a normalized point with a fixed size and offset.</summary>
        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 offset, Vector2 size,
                                    Color? bg = null, int fontSize = 34)
        {
            var rt = Rect(parent, name);
            Anchor(rt, anchor, offset, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg ?? UITheme.PanelSoft;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            colors.fadeDuration = 0.05f;
            btn.colors = colors;

            var txt = Label(rt, "Label", label, fontSize, UITheme.Text);
            Fill(txt.rectTransform, 6, 4, 6, 4);
            return btn;
        }

        /// <summary>Round-ish transparent hit area used for the fire / aim buttons.</summary>
        public static Button CircleButton(Transform parent, string name, string label, Vector2 anchor, Vector2 offset,
                                          float diameter, Color bg, int fontSize = 30)
        {
            var btn = Button(parent, name, label, anchor, offset, new Vector2(diameter, diameter), bg, fontSize);
            return btn;
        }

        public static Image Bar(Transform parent, string name, Color fill, Vector2 anchor, Vector2 offset, Vector2 size,
                                float fillAmount = 1f)
        {
            var back = Panel(parent, name, new Color(0f, 0f, 0f, 0.55f));
            Anchor(back.rectTransform, anchor, offset, size);

            var rt = Rect(back.transform, "Fill");
            Anchor(rt, new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(size.x - 4f, size.y - 6f));
            rt.pivot = new Vector2(0f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = fill;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = fillAmount;
            img.raycastTarget = false;
            return img;
        }

        public static Toggle Toggle(Transform parent, string name, string label, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rt = Rect(parent, name);
            Anchor(rt, anchor, offset, size);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = UITheme.PanelSoft;
            var toggle = rt.gameObject.AddComponent<Toggle>();

            var boxRt = Rect(rt, "Box");
            Anchor(boxRt, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(size.y - 16f, size.y - 16f));
            boxRt.pivot = new Vector2(0f, 0.5f);
            var box = boxRt.gameObject.AddComponent<Image>();
            box.color = new Color(0f, 0f, 0f, 0.6f);

            var checkRt = Rect(boxRt, "Check");
            Anchor(checkRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.y - 26f, size.y - 26f));
            var check = checkRt.gameObject.AddComponent<Image>();
            check.color = UITheme.Accent;

            var txt = Label(rt, "Label", label, 26, UITheme.Text, TextAnchor.MiddleLeft);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(size.y + 4f, 0);
            txt.rectTransform.offsetMax = new Vector2(-8f, 0);

            toggle.targetGraphic = bg;
            toggle.graphic = check;
            return toggle;
        }

        public static Slider Slider(Transform parent, string name, float min, float max, float value,
                                    Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rt = Rect(parent, name);
            Anchor(rt, anchor, offset, size);
            var slider = rt.gameObject.AddComponent<Slider>();

            var bgRt = Rect(rt, "Background");
            Fill(bgRt, 0, size.y * 0.25f, 0, size.y * 0.25f);
            var bg = bgRt.gameObject.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.55f);

            var fillArea = Rect(rt, "FillArea");
            Fill(fillArea, 0, size.y * 0.25f, 0, size.y * 0.25f);
            var fillRt = Rect(fillArea, "Fill");
            Fill(fillRt);
            var fill = fillRt.gameObject.AddComponent<Image>();
            fill.color = UITheme.Accent;

            var handleArea = Rect(rt, "HandleArea");
            Fill(handleArea);
            var handleRt = Rect(handleArea, "Handle");
            handleRt.sizeDelta = new Vector2(34f, size.y);
            var handle = handleRt.gameObject.AddComponent<Image>();
            handle.color = UITheme.Text;

            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            return slider;
        }

        public static ScrollRect ScrollList(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size,
                                            out RectTransform content)
        {
            var rt = Rect(parent, name);
            Anchor(rt, anchor, offset, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = UITheme.PanelSoft;
            var scroll = rt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var viewport = Rect(rt, "Viewport");
            Fill(viewport, 8, 8, 8, 8);
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.25f);
            viewport.gameObject.AddComponent<Outline>();

            content = Rect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, size.y);

            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        /// <summary>Vertical layout for scroll content.</summary>
        public static VerticalLayoutGroup VLayout(RectTransform rt, float spacing, RectOffset padding = null)
        {
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperLeft;
            return layout;
        }

        public static LayoutElement Preferred(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return le;
        }

        /// <summary>
        /// Temporarily activates an inactive parent while children are built.
        /// Returns the parent's previous active state so the caller can restore it.
        /// </summary>
        public static bool BeginBuild(Transform parent)
        {
            if (parent == null) return false;
            GameObject go = parent.gameObject;
            bool was = go.activeSelf;
            if (!was) go.SetActive(true);
            return was;
        }

        public static void EndBuild(Transform parent, bool wasActive)
        {
            if (parent == null) return;
            if (!wasActive) parent.gameObject.SetActive(false);
        }

        public static void Destroy(GameObject go)
        {
            if (go != null) Object.Destroy(go);
        }
    }
}
