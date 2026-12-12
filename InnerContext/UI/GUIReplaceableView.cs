using Color = UnityEngine.Color;
using GUI = InnerContext.Media.GUI;
// Derived from Nebula-Public / NebulaPluginNova and NebulaAPI. GPL-3.0-only.
// InnerContext adaptation: isolated UI runtime; see PORTING.md for provenance and boundaries.
using InnerContext.Compat;
using InnerContext.Media;

namespace InnerContext.UI;

/// <summary>
/// An area whose size is fixed and whose contents can be replaced later.
/// Use this when you want to update only a part of the screen without recreating the entire screen.
/// </summary>
public class GUIReplaceableView : AbstractGUIWidget
{
    public InnerContext.Compat.Vector2 Size { get; init; }
    public GUIWidgetSupplier? Inner { get; init; } = null;

    /// <summary>generated area. Before creation or after destruction, the screen will be null or invalid.</summary>
    public GUIScreen? Screen { get; private set; } = null;

    public GUIReplaceableView(GUIAlignment alignment, InnerContext.Compat.Vector2 size, GUIWidgetSupplier? inner = null) : base(alignment)
    {
        Size = size;
        Inner = inner;
    }

    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        var view = UnityHelper.CreateObject("ReplaceableView", null, UnityEngine.Vector3.zero, LayerExpansion.GetUILayer());
        //Place the contents in the center of the area
        var screen = new GUIScreenImpl(Anchor.At(new(0.5f, 0.5f)), new(Size), view.transform, UnityEngine.Vector3.zero);
        Screen = screen;
        if (Inner != null) screen.SetWidget(Inner.Invoke(), out _);

        actualSize = new(Size);
        return view;
    }

    /// <summary>Replace the contents. Does nothing before generation.</summary>
    public void SetWidget(InnerContext.Media.GUIWidget? widget) => Screen?.SetWidget(widget, out _);
}

