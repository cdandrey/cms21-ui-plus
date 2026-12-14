using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#if NET6_0_OR_GREATER
using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppCMS.MainMenu;
using Il2CppCMS.MainMenu.Controls;
using Il2CppCMS.MainMenu.Logic;
using Il2CppCMS.MainMenu.Windows;
using GenericButtonOutline = Il2CppCMS.UI.Controls.GenericButtonOutline;
using Il2CppCMS.UI.Description;
using Il2CppCMS.UI.Logic;
using Il2CppCMS.UI.Windows;
#else
using UnhollowerBaseLib;
using UnhollowerRuntimeLib;
using CMS.MainMenu;
using CMS.MainMenu.Controls;
using CMS.MainMenu.Logic;
using CMS.MainMenu.Windows;
using GenericButtonOutline = CMS.UI.Controls.GenericButtonOutline;
using CMS.UI.Description;
using CMS.UI.Logic;
using CMS.UI.Windows;
#endif

namespace Cms21UiPlus
{
    /// <summary>
    /// Creates mod UI objects from live native UI templates. Visual hierarchy
    /// is cloned where possible; native behaviour and events are disabled.
    /// </summary>
    internal static class NativeUiFactory
    {
        internal sealed class FooterHintHandle
        {
            public GameObject Root;
            public RectTransform Rect;
            public RectTransform ContentRect;
            public Vector2 NormalizedSize;
            public Button Button;
            public CanvasGroup CanvasGroup;
            public readonly List<Image> KeyImages = new List<Image>();
            public ControlDescription Description;
            public ControlDescription Source;
            public UIDescription InputOwner;
            public UnityAction Action;
            public string[] Keys;
            public string Text;
            public Text Label;
            public float Width;
            public float Height;
            public bool Enabled = true;
            public bool BlockKeyboardInput = true;
            public bool UsesNativeHoldSuffix;
            public bool HoldSuffixHovered;
            public EventTrigger HoldHoverTrigger;
            public string HoldBaseText;
            public string HoldSuffixText;
            public Color HoldBaseColor;
            public int HoldSuffixFontSize;
            public bool NormalizeRect;
            public ControlHintRowHandle Row;
        }

        internal sealed class ControlHintOptions
        {
            public ControlDescription Source;
            public ControlDescription Template;
            public ControlDescription VariantSource;
            public Transform Parent;
            public string Name;
            public string[] Keys;
            public string Label;
            public Action Action;
            public DescriptionInputHandlingMethod InputHandlingMethod =
                DescriptionInputHandlingMethod.ButtonDown;
            public bool CanHold;
            public float TimeToHold;
            public bool OnlyHandleMouseClickInput = true;
            public bool NormalizeRect = true;
            public bool SetAsLastSibling;
        }

        internal sealed class ControlHintSpec
        {
            public ControlDescription Source;
            public ControlDescription Template;
            public ControlDescription VariantSource;
            public string Name;
            public string[] Keys;
            public string Label;
            public Action Action;
            public DescriptionInputHandlingMethod InputHandlingMethod =
                DescriptionInputHandlingMethod.ButtonDown;
            public bool CanHold;
            public float TimeToHold;
            public bool OnlyHandleMouseClickInput = true;
            public bool Enabled = true;
        }

        internal sealed class ControlHintRowOptions
        {
            public Transform Parent;
            public ControlDescription Source;
            public string Name = "NativeControlHintRow";
            public ControlHintSpec[] Hints;
            public float Spacing = 10f;
            public bool NormalizeItems = true;
            public bool LayoutItems = true;
            public bool WrapItems = false;
            public float LineSpacing = 2f;
            public bool SetAsLastSibling;
        }

        internal sealed class ControlHintRowHandle
        {
            public Transform Parent;
            public readonly List<FooterHintHandle> Hints =
                new List<FooterHintHandle>();
            public float Spacing;
            public float Width;
            public float Height;
            public bool LayoutItems;
            public bool WrapItems;
            public float LineSpacing;
        }

        internal sealed class SortingWindowHandle
        {
            public GameObject Root;
            public readonly List<GenericButtonOutline> Buttons =
                new List<GenericButtonOutline>();
            public Il2CppSystem.Action<int> MouseHoverAction;
        }

        private sealed class RectStyle
        {
            public Vector2 AnchorMin = Vector2.zero;
            public Vector2 AnchorMax = Vector2.one;
            public Vector2 Pivot = new Vector2(0.5f, 0.5f);
            public Vector2 AnchoredPosition = Vector2.zero;
            public Vector2 SizeDelta = Vector2.zero;
            public Vector3 LocalScale = Vector3.one;

            public void Capture(RectTransform source)
            {
                if (source == null)
                    return;
                AnchorMin = source.anchorMin;
                AnchorMax = source.anchorMax;
                Pivot = source.pivot;
                AnchoredPosition = source.anchoredPosition;
                SizeDelta = source.sizeDelta;
                LocalScale = source.localScale;
            }

            public void Apply(RectTransform target)
            {
                if (target == null)
                    return;
                target.anchorMin = AnchorMin;
                target.anchorMax = AnchorMax;
                target.pivot = Pivot;
                target.anchoredPosition = AnchoredPosition;
                target.sizeDelta = SizeDelta;
                target.localScale = LocalScale;
            }
        }

        private sealed class ImageStyle
        {
            public Sprite Sprite;
            public Material Material;
            public Image.Type Type = Image.Type.Simple;
            public Color Color = Color.white;
            public bool PreserveAspect;
            public bool FillCenter = true;
            public Image.FillMethod FillMethod = Image.FillMethod.Radial360;
            public float FillAmount = 1f;
            public float PixelsPerUnitMultiplier = 1f;

            public void Capture(Image source)
            {
                if (source == null)
                    return;
                Sprite = source.sprite;
                Material = source.material;
                Type = source.type;
                Color = source.color;
                PreserveAspect = source.preserveAspect;
                FillCenter = source.fillCenter;
                FillMethod = source.fillMethod;
                FillAmount = source.fillAmount;
                PixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
            }

            public void Apply(Image target)
            {
                if (target == null)
                    return;
                target.sprite = Sprite;
                target.material = Material;
                target.type = Type;
                target.color = Color;
                target.preserveAspect = PreserveAspect;
                target.fillCenter = FillCenter;
                target.fillMethod = FillMethod;
                target.fillAmount = FillAmount;
                target.pixelsPerUnitMultiplier = PixelsPerUnitMultiplier;
            }
        }

        private sealed class TextStyle
        {
            public Font Font;
            public int FontSize = 20;
            public FontStyle FontStyle = FontStyle.Normal;
            public Color Color = Color.white;
            public TextAnchor Alignment = TextAnchor.MiddleLeft;
            public HorizontalWrapMode HorizontalOverflow =
                HorizontalWrapMode.Wrap;
            public VerticalWrapMode VerticalOverflow =
                VerticalWrapMode.Truncate;
            public bool ResizeTextForBestFit;
            public int ResizeTextMinSize = 10;
            public int ResizeTextMaxSize = 24;
            public float LineSpacing = 1f;

            public void Capture(Text source)
            {
                if (source == null)
                    return;
                Font = source.font;
                FontSize = source.fontSize;
                FontStyle = source.fontStyle;
                Color = source.color;
                Alignment = source.alignment;
                HorizontalOverflow = source.horizontalOverflow;
                VerticalOverflow = source.verticalOverflow;
                ResizeTextForBestFit = source.resizeTextForBestFit;
                ResizeTextMinSize = source.resizeTextMinSize;
                ResizeTextMaxSize = source.resizeTextMaxSize;
                LineSpacing = source.lineSpacing;
            }

            public void Apply(Text target)
            {
                if (target == null)
                    return;
                if (Font != null)
                    target.font = Font;
                target.fontSize = FontSize;
                target.fontStyle = FontStyle;
                target.color = Color;
                target.alignment = Alignment;
                target.horizontalOverflow = HorizontalOverflow;
                target.verticalOverflow = VerticalOverflow;
                target.resizeTextForBestFit = ResizeTextForBestFit;
                target.resizeTextMinSize = ResizeTextMinSize;
                target.resizeTextMaxSize = ResizeTextMaxSize;
                target.lineSpacing = LineSpacing;
            }
        }

        private static readonly RectStyle HintRect = new RectStyle();
        private static readonly RectStyle HintKeyRect = new RectStyle();

        private static readonly ImageStyle HintKeyImage =
            new ImageStyle();

        private static readonly TextStyle BaseText = new TextStyle();
        private static readonly TextStyle HintText = new TextStyle();

        private static readonly Dictionary<int, FooterHintHandle>
            NativeHoldHoverHints = new Dictionary<int, FooterHintHandle>();
        private const string ModifierKeyObjectPrefix =
            "CMS21UIPlus.ModifierKey_";

