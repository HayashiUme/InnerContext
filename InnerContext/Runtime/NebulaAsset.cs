// UI-only extraction from NebulaPluginNova/NebulaAsset.cs. GPL-3.0-only.
using Il2CppInterop.Runtime;
using InnerContext.Media;
namespace InnerContext.Runtime;
public static class NebulaAsset
{
    private static AssetBundle? bundle;
    public static bool IsReady => bundle && WhiteShader;
    public static void Initialize()
    {
        if(IsReady) return;
        using var stream = typeof(NebulaAsset).Assembly.GetManifestResourceStream("InnerContext.Resources.Assets.nebula_asset") ?? throw new FileNotFoundException("Embedded Nebula UI asset bundle is missing.");
        bundle = AssetBundle.LoadFromMemory(stream.ReadBytes()) ?? throw new InvalidOperationException("Nebula asset bundle could not be loaded by this Unity version.");
        WhiteShader = LoadAsset<Shader>("Sprites-White");
    }
    private static void InitializeMaps()
    {
        Initialize();
        if (DivMap[0] != null) return;
        string[][] maps = { new[]{"SkeldDivMap"}, new[]{"MIRADivMap"}, new[]{"PolusDivMap"}, Array.Empty<string>(),new[]{"AirshipDivMap"}, new[]{"FungleDivMap","FungleDivMapLab","FungleDivMapModified","FungleDivMapModifiedLab","FungleDivMapMidnight","FungleDivMapMidnightLab","FungleDivMapPoisoned","FungleDivMapPoisonedLab"} };
        for(int i=0;i<maps.Length;i++) DivMap[i]=maps[i].Select(LoadAsset<GameObject>).ToArray();
    }
    public static T LoadAsset<T>(string name) where T : UnityEngine.Object => bundle!.LoadAsset(name,Il2CppType.Of<T>())?.Cast<T>()?.MarkDontUnload() ?? throw new InvalidOperationException("Missing Nebula bundle asset: "+name);
    public static Shader WhiteShader { get; private set; } = null!;
    public static readonly Image WhiteImage = SpriteLoader.FromResource("InnerContext.Resources.White.png",100f);
    public static readonly ResourceExpandableSpriteLoader SharpWindowBackgroundSprite = new("InnerContext.Resources.StatisticsBackground.png",100f,5,5);
    public static SpriteRenderer CreateSharpBackground(VVector2 size, VColor color, Transform parent) => CreateSharpBackground(UnityHelper.CreateObject<SpriteRenderer>("Background",parent,new(0,0,.25f)),color,size);
    public static SpriteRenderer CreateSharpBackground(SpriteRenderer renderer,VColor color,VVector2 size) { renderer.sprite=SharpWindowBackgroundSprite.GetSprite(); renderer.drawMode=SpriteDrawMode.Sliced; renderer.tileMode=SpriteTileMode.Continuous; renderer.color=color.ToUnityColor(); renderer.size=size; return renderer; }
    public static GameObject[][] DivMap { get; } = new GameObject[6][];
    public static Sprite GetMapSprite(byte mapId, Int32 mask, Vector2? size = null, int? inMapId = null)
    {
        InitializeMaps();
        if (mapId >= DivMap.Length || DivMap[mapId] == null || (inMapId ?? 0) < 0 || (inMapId ?? 0) >= DivMap[mapId].Length)
            throw new ArgumentOutOfRangeException(nameof(mapId), "The requested divided map does not exist.");
        GameObject prefab = DivMap[mapId][inMapId ?? 0];
        if (prefab == null) return null!;
        if (size == null) size = prefab.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite.bounds.size * 100f;
        var obj = GameObject.Instantiate(prefab);
        Camera cam = obj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = size.Value.y / 200;
        cam.transform.localScale = Vector3.one;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        cam.cullingMask = 1 << 30;
        cam.enabled = true;

        try
        {
            int children = obj.transform.childCount;
            for (int i = 0; i < children; i++)
            {
                var c = obj.transform.GetChild(i);
                bool enable = (mask & 1) == 1;
                if(c.TryGetComponent<Renderer>(out var renderer)) renderer.material.SetFloat("_Coeff", enable ? 1f : 0.4f);
                c.transform.localPosition += new Vector3(0, 0, 1);
                mask >>= 1;
            }
        }
        catch
        {
        }


        RenderTexture rt = new RenderTexture((int)size.Value.x, (int)size.Value.y, 16);
        rt.Create();

        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = cam.targetTexture;
        Texture2D texture2D = new Texture2D(rt.width, rt.height, TextureFormat.ARGB32, false, false);
        texture2D.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        texture2D.Apply();

        RenderTexture.active = null;
        cam.targetTexture = null;
        GameObject.Destroy(rt);

        //Destroyはフレームの終わりまで効かない。1フレームのうちに何枚も撮ると、
        //まだ消えていない前のマップが次の写真に重なって写る。ここは待たずに片付ける。
        GameObject.DestroyImmediate(obj);

        return Sprite.Create(texture2D, new Rect(0, 0, texture2D.width, texture2D.height), new Vector2(.5f,.5f), 100f);
    }


}
