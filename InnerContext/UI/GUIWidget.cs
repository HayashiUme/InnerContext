using GUI = InnerContext.Media.GUI;
using Color = InnerContext.Compat.Color;
// Derived from Nebula-Public / NebulaPluginNova and NebulaAPI. GPL-3.0-only.
// InnerContext adaptation: isolated UI runtime; see PORTING.md for provenance and boundaries.

using InnerContext.Runtime;
using InnerContext.UI;


using InnerContext.Compat;

using InnerContext.Compat;
using InnerContext.Media;
using InnerContext.Text;

namespace InnerContext.UI;

public abstract class AbstractGUIWidget : InnerContext.Media.GUIWidget
{
    internal override GUIAlignment Alignment => alignment;
    private GUIAlignment alignment;
    internal override GameObject? Instantiate(Anchor anchor, Size size, out Size actualSize)
    {
        var obj = Instantiate(size, out actualSize);

        if (obj != null)
        {
            UnityEngine.Vector3 localPos = anchor.anchoredPosition.ToUnityVector() -
                new UnityEngine.Vector3(
                    actualSize.Width * (anchor.pivot.x - 0.5f),
                    actualSize.Height * (anchor.pivot.y - 0.5f),
                    0f);

            obj.transform.localPosition = localPos;
        }

        return obj;
    }

    public AbstractGUIWidget(GUIAlignment alignment)
    {
        this.alignment = alignment;
    }

    protected static float CalcWidth(GUIAlignment alignment, float myWidth, float maxWidth)
    {
        return Calc(alignment, myWidth, maxWidth, GUIAlignment.Left, GUIAlignment.Right);
    }

    protected static float CalcHeight(GUIAlignment alignment, float myHeight, float maxHeight)
    {
        return Calc(alignment, myHeight, maxHeight, GUIAlignment.Bottom, GUIAlignment.Top);
    }

    private static float Calc(GUIAlignment alignment, float myParam, float maxParam, GUIAlignment lower, GUIAlignment higher)
    {
        if ((int)(alignment & lower) != 0)
            return (myParam - maxParam) * 0.5f;
        if ((int)(alignment & higher) != 0)
            return (maxParam - myParam) * 0.5f;
        return 0f;
    }
}

public class LogicGUIWidget : InnerContext.Media.GUIWidget
{
    private InnerContext.Media.GUIWidget innerWidget;
    private Action<GameObject, Size> logic;
    public LogicGUIWidget(InnerContext.Media.GUIWidget innerWidget, Action<GameObject, Size> logic)
    {
        this.innerWidget = innerWidget;
        this.logic = logic;
    }

    internal override GUIAlignment Alignment => innerWidget.Alignment;
    internal override Image? BackImage { get => innerWidget.BackImage; set => innerWidget.BackImage = value; } 
    internal override bool GrayoutedBackImage { get => innerWidget.GrayoutedBackImage; set => innerWidget.GrayoutedBackImage = value; }
    
    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        var obj = innerWidget.Instantiate(size, out actualSize);
        logic.Invoke(obj, actualSize);
        return obj;
    }

    internal override GameObject? Instantiate(Anchor anchor, Size size, out Size actualSize)
    {
        var obj = innerWidget.Instantiate(anchor, size, out actualSize);
        logic.Invoke(obj, actualSize);
        return obj;
    }

    public override bool PostponesConsideringSize { get => innerWidget.PostponesConsideringSize; set => innerWidget.PostponesConsideringSize = value; }
}

public abstract class WidgetsHolder : AbstractGUIWidget
{
    protected IEnumerable<InnerContext.Media.GUIWidget> widgets;

    public WidgetsHolder(GUIAlignment alignment, IEnumerable<InnerContext.Media.GUIWidget?> widgets) : base(alignment)
    {
        this.widgets = widgets.Where(w => w != null)!;
    }
}

public class VerticalWidgetsHolder : WidgetsHolder {