        private static ControlDescription hintSource;
        private static Color hintNormalColor =
            new Color(0.74f, 0.74f, 0.74f, 1f);
        private static readonly Color HintHoverColor =
            new Color(1f, 153f / 255f, 0f, 1f);
        private static Vector2 nativeHintKeySize = new Vector2(14.4f, 14.4f);
        private static float nativeHintHeight = 15f;
        private static int nativeHintFontSize = 10;
        private static float hintSpacing = 4f;

        public static Font Font
        {
            get { EnsureBaseTextStyle(); return BaseText.Font; }
        }

        public static SortingWindowHandle CreateSortingWindow(
            SortingWindow source, string name, string title,
            string[] captions, Action<int> onSelected)
        {
            if (source == null || source.gameObject == null ||
                source.transform == null || source.transform.parent == null)
                return null;

            Transform sourceBackground = source.transform.Find("BG");
            Transform sourceWindow = source.transform.Find("Window");
            if (sourceBackground == null || sourceWindow == null)
                return null;

            GameObject root = CreateUiObject(name, source.transform.parent);
            root.SetActive(false);
            CopyRect(source.GetComponent<RectTransform>(),
                root.GetComponent<RectTransform>());

            GameObject background = GameObject.Instantiate(
                sourceBackground.gameObject, root.transform);
            background.name = "BG";
            GameObject window = GameObject.Instantiate(
                sourceWindow.gameObject, root.transform);
            window.name = "Window";

            Transform titleTransform = window.transform.Find("Top/Text");
            Text titleText = titleTransform != null
                ? titleTransform.GetComponent<Text>()
                : null;
            Transform bottom = window.transform.Find("Bottom");
            if (titleText == null || bottom == null || captions == null ||
                captions.Length == 0 || captions.Length > 8) {
                UnityEngine.Object.Destroy(root);
                return null;
            }

            SortingWindowHandle handle = new SortingWindowHandle {
                Root = root,
            };
            RectTransform previousButtonRect = null;
            RectTransform lastButtonRect = null;
            GameObject lastButtonObject = null;
            for (int index = 0; index < 6; index++) {
                string buttonName = index == 0
                    ? "GenericButtonOutline"
                    : "GenericButtonOutline (" + index + ")";
                Transform buttonTransform = bottom.Find(buttonName);
                GenericButtonOutline button = buttonTransform != null
                    ? buttonTransform.GetComponent<GenericButtonOutline>()
                    : null;
                RectTransform buttonRect = buttonTransform != null
                    ? buttonTransform.GetComponent<RectTransform>()
                    : null;
                if (button == null || buttonRect == null) {
                    DestroySortingWindow(handle);
                    return null;
                }

                bool active = index < captions.Length;
                buttonTransform.gameObject.SetActive(active);
                if (active)
                    handle.Buttons.Add(button);
                if (index == 4)
                    previousButtonRect = buttonRect;
                else if (index == 5) {
                    lastButtonRect = buttonRect;
                    lastButtonObject = buttonTransform.gameObject;
                }
            }

            if (captions.Length > 6) {
                if (previousButtonRect == null || lastButtonRect == null ||
                    lastButtonObject == null) {
                    DestroySortingWindow(handle);
                    return null;
                }

                Vector2 step = lastButtonRect.anchoredPosition -
                    previousButtonRect.anchoredPosition;
                if (Mathf.Abs(step.x) < 0.1f &&
                    Mathf.Abs(step.y) < 0.1f)
                    step = new Vector2(0f,
                        -Mathf.Max(1f, lastButtonRect.rect.height));

                for (int index = 6; index < captions.Length; index++) {
                    GameObject clone = GameObject.Instantiate(
                        lastButtonObject, bottom);
                    clone.name = "GenericButtonOutline (" + index + ")";
                    RectTransform cloneRect =
                        clone.GetComponent<RectTransform>();
                    GenericButtonOutline button =
                        clone.GetComponent<GenericButtonOutline>();
                    if (cloneRect == null || button == null) {
                        UnityEngine.Object.Destroy(clone);
                        DestroySortingWindow(handle);
                        return null;
                    }
                    cloneRect.anchoredPosition =
                        lastButtonRect.anchoredPosition +
                        step * (index - 5);
                    clone.SetActive(true);
                    handle.Buttons.Add(button);
                }
            }

            handle.MouseHoverAction =
                DelegateSupport.ConvertDelegate<Il2CppSystem.Action<int>>(
                    new Action<int>(hoveredIndex =>
                        SelectSortingButton(handle, hoveredIndex)));

            root.transform.SetAsLastSibling();
            root.SetActive(true);
            titleText.text = title ?? string.Empty;
            for (int index = 0; index < handle.Buttons.Count; index++) {
                GenericButtonOutline button = handle.Buttons[index];
                int selectedIndex = index;
                UnityEventUtility.RemoveAllListeners(button);
                UnityAction action = onSelected != null
                    ? DelegateSupport.ConvertDelegate<UnityAction>(
                        new Action(() => onSelected(selectedIndex)))
                    : null;
                button.Y = index;
                button.PlaySounds = true;
                button.Setup(action, captions[index] ?? string.Empty, false, false);
                button.OnMouseHover = handle.MouseHoverAction;
                button.SetDisabled(false, true);
                button.Deselect();
            }
            SelectSortingButton(handle, 0);
            return handle;
        }

        private static void SelectSortingButton(SortingWindowHandle handle,
            int selectedIndex)
        {
            if (handle == null || selectedIndex < 0 ||
                selectedIndex >= handle.Buttons.Count)
                return;

            for (int index = 0; index < handle.Buttons.Count; index++) {
                GenericButtonOutline button = handle.Buttons[index];
                if (button == null)
                    continue;
                if (index == selectedIndex)
                    button.Select();
                else
                    button.Deselect();
            }
        }

        public static void DestroySortingWindow(SortingWindowHandle handle)
        {
            if (handle == null)
                return;

            for (int index = 0; index < handle.Buttons.Count; index++) {
                GenericButtonOutline button = handle.Buttons[index];
                if (button == null)
                    continue;
                button.OnMouseHover = null;
                UnityEventUtility.RemoveAllListeners(button);
            }
            handle.MouseHoverAction = null;
            handle.Buttons.Clear();
            if (handle.Root != null) {
                handle.Root.SetActive(false);
                UnityEngine.Object.Destroy(handle.Root);
            }
            handle.Root = null;
        }

        internal static ControlHintRowHandle CreateControlHintRow(
            ControlHintRowOptions options)
        {
            if (options == null || options.Parent == null ||
                options.Hints == null || options.Hints.Length == 0)
                return null;

            ControlDescription defaultSource = options.Source;
            if (defaultSource == null) {
                string selectionReason;
                defaultSource = FindBestHintSource(options.Parent,
                    out selectionReason);
                if (defaultSource == null) {
                    if (hintSource == null)
                        CaptureHintStyles(null);
                    defaultSource = hintSource;
                }
            }
            if (defaultSource == null)
                return null;

            ControlHintRowHandle row = new ControlHintRowHandle {
                Parent = options.Parent,
                Spacing = options.Spacing >= 0f
                    ? options.Spacing
                    : ResolveControlHintRowSpacing(defaultSource),
                LayoutItems = options.LayoutItems,
                WrapItems = options.WrapItems,
                LineSpacing = Mathf.Max(0f, options.LineSpacing),
            };

            for (int i = 0; i < options.Hints.Length; i++) {
                ControlHintSpec spec = options.Hints[i];
                if (spec == null)
                    continue;

                ControlDescription source = spec.Source != null
                    ? spec.Source : defaultSource;
                if (source == null || source.gameObject == null)
                    continue;

                ControlDescription template = spec.Template;
                ControlDescription variant = spec.VariantSource;
                if (template == null) {
                    ControlDescription standard =
                        FindStandardActionDescription(source);
                    template = standard != null ? standard : source;
                    if (variant == null)
                        variant = standard;
                }

                FooterHintHandle handle = CreateControlHint(
                    new ControlHintOptions {
                        Source = source,
                        Template = template,
                        VariantSource = variant,
                        Parent = options.Parent,
                        Name = !string.IsNullOrEmpty(spec.Name)
                            ? spec.Name : options.Name + "_" + i,
                        Keys = spec.Keys,
                        Label = spec.Label,
                        Action = spec.Action,
                        InputHandlingMethod = spec.InputHandlingMethod,
                        CanHold = spec.CanHold,
                        TimeToHold = spec.TimeToHold,
                        OnlyHandleMouseClickInput =
                            spec.OnlyHandleMouseClickInput,
                        NormalizeRect = options.NormalizeItems,
                        SetAsLastSibling = options.SetAsLastSibling,
                    });
                if (handle == null)
                    continue;

                handle.Row = row;
                row.Hints.Add(handle);
                UpdateFooterHint(handle, spec.Label, spec.Enabled);
            }

            RelayoutControlHintRow(row);
            return row;
        }

