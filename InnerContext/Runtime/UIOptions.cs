namespace InnerContext.Runtime;
public static class UIOptions
{
    public static bool BlockPlayerMovement { get; set; } = true;
    /// <summary>
    /// Optional localization provider. Defaults to the game's string translation lookup.
    /// </summary>
    public static Func<string,string>? TranslationProvider { get; set; }
    /// <summary>
    /// Optional TMP sprite atlas supplied by the consuming mod.
    /// </summary>
    public static TMP_SpriteAsset? RoleIconAsset { get; set; }
    public static Func<string>? HighlightedDocumentProvider { get; set; }
}
public static class Language
{
    public static string Translate(string key) => UIOptions.TranslationProvider?.Invoke(key) ?? (DestroyableSingleton<TranslationController>.Instance ? DestroyableSingleton<TranslationController>.Instance.GetString(key,key) : key);
}
internal static class HighlightedDocument { public static string CurrentPiece => UIOptions.HighlightedDocumentProvider?.Invoke() ?? ""; }
internal static class Helpers { public static string GetClipboardString() => ClipboardHelper.GetClipboardString(); }
internal static class ManagedEffects
{
    public static IEnumerator Lerp(float seconds, Action<float> action)
    { for(float time=0f;time<seconds;time+=Time.deltaTime) { action(seconds>0 ? time/seconds : 1f); yield return null; } action(1f); }
}
