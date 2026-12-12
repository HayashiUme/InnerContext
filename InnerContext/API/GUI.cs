using Color = InnerContext.Compat.Color;
// Derived from Nebula-Public / NebulaPluginNova and NebulaAPI. GPL-3.0-only.
// InnerContext adaptation: isolated UI runtime; see PORTING.md for provenance and boundaries.
using UnityEngine;


using InnerContext.Compat;
using InnerContext.Text;

namespace InnerContext.Media;

/// <summary>
/// Specifies the placement position of objects displayed on the screen.
/// </summary>
[Flags]
public enum GUIAlignment
{
    /// <summary>
    /// Place it in the center.
    /// </summary>
    Center  = 0b0000,
    /// <summary>
    /// Place it on the left side.
    /// </summary>
    Left    = 0b0001,
    /// <summary>
    /// Place it on the right side.
    /// </summary>
    Right   = 0b0010,
    /// <summary>
    /// Place it towards the bottom.
    /// </summary>
    Bottom  = 0b0100,
    /// <summary>
    /// Place it towards the top.
    /// </summary>
    Top     = 0b1000,

    /// <summary>
    /// Place it at the top and to the left.
    /// </summary>
    TopLeft     = Left | Top,
    /// <summary>
    /// Place it on the top right side.
    /// </summary>
    TopRight    = Right | Top,
    /// <summary>
    /// Place it at the bottom left side.
    /// </summary>
    BottomLeft  = Left | Bottom,
    /// <summary>
    /// Place it at the bottom right side.
    /// </summary>
    BottomRight = Right | Bottom,
}

/// <summary>
/// Represents the reference point on the screen.
/// The generated points on the screen and the points in space are superimposed so that they are in the same position.
/// </summary>
/// <param name="pivot">points on the screen to overlap</param>
/// <param name="anchoredPosition">Points in space that can be superimposed</param>
public record Anchor(InnerContext.Compat.Vector2 pivot, InnerContext.Compat.Vector3 anchoredPosition)
{
    public static Anchor At(Compat.Vector2 pivot) => new(pivot,new(0f,0f,0f));
}

/// <summary>
/// Represents the GUI screen.
/// </summary>
public interface GUIScreen
{
    /// <summary>
    /// Updates the display on the screen.
    /// </summary>
    /// <param name="Widget">Widget definition to display</param>
    /// <param name="actualSize">Generated screen size</param>
    void SetWidget(GUIWidget? Widget, out Size actualSize);
}

public delegate GUIWidget GUIWidgetSupplier();
public delegate void GUIClickableAction(GUIClickable clickable);

/// <summary>
/// Represents the definition of objects that can be displayed on the GUI.
/// </summary>
public abstract class GUIWidget
{
    internal abstract GUIAlignment Alignment { get; }
    internal virtual Image? BackImage { get; set; } = null!;
    internal virtual bool GrayoutedBackImage { get; set; } = false;
    internal abstract GameObject? Instantiate(Size size, out Size actualSize);
    internal abstract GameObject? Instantiate(Anchor anchor, Size size, out Size actualSize);

    /// <summary>
    /// Used with widgets that postpone consideration of size.
    /// You can place multiple widgets in the same position.
    /// </summary>
    public virtual bool PostponesConsideringSize { get; set; } = false;

    /// <summary>
    /// Convert GUIWidget to Supplier format.
    /// </summary>
    /// <param name="widget"></param>
    public static implicit operator GUIWidgetSupplier(GUIWidget? widget) => () => widget ?? InnerContext.Media.GUI.API.EmptyWidget;
}

/// <summary>
/// Represents a clickable object on a GUI.
/// </summary>
public class GUIClickable
{
    internal PassiveUiElement uiElement { get; init; }
    public IGUISelectable? Selectable { get; private init; }

    internal GUIClickable(PassiveUiElement uiElement, IGUISelectable? selectable = null)
    {
        this.uiElement = uiElement;
        this.Selectable = selectable;
    }
}

public interface IGUISelectable
{
    void Unselect();
    void Select();
    public bool IsSelected { get; }
}

/// <summary>
/// Updatable text
/// </summary>
public interface GUIUpdatableText
{
    void UpdateText(string rawText);
    void UpdateText(TextComponent text);
}

/// <summary>
/// You can generate definitions of various objects displayed on the GUI and related objects.
/// </summary>
public interface GUI
{
    public static GUI API => InnerContext.UI.NebulaGUIWidgetEngine.API;
    public static InnerContext.UI.NebulaGUIWidgetEngine Instance => InnerContext.UI.NebulaGUIWidgetEngine.Instance;
    /// <summary>
    /// This is a widget that does not display anything.
    /// </summary>
    GUIWidget EmptyWidget { get; }