        internal static ControlHintRowHandle CreateNativeFooterHint(
            ControlDescription source, string name, string[] keys,
            string text, Action action,
            ControlDescription variantSource = null,
            DescriptionInputHandlingMethod inputHandlingMethod =
                DescriptionInputHandlingMethod.ButtonDown,
            bool canHold = false, float timeToHold = 0f,
            bool onlyHandleMouseClickInput = true)
        {
            if (source == null || source.transform == null ||
                source.transform.parent == null)
                return null;

            return CreateControlHintRow(new ControlHintRowOptions {
                Parent = source.transform.parent,
                Source = source,
                Name = name,
                NormalizeItems = false,
                LayoutItems = false,
                WrapItems = false,
                SetAsLastSibling = true,
                Hints = new ControlHintSpec[] {
                    new ControlHintSpec {
                        Source = source,
                        Template = source,
                        VariantSource = variantSource,
                        Name = name,
                        Keys = keys,
                        Label = text,
                        Action = action,
                        InputHandlingMethod = inputHandlingMethod,
                        CanHold = canHold,
                        TimeToHold = timeToHold,
                        OnlyHandleMouseClickInput =
                            onlyHandleMouseClickInput,
                    },
                },
            });
        }

        internal static void RelayoutControlHintRow(
            ControlHintRowHandle row)
        {
            if (row == null || row.Parent == null || !row.LayoutItems)
                return;

            Canvas.ForceUpdateCanvases();
            RectTransform parentRect =
                row.Parent.GetComponent<RectTransform>();
            float originX = parentRect != null
                ? parentRect.rect.xMin : 0f;
            float originY = parentRect != null
                ? parentRect.rect.yMin : 0f;
            float availableWidth = parentRect != null
                ? Mathf.Abs(parentRect.rect.width) : 0f;
            float maximumX = availableWidth > 0f
                ? originX + availableWidth : float.MaxValue;

            float cursorX = originX;
            float cursorY = originY;
            float lineHeight = 0f;
            float furthestRight = originX;
            float furthestTop = originY;
            bool placedInLine = false;

            for (int i = 0; i < row.Hints.Count; i++) {
                FooterHintHandle handle = row.Hints[i];
                if (handle == null || handle.Root == null ||
                    handle.Rect == null || !handle.Root.activeSelf)
                    continue;

                if (handle.NormalizeRect)
                    PrepareNormalizedControlHint(handle, false);

                handle.Rect.anchoredPosition = Vector2.zero;
                LayoutRebuilder.ForceRebuildLayoutImmediate(handle.Rect);

                Bounds bounds;
                bool hasBounds = TryGetControlHintVisualBounds(
                    handle, row.Parent, out bounds);
                float itemWidth = hasBounds
                    ? Mathf.Max(1f, bounds.size.x)
                    : CalculateControlHintWidth(handle.Rect);
                float itemHeight = hasBounds
                    ? Mathf.Max(1f, bounds.size.y)
                    : Mathf.Max(1f, handle.Height);

                if (row.WrapItems && placedInLine &&
                    cursorX + itemWidth > maximumX) {
                    cursorX = originX;
                    cursorY += lineHeight + row.LineSpacing;
                    lineHeight = 0f;
                    placedInLine = false;
                }

                Vector2 position = handle.Rect.anchoredPosition;
                if (hasBounds) {
                    position.x += cursorX - bounds.min.x;
                    position.y += cursorY - bounds.min.y;
                } else if (parentRect != null) {
                    position.x = cursorX - parentRect.rect.xMin;
                    position.y = cursorY - parentRect.rect.yMin;
                } else {
                    position.x = cursorX;
                    position.y = cursorY;
                }
                handle.Rect.anchoredPosition = position;
                LayoutRebuilder.ForceRebuildLayoutImmediate(handle.Rect);

                if (TryGetControlHintVisualBounds(handle, row.Parent,
                        out bounds)) {
                    itemWidth = Mathf.Max(1f, bounds.size.x);
                    itemHeight = Mathf.Max(1f, bounds.size.y);
                    cursorX = bounds.max.x + row.Spacing;
                    lineHeight = Mathf.Max(lineHeight, itemHeight);
                    furthestRight = Mathf.Max(furthestRight,
                        bounds.max.x);
                    furthestTop = Mathf.Max(furthestTop,
                        bounds.max.y);
                } else {
                    cursorX += itemWidth + row.Spacing;
                    lineHeight = Mathf.Max(lineHeight, itemHeight);
                    furthestRight = Mathf.Max(furthestRight,
                        cursorX - row.Spacing);
                    furthestTop = Mathf.Max(furthestTop,
                        cursorY + itemHeight);
                }

                handle.Width = itemWidth;
                handle.Height = itemHeight;
                placedInLine = true;
            }

            row.Width = Mathf.Max(0f, furthestRight - originX);
            row.Height = Mathf.Max(0f, furthestTop - originY);
        }

        private static float ResolveControlHintRowSpacing(
            ControlDescription source)
        {
            Transform parent = source != null
                ? source.transform.parent : null;
            if (parent == null)
                return 10f;

            ControlDescription[] descriptions =
                parent.GetComponentsInChildren<ControlDescription>(true);
            float smallestGap = float.MaxValue;
            for (int i = 0; i < descriptions.Length; i++) {
                ControlDescription left = descriptions[i];
                if (left == null || left.transform.parent != parent ||
                    left.gameObject == null || !left.gameObject.activeSelf)
                    continue;

                Bounds leftBounds;
                if (!TryGetControlDescriptionVisualBounds(left, parent,
                        out leftBounds))
                    continue;

                for (int j = 0; j < descriptions.Length; j++) {
                    if (i == j)
                        continue;
                    ControlDescription right = descriptions[j];
                    if (right == null || right.transform.parent != parent ||
                        right.gameObject == null ||
                        !right.gameObject.activeSelf)
                        continue;

                    Bounds rightBounds;
                    if (!TryGetControlDescriptionVisualBounds(right, parent,
                            out rightBounds) ||
                        rightBounds.min.x < leftBounds.max.x)
                        continue;

                    float gap = rightBounds.min.x - leftBounds.max.x;
                    if (gap > 0.1f && gap < smallestGap)
                        smallestGap = gap;
                }
            }

            float fallback = Mathf.Max(6f, hintSpacing * 2.5f);
            return smallestGap < float.MaxValue &&
                smallestGap <= fallback * 3f
                    ? smallestGap : fallback;
        }

        internal static void DestroyControlHintRow(
            ControlHintRowHandle row)
        {
            if (row == null)
                return;
            for (int i = row.Hints.Count - 1; i >= 0; i--)
                DestroyFooterHint(row.Hints[i]);
            row.Hints.Clear();
            row.Parent = null;
            row.Width = 0f;
            row.Height = 0f;
        }

