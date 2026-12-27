using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AutoUpgradeBuildings
{
    internal class SettingsWindow
    {
        private static readonly Color Panel = new Color(0.13f, 0.10f, 0.07f, 0.97f);
        private static readonly Color Row = new Color(0.22f, 0.17f, 0.12f, 1f);
        private static readonly Color Control = new Color(0.36f, 0.27f, 0.17f, 1f);
        private static readonly Color On = new Color(0.27f, 0.48f, 0.22f, 1f);
        private static readonly Color Text = new Color(0.95f, 0.90f, 0.78f, 1f);
        private static readonly Color Muted = new Color(0.74f, 0.67f, 0.54f, 1f);

        private const float Width = 620f;
        private const float Height = 720f;
        private const float Margin = 16f;

        private readonly Settings settings;
        private readonly List<Action> refreshRows = new List<Action>();

        private TMP_FontAsset font;
        private RectTransform canvas;
        private Canvas rootCanvas;
        private RectTransform openButton;
        private GameObject panel;
        private TextMeshProUGUI status;

        public SettingsWindow(Settings settings)
        {
            this.settings = settings;
        }

        public void Update(GameManager game, GameUpgradeLock gameLock)
        {
            if (canvas == null)
            {
                font = gameLock.TopBar.GetComponentInChildren<TextMeshProUGUI>(true).font;
                BuildCanvas(game);
            }

            // The game hides its UI with CanvasGroup alpha, which this separate canvas does not inherit.
            rootCanvas.enabled = !UIManager.isUIHidden;
            FollowIcon(gameLock.VisibleIcon);
            if (panel != null && game.uiManager.windowManager.optionsMenu.gameObject.activeInHierarchy)
            {
                Close();
            }

            if (panel != null)
            {
                status.text = gameLock.IsLocked
                    ? "Paused: the auto-upgrade lock in the top bar is closed."
                    : "Active. Homes keep using the game's own auto-upgrade.";
            }
        }

        private void BuildCanvas(GameManager game)
        {
            var root = new GameObject("AutoUpgradeBuildings", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            rootCanvas = root.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 50;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            canvas = (RectTransform)root.transform;

            openButton = Button(canvas, "Upgrades", 15f, () => Toggle(game));
            openButton.anchorMin = openButton.anchorMax = new Vector2(0.5f, 0.5f);
            openButton.pivot = new Vector2(0.5f, 1f);
            openButton.sizeDelta = new Vector2(92f, 26f);
        }

        // The button sits on its own canvas, so mods that rearrange the top bar do not break it.
        private void FollowIcon(RectTransform icon)
        {
            var iconCanvas = icon.GetComponentInParent<Canvas>();
            var visible = icon.gameObject.activeInHierarchy && iconCanvas != null;
            openButton.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            var gameCanvas = iconCanvas.rootCanvas;
            var camera = gameCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : gameCanvas.worldCamera;
            var bottomCentre = icon.TransformPoint(new Vector3(icon.rect.center.x, icon.rect.yMin));
            var screen = RectTransformUtility.WorldToScreenPoint(camera, bottomCentre);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out var local);
            var limit = (canvas.rect.width - openButton.rect.width) / 2f;
            openButton.anchoredPosition = new Vector2(Mathf.Clamp(local.x, -limit, limit), local.y - 8f);
        }

        private void Toggle(GameManager game)
        {
            if (panel != null)
            {
                UnityEngine.Object.Destroy(panel);
                panel = null;
                return;
            }

            BuildPanel(UpgradeCatalog.Load(game.resourceManager));
        }

        private void BuildPanel(List<UpgradeOption> options)
        {
            refreshRows.Clear();
            var rect = Box(canvas, Panel);
            panel = rect.gameObject;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(Width, Height);

            PlaceTop(Label(rect, "Auto Upgrade Buildings", 26f, Text), Margin, 10f, 480f, 40f);
            PlaceTop(Button(rect, "X", 20f, Close), Width - Margin - 36f, 14f, 36f, 36f);
            status = Label(rect, "", 16f, Muted);
            PlaceTop(status, Margin, 50f, Width - 2f * Margin, 24f);

            AddLimit(rect, 86f, "Buildings at the same time", () => settings.MaxBuildings, value => settings.MaxBuildings = value);
            AddLimit(rect, 124f, "Road sections at the same time", () => settings.MaxRoads, value => settings.MaxRoads = value);

            var ids = options.Select(o => o.Id).ToList();
            PlaceTop(Button(rect, "All on", 16f, () => SetAll(ids, true)), Width - Margin - 158f, 86f, 75f, 32f);
            PlaceTop(Button(rect, "All off", 16f, () => SetAll(ids, false)), Width - Margin - 75f, 86f, 75f, 32f);

            var content = ScrollArea(rect, 168f);
            foreach (var category in options.GroupBy(o => o.Category))
            {
                SetHeight(Label(content, category.Key, 19f, Muted).gameObject, 34f);
                foreach (var option in category)
                {
                    AddRow(content, option);
                }
            }
        }

        private void AddLimit(RectTransform rect, float y, string text, Func<int> get, Action<int> set)
        {
            PlaceTop(Label(rect, text, 18f, Text), Margin, y, 300f, 32f);
            var number = Label(rect, get().ToString(), 20f, Text, TextAlignmentOptions.Center);
            void Change(int by)
            {
                set(get() + by);
                number.text = get().ToString();
            }

            PlaceTop(Button(rect, "-", 22f, () => Change(-1)), 320f, y, 32f, 32f);
            PlaceTop(number, 352f, y, 44f, 32f);
            PlaceTop(Button(rect, "+", 22f, () => Change(1)), 396f, y, 32f, 32f);
        }

        private void AddRow(RectTransform content, UpgradeOption option)
        {
            var row = Box(content, Row);
            SetHeight(row.gameObject, 46f);

            var title = option.Name == option.UpgradedName ? option.Name : $"{option.Name} > {option.UpgradedName}";
            PlaceTop(Label(row, title, 17f, Text), 12f, 2f, 440f, 24f);
            PlaceTop(Label(row, $"Tier {option.Tier} > {option.UpgradedTier}, {option.CountInTown} in town", 14f, Muted), 12f, 24f, 440f, 20f);

            var toggle = Button(row, "", 16f, () =>
            {
                settings.SetEnabled(new[] { option.Id }, !settings.IsEnabled(option.Id));
                RefreshRows();
            });
            toggle.anchorMin = toggle.anchorMax = toggle.pivot = new Vector2(1f, 0.5f);
            toggle.anchoredPosition = new Vector2(-8f, 0f);
            toggle.sizeDelta = new Vector2(72f, 32f);

            var background = toggle.GetComponent<Image>();
            var label = toggle.GetComponentInChildren<TextMeshProUGUI>();
            void Refresh()
            {
                var on = settings.IsEnabled(option.Id);
                background.color = on ? On : Control;
                label.text = on ? "On" : "Off";
            }

            refreshRows.Add(Refresh);
            Refresh();
        }

        private void SetAll(IEnumerable<string> ids, bool on)
        {
            settings.SetEnabled(ids, on);
            RefreshRows();
        }

        private void RefreshRows() => refreshRows.ForEach(refresh => refresh());

        private void Close()
        {
            UnityEngine.Object.Destroy(panel);
            panel = null;
        }

        private RectTransform ScrollArea(RectTransform parent, float top)
        {
            var view = Box(parent, new Color(0f, 0f, 0f, 0.25f));
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(Margin, Margin);
            view.offsetMax = new Vector2(-Margin, -top);
            view.gameObject.AddComponent<RectMask2D>();

            var content = Child(view, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.padding = new RectOffset(6, 18, 6, 6);
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var track = Box(view, Row);
            track.anchorMin = new Vector2(1f, 0f);
            track.anchorMax = track.pivot = Vector2.one;
            track.sizeDelta = new Vector2(12f, 0f);
            var handle = Box(track, Control);
            handle.offsetMin = handle.offsetMax = Vector2.zero;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.targetGraphic = handle.GetComponent<Image>();
            bar.direction = Scrollbar.Direction.BottomToTop;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            scroll.verticalScrollbar = bar;
            return content;
        }

        private RectTransform Button(RectTransform parent, string text, float size, Action onClick)
        {
            var rect = Box(parent, Control);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());

            var label = Label(rect, text, size, Text, TextAlignmentOptions.Center).rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = label.offsetMax = Vector2.zero;
            return rect;
        }

        private TextMeshProUGUI Label(RectTransform parent, string text, float size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var label = Child(parent, "Label").gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private static RectTransform Box(RectTransform parent, Color color)
        {
            var rect = Child(parent, "Box");
            rect.gameObject.AddComponent<Image>().color = color;
            return rect;
        }

        private static RectTransform Child(RectTransform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void SetHeight(GameObject target, float height)
        {
            var element = target.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
        }

        private static void PlaceTop(Component target, float x, float y, float width, float height)
        {
            var rect = (RectTransform)target.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