    /// <summary>
    /// This is a raw string widget.
    /// This is a redundant method that simplifies calling the Text method.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="attribute">text attributes</param>
    /// <param name="rawText">String to display</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget RawText(GUIAlignment alignment, TextAttribute attribute, string rawText);

    /// <summary>
    /// This is a string widget that corresponds to the translation key.
    /// This is a redundant method that simplifies calling the Text method.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="attribute">text attributes</param>
    /// <param name="translationKey">translation key</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget LocalizedText(GUIAlignment alignment, TextAttribute attribute, string translationKey);

    /// <summary>
    /// This is a string widget.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="attribute">text attributes</param>
    /// <param name="text">A component that represents text</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget Text(GUIAlignment alignment, TextAttribute attribute, TextComponent text);

    /// <summary>
    /// A widget with changeable text.
    /// </summary>
    /// <returns>Generated widget definition</returns>
    //GUIWidget Text(GUIAlignment alignment, TextAttribute attribute, TextComponent defaultText,out Artifact<GUIUpdatableText> artifact);

    GUIWidget RealtimeText(GUIAlignment alignment, TextAttribute attribute, Func<string> textSupplier, int length);

    /// <summary>
    /// This button displays translated text.
    /// This is a redundant method that simplifies calling the Button method.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="attribute">text attributes</param>
    /// <param name="translationKey">translation key</param>
    /// <param name="onClick">Action to perform when clicked</param>
    /// <param name="onMouseOver">Action to perform when cursor touches</param>
    /// <param name="onMouseOut">Action to perform when cursor leaves</param>
    /// <param name="onRightClick">Action to perform when right-clicked</param>
    /// <param name="color">button color</param>
    /// <param name="selectedColor">Button color when the cursor is over it</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget LocalizedButton(GUIAlignment alignment, TextAttribute attribute, string translationKey, GUIClickableAction onClick, GUIClickableAction? onMouseOver = null, GUIClickableAction? onMouseOut = null, GUIClickableAction? onRightClick = null, Color? color = null, Color? selectedColor = null, float? margin = null)
        => Button(alignment, attribute, LocalizedTextComponent(translationKey), onClick, onMouseOver, onMouseOut, onRightClick, color, selectedColor, margin);

    /// <summary>
    /// This button displays the raw string.
    /// This is a redundant method that simplifies calling the Button method.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="attribute">text attributes</param>
    /// <param name="rawText">text to display</param>
    /// <param name="onClick">Action to perform when clicked</param>
    /// <param name="onMouseOver">Action to perform when cursor touches</param>
    /// <param name="onMouseOut">Action to perform when cursor leaves</param>
    /// <param name="onRightClick">Action to perform when right-clicked</param>
    /// <param name="color">button color</param>
    /// <param name="selectedColor">Button color when the cursor is over it</param>
    /// <param name="margin">Margin width default is 0.26</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget RawButton(GUIAlignment alignment, TextAttribute attribute, string rawText, GUIClickableAction onClick, GUIClickableAction? onMouseOver = null, GUIClickableAction? onMouseOut = null, GUIClickableAction? onRightClick = null, Color? color = null, Color? selectedColor = null, float? margin = null)
        => Button(alignment, attribute, RawTextComponent(rawText), onClick, onMouseOver, onMouseOut, onRightClick, color, selectedColor, margin);

    /// <summary>
    /// A button that displays text.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="attribute">text attributes</param>
    /// <param name="text">A component that represents text</param>
    /// <param name="onClick">Action to perform when clicked</param>
    /// <param name="onMouseOver">Action to perform when cursor touches</param>
    /// <param name="onMouseOut">Action to perform when cursor leaves</param>
    /// <param name="onRightClick">Action to perform when right-clicked</param>
    /// <param name="color">button color</param>
    /// <param name="selectedColor">Button color when the cursor is over it</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget Button(GUIAlignment alignment, TextAttribute attribute, TextComponent text, GUIClickableAction onClick, GUIClickableAction? onMouseOver = null, GUIClickableAction? onMouseOut = null, GUIClickableAction? onRightClick = null, Color? color = null, Color? selectedColor = null, float? margin = null);

    GUIWidget ModernButton(GUIAlignment alignment, TextAttribute attribute, TextComponent text, GUIClickableAction onClick, GUIClickableAction? onMouseOver = null, GUIClickableAction? onMouseOut = null, GUIClickableAction? onRightClick = null, Color? color = null, Color? selectedColor = null, float? margin = null, bool withCheckMark = false, bool selectedDefault = false);