        internal static FooterHintHandle CreateControlHint(
            ControlHintOptions options)
        {
            if (options == null || options.Source == null ||
                options.Source.gameObject == null || options.Parent == null)
                return null;

            ControlDescription template = options.Template != null
                ? options.Template : options.Source;
            if (template.gameObject == null)
                template = options.Source;

            string objectName = !string.IsNullOrEmpty(options.Name)
                ? options.Name : "NativeControlHint";
            RectTransform templateRect =
                template.GetComponent<RectTransform>();
            Vector2 normalizedSize = options.NormalizeRect
                ? GetSizeRelativeToTarget(templateRect, options.Parent)
                : Vector2.zero;
            if (normalizedSize.x < 1f)
                normalizedSize.x = templateRect != null
                    ? Mathf.Abs(templateRect.rect.width) : nativeHintHeight;
            if (normalizedSize.y < 1f)
                normalizedSize.y = templateRect != null
                    ? Mathf.Abs(templateRect.rect.height) : nativeHintHeight;

            GameObject root = GameObject.Instantiate(
                template.gameObject, options.Parent);
            if (root == null)
                return null;
            root.name = objectName;
            RectTransform rect = root.GetComponent<RectTransform>();
            ControlDescription description =
                root.GetComponent<ControlDescription>();
            if (description == null || rect == null) {
                UnityEngine.Object.Destroy(root);
                return null;
            }
            root.SetActive(false);

            if (description.OnAction != null)
                description.OnAction.RemoveAllListeners();
            if (description.OnFill != null)
                description.OnFill.RemoveAllListeners();

            description.actionName = options.Source.actionName;
            description.descriptionVariant = options.VariantSource != null
                ? options.VariantSource.descriptionVariant
                : options.Source.descriptionVariant;
            description.inputHandlingMethod = options.InputHandlingMethod;
            description.isUIDescription = true;
            description.canHold = options.CanHold;
            description.timeToHold = options.TimeToHold;
            description.timeToWaitBeforeInvokingAction =
                options.Source.timeToWaitBeforeInvokingAction;
            description.OnlyHandleMouseClickInput =
                options.OnlyHandleMouseClickInput;
            description.blockKeyboardInput =
                options.OnlyHandleMouseClickInput;
            description.blockMouseInput = false;
            description.blockInput = false;
            description.blockBothSoft = false;
            description.hasAction = true;
            ResetControlHintInput(description);

            CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = root.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;

            if (options.SetAsLastSibling)
                root.transform.SetAsLastSibling();
            root.SetActive(true);
            description.Show();
            description.inputHandlingMethod = options.InputHandlingMethod;
            description.isUIDescription = true;
            description.canHold = options.CanHold;
            description.timeToHold = options.TimeToHold;
            description.OnlyHandleMouseClickInput =
                options.OnlyHandleMouseClickInput;
            description.blockKeyboardInput =
                options.OnlyHandleMouseClickInput;
            description.blockMouseInput = false;
            description.blockInput = false;
            description.blockBothSoft = false;
            description.hasAction = true;
            description.forceNormalColor = false;
            description.canRunUpdate = true;
            ResetControlHintInput(description);
            ApplyControlHintContent(description, options.Source,
                options.Keys, options.Label);
            if (!options.CanHold)
                HideNonActionControlHintTexts(description, root);
            description.RefreshLayout();
            ArrangeModifierKeyImages(description, options.Keys);

            if (description.OnAction != null) {
                description.OnAction.RemoveAllListeners();
                if (options.Action != null) {
                    Action action = delegate {
                        options.Action();
                    };
                    UnityAction unityAction =
                        DelegateSupport.ConvertDelegate<UnityAction>(action);
                    description.OnAction.AddListener(unityAction);
                }
            }

            FooterHintHandle handle = new FooterHintHandle {
                Root = root,
                Rect = rect,
                ContentRect = rect,
                NormalizedSize = normalizedSize,
                CanvasGroup = canvasGroup,
                Description = description,
                Source = options.Source,
                Keys = options.Keys,
                Text = options.Label ?? string.Empty,
                Label = description.texts != null &&
                    description.texts.Length > 0
                        ? description.texts[0] : null,
                Height = Mathf.Max(1f, Mathf.Abs(rect.rect.height)),
                Width = CalculateControlHintWidth(rect),
                Enabled = true,
                BlockKeyboardInput = options.OnlyHandleMouseClickInput,
                NormalizeRect = options.NormalizeRect,
            };

            if (options.NormalizeRect)
                PrepareNormalizedControlHint(handle, true);
            else
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);

            Bounds bounds;
            if (TryGetControlHintVisualBounds(handle, options.Parent,
                    out bounds)) {
                handle.Width = Mathf.Max(1f, bounds.size.x);
                handle.Height = Mathf.Max(1f, bounds.size.y);
            }

            if (!RegisterControlHintInputOwner(handle)) {
                DestroyFooterHint(handle);
                return null;
            }
            return handle;
        }

        private static bool RegisterControlHintInputOwner(
            FooterHintHandle handle)
        {
            if (handle == null || handle.Description == null ||
                handle.Source == null || handle.BlockKeyboardInput ||
                !handle.Description.canHold)
                return true;

            UIDescription owner =
                handle.Source.GetComponentInParent<UIDescription>();
            if (owner == null || owner.descriptions == null)
                return false;

            ControlDescription[] descriptions = owner.descriptions;
            for (int i = 0; i < descriptions.Length; i++) {
                if (descriptions[i] != handle.Description)
                    continue;
                handle.InputOwner = owner;
                return true;
            }

            ControlDescription[] expanded =
                new ControlDescription[descriptions.Length + 1];
            Array.Copy(descriptions, expanded, descriptions.Length);
            expanded[descriptions.Length] = handle.Description;
            owner.descriptions = expanded;
            handle.InputOwner = owner;
            return true;
        }

        private static void UnregisterControlHintInputOwner(
            FooterHintHandle handle)
        {
            if (handle == null)
                return;

            UIDescription owner = handle.InputOwner;
            handle.InputOwner = null;
            if (owner == null || owner.descriptions == null ||
                handle.Description == null)
                return;

            ControlDescription[] descriptions = owner.descriptions;
            int index = -1;
            for (int i = 0; i < descriptions.Length; i++) {
                if (descriptions[i] != handle.Description)
                    continue;
                index = i;
                break;
            }
            if (index < 0)
                return;

            ControlDescription[] reduced =
                new ControlDescription[descriptions.Length - 1];
            if (index > 0)
                Array.Copy(descriptions, 0, reduced, 0, index);
            if (index < descriptions.Length - 1)
                Array.Copy(descriptions, index + 1, reduced, index,
                    descriptions.Length - index - 1);
            owner.descriptions = reduced;
        }

        internal static void ApplyNativeHoldSuffix(FooterHintHandle handle,
            string baseText, string holdText)
        {
            if (handle == null || handle.Description == null ||
                handle.Label == null)
                return;

            Text sourceLabel = handle.Source != null &&
                handle.Source.texts != null &&
                handle.Source.texts.Length > 0
                    ? handle.Source.texts[0] : null;
            if (!handle.UsesNativeHoldSuffix) {
                handle.HoldBaseColor = sourceLabel != null
                    ? GetRenderedTextColor(sourceLabel) : hintNormalColor;
                handle.HoldSuffixFontSize =
                    Mathf.Max(8, handle.Label.fontSize - 2);
                Text nativeHold = FindNativeHoldText(handle.Source);
                if (nativeHold != null)
                    handle.HoldSuffixFontSize = nativeHold.fontSize;
            }

            handle.Description.forceNormalColor = true;
            handle.UsesNativeHoldSuffix = true;
            handle.HoldBaseText = baseText ?? string.Empty;
            handle.HoldSuffixText = holdText ?? string.Empty;
            handle.HoldSuffixHovered = handle.Description.mouseOver;
            EnsureNativeHoldHoverEvents(handle);
            RenderNativeHoldSuffix(handle, handle.HoldSuffixHovered, true);
        }

        private static void EnsureNativeHoldHoverEvents(
            FooterHintHandle handle)
        {
            if (handle == null || handle.Root == null ||
                handle.HoldHoverTrigger != null)
                return;

            EventTrigger trigger = handle.Root.GetComponent<EventTrigger>();
            if (trigger == null)
                trigger = handle.Root.AddComponent<EventTrigger>();
            if (trigger == null)
                return;

            handle.HoldHoverTrigger = trigger;
            NativeHoldHoverHints[trigger.GetInstanceID()] = handle;
        }

        internal static void OnNativeHoldPointerEnter(EventTrigger trigger)
        {
            SetNativeHoldHoverState(trigger, true);
        }

        internal static void OnNativeHoldPointerExit(EventTrigger trigger)
        {
            SetNativeHoldHoverState(trigger, false);
        }

        private static void SetNativeHoldHoverState(EventTrigger trigger,
            bool hovered)
        {
            if (trigger == null)
                return;

            FooterHintHandle handle;
            if (!NativeHoldHoverHints.TryGetValue(trigger.GetInstanceID(),
                    out handle) || handle == null || handle.Root == null ||
                handle.Label == null || !handle.UsesNativeHoldSuffix ||
                handle.HoldSuffixHovered == hovered)
                return;

            handle.HoldSuffixHovered = hovered;
            RenderNativeHoldSuffix(handle, hovered, false);
        }

        private static void RenderNativeHoldSuffix(FooterHintHandle handle,
            bool hovered, bool refreshLayout)
        {
            if (handle == null || handle.Label == null)
                return;

            Color baseColor = hovered ? HintHoverColor : handle.HoldBaseColor;
            Text label = handle.Label;
            label.supportRichText = true;
            label.color = Color.white;
            label.CrossFadeColor(Color.white, 0f, true, true);
            string displayText =
                "<color=#" + ColorToHtmlRgba(baseColor) + ">" +
                (handle.HoldBaseText ?? string.Empty) + "</color> " +
                "<size=" + handle.HoldSuffixFontSize + "><color=#" +
                ColorToHtmlRgba(HintHoverColor) + ">[" +
                (handle.HoldSuffixText ?? string.Empty) +
                "]</color></size>";
            if (string.Equals(label.text, displayText,
                    StringComparison.Ordinal)) {
                handle.Text = displayText;
                return;
            }

            label.text = displayText;
            handle.Text = displayText;
            if (refreshLayout && handle.Description != null)
                handle.Description.RefreshLayout();
        }

        private static string ColorToHtmlRgba(Color color)
        {
            int r = Mathf.RoundToInt(Mathf.Clamp01(color.r) * 255f);
            int g = Mathf.RoundToInt(Mathf.Clamp01(color.g) * 255f);
            int b = Mathf.RoundToInt(Mathf.Clamp01(color.b) * 255f);
            int a = Mathf.RoundToInt(Mathf.Clamp01(color.a) * 255f);
            return r.ToString("X2") + g.ToString("X2") +
                b.ToString("X2") + a.ToString("X2");
        }

