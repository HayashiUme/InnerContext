// Derived from Nebula-Public / NebulaPluginNova and NebulaAPI. GPL-3.0-only.
// InnerContext adaptation: isolated UI runtime; see PORTING.md for provenance and boundaries.
using System.Text;
using InnerContext.Text;

namespace InnerContext.Utilities;

public class CombinedComponent : TextComponent
{
    TextComponent[] components;

    public CombinedComponent(params TextComponent[] components)
    {
        this.components = components;
    }

    public string GetString()
    {
        StringBuilder builder = new();
        foreach (var str in components) builder.Append(str.GetString());
        return builder.ToString();
    }

    string TextComponent.TextForCompare => components.Length > 0 ? components[0].TextForCompare : "";
}

public class RawTextComponent : TextComponent
{
    public string RawText { get; set; }
    public string GetString() => RawText;

    public RawTextComponent(string text)
    {
        RawText = text;
    }
}

public class LazyTextComponent : TextComponent
{
    private Func<string> supplier;
    private string? textForCompare;
    public LazyTextComponent(Func<string> supplier, string? textForCompare = null)
    {
        this.supplier = supplier;
        this.textForCompare = textForCompare;
    }

    public string GetString() => supplier.Invoke();
    string TextComponent.TextForCompare => textForCompare ?? GetString();
}

public class ColorTextComponent : TextComponent
{
    public InnerContext.Compat.Color Color { get; set; }
    TextComponent Inner { get; set; }
    public string GetString() => Inner.GetString().Color(Color.ToUnityColor());
    public ColorTextComponent(InnerContext.Compat.Color color, TextComponent inner)
    {
        Color = color;
        Inner = inner;
    }

    string TextComponent.TextForCompare => Inner.TextForCompare;
}

public class SizedTextComponent : TextComponent
{
    public int percentageSize { get; set; }
    TextComponent Inner { get; set; }
    public string GetString() => $"<size={percentageSize}%>" + Inner.GetString() + "</size>";
    public SizedTextComponent(int percentageSize, TextComponent inner)
    {
        this.percentageSize = percentageSize;
        Inner = inner;
    }

    string TextComponent.TextForCompare => Inner.TextForCompare;
}

public class TranslateTextComponent : TextComponent
{
    public string TranslationKey { get; set; }
    public string GetString() => Language.Translate(TranslationKey);
    public TranslateTextComponent(string translationKey)
    {
        TranslationKey = translationKey;
    }

    string TextComponent.TextForCompare => TranslationKey;
}
