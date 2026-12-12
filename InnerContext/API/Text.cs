using Color = InnerContext.Compat.Color;
// Derived from Nebula-Public / NebulaPluginNova and NebulaAPI. GPL-3.0-only.
// InnerContext adaptation: isolated UI runtime; see PORTING.md for provenance and boundaries.
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using InnerContext.Compat;

namespace InnerContext.Text;

public enum FontAsset
{
    Gothic,
    GothicMasked,
    Oblong,
    OblongMasked,
    Prespawn,
    Barlow
}

public enum TextAlignment
{
    Left = TMPro.TextAlignmentOptions.Left,
    Right = TMPro.TextAlignmentOptions.Right,
    Center = TMPro.TextAlignmentOptions.Center,
    TopLeft = TMPro.TextAlignmentOptions.TopLeft,
    TopRight = TMPro.TextAlignmentOptions.TopRight,
    Top = TMPro.TextAlignmentOptions.Top,
    BottomLeft = TMPro.TextAlignmentOptions.BottomLeft,
    BottomRight = TMPro.TextAlignmentOptions.BottomRight,
    Bottom = TMPro.TextAlignmentOptions.Bottom,
}

[Flags]
internal enum AttributeTemplateFlag
{
    FontMask = 0b1111,
    FontStandard = 0b0001,
    FontOblong = 0b0010,
    FontBarlow = 0b0011,

    AlignmentMask = 0b11 << 4,
    AlignmentLeft = 0b01 << 4,
    AlignmentCenter = 0b10 << 4,
    AlignmentRight = 0b11 << 4,

    MaterialMask = 0b1 << 6,
    MaterialNormal = 0b0 << 6,
    MaterialBared = 0b1 << 6,
    
    StyleMask = 0b1 << 7,
    StyleBold = 0b1 << 7,

    OtherSetingMask = 0b1 << 8,
    IsFlexible = 0b1 << 8,
}

[Flags]
public enum AttributeParams
{
    StandardBared = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialBared | AttributeTemplateFlag.IsFlexible,
    StandardBaredBold = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialBared | AttributeTemplateFlag.IsFlexible | AttributeTemplateFlag.StyleBold, 
    StandardBaredLeft = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialBared | AttributeTemplateFlag.IsFlexible,
    StandardBaredBoldLeft = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialBared | AttributeTemplateFlag.IsFlexible | AttributeTemplateFlag.StyleBold,
    Standard = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialNormal | AttributeTemplateFlag.IsFlexible,
    StandardBold = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialNormal | AttributeTemplateFlag.IsFlexible | AttributeTemplateFlag.StyleBold,
    StandardLeft = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialNormal | AttributeTemplateFlag.IsFlexible,
    StandardBoldLeft = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialNormal | AttributeTemplateFlag.IsFlexible | AttributeTemplateFlag.StyleBold, 

    StandardBaredNonFlexible = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialBared,
    StandardBaredBoldNonFlexible = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialBared | AttributeTemplateFlag.StyleBold,
    StandardBaredLeftNonFlexible = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialBared,
    StandardBaredBoldLeftNonFlexible = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialBared | AttributeTemplateFlag.StyleBold,
    StandardNonFlexible = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialNormal,
    StandardBoldNonFlexible = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialNormal | AttributeTemplateFlag.StyleBold,
    StandardLeftNonFlexible = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialNormal,
    StandardBoldLeftNonFlexible = AttributeTemplateFlag.FontStandard | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialNormal | AttributeTemplateFlag.StyleBold,

    OblongBared = AttributeTemplateFlag.FontOblong | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialBared,
    OblongBaredLeft = AttributeTemplateFlag.FontOblong | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialBared,
    Oblong = AttributeTemplateFlag.FontOblong | AttributeTemplateFlag.AlignmentCenter | AttributeTemplateFlag.MaterialNormal,
    OblongLeft = AttributeTemplateFlag.FontOblong | AttributeTemplateFlag.AlignmentLeft | AttributeTemplateFlag.MaterialNormal

    
}

public enum AttributeAsset
{
    /// <summary>
    /// Vertical text on the title screen. It is used in the header of the performance confirmation screen, etc.
    /// </summary>
    OblongHeader,
    
    /// <summary>
    /// Fixed size text attribute for buttons.
    /// It is the same size as the Reload button and Save As... button on the Preset loading screen.
    /// </summary>
    StandardMediumMasked,

    /// <summary>
    /// Fixed size text attribute for buttons.
    /// It is the same size as each preset button on the Preset loading screen.
    /// </summary>
    StandardLargeWideMasked,