        private static Color GetRenderedTextColor(Text text)
        {
            return text != null && text.canvasRenderer != null
                ? text.canvasRenderer.GetColor() : Color.clear;
        }

        private static Text FindNativeHoldText(ControlDescription source)
        {
            if (source == null)
                return null;

            Transform direct = source.transform.Find("hold");
            Text directText = direct != null
                ? direct.GetComponent<Text>() : null;
            if (directText != null)
                return directText;

            UIDescription owner = source.GetComponentInParent<UIDescription>();
            if (owner == null)
                return null;

            ControlDescription[] descriptions =
                owner.GetComponentsInChildren<ControlDescription>(true);
            for (int i = 0; i < descriptions.Length; i++) {
                ControlDescription candidate = descriptions[i];
                if (candidate == null || candidate.transform == null)
                    continue;

                Transform hold = candidate.transform.Find("hold");
                Text holdText = hold != null
                    ? hold.GetComponent<Text>() : null;
                if (holdText != null)
                    return holdText;
            }
            return null;
        }

        private static void NormalizeControlHintRect(
            RectTransform rect, Vector2 size, bool resetPosition)
        {
            if (rect == null)
                return;

            Vector2 position = resetPosition
                ? Vector2.zero : rect.anchoredPosition;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            if (size.x > 0f && size.y > 0f)
                rect.sizeDelta = size;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        private static void PrepareNormalizedControlHint(
            FooterHintHandle handle, bool resetPosition)
        {
            if (handle == null || handle.Rect == null ||
                handle.Description == null || !handle.NormalizeRect)
                return;

            NormalizeControlHintRect(handle.Rect,
                handle.NormalizedSize, resetPosition);
            LayoutRebuilder.ForceRebuildLayoutImmediate(handle.Rect);
        }

        private static void NormalizeWrappedControlHint(
            FooterHintHandle handle)
        {
            if (handle == null || !handle.NormalizeRect)
                return;

            PrepareNormalizedControlHint(handle, false);
            Transform relativeTo = handle.Rect != null
                ? handle.Rect.parent : null;
            Bounds bounds;
            if (relativeTo != null && TryGetControlHintVisualBounds(
                    handle, relativeTo, out bounds)) {
                handle.Width = Mathf.Max(1f, bounds.size.x);
                handle.Height = Mathf.Max(1f, bounds.size.y);
            }
        }

        private static bool ApplyControlHintContent(
            ControlDescription description, ControlDescription source,
            string[] keys, string label)
        {
            if (description == null || source == null)
                return false;

            Sprite mainSprite = null;
            if (keys == null || keys.Length == 0) {
                if (source.buttonImage != null)
                    mainSprite = source.buttonImage.sprite;
            } else {
                mainSprite = FindPcButtonSprite(keys[keys.Length - 1]);
            }

            bool changed = false;
            if (mainSprite != null &&
                (description.buttonImage == null ||
                    description.buttonImage.sprite != mainSprite)) {
                description.SetMainButton(mainSprite);
                changed = true;
            }
            description.DisableAdditionalButtons();

            string desiredText = label ?? string.Empty;
            Text currentText = description.texts != null &&
                description.texts.Length > 0
                    ? description.texts[0] : null;
            if (currentText == null || currentText.text != desiredText) {
                description.SetText(desiredText);
                changed = true;
            }
            return changed;
        }

        private static void ArrangeModifierKeyImages(
            ControlDescription description, string[] keys)
        {
            if (description == null || description.buttonImage == null)
                return;

            RectTransform mainRect = description.buttonImage.rectTransform;
            Transform parent = mainRect != null ? mainRect.parent : null;
            if (mainRect == null || parent == null)
                return;

            int modifierCount = keys != null
                ? Mathf.Max(0, keys.Length - 1) : 0;
            SetModifierKeyImagesActive(parent, modifierCount);
            if (modifierCount == 0)
                return;

            float keyHeight = Mathf.Abs(mainRect.rect.height);
            if (keyHeight < 1f)
                keyHeight = Mathf.Abs(mainRect.sizeDelta.y);
            if (keyHeight < 1f)
                keyHeight = nativeHintKeySize.y;

            float scaleX = Mathf.Abs(mainRect.localScale.x);
            float scaleY = Mathf.Abs(mainRect.localScale.y);
            if (scaleX < 0.0001f)
                scaleX = 1f;
            if (scaleY < 0.0001f)
                scaleY = 1f;

            float mainWidth = Mathf.Abs(mainRect.rect.width);
            if (mainWidth < 1f)
                mainWidth = Mathf.Abs(mainRect.sizeDelta.x);
            float mainLeft = mainRect.anchoredPosition.x -
                mainRect.pivot.x * mainWidth * scaleX;
            float gap = Mathf.Max(1f, keyHeight * scaleY * 0.10f);
            float cursorRight = mainLeft - gap;
            Image[] modifierImages = new Image[modifierCount];

            for (int i = modifierCount - 1; i >= 0; i--) {
                Sprite sprite = FindPcButtonSprite(keys[i]);
                Image image = GetOrCreateModifierKeyImage(parent, i,
                    description.buttonImage);
                modifierImages[i] = image;
                if (image == null)
                    continue;

                RectTransform rect = image.rectTransform;
                float width = keyHeight;
                if (sprite != null && sprite.rect.height > 0f) {
                    width = keyHeight * sprite.rect.width /
                        sprite.rect.height;
                    width = Mathf.Clamp(width, keyHeight * 0.72f,
                        keyHeight * 3.5f);
                }

                image.sprite = sprite;
                image.gameObject.SetActive(sprite != null);
                rect.anchorMin = mainRect.anchorMin;
                rect.anchorMax = mainRect.anchorMax;
                rect.pivot = new Vector2(1f, mainRect.pivot.y);
                rect.sizeDelta = new Vector2(width, keyHeight);
                rect.anchoredPosition = new Vector2(cursorRight,
                    mainRect.anchoredPosition.y);
                rect.localRotation = mainRect.localRotation;
                rect.localScale = mainRect.localScale;
                cursorRight -= width * scaleX + gap;
            }

            SyncModifierKeyImageColors(description);
        }

        private static Image GetOrCreateModifierKeyImage(
            Transform parent, int index, Image source)
        {
            if (parent == null || source == null)
                return null;

            string name = ModifierKeyObjectPrefix + index;
            Transform existing = parent.Find(name);
            Image image = existing != null
                ? existing.GetComponent<Image>() : null;
            if (image == null) {
                GameObject root = CreateUiObject(name, parent);
                image = root.AddComponent<Image>();
            }

            image.material = source.material;
            image.type = source.type;
            image.preserveAspect = source.preserveAspect;
            image.fillCenter = source.fillCenter;
            image.fillMethod = source.fillMethod;
            image.fillAmount = source.fillAmount;
            image.pixelsPerUnitMultiplier =
                source.pixelsPerUnitMultiplier;
            image.raycastTarget = false;
            LayoutElement layout = image.GetComponent<LayoutElement>();
            if (layout == null)
                layout = image.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            return image;
        }

        private static void SetModifierKeyImagesActive(
            Transform parent, int activeCount)
        {
            if (parent == null)
                return;

            for (int i = 0; i < parent.childCount; i++) {
                Transform child = parent.GetChild(i);
                if (child == null || child.gameObject == null ||
                    !child.gameObject.name.StartsWith(
                        ModifierKeyObjectPrefix,
                        StringComparison.Ordinal))
                    continue;

                int index;
                string suffix = child.gameObject.name.Substring(
                    ModifierKeyObjectPrefix.Length);
                bool valid = int.TryParse(suffix, out index) &&
                    index >= 0 && index < activeCount;
                child.gameObject.SetActive(valid);
            }
        }

        private static void SyncModifierKeyImageColors(
            ControlDescription description)
        {
            if (description == null || description.buttonImage == null ||
                description.buttonImage.rectTransform == null)
                return;

            Transform parent =
                description.buttonImage.rectTransform.parent;
            if (parent == null)
                return;

            Color componentColor = description.buttonImage.color;
            Color rendererColor = description.buttonImage.canvasRenderer != null
                ? description.buttonImage.canvasRenderer.GetColor()
                : componentColor;
            for (int i = 0; i < parent.childCount; i++) {
                Transform child = parent.GetChild(i);
                if (child == null || child.gameObject == null ||
                    !child.gameObject.name.StartsWith(
                        ModifierKeyObjectPrefix,
                        StringComparison.Ordinal))
                    continue;

                Image image = child.GetComponent<Image>();
                if (image == null)
                    continue;
                image.color = componentColor;
                if (image.canvasRenderer != null)
                    image.canvasRenderer.SetColor(rendererColor);
            }
        }

        private static void HideNonActionControlHintTexts(
            ControlDescription description, GameObject root)
        {
            if (description == null || root == null)
                return;

            Text[] allTexts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < allTexts.Length; i++) {
                Text candidate = allTexts[i];
                if (candidate == null || candidate.gameObject == null)
                    continue;

                bool isActionText = false;
                if (description.texts != null) {
                    for (int textIndex = 0;
                        textIndex < description.texts.Length; textIndex++) {
                        if (description.texts[textIndex] == candidate) {
                            isActionText = true;
                            break;
                        }
                    }
                }

                if (!isActionText)
                    candidate.gameObject.SetActive(false);
            }
        }