    public VerticalWidgetsHolder(GUIAlignment alignment, IEnumerable<InnerContext.Media.GUIWidget?> widgets) : base(alignment, widgets) { }
    public VerticalWidgetsHolder(GUIAlignment alignment, params InnerContext.Media.GUIWidget?[] widgets) : base(alignment, widgets) { }
    public float? FixedWidth { get; init; } = null;
    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        var results = widgets.Select(c => (c.Instantiate(size, out var acSize), acSize, c)).ToArray();
        (float maxWidth, float sumHeight, float? temp) = results.Aggregate((0f, 0f, (float?)null), (r, current) =>
        {
            float maxWidth = Mathn.Max(r.Item1, current.acSize.Width);
            float height = r.Item2;
            float? tempHeight = r.Item3;
            if (current.c.PostponesConsideringSize)
            {
                tempHeight = Mathn.Max(tempHeight ?? current.acSize.Height, current.acSize.Height);
            }
            else
            {
                height += Mathn.Max(current.acSize.Height, tempHeight ?? current.acSize.Height);
                tempHeight = 0f;
            }
            return (maxWidth, height, tempHeight);
        });
        if (FixedWidth != null) maxWidth = FixedWidth.Value;

        GameObject myObj = UnityHelper.CreateObject("WidgetsHolder", null, UnityEngine.Vector3.zero);


        float height = sumHeight * 0.5f;
        float? maxHeight = null;
        foreach (var r in results)
        {
            if (r.Item1 != null)
            {
                r.Item1.transform.SetParent(myObj.transform);
                r.Item1.transform.localPosition = new UnityEngine.Vector3(CalcWidth(r.c.Alignment, r.acSize.Width, maxWidth), height - r.acSize.Height * 0.5f, 0f);
            }

            if (r.c.PostponesConsideringSize)
            {
                maxHeight = Mathn.Max(maxHeight ?? r.acSize.Height, r.acSize.Height);
            }
            else
            {
                height -= Mathn.Max(maxHeight ?? r.acSize.Height, r.acSize.Height);
                maxHeight = null;
            }
        }

        actualSize = new(maxWidth, sumHeight);
        return myObj;
    }
}

public class HorizontalWidgetsHolder : WidgetsHolder
{

    public HorizontalWidgetsHolder(GUIAlignment alignment, IEnumerable<InnerContext.Media.GUIWidget?> widgets) : base(alignment, widgets) { }
    public HorizontalWidgetsHolder(GUIAlignment alignment, params InnerContext.Media.GUIWidget?[] widgets) : base(alignment, widgets) { }
    public float? FixedHeight { get; init; } = null;

    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        var results = widgets.Select(c => (c.Instantiate(size, out var acSize), acSize, c)).ToArray();
        (float sumWidth, float maxHeight, float? temp) = results.Aggregate((0f, 0f, (float?)null), (r, current) => {
            var maxHeight = Math.Max(r.Item2, current.acSize.Height);
            var width = r.Item1;
            var tempWidth = r.Item3;
            if(current.c.PostponesConsideringSize)
            {
                tempWidth = Mathn.Max(tempWidth ?? current.acSize.Width, current.acSize.Width);
            }
            else
            {
                width += Mathn.Max(current.acSize.Width, tempWidth ?? current.acSize.Width);
                tempWidth = 0f;
            }
            return (width, maxHeight, tempWidth);
        });
        if (FixedHeight != null) maxHeight = FixedHeight.Value;

        GameObject myObj = UnityHelper.CreateObject("WidgetsHolder", null, UnityEngine.Vector3.zero);


        float width = -sumWidth * 0.5f;
        float? maxWidth = null;
        foreach (var r in results)
        {
            if (r.Item1 != null)
            {
                r.Item1.transform.SetParent(myObj.transform);
                r.Item1.transform.localPosition = new UnityEngine.Vector3(width + r.acSize.Width * 0.5f, CalcHeight(r.c.Alignment, r.acSize.Height, maxHeight), 0f);
            }

            if (r.c.PostponesConsideringSize)
            {
                maxWidth = Mathn.Max(maxWidth ?? r.acSize.Width, r.acSize.Width);
            }
            else
            {
                width += Mathn.Max(maxWidth ?? r.acSize.Width, r.acSize.Width);
                maxWidth = null;
            }
        }

