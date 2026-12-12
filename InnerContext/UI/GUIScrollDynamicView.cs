using Color = UnityEngine.Color;
using GUI = InnerContext.Media.GUI;
// Derived from Nebula-Public / NebulaPluginNova and NebulaAPI. GPL-3.0-only.
// InnerContext adaptation: isolated UI runtime; see PORTING.md for provenance and boundaries.
using Il2CppInterop.Runtime.Injection;
using InnerContext.Runtime;
using InnerContext.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using InnerContext.Compat;
using InnerContext.Media;

namespace InnerContext.UI;

/// <summary>
/// 
/// </summary>
public class GUIScrollDynamicInnerContent
{
    /// <summary>
    /// GUI widget
    /// </summary>
    public GUIWidgetSupplier? Widget { get; private init; }

    /// <summary>
    /// alignment. Valid only for Left, Center, and Right.
    /// </summary>
    public GUIAlignment Alignment { get; private init; }
    /// <summary>
    /// Width to reserve for this element.
    /// </summary>
    public float Height { get; private init; }

    public GUIScrollDynamicInnerContent(GUIAlignment alignment, GUIWidgetSupplier widget, float height)
    {
        this.Widget = widget;
        this.Height = height;
        this.Alignment = alignment;
    }
}

public class NoSGUIScrollDynamicViewer : MonoBehaviour
{
    static NoSGUIScrollDynamicViewer() => ClassInjector.RegisterTypeInIl2Cpp<NoSGUIScrollDynamicViewer>();

    private IReadOnlyList<GUIScrollDynamicInnerContent> contents;
    private GameObject[] objects;
    Scroller scroller;
    Collider2D scrollerCollider;
    private Size scrollViewSize;
    private float lastCheckedLocalY = 0f;

    public void SetUp(IReadOnlyList<GUIScrollDynamicInnerContent> contents, Scroller scroller, Collider2D collider, Size scrollViewSize)
    {
        this.contents = contents;
        this.objects = new GameObject[contents.Count];
        this.scroller = scroller;
        this.scrollerCollider = collider;
        this.scrollViewSize = scrollViewSize;
    }

    void Start()
    {
        UpdateContents();
    }

    void Update()
    {
        CheckAndUpdateContents();
    }

    /// <summary>
    /// Update the content as necessary.
    /// </summary>
    void CheckAndUpdateContents()
    {
        if (Math.Abs(lastCheckedLocalY - scroller.Inner.transform.localPosition.y) > 0.45f) UpdateContents();
    }

    /// <summary>
    /// Update content. Remove content that is out of range and display content that is in range.
    /// </summary>
    void UpdateContents()
    {
        float hSum = 0f;

        //Top of display range
        float currentDiffUpper = scroller.Inner.transform.localPosition.y - scroller.ContentYBounds.min;
        //bottom of display range
        float currentDiffLower = currentDiffUpper + scrollViewSize.Height;
        //Extend the top and bottom edges by 0.5
        currentDiffUpper -= 0.5f;
        currentDiffLower += 0.5f;

        lastCheckedLocalY = scroller.Inner.transform.localPosition.y;

        for (int i = 0; i < contents.Count; i++)
        {
            float myUpper = hSum;
            hSum += contents[i].Height;
            float myLower = hSum;
            
            bool show = myLower > currentDiffUpper && myUpper < currentDiffLower;

            if (objects[i] != show)
            {
                if (show)
                {
                    objects[i] = contents[i].Widget?.Invoke().Instantiate(new Anchor(new(
                        contents[i].Alignment switch
                        {
                            GUIAlignment.Left => 0f,
                            GUIAlignment.Right => 1f,
                            _ => 0.5f
                        }, 0.5f), new(
                        contents[i].Alignment switch
                        {
                            GUIAlignment.Left => -0.5f * scrollViewSize.Width,
                            GUIAlignment.Right => 0.5f * scrollViewSize.Width,
                            _ => 0f
                        }, scrollViewSize.Height * 0.5f - (myUpper + myLower) * 0.5f 
                        )), new Size(scrollViewSize.Width, contents[i].Height), out _)!;
                    if (objects[i])
                    {
                        objects[i].transform.SetParent(scroller.Inner, false);
                        foreach (var button in objects[i].GetComponentsInChildren<PassiveButton>()) button.ClickMask = scrollerCollider;
                    }
                }
                else
                {
                    GameObject.Destroy(objects[i]);
                    objects[i] = null!;
                }
            }
        }
    }
}

public class GUIScrollDynamicView : AbstractGUIWidget
{

    public string? ScrollerTag { get; init; } = null;
    public UnityEngine.Vector2 Size { get; init; }
    public bool WithMask { get; init; } = true;
    public IReadOnlyList<GUIScrollDynamicInnerContent> widgets { get; init; }
    public GUIScrollDynamicView(InnerContext.Media.GUIAlignment alignment, UnityEngine.Vector2 size, IReadOnlyList<GUIScrollDynamicInnerContent> widgets) : base(alignment)
    {
        this.Size = size;
        this.widgets = widgets;
    }



    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        var view = UnityHelper.CreateObject("ScrollView", null, new UnityEngine.Vector3(0f, 0f, 0f), LayerExpansion.GetUILayer());
        var inner = UnityHelper.CreateObject("Inner", view.transform, new UnityEngine.Vector3(-0.2f, 0f, -0.1f));
        var innerSize = Size - new UnityEngine.Vector2(0.4f, 0f);

        if (WithMask)
        {
            view.AddComponent<SortingGroup>();
            var mask = UnityHelper.CreateObject<SpriteMask>("Mask", view.transform, new UnityEngine.Vector3(-0.2f, 0, 0));
            mask.sprite = VanillaAsset.FullScreenSprite;
            mask.transform.localScale = innerSize;
        }

        var scroller = VanillaAsset.GenerateScroller(Size, view.transform, new UnityEngine.Vector2(Size.x / 2 - 0.15f, 0f), inner.transform, new FloatRange(0, Size.y), Size.y);
        var hitBox = scroller.GetComponent<Collider2D>();

        //Generate contents from here
        var innerHeightSum = widgets.Sum(w => w.Height);
        scroller.SetBounds(new FloatRange(0, Math.Max(0f, innerHeightSum - Size.y)), null);
        scroller.Inner.gameObject.AddComponent<NoSGUIScrollDynamicViewer>().SetUp(widgets, scroller, hitBox, new(innerSize));
        //Generate the contents so far


        if (ScrollerTag != null)
            scroller.Inner.transform.localPosition = scroller.Inner.transform.localPosition +
                new UnityEngine.Vector3(0f, Mathn.Clamp(GUIScrollView.TryGetDistHistory(ScrollerTag) + scroller.ContentYBounds.min, scroller.ContentYBounds.min, scroller.ContentYBounds.max), 0f);

        if (ScrollerTag != null)
            scroller.Inner.gameObject.AddComponent<ScriptBehaviour>().UpdateHandler += () => { GUIScrollView.UpdateDistHistory(ScrollerTag, scroller.Inner.transform.localPosition.y - scroller.ContentYBounds.min); };

        actualSize = new(Size.x + 0.15f, Size.y + 0.08f);
        scroller.UpdateScrollBars();

        return view;
    }
}

