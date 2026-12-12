using Il2CppInterop.Runtime;
using InnerContext.Media;
namespace InnerContext.Runtime;
public static class NebulaAsset
{
    /// <summary>
    /// Supplies textures identified by former Nebula asset names.
    /// </summary>
    public static Func<string, Texture2D?>? TextureProvider { get; set; }
    /// <summary>
    /// Supplies divided map images for the old map widget.
    /// </summary>
    public static Func<byte, int, Vector2?, int?, Sprite?>? MapSpriteProvider { get; set; }
    /// <summary>
    /// Optional shader for grayed-out background images.
    /// </summary>
    public static Shader? WhiteShader { get; set; }
    public static bool IsReady => true;
    public static void Initialize() { }
    public static T LoadAsset<T>(string name) where T : UnityEngine.Object
    {
        if (typeof(T) == typeof(Texture2D) && TextureProvider?.Invoke(name) is Texture2D texture)
            return (T)(UnityEngine.Object)texture;
        throw new InvalidOperationException($"No resource provider supplied the asset '{name}'.");
    }
    public static readonly Image WhiteImage = SpriteLoader.FromResource("InnerContext.Resources.White.png",100f);
    public static readonly ResourceExpandableSpriteLoader SharpWindowBackgroundSprite = new("InnerContext.Resources.StatisticsBackground.png",100f,5,5);
    public static SpriteRenderer CreateSharpBackground(VVector2 size, VColor color, Transform parent) => CreateSharpBackground(UnityHelper.CreateObject<SpriteRenderer>("Background",parent,new(0,0,.25f)),color,size);
    public static SpriteRenderer CreateSharpBackground(SpriteRenderer renderer,VColor color,VVector2 size) { renderer.sprite=SharpWindowBackgroundSprite.GetSprite(); renderer.drawMode=SpriteDrawMode.Sliced; renderer.tileMode=SpriteTileMode.Continuous; renderer.color=color.ToUnityColor(); renderer.size=size; return renderer; }
    public static Sprite GetMapSprite(byte mapId, int mask, Vector2? size = null, int? inMapId = null)
    {
        return MapSpriteProvider?.Invoke(mapId, mask, size, inMapId)
            ?? throw new InvalidOperationException("Set NebulaAsset.MapSpriteProvider to supply divided map images.");
    }
}
