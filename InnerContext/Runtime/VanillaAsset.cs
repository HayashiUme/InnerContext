// UI prefab/asset extraction adapted from NebulaPluginNova/VanillaAsset.cs. GPL-3.0-only.
using Twitch;
namespace InnerContext.Runtime;
public static class VanillaAsset
{
    public static bool IsReady => NebulaAsset.IsReady && StandardTextPrefab && PopUpBackSprite && FullScreenSprite && TextButtonSprite && CloseButtonSprite;
    public static Sprite PopUpBackSprite { get; private set; } = null!;
    public static Sprite FullScreenSprite { get; private set; } = null!;
    public static Sprite TextButtonSprite { get; private set; } = null!;
    public static Sprite CloseButtonSprite { get; private set; } = null!;
    public static TextMeshPro StandardTextPrefab { get; private set; } = null!;
    public static PlayerCustomizationMenu PlayerOptionsMenuPrefab { get; private set; } = null!;
    public static Material StandardMaskedFontMaterial => UnityHelper.FindAsset<Material>("LiberationSans SDF - BlackOutlineMasked") ?? StandardTextPrefab.fontMaterial;
    public static Material OblongMaskedFontMaterial => UnityHelper.FindAsset<Material>("Brook Atlas Material Masked") ?? StandardMaskedFontMaterial;
    public static TMP_FontAsset VersionFont => UnityHelper.FindAsset<TMP_FontAsset>("Barlow-Medium SDF") ?? StandardTextPrefab.font;
    public static TMP_FontAsset PreSpawnFont => UnityHelper.FindAsset<TMP_FontAsset>("DIN_Pro_Bold_700 SDF") ?? StandardTextPrefab.font;
    public static TMP_FontAsset BrookFont => UnityHelper.FindAsset<TMP_FontAsset>("Brook SDF") ?? StandardTextPrefab.font;
    private static AudioClip? selectClip, hoverClip;
    public static void PlaySelectSE() { selectClip ??= UnityHelper.FindAsset<AudioClip>("UI_Select"); if(selectClip && SoundManager.Instance) SoundManager.Instance.PlaySound(selectClip,false,.8f); }
    public static void PlayHoverSE() { hoverClip ??= UnityHelper.FindAsset<AudioClip>("UI_Hover"); if(hoverClip && SoundManager.Instance) SoundManager.Instance.PlaySound(hoverClip,false,.8f); }
    public static bool TryInitialize()
    {
        if(IsReady) return true;
        if(!TwitchManager.Instance || TwitchManager.Instance.transform.childCount==0) return false;
        var popup=TwitchManager.Instance.transform.GetChild(0);
        if(popup.childCount < 4) return false;
        var text=popup.GetChild(1).GetComponent<TextMeshPro>();
        var background=popup.GetChild(3).GetComponent<SpriteRenderer>();
        var button=popup.GetChild(2).GetComponent<SpriteRenderer>();
        var screen=popup.GetChild(0).GetComponent<SpriteRenderer>();
        if(!text || !background || !button || !screen) return false;
        var close=UnityHelper.FindAsset<Sprite>("closeButton"); if(!close) return false;
        PopUpBackSprite=background.sprite.MarkDontUnload(); TextButtonSprite=button.sprite.MarkDontUnload(); FullScreenSprite=screen.sprite.MarkDontUnload(); CloseButtonSprite=close.MarkDontUnload();
        if(!StandardTextPrefab)
        {
            StandardTextPrefab=UnityEngine.Object.Instantiate(text,(Transform)null!); StandardTextPrefab.name="InnerContext.TextPrefab";
            if(StandardTextPrefab.spriteAnimator) UnityEngine.Object.Destroy(StandardTextPrefab.spriteAnimator);
            StandardTextPrefab.gameObject.SetActive(false); StandardTextPrefab.gameObject.MarkDontUnload();
        }
        PlayerOptionsMenuPrefab=UnityHelper.FindAsset<PlayerCustomizationMenu>("LobbyPlayerCustomizationMenu")!;
        NebulaAsset.Initialize(); return IsReady;
    }
    /// <summary>Instantiate an active UI text object from the inactive persistent prefab.</summary>
    public static TextMeshPro InstantiateText(Transform? parent = null)
    {
        if (!IsReady) throw new InvalidOperationException("UI text assets are not ready. Use UIHost.WhenReady.");
        var text = UnityEngine.Object.Instantiate(StandardTextPrefab, parent);
        text.gameObject.layer = LayerExpansion.GetUILayer();
        text.gameObject.SetActive(true);
        return text;
    }