        private static float CalculateControlHintWidth(RectTransform rect)
        {
            if (rect == null)
                return 0f;
            float width = Mathf.Abs(rect.rect.width);
            float preferred = LayoutUtility.GetPreferredWidth(rect);
            if (preferred > width)
                width = preferred;
            if (width < 1f)
                width = Mathf.Abs(rect.sizeDelta.x);
            return Mathf.Max(1f, width);
        }

        internal static bool TryGetControlHintVisualBounds(
            FooterHintHandle handle, Transform relativeTo, out Bounds bounds)
        {
            if (handle == null || handle.Root == null ||
                handle.Description == null) {
                bounds = new Bounds();
                return false;
            }

            return TryGetControlDescriptionVisualBounds(
                handle.Description, handle.Root.transform, handle.Keys,
                relativeTo, out bounds);
        }

        internal static bool TryGetRectTransformBounds(RectTransform rect,
            Transform relativeTo, out Bounds bounds)
        {
            bounds = new Bounds();
            if (rect == null || relativeTo == null)
                return false;
            Il2CppStructArray<Vector3> corners =
                new Il2CppStructArray<Vector3>(4);
            rect.GetWorldCorners(corners);
            Vector3 minimum = relativeTo.InverseTransformPoint(corners[0]);
            Vector3 maximum = minimum;
            for (int i = 1; i < corners.Length; i++) {
                Vector3 point = relativeTo.InverseTransformPoint(corners[i]);
                minimum = Vector3.Min(minimum, point);
                maximum = Vector3.Max(maximum, point);
            }
            bounds.SetMinMax(minimum, maximum);
            return true;
        }

        internal static bool TryGetControlDescriptionVisualBounds(
            ControlDescription description, Transform relativeTo,
            out Bounds bounds)
        {
            Transform root = description != null
                ? description.transform : null;
            return TryGetControlDescriptionVisualBounds(description, root,
                null, relativeTo, out bounds);
        }

        private static bool TryGetControlDescriptionVisualBounds(
            ControlDescription description, Transform hintRoot,
            string[] keys, Transform relativeTo, out Bounds bounds)
        {
            bounds = new Bounds();
            if (description == null || hintRoot == null ||
                relativeTo == null)
                return false;

            bool found = false;
            Vector3 minimum = Vector3.zero;
            Vector3 maximum = Vector3.zero;
            Graphic[] graphics =
                hintRoot.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++) {
                Graphic graphic = graphics[i];
                if (!IsControlHintContentGraphic(description, hintRoot,
                        keys, graphic))
                    continue;

                Vector3 graphicMinimum;
                Vector3 graphicMaximum;
                if (!TryGetGraphicBounds(graphic, relativeTo,
                        out graphicMinimum, out graphicMaximum))
                    continue;

                if (!found) {
                    minimum = graphicMinimum;
                    maximum = graphicMaximum;
                    found = true;
                } else {
                    minimum = Vector3.Min(minimum, graphicMinimum);
                    maximum = Vector3.Max(maximum, graphicMaximum);
                }
            }