        actualSize = new(sumWidth, maxHeight);
        return myObj;
    }
}

public class GUIEmptyWidget : AbstractGUIWidget
{
    static public GUIEmptyWidget Default = new();

    public GUIEmptyWidget(GUIAlignment alignment = GUIAlignment.Left) : base(alignment)
    {
    }

    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        actualSize = new(0f,0f);
        return null;
    }
}


public class NoSGUIMargin : AbstractGUIWidget
{
    protected VVector2 margin;

    public NoSGUIMargin(GUIAlignment alignment, VVector2 margin) : base(alignment)
    {
        this.margin = margin;
    }

    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        actualSize = new(margin);
        return null;
    }
}

public class NoSGameObjectGUIWrapper : AbstractGUIWidget
{
    private Func<(GameObject gameObject, Size size)> generator;

    public NoSGameObjectGUIWrapper(GUIAlignment alignment, Func<(GameObject gameObject, Size size)> generator) : base(alignment)
    {
        this.generator = generator;
    }

    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        var generated = generator.Invoke();
        actualSize = generated.size;
        return generated.gameObject;
    }

    public NoSGameObjectGUIWrapper(GUIAlignment alignment, IMetaParallelPlacableOld widget) : base(alignment)
    {
        this.generator = () =>
        {
            var holder = UnityHelper.CreateObject("Holder", null, UnityEngine.Vector3.zero, LayerExpansion.GetUILayer());
            var height = widget.Generate(holder, VVector2.Zero, out var width);
            return (holder, new(width * 2f, height));
        };
    }
}

public class GUISizeFixer : AbstractGUIWidget
{
    private Size size;
    private InnerContext.Media.GUIWidget inner;
    public GUISizeFixer(InnerContext.Media.GUIWidget inner, Size size) : base(inner.Alignment)
    {
        this.size = size;
        this.inner = inner;
    }

    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        actualSize = this.size;
        return inner.Instantiate(size, out _);
    }
}

public class LazyGUIWidget : AbstractGUIWidget
{
    private GUIWidgetSupplier supprier;
    private InnerContext.Media.GUIWidget? evaluated = null;
    private bool run = false;

    internal override GameObject? Instantiate(Size size, out Size actualSize)
    {
        if (!run)
        {
            evaluated = supprier.Invoke();
            run = true;
        }
        if(evaluated != null)
            return evaluated.Instantiate(size, out actualSize);
        else
        {
            actualSize = new(0f, 0f);
            return null;
        }
    }

    public LazyGUIWidget(GUIAlignment alignment, GUIWidgetSupplier supplier) : base(alignment)
    {
        this.supprier = supplier;
    }
}

public class NebulaGUIWidgetEngine : InnerContext.Media.GUI
{
    public static NebulaGUIWidgetEngine Instance { get; private set; } = new();
    public static InnerContext.Media.GUI API => Instance;

    private Dictionary<AttributeParams, InnerContext.Text.TextAttribute> allAttr = new();
    private Dictionary<AttributeAsset, InnerContext.Text.TextAttribute> allAttrAsset = new();
    public InnerContext.Media.GUIWidget EmptyWidget => GUIEmptyWidget.Default;
    public InnerContext.Text.TextAttribute GetAttribute(AttributeParams attribute)
    {
        if (allAttr.TryGetValue(attribute, out var attr))
        {
            return attr;
        }
        else
        {
            var isFlexible = attribute.HasFlag((AttributeParams)AttributeTemplateFlag.IsFlexible);
            var newAttr = GenerateAttribute(attribute, new InnerContext.Compat.Color(255, 255, 255), new FontSize(2.2f, 1.2f, 2.5f), new Size(isFlexible ? 10f : 3f, isFlexible ? 10f : 0.5f));
            allAttr[attribute] = newAttr;
            return newAttr;
        }
    }