    public static ShipStatus[] MapAsset { get; } = new ShipStatus[6];
    public static IEnumerator LoadMaps()
    {
        while(!AmongUsClient.Instance) yield return null;
        var prefabs=AmongUsClient.Instance.ShipPrefabs;
        for(int i=0;i<MapAsset.Length && i<prefabs.Count;i++)
        {
            if(i==3 || MapAsset[i]) continue;
            var handle=UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<GameObject>(prefabs[i].RuntimeKey);
            while(!handle.IsDone) yield return null;
            if(handle.Result) MapAsset[i]=handle.Result.GetComponent<ShipStatus>();
        }
    }
    private static ShipStatus GetMap(byte id) => id<MapAsset.Length && MapAsset[id] ? MapAsset[id] : throw new InvalidOperationException("Map assets are not ready. Await UIHost.WhenMapsReady before using minimaps.");
    public static Material GetMapMaterial() => GetMap(0).MapPrefab.ColorControl.gameObject.GetComponent<SpriteRenderer>().material;
    public static VVector2 GetMapCenter(byte id) => GetMap(id).MapPrefab.transform.GetChild(5).localPosition;
    public static float GetMapScale(byte id) => GetMap(id).MapScale;
    public static VVector2 ConvertToMinimapPos(VVector2 p, byte id) => p/GetMapScale(id)+GetMapCenter(id);
    public static VVector2 ConvertToMinimapPos(VVector2 p,VVector2 center,float scale) => p/scale+center;
    public static UnityEngine.Color MapBlue => new(.05f,.2f,1f,1f);
    private const string ClickMaskName="InnerContext.ScrollClickMask";
    static public Scroller GenerateScroller(VVector2 size, Transform transform, VVector3 scrollBarLocalPos, Transform target, FloatRange bounds, float scrollerHeight)
    {
        PlayerOptionsMenuPrefab = PlayerOptionsMenuPrefab ? PlayerOptionsMenuPrefab : UnityHelper.FindAsset<PlayerCustomizationMenu>("LobbyPlayerCustomizationMenu") ?? throw new InvalidOperationException("LobbyPlayerCustomizationMenu prefab is not loaded.");
        var barBack = GameObject.Instantiate(PlayerOptionsMenuPrefab.transform.GetChild(4).FindChild("UI_ScrollbarTrack").gameObject, transform);
        var bar = GameObject.Instantiate(PlayerOptionsMenuPrefab.transform.GetChild(4).FindChild("UI_Scrollbar").gameObject, transform);
        barBack.transform.localPosition = scrollBarLocalPos + new VVector3(0.12f, 0f, 0f);
        bar.transform.localPosition = scrollBarLocalPos;

        var scrollBar = bar.GetComponent<Scrollbar>();

        var scroller = UnityHelper.CreateObject<Scroller>("Scroller", transform, new(0, 0, 5));
        var collider = scroller.gameObject.AddComponent<BoxCollider2D>();
        collider.size = size;

        scrollBar.parent = scroller;
        scrollBar.graphic = bar.GetComponent<SpriteRenderer>();
        scrollBar.trackGraphic = barBack.GetComponent<SpriteRenderer>();
        scrollBar.trackGraphic.size = new Vector2(scrollBar.trackGraphic.size.x, scrollerHeight);

        var ratio = scrollerHeight / 3.88f;

        scroller.Inner = target;
        scroller.SetBounds(bounds, null);
        scroller.allowY = true;
        scroller.allowX = false;
        scroller.ScrollbarYBounds = new FloatRange(-1.8f * ratio + scrollBarLocalPos.y + 0.4f, 1.8f * ratio + scrollBarLocalPos.y - 0.4f);
        scroller.ScrollbarY = scrollBar;
        scroller.active = true;

        scroller.name = ClickMaskName;
        var instanceId = scroller.gameObject.GetInstanceID();
        var buttonManager = PassiveButtonManager.Instance;
        var predicate = (Il2CppSystem.Predicate<PassiveUiElement>)(b => b != null && b && b.isActiveAndEnabled && b.name == ClickMaskName);
        scroller.gameObject.AddComponent<ScriptBehaviour>().UpdateHandler += () =>
        {
            var found = buttonManager.Buttons.Find(predicate);
            if (found.AsBoolFast() && found.gameObject.GetInstanceID() == instanceId)
            {
                scroller.MouseMustBeOverToScroll = false;
                collider.size = size;
            }
            else
            {
                scroller.MouseMustBeOverToScroll = true;
                collider.size = Vector2.zero;
                scroller.mouseOver = false;
            }
        };

        //scroller.Colliders = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Collider2D>(new Collider2D[] { hitBox });

        scroller.ScrollToTop();

        return scroller;
    }

}
