using InnerContext.Media;
using InnerContext.Runtime;
using InnerContext.Utilities;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace InnerContext.Example;

/// <summary>A right-aligned HUD row using Nebula's upper-right button assets and spacing.</summary>
internal sealed class UpperRightButtons : MonoBehaviour
{
    private const float BackgroundScale = 0.551f;
    private const float ButtonWidth = 0.55f;
    private static readonly ResourceExpandableSpriteLoader BackgroundImage =
        new("InnerContext.Example.Resources.RightUpperButtonHolder.png", 100f, new Vector4(50f, 50f, 50f, 50f), typeof(UpperRightButtons).Assembly);
    private static readonly IDividedSpriteLoader ButtonImages =
        DividedSpriteLoader.FromResource(typeof(UpperRightButtons).Assembly, "InnerContext.Example.Resources.UpperRightButton.png", 100f, 100, 94, true);

    private readonly List<Entry> entries = new();
    private Transform holder = null!;
    private SpriteRenderer background = null!;
    private float backgroundHeight;

    private sealed class Entry
    {
        public int Priority;
        public PassiveButton Button = null!;
        public bool Owned;
        public Func<bool>? Visible;
        public Func<bool>? Selected;
        public Image? Normal;
        public Image? Hover;
        public Image? Active;
        public bool IsHovered;
        public AspectPosition? OriginalAspect;
        public bool OriginalAspectEnabled;
        public Transform? OriginalBackground;
        public bool OriginalBackgroundActive;
        public Vector3 OriginalLocalPosition;
    }

    static UpperRightButtons() => ClassInjector.RegisterTypeInIl2Cpp<UpperRightButtons>();

    /// <summary>Creates a row on the given HUD. Call on Unity's main thread.</summary>
    public static UpperRightButtons Create(HudManager hud)
    {
        if (!hud || !hud.UICamera) throw new InvalidOperationException("An active HUD UI camera is required.");
        var root = UnityHelper.CreateObject("InnerContext.UpperRightButtons", hud.transform, Vector3.zero);
        var aspect = root.AddComponent<AspectPosition>();
        aspect.Alignment = AspectPosition.EdgeAlignments.RightTop;
        aspect.DistanceFromEdge = new Vector3(0.48f, 0.51f, -400f);
        aspect.parentCam = hud.UICamera;
        aspect.updateAlways = true;
        return root.AddComponent<UpperRightButtons>();
    }

    public void Awake()
    {
        background = UnityHelper.CreateObject<SpriteRenderer>("background", transform, Vector3.zero);
        background.sprite = BackgroundImage.GetSprite();
        background.drawMode = SpriteDrawMode.Sliced;
        background.tileMode = SpriteTileMode.Continuous;
        background.transform.localScale = new Vector3(BackgroundScale, BackgroundScale, 1f);
        backgroundHeight = background.sprite.bounds.size.y;
        holder = UnityHelper.CreateObject("Holder", transform, new Vector3(0f, 0f, -10f)).transform;
    }

    /// <summary>Creates a button using the three PNG frames at the supplied index.</summary>
    public PassiveButton AddButton(int priority, int imageIndex, Action onClick,
        Func<bool>? visible = null, Func<bool>? selected = null)
        => AddButton(priority, ButtonImages.AsLoader(imageIndex * 3), ButtonImages.AsLoader(imageIndex * 3 + 1),
            ButtonImages.AsLoader(imageIndex * 3 + 2), onClick, visible, selected);

    /// <summary>Creates a button using consumer-supplied normal, hover and selected images.</summary>
    public PassiveButton AddButton(int priority, Image normal, Image hover, Image selectedImage, Action onClick,
        Func<bool>? visible = null, Func<bool>? selected = null)
    {
        var renderer = UnityHelper.CreateObject<SpriteRenderer>("Button", holder, Vector3.zero);
        renderer.sprite = normal.GetSprite();
        renderer.transform.localScale = new Vector3(BackgroundScale, BackgroundScale, 1f);
        var collider = renderer.gameObject.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;
        collider.isTrigger = true;
        var button = renderer.gameObject.SetUpButton(true, renderer, InnerContext.Compat.Color.White, InnerContext.Compat.Color.White);
        var entry = new Entry { Priority = priority, Button = button, Owned = true, Visible = visible,
            Selected = selected, Normal = normal, Hover = hover, Active = selectedImage };
        button.OnMouseOver.AddListener(() => entry.IsHovered = true);
        button.OnMouseOut.AddListener(() => entry.IsHovered = false);
        button.OnClick.AddListener(onClick);
        Insert(entry);
        return button;
    }

    /// <summary>Arranges an existing button without taking ownership of it.</summary>
    public void RegisterExisting(PassiveButton button, int priority)
    {
        if (!button) throw new ArgumentNullException(nameof(button));
        var aspect = button.GetComponent<AspectPosition>();
        var backgroundTransform = button.transform.FindChild("background") ?? button.transform.FindChild("Background");
        var entry = new Entry { Priority = priority, Button = button, OriginalAspect = aspect,
            OriginalAspectEnabled = aspect && aspect.enabled, OriginalBackground = backgroundTransform,
            OriginalBackgroundActive = backgroundTransform && backgroundTransform.gameObject.activeSelf,
            OriginalLocalPosition = button.transform.localPosition };
        if (aspect) aspect.enabled = false;
        if (backgroundTransform) backgroundTransform.gameObject.SetActive(false);
        Insert(entry);
    }

    private void Insert(Entry entry)
    {
        int index = entries.FindIndex(existing => existing.Priority > entry.Priority);
        if (index < 0) entries.Add(entry);
        else entries.Insert(index, entry);
    }

    public void OnDestroy()
    {
        foreach (var entry in entries)
        {
            if (entry.Owned || !entry.Button) continue;
            entry.Button.transform.localPosition = entry.OriginalLocalPosition;
            if (entry.OriginalAspect) entry.OriginalAspect!.enabled = entry.OriginalAspectEnabled;
            if (entry.OriginalBackground) entry.OriginalBackground!.gameObject.SetActive(entry.OriginalBackgroundActive);
        }
        entries.Clear();
    }

    public void LateUpdate()
    {
        entries.RemoveAll(entry => !entry.Button);
        int index = 0;
        foreach (var entry in entries)
        {
            if (entry.Owned)
            {
                bool visible = entry.Visible?.Invoke() ?? true;
                if (entry.Button.gameObject.activeSelf != visible) entry.Button.gameObject.SetActive(visible);
                if (visible)
                {
                    var renderer = entry.Button.GetComponent<SpriteRenderer>();
                    renderer.sprite = (entry.Selected?.Invoke() == true ? entry.Active : entry.IsHovered ? entry.Hover : entry.Normal)!.GetSprite();
                }
            }
            if (!entry.Button.gameObject.activeInHierarchy) continue;
            var position = new Vector3(-ButtonWidth * index++, 0f, 0f);
            if (entry.Owned) entry.Button.transform.localPosition = position;
            else entry.Button.transform.position = holder.TransformPoint(position);
        }
        background.gameObject.SetActive(index > 0);
        if (index == 0) return;
        background.transform.localPosition = new Vector3(-ButtonWidth * 0.5f * (index - 1) + 0.008f, 0.0228f, 0.1f);
        background.size = new Vector2(1.48f + ButtonWidth / BackgroundScale * (index - 1), backgroundHeight);
    }
}