    /// <summary>
    /// Variable size text attribute for center-aligned subheadings and attention-grabbing text.
    /// </summary>
    CenteredBold,

    /// <summary>
    /// Fixed size text attribute for center-aligned subheadings and buttons.
    /// </summary>
    CenteredBoldFixed,

    /// <summary>
    /// Fixed size text attribute for left-aligned subheadings and buttons.
    /// </summary>
    LeftBoldFixed,

    /// <summary>
    /// A variable size text attribute for headings, primarily for overlays.
    /// </summary>
    OverlayTitle,

    /// <summary>
    /// Variable size text attribute for body, primarily for overlays.
    /// </summary>
    OverlayContent,
    OverlayBold,

    /// <summary>
    /// This is a text attribute provided by TextStyle "Standard" of SerializableDocument.
    /// </summary>
    DocumentStandard,

    /// <summary>
    /// Text attribute provided by SerializableDocument's TextStyle "Bold".
    /// </summary>
    DocumentBold,

    /// <summary>
    /// This is a text attribute provided by TextStyle"Title" of SerializableDocument.
    /// </summary>
    DocumentTitle,

    /// <summary>
    /// A text attribute that is smaller than DocumentTitle and larger than DocumentSubtitle2.
    /// </summary>
    DocumentSubtitle1,

    /// <summary>
    /// A text attribute that is smaller than DocumentSubtitle1 and larger than DocumentStandard.
    /// </summary>
    DocumentSubtitle2,

    /// <summary>
    /// This is a horizontal button used in the device settings of VC Settings.
    /// </summary>
    DeviceButton,

    /// <summary>
    /// This is a fixed length text attribute used to display the option name.
    /// </summary>
    OptionsTitle,

    /// <summary>
    /// This is a fixed length text attribute used to display the option name.
    /// </summary>
    OptionsTitleHalf,

    /// <summary>
    /// This is a fixed length text attribute used to display the option name.
    /// </summary>
    OptionsTitleShortest,

    /// <summary>
    /// Fixed length text attribute used to display option values.
    /// </summary>
    OptionsValue,

    /// <summary>
    /// Fixed length text attribute used to display option values.
    /// </summary>
    OptionsValueShorter,

    /// <summary>
    /// This is a fixed length text attribute used in the option value change button.
    /// </summary>
    OptionsButton,

    /// <summary>
    /// Fixed length text attribute used with boolean options.
    /// </summary>
    OptionsButtonMedium,

    /// <summary>
    /// Fixed length text attribute used in buttons that change how they are set in the cooldown option.
    /// </summary>
    OptionsButtonLonger,

    /// <summary>
    /// A variable text attribute in the same font as the option value or option name.
    /// </summary>
    OptionsFlexible,

    /// <summary>
    /// A variable length text attribute used in the title of grouped options.
    /// </summary>
    OptionsGroupTitle,

    /// <summary>
    /// String A fixed-length text attribute used in option descriptions on option selection screens.
    /// </summary>
    OptionsDetailInSelectionWindow,

    /// <summary>
    /// Fixed length text attribute used in marketplace titles.
    /// </summary>
    MarketplaceTitle,

    /// <summary>
    /// Fixed length text attribute used in marketplace author names.
    /// </summary>
    MarketplaceDeveloper,

    /// <summary>
    /// Fixed length text attribute used in marketplace headings.
    /// </summary>
    MarketplaceBlurb,

    /// <summary>
    /// Text attribute used for square buttons in the marketplace.
    /// </summary>
    MarketplacePublishButton,

    /// <summary>
    /// Text attribute used for add-on and costume toggle buttons in the marketplace.
    /// </summary>
    MarketplaceCategoryButton,

    /// <summary>
    /// Text attributes used for tab buttons in the marketplace.
    /// </summary>
    MarketplaceTabButton,

    /// <summary>
    /// This is an unmasked version of the text attribute used for tab buttons in the Marketplace.
    /// </summary>
    MarketplaceTabNonMaskedButton,

    /// <summary>
    /// Text attributes used in titles displayed during meetings.
    /// </summary>
    MeetingTitle,

    /// <summary>
    /// Text attribute used in version display in lobby.
    /// </summary>
    VersionShower,

    /// <summary>
    /// This is the text attribute used in the role selection button in free play.
    /// </summary>
    MetaRoleButton,

    /// <summary>
    /// This is a small horizontal text attribute used in the number of people settings on the Casting tab.
    /// </summary>
    SmallWideButton,
    SmallWideButtonMasked,