    /// <summary>
    /// These buttons can be used to increase or decrease values.
    /// </summary>
    /// <param name="alignment"></param>
    /// <param name="onClick"></param>
    /// <returns></returns>
    GUIWidget SpinButton(GUIAlignment alignment, Action<bool> onClick);

    /// <summary>
    /// A widget that displays images.
    /// </summary>
    /// <param name="alignment">Image display position</param>
    /// <param name="image">image</param>
    /// <param name="size">display size</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget Image(GUIAlignment alignment, Image image, FuzzySize size, GUIClickableAction? onClick = null, GUIWidgetSupplier? overlay = null, bool isMasked = true);

    /// <summary>
    /// A widget that displays job title icons.
    /// </summary>
    /// <param name="alignment">Image display position</param>
    /// <param name="image">image</param>
    /// <param name="size">display size</param>
    /// <returns>Generated widget definition</returns>

    /// <summary>
    /// It's a scroll view.
    /// </summary>
    /// <param name="alignment">View placement position</param>
    /// <param name="size">view size</param>
    /// <param name="scrollerTag">Tag to reproduce scroller position</param>
    /// <param name="inner">Widgets to display within the view</param>
    /// <param name="artifact">Accessor to the screen generated within the view</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget ScrollView(GUIAlignment alignment, Size size, string? scrollerTag, GUIWidget? inner, out Artifact<GUIScreen> artifact);

    /// <summary>
    /// A view without a scroller. Represents a pre-occupied area whose display content can be dynamically changed.
    /// Internal widget definitions can be rewritten at any time.
    /// </summary>
    /// <param name="alignment">View placement position</param>
    /// <param name="size">view size</param>
    /// <param name="inner">Default widget to display in view</param>
    /// <param name="artifact">Accessor to the screen generated within the view</param>
    /// <returns></returns>
    //GUIWidget FixedView(GUIAlignment alignment, Size size, GUIWidget? inner, out Artifact<GUIScreen> artifact);

    /// <summary>
    /// Arrange widgets vertically.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="innerReference">Sorting widgets Evaluated when GUIScreen.SetWidget is called</param>
    /// <param name="fixedWidth">Widget fixed width If null, set width flexibly</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget VerticalHolder(GUIAlignment alignment, IEnumerable<GUIWidget?> innerReference, float? fixedWidth = null);

    /// <summary>
    /// Arrange widgets horizontally.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="innerReference">Sorting widgets Evaluated when GUIScreen.SetWidget is called</param>
    /// <param name="fixedHeight">Widget fixed length If null, set height flexibly</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget HorizontalHolder(GUIAlignment alignment, IEnumerable<GUIWidget?> innerReference, float? fixedHeight = null);

    /// <summary>
    /// Arrange widgets vertically.
    /// Overload to simplify calls.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="fixedWidth">Widget fixed width If null, set width flexibly</param>
    /// <param name="inner">widget to arrange</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget VerticalHolder(GUIAlignment alignment, float fixedWidth, params GUIWidget?[] inner) => VerticalHolder(alignment, inner, fixedWidth);

    /// <summary>
    /// Arrange widgets horizontally.
    /// Overload to simplify calls.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="fixedHeight">Widget fixed length If null, set height flexibly</param>
    /// <param name="inner">widget to arrange</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget HorizontalHolder(GUIAlignment alignment, float fixedHeight, params GUIWidget?[] inner) => HorizontalHolder(alignment, inner, fixedHeight);

    /// <summary>
    /// Arranges widgets by stretching them vertically by the specified number.
    /// </summary>
    /// <param name="alignment"></param>
    /// <param name="inner"></param>
    /// <param name="perLine"></param>
    /// <returns></returns>
    GUIWidget Arrange(GUIAlignment alignment, IEnumerable<InnerContext.Media.GUIWidget?> inner, int perLine);

    /// <summary>
    /// Arrange widgets vertically.
    /// Overload to simplify calls.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="inner">widget to arrange</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget VerticalHolder(GUIAlignment alignment, params GUIWidget?[] inner) => VerticalHolder(alignment, inner, null);

    /// <summary>
    /// Arrange widgets horizontally.
    /// Overload to simplify calls.
    /// </summary>
    /// <param name="alignment">Widget placement position</param>
    /// <param name="inner">widget to arrange</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget HorizontalHolder(GUIAlignment alignment, params GUIWidget?[] inner) => HorizontalHolder(alignment, inner, null);
    