    public InnerContext.Text.TextAttribute GetAttribute(AttributeAsset attribute)
    {
        if (!allAttrAsset.TryGetValue(attribute, out var attr))
        {
            allAttrAsset[attribute] = attribute switch
            {
                AttributeAsset.OblongHeader => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.Oblong), InnerContext.Text.FontStyle.Normal, new(5.2f, false), new(0.45f, 3f), new(255, 255, 255), true),
                AttributeAsset.StandardMediumMasked => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.Gothic), InnerContext.Text.FontStyle.Bold, new(1.6f, 0.8f, 1.6f), new(1.45f, 0.3f), new(255, 255, 255), false),
                AttributeAsset.StandardLargeWideMasked => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.7f, 1f, 1.7f), new(2.9f, 0.45f), new(255, 255, 255), false),
                AttributeAsset.CenteredBold => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.Gothic), InnerContext.Text.FontStyle.Bold, new(1.9f, 1f, 1.9f), new(8f, 8f), new(255, 255, 255), true),
                AttributeAsset.CenteredBoldFixed => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.Gothic), InnerContext.Text.FontStyle.Bold, new(1.9f, 1f, 1.9f), new(1.1f, 0.32f), new(255, 255, 255), false),
                AttributeAsset.LeftBoldFixed => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.Gothic), InnerContext.Text.FontStyle.Bold, new(1.9f, 1f, 1.9f), new(1.1f, 0.32f), new(255, 255, 255), false),

                AttributeAsset.OverlayTitle => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBaredBoldLeft)) { FontSize = new(1.8f) },
                AttributeAsset.OverlayContent => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBaredLeft)) { FontSize = new(1.5f, 1.1f, 1.5f), Size = new(5f, 6f) },
                AttributeAsset.OverlayBold => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBaredLeft)) { FontSize = new(1.5f, 1.1f, 1.5f), Size = new(5f, 6f), Style = InnerContext.Text.FontStyle.Bold },

                AttributeAsset.DocumentStandard => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardLeft)) { FontSize = new(1.2f, 0.6f, 1.2f), Size = new(7f, 6f) },
                AttributeAsset.DocumentBold => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBoldLeft)) { FontSize = new(1.2f, 0.6f, 1.2f), Size = new(5f, 6f) },
                AttributeAsset.DocumentTitle => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBoldLeft)) { FontSize = new(2.2f, 0.6f, 2.2f), Size = new(5f, 6f) },
                AttributeAsset.DocumentSubtitle1 => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBoldLeft)) { FontSize = new(1.9f, 0.6f, 1.9f), Size = new(5f, 6f) },
                AttributeAsset.DocumentSubtitle2 => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBoldLeft)) { FontSize = new(1.6f, 0.6f, 1.6f), Size = new(5f, 6f) },
                
                AttributeAsset.DeviceButton => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.9f, 1f, 1.9f), new(2.85f, 0.28f), new(255, 255, 255), false),
                
                AttributeAsset.OptionsTitle => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(4f, 0.4f), new(255, 255, 255), false),
                AttributeAsset.OptionsTitleHalf => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(1.8f, 0.4f), new(255, 255, 255), false),
                AttributeAsset.OptionsTitleShortest => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(1f, 0.4f), new(255, 255, 255), false),
                AttributeAsset.OptionsValue => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(1.1f, 0.4f), new(255, 255, 255), false),
                AttributeAsset.OptionsValueShorter => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(0.7f, 0.4f), new(255, 255, 255), false),
                AttributeAsset.OptionsButton => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(0.32f, 0.22f), new(255, 255, 255), false),
                AttributeAsset.OptionsButtonLonger => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(1.8f, 0.22f), new(255, 255, 255), false),
                AttributeAsset.OptionsButtonMedium => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(0.9f, 0.22f), new(255, 255, 255), false),
                AttributeAsset.OptionsFlexible => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(6f, 0.22f), new(255, 255, 255), true),
                AttributeAsset.OptionsGroupTitle => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Normal, new(1.5f, 1f, 1.6f), new(6f, 0.22f), new(255, 255, 255), true, 0f),
                AttributeAsset.OptionsDetailInSelectionWindow => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.Gothic), InnerContext.Text.FontStyle.Normal, new(1.5f, 1f, 1.6f), new(6f, 0.55f), new(255, 255, 255), false),

                AttributeAsset.MarketplaceTitle => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(2.6f, 1f, 2f), new(3.8f, 0.4f), new(255, 255, 255), false),
                AttributeAsset.MarketplaceDeveloper => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Normal, new(1.4f, 1f, 1.4f), new(2f, 0.32f), new(255, 255, 255), false),
                AttributeAsset.MarketplaceBlurb => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Normal, new(1.4f, 1f, 1.4f), new(6f, 0.3f), new(255, 255, 255), false),
                AttributeAsset.MarketplacePublishButton => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBold)) { FontSize = new(2.2f, 0.6f, 2.2f), Size = new(0.95f, 0.17f) },
                AttributeAsset.MarketplaceCategoryButton => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBoldNonFlexible)) { FontSize = new(1.5f, 0.6f, 1.5f), Size = new(0.95f, 0.32f) },
                AttributeAsset.MarketplaceTabButton => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBoldNonFlexible)) { FontSize = new(1.5f, 0.6f, 1.5f), Size = new(1.3f, 0.35f) },
                AttributeAsset.MarketplaceTabNonMaskedButton => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBaredBoldNonFlexible)) { FontSize = new(1.5f, 0.6f, 1.5f), Size = new(1.3f, 0.35f) },

                AttributeAsset.MeetingTitle => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBaredBoldLeft)) { FontSize = new(1.8f,0.6f,1.8f), Size = new(2f,0.5f) },
                AttributeAsset.VersionShower => new TextAttribute(InnerContext.Text.TextAlignment.Left, GetFont(FontAsset.Barlow), InnerContext.Text.FontStyle.Normal, new(1.28f, false), new(1f, 0.4f), new(255, 255, 255), true),
                AttributeAsset.MetaRoleButton => new TextAttribute(InnerContext.Text.TextAlignment.Center, GetFont(FontAsset.GothicMasked), InnerContext.Text.FontStyle.Bold, new(1.8f, 1f, 2f), new(1.4f, 0.26f), new(255, 255, 255), false),
                
                AttributeAsset.SmallWideButton=> new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBaredBoldLeft)) { FontSize = new(1f, 0.4f, 1f), Size = new(0.85f, 0.18f) },
                AttributeAsset.SmallWideButtonMasked => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBoldLeft)) { FontSize = new(1f, 0.4f, 1f), Size = new(0.85f, 0.18f) },
                AttributeAsset.SmallArrowButton => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBaredBoldLeft)) { FontSize = new(1f, 0.4f, 1f), Size = new(0.22f, 0.18f) },
                AttributeAsset.SmallArrowButtonMasked => new TextAttribute(NebulaGUIWidgetEngine.Instance.GetAttribute(AttributeParams.StandardBoldLeft)) { FontSize = new(1f, 0.4f, 1f), Size = new(0.22f, 0.18f) },
                _ => null!
            };
        }
        
        return allAttrAsset[attribute];
    }

    public InnerContext.Text.TextAttribute GenerateAttribute(AttributeParams attribute, InnerContext.Compat.Color color, FontSize fontSize, Size size)
    {
        InnerContext.Text.TextAlignment alignment =
            (((AttributeTemplateFlag)(int)attribute) & AttributeTemplateFlag.AlignmentMask) switch
            {
                AttributeTemplateFlag.AlignmentLeft => InnerContext.Text.TextAlignment.Left,
                AttributeTemplateFlag.AlignmentRight => InnerContext.Text.TextAlignment.Right,
                _ => InnerContext.Text.TextAlignment.Center
            };
        InnerContext.Text.Font font = GetFont(
            (((AttributeTemplateFlag)(int)attribute) & (AttributeTemplateFlag.FontMask | AttributeTemplateFlag.MaterialMask)) switch
            {
                AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.MaterialBared => FontAsset.Gothic,
                AttributeTemplateFlag.FontStandard => FontAsset.GothicMasked,
                AttributeTemplateFlag.FontOblong | AttributeTemplateFlag.MaterialBared => FontAsset.Oblong,
                AttributeTemplateFlag.FontOblong => FontAsset.OblongMasked,
                AttributeTemplateFlag.FontBarlow | AttributeTemplateFlag.MaterialBared => FontAsset.Barlow,
                AttributeTemplateFlag.FontBarlow => FontAsset.Barlow,
                _ => FontAsset.GothicMasked,
            }
            );

        InnerContext.Text.FontStyle style = 0;
        if (((AttributeTemplateFlag)attribute & AttributeTemplateFlag.StyleBold) != 0) style |= InnerContext.Text.FontStyle.Bold;

        bool isFlexible = ((AttributeTemplateFlag)attribute & AttributeTemplateFlag.IsFlexible) != 0;
        return new InnerContext.Text.TextAttribute(alignment, font, style, fontSize, size, color, isFlexible);
    }

    public InnerContext.Text.Font GetFont(FontAsset font)
    {
        return font switch
        {
            FontAsset.Prespawn => new StaticFont(null, VanillaAsset.PreSpawnFont, false),
            FontAsset.Barlow => new StaticFont(null, VanillaAsset.VersionFont, false),
            FontAsset.Gothic => new DynamicFont(() => null, () => VanillaAsset.StandardTextPrefab.font, false),
            FontAsset.GothicMasked => new DynamicFont(() => VanillaAsset.StandardMaskedFontMaterial, () => VanillaAsset.StandardTextPrefab.font, true),
            FontAsset.Oblong => new StaticFont(null, VanillaAsset.BrookFont, false),
            FontAsset.OblongMasked => new StaticFont(VanillaAsset.OblongMaskedFontMaterial, VanillaAsset.BrookFont, true),
            _ => new DynamicFont(() => null, () => VanillaAsset.StandardTextPrefab.font, false),
        };
    }

    public InnerContext.Media.GUIWidget Arrange(GUIAlignment alignment, IEnumerable<InnerContext.Media.GUIWidget?> inner, int perLine)
    {
        List<InnerContext.Media.GUIWidget> widgets = new();
        List<InnerContext.Media.GUIWidget> horizontalWidgets = new();
        foreach(var widget in inner)
        {
            if (widget == null) continue;

            horizontalWidgets.Add(widget);
            if (horizontalWidgets.Count == perLine)
            {
                widgets.Add(HorizontalHolder(alignment, horizontalWidgets.ToArray()));
                horizontalWidgets.Clear();
            }
        }
        if(horizontalWidgets.Count > 0) widgets.Add(HorizontalHolder(alignment, horizontalWidgets));

        return VerticalHolder(alignment, widgets);
    }

    public InnerContext.Media.GUIWidget HorizontalHolder(GUIAlignment alignment, IEnumerable<InnerContext.Media.GUIWidget?> inner, float? fixedHeight = null) => new HorizontalWidgetsHolder(alignment, inner) { FixedHeight = fixedHeight };

    public InnerContext.Media.GUIWidget VerticalHolder(GUIAlignment alignment, IEnumerable<InnerContext.Media.GUIWidget?> inner, float? fixedWidth = null) => new VerticalWidgetsHolder(alignment, inner) { FixedWidth = fixedWidth };

    public InnerContext.Media.GUIWidget Image(GUIAlignment alignment, Image image, FuzzySize size, GUIClickableAction? onClick = null, GUIWidgetSupplier? overlay = null, bool isMasked = true) => new NoSGUIImage(alignment, image, size, null, onClick, overlay) { IsMasked = isMasked };

    public InnerContext.Media.GUIWidget ScrollView(GUIAlignment alignment, Size size, string? scrollerTag, InnerContext.Media.GUIWidget? inner, out Artifact<GUIScreen> artifact) {
        var result = new GUIScrollView(alignment, size.ToUnityVector(), inner) { ScrollerTag = scrollerTag, WithMask = true };
        artifact = result.Artifact;
        return result;
    }

    public InnerContext.Media.GUIWidget Button(GUIAlignment alignment, InnerContext.Text.TextAttribute attribute, TextComponent text, GUIClickableAction onClick, GUIClickableAction? onMouseOver = null, GUIClickableAction? onMouseOut = null, GUIClickableAction? onRightClick = null, InnerContext.Compat.Color? color = null, InnerContext.Compat.Color? selectedColor = null, float? margin = null)
        => new GUIButton(alignment, attribute, text) { OnClick = onClick, OnMouseOver = onMouseOver, OnMouseOut = onMouseOut, OnRightClick = onRightClick, Color = color, SelectedColor = selectedColor, TextMargin = margin ?? 0.26f };

    public InnerContext.Media.GUIWidget ModernButton(GUIAlignment alignment, InnerContext.Text.TextAttribute attribute, TextComponent text, GUIClickableAction onClick, GUIClickableAction? onMouseOver = null, GUIClickableAction? onMouseOut = null, GUIClickableAction? onRightClick = null, InnerContext.Compat.Color? color = null, InnerContext.Compat.Color? selectedColor = null, float? margin = null, bool withCheckMark = false, bool selectedDefault = false) 
        => new GUIModernButton(alignment, attribute, text) { OnClick = onClick, OnMouseOver = onMouseOver, OnMouseOut = onMouseOut, OnRightClick = onRightClick, TextMargin = margin ?? 0.26f, WithCheckMark = withCheckMark, SelectedDefault = selectedDefault };

    public InnerContext.Media.GUIWidget SpinButton(GUIAlignment alignment, Action<bool> onClick) => new GUISpinButton(alignment, onClick);

    public InnerContext.Media.GUIWidget LocalizedText(GUIAlignment alignment, InnerContext.Text.TextAttribute attribute, string translationKey) => new NoSGUIText(alignment, attribute, new TranslateTextComponent(translationKey));
    
    public InnerContext.Media.GUIWidget RawText(GUIAlignment alignment, InnerContext.Text.TextAttribute attribute, string rawText) => new NoSGUIText(alignment, attribute, new RawTextComponent(rawText));
    
    public InnerContext.Media.GUIWidget Text(GUIAlignment alignment, InnerContext.Text.TextAttribute attribute, TextComponent text) => new NoSGUIText(alignment, attribute, text);
    public InnerContext.Media.GUIWidget RealtimeText(GUIAlignment alignment, InnerContext.Text.TextAttribute attribute, Func<string> textSupplier, int length) => new NoSGUIText(alignment, attribute, new RawTextComponent(new string('O', length))) { 
        PostBuilder = text =>
        {
            text.gameObject.AddComponent<ScriptBehaviour>().UpdateHandler += () => text.text = textSupplier.Invoke();
            text.text = textSupplier.Invoke();
            text.ForceMeshUpdate();
        }
    };
    


    public InnerContext.Media.GUIWidget Margin(FuzzySize margin) => new NoSGUIMargin(GUIAlignment.Center, new(margin.Width ?? 0f, margin.Height ?? 0f));

    public TextComponent TextComponent(InnerContext.Compat.Color color, string transrationKey) => new ColorTextComponent(color, new TranslateTextComponent(transrationKey)); 
    public TextComponent RawTextComponent(string rawText) => new RawTextComponent(rawText);
    public TextComponent LocalizedTextComponent(string translationKey) => new TranslateTextComponent(translationKey);
    public TextComponent ColorTextComponent(InnerContext.Compat.Color color, TextComponent component) => new ColorTextComponent(color, component);
    public TextComponent SizedTextComponent(float size, TextComponent component) => new SizedTextComponent((int)(size * 100f), component);
    public TextComponent BoldTextComponent(TextComponent component) => new LazyTextComponent(() => component.GetString().Bold());
    public TextComponent ItalicTextComponent(TextComponent component) => new LazyTextComponent(()=> component.GetString().Italic());
    public TextComponent FunctionalTextComponent(Func<string> supplier) => new LazyTextComponent(supplier);
    public TextComponent FunctionalTextComponent(Func<string> supplier, string textForCompare) => new LazyTextComponent(supplier, textForCompare);
    public InnerContext.Media.GUIWidget Masked(InnerContext.Media.GUIWidget inner) => new GUIMasking(inner);
    public InnerContext.Media.GUIWidget ButtonGrouped(InnerContext.Media.GUIWidget inner) => new GUIButtonGroup(inner);
    public InnerContext.Media.GUIWidget Logic(InnerContext.Media.GUIWidget inner, Action<GameObject, Size> logic) => new LogicGUIWidget(inner, logic);
    public InnerContext.Media.GUIWidget FixSize(InnerContext.Media.GUIWidget inner, Size size) => new GUISizeFixer(inner, size);
    public void MarkAsCenter(GameObject obj, Size size) => ScrollViewInitializer.Adjust(obj, size);

    public void ShowStickerOverlay(InnerContext.Media.GUIWidget widget, float duration, InnerContext.Compat.Vector2 position) => UIRuntime.Instance.ShowSticker(widget, duration, position);
    public void ShowStickerOverlay(InnerContext.Media.GUIWidget widget, InnerContext.Compat.Vector2 position, Func<bool> dead, Func<bool> predicate) => UIRuntime.Instance.ShowSticker(widget, position, dead, predicate);
    public void ShowOverlay(InnerContext.Media.GUIWidget widget, GUIClickable? clickable = null) => UIRuntime.Instance?.SetHelpWidget(clickable?.uiElement, widget);

    public void HideOverlay() => UIRuntime.Instance.HideHelpWidget();

    public void HideOverlayIf(GUIClickable? clickable) => UIRuntime.Instance.HideHelpWidgetIf(clickable?.uiElement);

    
    public void MoveGUIContent(GUIAlignment alignment, GameObject content, Size contentSize, Size screenSize, float? z = null)
    {
        float x = 0f;
        float y = 0f;
        if (screenSize.Width > contentSize.Width)
        {
            var diff = (screenSize.Width - contentSize.Width) * 0.5f;
            if (alignment.HasFlag(GUIAlignment.Left)) x -= diff;
            if (alignment.HasFlag(GUIAlignment.Right)) x += diff;
        }
        if (screenSize.Height > contentSize.Height)
        {
            var diff = (screenSize.Height - contentSize.Height) * 0.5f;
            if (alignment.HasFlag(GUIAlignment.Bottom)) y -= diff;
            if (alignment.HasFlag(GUIAlignment.Top)) y += diff;
        }
        z ??= content.transform.localPosition.z;
        content.transform.localPosition = new(x, y, z.Value);
    }
}

public class GUIScreenImpl : GUIScreen
{
    GameObject myScreen;
    Anchor myAnchor;
    Size screenSize;

    public GUIScreenImpl(Anchor anchor,Size screenSize, Transform? parent, UnityEngine.Vector3 localPos)
    {
        this.myAnchor = anchor;
        this.screenSize = screenSize;
        this.myScreen = UnityHelper.CreateObject("Screen", parent, localPos, LayerExpansion.GetUILayer());
    }

    public void SetWidget(InnerContext.Media.GUIWidget? widget, out Size actualSize)
    {
        if (!myScreen)
        {
            actualSize = new(0f, 0f);
            return;
        }

        myScreen.ForEachChild((Il2CppSystem.Action<GameObject>)(obj => GameObject.Destroy(obj)));

        if (widget != null)
        {
            var obj = widget.Instantiate(myAnchor, screenSize, out actualSize);
            if (obj != null) obj.transform.SetParent(myScreen.transform, false);
        }
        else
        {
            actualSize = new(0f, 0f);
        }
    }
}