    /// <summary>
    /// This is a text attribute for the small arrow used to set the number of people in the cast tab.
    /// </summary>
    SmallArrowButton,
    SmallArrowButtonMasked,
}

[Flags]
public enum FontStyle
{
    Normal = TMPro.FontStyles.Normal,
    Bold = TMPro.FontStyles.Bold,
    Italic = TMPro.FontStyles.Italic
}

public interface Font
{
    internal Material? FontMaterial { get; }
    internal TMPro.TMP_FontAsset Font { get; }
    bool IsMasked { get; }
}

internal class StaticFont : Font
{
    public Material? FontMaterial { get; init; }

    public TMP_FontAsset Font { get; init; }
    public bool IsMasked { get; }
    public StaticFont(Material? material, TMP_FontAsset font, bool isMasked)
    {
        FontMaterial = material;
        Font = font;
        this.IsMasked = isMasked;
    }
}

internal class DynamicFont : Font
{
    public Material? FontMaterial => FontMaterialSupplier.Invoke();

    public TMP_FontAsset Font => FontSupplier.Invoke();

    public Func<Material?> FontMaterialSupplier { get; init; }
    public Func<TMP_FontAsset> FontSupplier { get; init; }
    public bool IsMasked { get; }

    public DynamicFont(Func<Material?> material, Func<TMP_FontAsset> font, bool isMasked)
    {
        FontMaterialSupplier = material;
        FontSupplier = font;
        this.IsMasked = isMasked;
    }
}

public class FontSize
{
    internal float FontSizeDefault { get; private init; }
    internal float FontSizeMin { get; private init; }
    internal float FontSizeMax { get; private init; }
    internal bool AllowAutoSizing { get; private init; }

    public FontSize(float fontSize, float fontSizeMin, float fontSizeMax, bool allowAutoSizing = true)
    {
        FontSizeDefault = fontSize;
        FontSizeMin = fontSizeMin;
        FontSizeMax = fontSizeMax;
        AllowAutoSizing = allowAutoSizing;
    }

    public FontSize(float fontSize, bool allowAutoSizing = true) : this(fontSize, fontSize, fontSize, allowAutoSizing) { }
}

public class TextAttribute
{
    public TextAlignment Alignment { get; init; }
    public Font Font { get; init; }
    public FontStyle Style { get; init; }
    public FontSize FontSize { get; init; }
    public Size Size { get; init; }
    public Color Color { get; init; }
    public bool IsFlexible { get; init; }
    public bool Wrapping { get; init; } = false;
    public float? OutlineWidth { get; init; } = null;

    public TextAttribute(TextAlignment alignment, Font font, FontStyle style, FontSize fontSize, Size size, Color color, bool isFlexible, float? outlineWidth = null)
    {
        Alignment = alignment;
        Font = font;
        Style = style;
        FontSize = fontSize;
        Size = size;
        Color = color;
        IsFlexible = isFlexible;
        OutlineWidth = outlineWidth;
    }

    public TextAttribute(TextAttribute original)
    {
        Alignment = original.Alignment;
        Font = original.Font;
        Style = original.Style;
        FontSize = original.FontSize;
        Size = original.Size;
        Color = original.Color;
        IsFlexible = original.IsFlexible;
        OutlineWidth = original.OutlineWidth;
    }

    public static implicit operator TextAttribute(AttributeParams param) => InnerContext.Media.GUI.API.GetAttribute(param);
    public static implicit operator TextAttribute(AttributeAsset asset) => InnerContext.Media.GUI.API.GetAttribute(asset);
}

public interface TextComponent
{
    string GetString();
    string TextForCompare => GetString();
}

public static class TextComponentHelper
{
    public static TextComponent Color(this TextComponent component, InnerContext.Compat.Color color) => InnerContext.Media.GUI.API.ColorTextComponent(color, component);
    public static TextComponent Size(this TextComponent component, float size) => InnerContext.Media.GUI.API.SizedTextComponent(size, component);
    public static TextComponent Lines(params TextComponent[] components) => InnerContext.Media.GUI.API.FunctionalTextComponent(() => string.Join("<br>", components.Select(c => c.GetString())));
    public static TextComponent Italic(this TextComponent component) => InnerContext.Media.GUI.API.ItalicTextComponent(component);
    public static TextComponent Bold(this TextComponent component) => InnerContext.Media.GUI.API.BoldTextComponent(component);
}

public class CombinedTextComponent : TextComponent
{
    private TextComponent[] components;
    public string GetString() => string.Join<string>("", components.Select(c => c.GetString()));

    public CombinedTextComponent(params TextComponent[] components)
    {
        this.components = components;
    }
}