    /// <summary>
    /// A widget that represents margins. Used to improve appearance.
    /// </summary>
    /// <param name="margin">margin size</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget Margin(FuzzySize margin);

    /// <summary>
    /// A widget that represents margins.
    /// Redundant method to simplify calling Margin.
    /// </summary>
    /// <param name="margin">vertical margin</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget VerticalMargin(float margin) => Margin(new(null, margin));

    /// <summary>
    /// A widget that represents margins.
    /// Redundant method to simplify calling Margin.
    /// </summary>
    /// <param name="margin">horizontal margin</param>
    /// <returns>Generated widget definition</returns>
    GUIWidget HorizontalMargin(float margin) => Margin(new(margin, null));


    /// <summary>
    /// A widget that displays players.
    /// </summary>
    /// <param name="player"></param>
    /// <returns>Generated widget definition</returns>
    //GUIWidget PlayerDisplay(Game.Player player);

    /// <summary>
    /// A widget that displays a player icon.
    /// </summary>
    /// <param name="playerId">Player ID For NoS, same as color ID</param>
    /// <returns>Generated widget definition</returns>

    //GUIWidget PlayerIcon(byte playerId);

    /// <summary>
    /// This is a widget that scales up and down.
    /// </summary>
    /// <param name="scale">Magnification rate</param>
    /// <returns>Generated widget definition</returns>
    //GUIWidget Scaler(float scale);

    /// <summary>
    /// Get the font.
    /// </summary>
    /// <param name="font">font identifier</param>
    /// <returns>font</returns>
    Text.Font GetFont(Text.FontAsset font);

    /// <summary>
    /// Get text attributes from parameters.
    /// You can also generate an equivalent text attribute with the GenerateAttribute method, but the text attributes you get from this method are cached and do not overly strain memory.
    /// </summary>
    /// <param name="attribute">Attribute parameters</param>
    /// <returns>text attributes</returns>
    Text.TextAttribute GetAttribute(Text.AttributeParams attribute);

    /// <summary>
    /// Get text attributes from an identifier.
    /// You can directly borrow the text attributes used in Nebula.
    /// You can also generate an equivalent text attribute with the GenerateAttribute method, but the text attributes you get from this method are cached and do not overly strain memory.
    /// </summary>
    /// <param name="attribute">attribute identifier</param>
    /// <returns>text attributes</returns>
    Text.TextAttribute GetAttribute(Text.AttributeAsset attribute);

    /// <summary>
    /// Generate text attributes.
    /// Generating the same attributes over and over again is inefficient. Text attributes are immutable, so be sure to actively reuse text attributes that can be reused.
    /// </summary>
    /// <param name="attribute">Attribute parameters</param>
    /// <param name="color">text color</param>
    /// <param name="fontSize">font size</param>
    /// <param name="size">Upper limit of size occupied by string</param>
    /// <returns></returns>
    Text.TextAttribute GenerateAttribute(Text.AttributeParams attribute, Color color, FontSize fontSize, Size size);

    /// <summary>
    /// Generates a colored translated text component.
    /// Redundant method to simplify calls.
    /// </summary>
    /// <param name="color">text color</param>
    /// <param name="transrationKey">translation key</param>
    /// <returns>text component</returns>
    TextComponent TextComponent(InnerContext.Compat.Color color, string transrationKey);

    /// <summary>
    /// Generates a raw string text component.
    /// </summary>
    /// <param name="rawText">text to represent</param>
    /// <returns>text component</returns>
    TextComponent RawTextComponent(string rawText);

    /// <summary>
    /// Generates translated text components.
    /// </summary>
    /// <param name="translationKey">translation key</param>
    /// <returns></returns>
    TextComponent LocalizedTextComponent(string translationKey);

    /// <summary>
    /// Generates a colored text component.
    /// </summary>
    /// <param name="color">text color</param>
    /// <param name="component">text component</param>
    /// <returns>colored text component</returns>
    TextComponent ColorTextComponent(InnerContext.Compat.Color color, TextComponent component);

    TextComponent SizedTextComponent(float size, TextComponent component);
    TextComponent ItalicTextComponent(TextComponent component);
    TextComponent BoldTextComponent(TextComponent component);

    TextComponent FunctionalTextComponent(Func<string> supplier);
    TextComponent FunctionalTextComponent(Func<string> supplier, string textForCompare);