            if (!found)
                return false;
            bounds.SetMinMax(minimum, maximum);
            return true;
        }

        private static bool IsControlHintContentGraphic(
            ControlDescription description, Transform hintRoot,
            string[] keys, Graphic graphic)
        {
            if (description == null || hintRoot == null ||
                graphic == null || !graphic.enabled ||
                graphic.gameObject == null ||
                !IsActiveInsideHint(graphic.transform, hintRoot))
                return false;

            Text text = graphic.TryCast<Text>();
            if (text != null) {
                if (description.texts == null)
                    return false;
                for (int i = 0; i < description.texts.Length; i++) {
                    if (description.texts[i] == text)
                        return true;
                }
                return false;
            }

            Image image = graphic.TryCast<Image>();
            if (image == null || image.sprite == null)
                return false;
            if (image == description.buttonImage ||
                image == description.buttonFill)
                return true;

            if (keys == null)
                return false;
            for (int i = 0; i < keys.Length; i++) {
                Sprite expected = FindPcButtonSprite(keys[i]);
                if (expected == null)
                    continue;
                if (image.sprite == expected || string.Equals(
                        image.sprite.name, expected.name,
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool IsActiveInsideHint(Transform item,
            Transform hintRoot)
        {
            Transform current = item;
            while (current != null) {
                if (current.gameObject == null ||
                    !current.gameObject.activeSelf)
                    return false;
                if (current == hintRoot)
                    return true;
                current = current.parent;
            }
            return false;
        }

        private static bool TryGetGraphicBounds(Graphic graphic,
            Transform relativeTo, out Vector3 minimum, out Vector3 maximum)
        {
            minimum = Vector3.zero;
            maximum = Vector3.zero;
            RectTransform rect = graphic != null
                ? graphic.rectTransform : null;
            if (rect == null || relativeTo == null)
                return false;

            Il2CppStructArray<Vector3> corners =
                new Il2CppStructArray<Vector3>(4);
            rect.GetWorldCorners(corners);
            minimum = relativeTo.InverseTransformPoint(corners[0]);
            maximum = minimum;
            for (int i = 1; i < corners.Length; i++) {
                Vector3 point = relativeTo.InverseTransformPoint(corners[i]);
                minimum = Vector3.Min(minimum, point);
                maximum = Vector3.Max(maximum, point);
            }

            Text text = graphic.TryCast<Text>();
            if (text == null)
                return true;

            float rectWidth = Mathf.Abs(rect.rect.width);
            float renderedWidth = Mathf.Abs(maximum.x - minimum.x);
            if (rectWidth < 0.001f || renderedWidth < 0.001f)
                return true;

            float preferredWidth = Mathf.Max(0f, text.preferredWidth) *
                renderedWidth / rectWidth;
            if (preferredWidth < 0.001f)
                return true;

            float center = (minimum.x + maximum.x) * 0.5f;
            TextAnchor alignment = text.alignment;
            if (alignment == TextAnchor.UpperRight ||
                alignment == TextAnchor.MiddleRight ||
                alignment == TextAnchor.LowerRight) {
                minimum.x = maximum.x - preferredWidth;
            } else if (alignment == TextAnchor.UpperCenter ||
                alignment == TextAnchor.MiddleCenter ||
                alignment == TextAnchor.LowerCenter) {
                minimum.x = center - preferredWidth * 0.5f;
                maximum.x = center + preferredWidth * 0.5f;
            } else {
                maximum.x = minimum.x + preferredWidth;
            }
            return true;
        }

        private static ControlDescription FindStandardActionDescription(
            ControlDescription source)
        {
            if (source == null)
                return null;

            UIDescription owner = source.GetComponentInParent<UIDescription>();
            ControlDescription fallback = null;
            if (owner != null && owner.descriptions != null) {
                for (int i = 0; i < owner.descriptions.Length; i++) {
                    ControlDescription candidate = owner.descriptions[i];
                    if (!IsUsableStandardActionDescription(candidate))
                        continue;
                    if (string.Equals(candidate.descriptionVariant.ToString(),
                            "Action", StringComparison.Ordinal))
                        return candidate;
                    if (fallback == null)
                        fallback = candidate;
                }
            }
            if (fallback != null)
                return fallback;

            Transform root = owner != null
                ? owner.transform : source.transform.root;
            if (root == null)
                return null;
            ControlDescription[] descriptions =
                root.GetComponentsInChildren<ControlDescription>(true);
            for (int i = 0; i < descriptions.Length; i++) {
                ControlDescription candidate = descriptions[i];
                if (!IsUsableStandardActionDescription(candidate))
                    continue;
                if (string.Equals(candidate.descriptionVariant.ToString(),
                        "Action", StringComparison.Ordinal))
                    return candidate;
                if (fallback == null)
                    fallback = candidate;
            }
            return fallback;
        }

        private static bool IsUsableStandardActionDescription(
            ControlDescription description)
        {
            return description != null && description.gameObject != null &&
                description.buttonImage != null &&
                !IsAlternativeActionDescription(description);
        }

        private static bool IsAlternativeActionDescription(
            ControlDescription description)
        {
            return description != null && string.Equals(
                description.descriptionVariant.ToString(),
                "AlternativeAction", StringComparison.Ordinal);
        }

        private static void ResetControlHintInput(
            ControlDescription description)
        {
            if (description == null)
                return;
            description.FillEventRegistered = false;
            description.holdTime = 0f;
            description.eventInvoked = false;
            description.eventInvoking = false;
            description.mouseDown = false;
            description.mouseOver = false;
            if (description.buttonFill != null)
                description.buttonFill.fillAmount = 0f;
        }

        public static void UpdateFooterHint(FooterHintHandle handle,
            string label, bool enabled)
        {
            if (handle == null || handle.Root == null)
                return;

            handle.Text = label ?? string.Empty;
            handle.Enabled = enabled;

            if (handle.Description == null)
                return;

            if (handle.Label == null && handle.Description.texts != null &&
                handle.Description.texts.Length > 0)
                handle.Label = handle.Description.texts[0];
            if (handle.Label == null ||
                handle.Label.text != handle.Text) {
                handle.Description.SetText(handle.Text);
                handle.Description.RefreshLayout();
                ArrangeModifierKeyImages(handle.Description,
                    handle.Keys);
                if (handle.NormalizeRect)
                    NormalizeWrappedControlHint(handle);
                else if (handle.ContentRect != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(
                        handle.ContentRect);
                handle.Width = Mathf.Max(1f,
                    Mathf.Abs(handle.Rect.rect.width));
                handle.Height = Mathf.Max(1f,
                    Mathf.Abs(handle.Rect.rect.height));
                if (handle.Description.texts != null &&
                    handle.Description.texts.Length > 0)
                    handle.Label = handle.Description.texts[0];
            }

            handle.Description.blockInput = !enabled;
            handle.Description.blockMouseInput = !enabled;
            handle.Description.blockKeyboardInput =
                handle.BlockKeyboardInput || !enabled;
            if (!enabled)
                ResetControlHintInput(handle.Description);
            if (handle.CanvasGroup != null)
                handle.CanvasGroup.alpha = enabled ? 1f : 0.55f;
            if (handle.Row != null)
                RelayoutControlHintRow(handle.Row);
        }

        public static void SetFooterHintActive(FooterHintHandle handle,
            bool active)
        {
            if (handle == null || handle.Root == null)
                return;
            if (handle.Root.activeSelf == active)
                return;

            if (!active && handle.Description != null)
                handle.Description.Hide();
            handle.Root.SetActive(active);
            if (handle.Description == null)
                return;
            if (!active) {
                if (handle.Row != null)
                    RelayoutControlHintRow(handle.Row);
                return;
            }

            handle.Description.Show();
            handle.Description.blockInput = !handle.Enabled;
            handle.Description.blockMouseInput = !handle.Enabled;
            handle.Description.blockKeyboardInput =
                handle.BlockKeyboardInput || !handle.Enabled;
            handle.Description.hasAction = true;
            ResetControlHintInput(handle.Description);
            ApplyControlHintContent(handle.Description, handle.Source,
                handle.Keys, handle.Text);
            handle.Description.RefreshLayout();
            ArrangeModifierKeyImages(handle.Description, handle.Keys);
            if (handle.NormalizeRect)
                NormalizeWrappedControlHint(handle);
            else if (handle.ContentRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    handle.ContentRect);
            handle.Width = Mathf.Max(1f,
                Mathf.Abs(handle.Rect.rect.width));
            handle.Height = Mathf.Max(1f,
                Mathf.Abs(handle.Rect.rect.height));
            if (handle.Row != null)
                RelayoutControlHintRow(handle.Row);
        }

        public static void DestroyFooterHint(FooterHintHandle handle)
        {
            if (handle == null)
                return;
            ControlHintRowHandle row = handle.Row;
            handle.Row = null;
            if (row != null)
                row.Hints.Remove(handle);
            UnregisterControlHintInputOwner(handle);
            if (handle.HoldHoverTrigger != null)
                NativeHoldHoverHints.Remove(
                    handle.HoldHoverTrigger.GetInstanceID());
            if (handle.Description != null &&
                handle.Description.OnAction != null)
                handle.Description.OnAction.RemoveAllListeners();
            if (handle.Description != null &&
                handle.Description.OnFill != null)
                handle.Description.OnFill.RemoveAllListeners();
            if (handle.Button != null)
                handle.Button.onClick.RemoveAllListeners();
            if (handle.Root != null) {
                handle.Root.SetActive(false);
                UnityEngine.Object.Destroy(handle.Root);
            }
            handle.Root = null;
            handle.Rect = null;
            handle.ContentRect = null;
            handle.Button = null;
            handle.KeyImages.Clear();
            handle.HoldHoverTrigger = null;
            handle.Description = null;
            handle.Source = null;
            handle.InputOwner = null;
            handle.Action = null;
            handle.Keys = null;
            handle.Text = null;
            if (row != null)
                RelayoutControlHintRow(row);
        }

        private static ControlDescription FindBestHintSource(
            Transform preferredRoot, out string reason)
        {
            ControlDescription best = null;
            int bestScore = int.MinValue;
            int bestLevel = -1;
            if (preferredRoot != null) {
                Transform searchRoot = preferredRoot;
                for (int level = 0; level < 3 && searchRoot != null; level++) {
                    ControlDescription[] local = searchRoot
                        .GetComponentsInChildren<ControlDescription>(true);
                    for (int i = 0; i < local.Length; i++) {
                        int score = ScoreHint(local[i], true) - level * 20;
                        if (score > bestScore) {
                            best = local[i];
                            bestScore = score;
                            bestLevel = level;
                        }
                    }
                    searchRoot = searchRoot.parent;
                }
            }
            if (best != null) {
                reason = "local candidate; ancestor level=" + bestLevel +
                    "; score=" + bestScore;
                return best;
            }
            reason = hintSource != null
                ? "cached global ControlDescription; no local candidate"
                : "no local or cached ControlDescription";
            return hintSource;
        }

        private static Vector2 GetSizeRelativeToTarget(
            RectTransform source, Transform target)
        {
            if (source == null)
                return Vector2.zero;
            Transform reference = target != null ? target : source.parent;
            float targetScaleX = reference != null
                ? Mathf.Abs(reference.lossyScale.x) : 1f;
            float targetScaleY = reference != null
                ? Mathf.Abs(reference.lossyScale.y) : 1f;
            if (targetScaleX < 0.0001f)
                targetScaleX = 1f;
            if (targetScaleY < 0.0001f)
                targetScaleY = 1f;
            return new Vector2(
                Mathf.Abs(source.rect.width) *
                    Mathf.Abs(source.lossyScale.x) / targetScaleX,
                Mathf.Abs(source.rect.height) *
                    Mathf.Abs(source.lossyScale.y) / targetScaleY);
        }

        private static float ResolveHintSpacingRelativeToTarget(
            RectTransform keyRect, Text text, Transform target)
        {
            if (keyRect == null || text == null)
                return 4f;
            RectTransform textRect = text.rectTransform;
            if (textRect == null || keyRect.parent != textRect.parent)
                return 4f;

            float keyWidth = Mathf.Abs(keyRect.rect.width) *
                Mathf.Abs(keyRect.localScale.x);
            float textWidth = Mathf.Abs(textRect.rect.width) *
                Mathf.Abs(textRect.localScale.x);
            float keyRight = keyRect.anchoredPosition.x +
                (1f - keyRect.pivot.x) * keyWidth;
            float textLeft = textRect.anchoredPosition.x -
                textRect.pivot.x * textWidth;
            float gap = textLeft - keyRight;

            Transform sourceParent = keyRect.parent;
            float sourceScale = sourceParent != null
                ? Mathf.Abs(sourceParent.lossyScale.x) : 1f;
            float targetScale = target != null
                ? Mathf.Abs(target.lossyScale.x) : sourceScale;
            if (targetScale < 0.0001f)
                targetScale = 1f;
            gap = gap * sourceScale / targetScale;
            if (gap < 1f || gap > 24f)
                gap = 4f;
            return gap;
        }



        public static Image CreateImage(Transform parent, string name,
            Sprite sprite, Color color, bool raycastTarget)
        {
            GameObject root = CreateUiObject(name, parent);
            Image image = root.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        public static Text CloneText(Transform parent, string name, Text source)
        {
            if (parent == null || source == null || source.gameObject == null)
                return null;

            GameObject root = GameObject.Instantiate(source.gameObject, parent);
            root.name = name;
            root.transform.localScale = Vector3.one;
            return root.GetComponent<Text>();
        }

        public static Text CreateText(Transform parent, string name,
            string value, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject root = CreateUiObject(name, parent);
            Text text = root.AddComponent<Text>();
            EnsureBaseTextStyle();
            BaseText.Apply(text);
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        public static GameObject CreateNativeNoItemsPage(Transform parent)
        {
            if (parent == null)
                return null;

            Transform template = FindNativeNoItemsPage(parent.root);
            if (template == null || template.gameObject == null)
                return null;

            GameObject root = GameObject.Instantiate(
                template.gameObject, parent);
            root.name = "QNativeNoItemsPage";
            root.transform.localScale = Vector3.one;
            root.SetActive(true);
            return root;
        }

        private static Transform FindNativeNoItemsPage(Transform root)
        {
            if (root == null)
                return null;

            RectTransform[] transforms =
                root.GetComponentsInChildren<RectTransform>(true);
            for (int index = 0; index < transforms.Length; index++) {
                RectTransform candidate = transforms[index];
                if (candidate == null || candidate.gameObject == null)
                    continue;
                if (string.Equals(candidate.gameObject.name, "NoItemsPage",
                        StringComparison.OrdinalIgnoreCase))
                    return candidate;
            }
            return null;
        }

        public static GameObject CreateUiObject(string name,
            Transform parent)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.layer = parent != null
                ? parent.gameObject.layer : 5;
            RectTransform rect = gameObject.AddComponent<RectTransform>();
            if (parent != null)
                rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            return gameObject;
        }

        public static void Stretch(RectTransform rect, float left,
            float bottom, float right, float top)
        {
            if (rect == null)
                return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        public static void CopyRect(RectTransform source,
            RectTransform target)
        {
            if (source == null || target == null)
                return;
            target.anchorMin = source.anchorMin;
            target.anchorMax = source.anchorMax;
            target.pivot = source.pivot;
            target.anchoredPosition = source.anchoredPosition;
            target.sizeDelta = source.sizeDelta;
            target.localScale = source.localScale;
        }

        private static void EnsureBaseTextStyle()
        {
            if (BaseText.Font != null)
                return;
            CaptureHintStyles(null);
            if (BaseText.Font == null)
                BaseText.Font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static void CaptureHintStyles(
            TutorialsWindow tutorialsWindow)
        {
            int bestScore = int.MinValue;
            if (tutorialsWindow != null &&
                tutorialsWindow.uiDescription != null) {
                ControlDescription[] local = tutorialsWindow.uiDescription
                    .GetComponentsInChildren<ControlDescription>(true);
                for (int i = 0; i < local.Length; i++) {
                    int score = ScoreHint(local[i], true);
                    if (score > bestScore) {
                        bestScore = score;
                        hintSource = local[i];
                    }
                }
            }

            Il2CppReferenceArray<UnityEngine.Object> loaded =
                Resources.FindObjectsOfTypeAll(
                    Il2CppType.Of<ControlDescription>());
            foreach (UnityEngine.Object item in loaded) {
                ControlDescription candidate =
                    item.TryCast<ControlDescription>();
                int score = ScoreHint(candidate, false);
                if (score > bestScore) {
                    bestScore = score;
                    hintSource = candidate;
                }
            }

            CaptureResolvedHintStyle();
        }

        private static void CaptureResolvedHintStyle()
        {
            if (hintSource == null)
                return;

            RectTransform hintRect =
                hintSource.GetComponent<RectTransform>();
            HintRect.Capture(hintRect);
            if (hintRect != null) {
                Vector2 rendered = GetSizeRelativeToTarget(
                    hintRect, hintRect.parent);
                if (rendered.y > 4f)
                    nativeHintHeight = rendered.y;
            }

            HintKeyImage.Capture(hintSource.buttonImage);
            RectTransform sourceKeyRect = hintSource.buttonImage != null
                ? hintSource.buttonImage.rectTransform : null;
            HintKeyRect.Capture(sourceKeyRect);
            if (sourceKeyRect != null) {
                Vector2 size = GetSizeRelativeToTarget(
                    sourceKeyRect, hintSource.transform.parent);
                if (size.x >= 8f && size.y >= 8f)
                    nativeHintKeySize = size;
            }

            Text hintText = null;
            if (hintSource.texts != null && hintSource.texts.Length > 0)
                hintText = hintSource.texts[0];
            HintText.Capture(hintText);
            if (hintText != null) {
                nativeHintFontSize = hintText.fontSize;
                hintNormalColor = hintText.canvasRenderer != null
                    ? hintText.canvasRenderer.GetColor()
                    : hintText.color;
            }
            if (sourceKeyRect != null && hintText != null)
                hintSpacing = ResolveHintSpacingRelativeToTarget(
                    sourceKeyRect, hintText, hintSource.transform.parent);
            if (BaseText.Font == null)
                BaseText.Capture(hintText);
        }

        private static int ScoreHint(ControlDescription candidate,
            bool local)
        {
            if (candidate == null || candidate.gameObject == null ||
                candidate.buttonImage == null)
                return int.MinValue;
            int score = local ? 200 : 0;
            if (candidate.gameObject.scene.IsValid())
                score += 50;
            if (candidate.gameObject.activeInHierarchy)
                score += 50;
            if (candidate.texts != null && candidate.texts.Length > 0)
                score += 30;
            return score;
        }

        private static Sprite FindPcButtonSprite(string key)
        {
            string[] names;
            if (string.Equals(key, "Enter",
                StringComparison.OrdinalIgnoreCase))
                names = new string[] { "enter", "return" };
            else if (string.Equals(key, "Esc",
                StringComparison.OrdinalIgnoreCase))
                names = new string[] { "esc", "escape" };
            else if (string.Equals(key, "R",
                StringComparison.OrdinalIgnoreCase))
                names = new string[] { "r", "keyr", "keyboardr",
                    "rkey" };
            else if (string.Equals(key, "Shift",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(key, "Shift L",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(key, "LeftShift",
                    StringComparison.OrdinalIgnoreCase))
                names = new string[] { "leftshift", "shiftleft", "shift" };
            else if (string.Equals(key, "Shift R",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(key, "RightShift",
                    StringComparison.OrdinalIgnoreCase))
                names = new string[] { "rightshift", "shiftright", "shift" };
            else if (string.Equals(key, "Alt L",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(key, "LeftAlt",
                    StringComparison.OrdinalIgnoreCase))
                names = new string[] { "leftalt", "altleft", "alt" };
            else if (string.Equals(key, "Space",
                StringComparison.OrdinalIgnoreCase))
                names = new string[] { "spacebar", "space" };
            else if (string.Equals(key, "MouseLeft",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(key, "LMB",
                    StringComparison.OrdinalIgnoreCase))
                names = new string[] { "mouseleft", "leftmouse",
                    "mouseleftbutton", "leftmousebutton",
                    "mousebuttonleft", "mouseleftclick", "leftclick",
                    "mouse0", "mousebutton0", "leftbutton", "lmb" };
            else if (string.Equals(key, "MouseRight",
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(key, "RMB",
                    StringComparison.OrdinalIgnoreCase))
                names = new string[] { "mouseright", "rightmouse",
                    "mouserightbutton", "rightmousebutton",
                    "mousebuttonright", "mouserightclick", "rightclick",
                    "rmb" };
            else
                names = new string[] { key };

            if (GameInventory.Instance == null ||
                GameInventory.Instance.buttonSpritesProvider == null ||
                GameInventory.Instance.buttonSpritesProvider.PCButtons == null)
                return null;

            foreach (SpriteContainer container in
                GameInventory.Instance.buttonSpritesProvider.PCButtons) {
                if (container.sprite == null)
                    continue;
                string containerName = Normalize(container.name);
                string spriteName = Normalize(container.sprite.name);
                for (int i = 0; i < names.Length; i++) {
                    string wanted = Normalize(names[i]);
                    if (containerName == wanted || spriteName == wanted)
                        return container.sprite;
                }
            }

            foreach (SpriteContainer container in
                GameInventory.Instance.buttonSpritesProvider.PCButtons) {
                if (container.sprite == null)
                    continue;
                string containerName = Normalize(container.name);
                string spriteName = Normalize(container.sprite.name);
                for (int i = 0; i < names.Length; i++) {
                    string wanted = Normalize(names[i]);
                    if (wanted.Length <= 1)
                        continue;
                    if (containerName.IndexOf(wanted,
                            StringComparison.OrdinalIgnoreCase) >= 0 ||
                        spriteName.IndexOf(wanted,
                            StringComparison.OrdinalIgnoreCase) >= 0)
                        return container.sprite;
                }
            }
            return null;
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            StringBuilder builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++) {
                char character = char.ToLowerInvariant(value[i]);
                if (char.IsLetterOrDigit(character))
                    builder.Append(character);
            }
            return builder.ToString();
        }

    }

    [HarmonyPatch]
    internal static class NativeHoldFooterPointerPatch
    {
        [HarmonyPatch(typeof(EventTrigger), nameof(EventTrigger.OnPointerEnter))]
        [HarmonyPostfix]
        private static void OnPointerEnterPostfix(EventTrigger __instance)
        {
            NativeUiFactory.OnNativeHoldPointerEnter(__instance);
        }

        [HarmonyPatch(typeof(EventTrigger), nameof(EventTrigger.OnPointerExit))]
        [HarmonyPostfix]
        private static void OnPointerExitPostfix(EventTrigger __instance)
        {
            NativeUiFactory.OnNativeHoldPointerExit(__instance);
        }
    }
}