    GUIWidget Masked(InnerContext.Media.GUIWidget inner);
    GUIWidget ButtonGrouped(InnerContext.Media.GUIWidget inner);
    internal GUIWidget Logic(InnerContext.Media.GUIWidget inner, Action<GameObject, Size> logic);
    internal GUIWidget FixSize(InnerContext.Media.GUIWidget inner, Size size);
    internal void MarkAsCenter(GameObject obj, Size size);


    /// <summary>
    /// Displays an overlay stuck to the location inside the ship.
    /// </summary>
    /// <param name="widget"></param>
    /// <param name="duration"></param>
    /// <param name="stuckPosition"></param>
    void ShowStickerOverlay(GUIWidget widget, float duration, InnerContext.Compat.Vector2 stuckPosition);
    /// <summary>
    /// Displays an overlay stuck to the location inside the ship.
    /// </summary>
    /// <param name="widget"></param>
    /// <param name="stuckPosition"></param>
    /// <param name="isFinallyDead"></param>
    /// <param name="predicate"></param>
    void ShowStickerOverlay(GUIWidget widget, InnerContext.Compat.Vector2 stuckPosition, Func<bool> isFinallyDead, Func<bool> predicate);

    /// <summary>
    /// Show overlay.
    /// </summary>
    /// <param name="widget"></param>
    /// <param name="clickable"></param>
    void ShowOverlay(GUIWidget widget, GUIClickable? clickable = null);
    /// <summary>
    /// Hide the overlay.
    /// </summary>
    void HideOverlay();
    /// <summary>
    /// If the overlay associated with the specified GUIClickable is currently displayed, it will be hidden.
    /// </summary>
    /// <param name="clickable"></param>
    void HideOverlayIf(GUIClickable? clickable);
}

public static class GUIWidgetHelpers
{
    public static GUIWidget FixSize(this GUIWidget inner, InnerContext.Compat.Size size) => InnerContext.Media.GUI.API.FixSize(inner, size);
    public static GUIWidget Enmask(this GUIWidget inner) => InnerContext.Media.GUI.API.Masked(inner);
    public static GUIWidget AsButtonGroup(this GUIWidget inner) => InnerContext.Media.GUI.API.ButtonGrouped(inner);
    public static GUIWidget WithLogic(this GUIWidget inner, Action<GameObject, Size> logic) => InnerContext.Media.GUI.API.Logic(inner, logic);
    public static GUIWidget Move(this GUIWidget inner, InnerContext.Compat.Vector2 diff)
    {
        if (diff.x > 0f)
            inner = InnerContext.Media.GUI.API.HorizontalHolder(inner.Alignment, InnerContext.Media.GUI.API.HorizontalMargin(diff.x), inner);
        if (diff.x < 0f)
            inner = InnerContext.Media.GUI.API.HorizontalHolder(inner.Alignment, inner, InnerContext.Media.GUI.API.HorizontalMargin(-diff.x));

        if (diff.y > 0f)
            inner = InnerContext.Media.GUI.API.VerticalHolder(inner.Alignment, InnerContext.Media.GUI.API.VerticalMargin(diff.y), inner);
        if (diff.y < 0f)
            inner = InnerContext.Media.GUI.API.VerticalHolder(inner.Alignment, inner, InnerContext.Media.GUI.API.HorizontalMargin(-diff.y));

        return inner;
    }
    public static GUIWidget WithRoom(this GUIWidget inner, InnerContext.Compat.Vector2 margin)
    {
        if (margin.x > 0f)
        {
            var xMargin = InnerContext.Media.GUI.API.HorizontalMargin(margin.x * 0.5f);
            inner = InnerContext.Media.GUI.API.HorizontalHolder(inner.Alignment, xMargin, inner, xMargin);
        }
        if (margin.y > 0f)
        {
            var yMargin = InnerContext.Media.GUI.API.VerticalMargin(margin.y * 0.5f);
            inner = InnerContext.Media.GUI.API.VerticalHolder(inner.Alignment, yMargin, inner, yMargin);
        }
        return inner;
    }

    public static GUIWidget MarkCenterIf(this GUIWidget inner, string pieceId) => inner.WithLogic((obj, size) => {
        if (pieceId == HighlightedDocument.CurrentPiece) InnerContext.Media.GUI.API.MarkAsCenter(obj, size);
    });

    public static GUIWidget MarkCenterIf(this GUIWidget inner, Predicate<string> predicate) => inner.WithLogic((obj, size) => {
        var currentPiece = HighlightedDocument.CurrentPiece;
        if (currentPiece != null && predicate.Invoke(currentPiece)) InnerContext.Media.GUI.API.MarkAsCenter(obj, size);
    });
}
