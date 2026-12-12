using BepInEx.Logging;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using Reactor.Utilities;
using InnerContext.Media;
namespace InnerContext.Runtime;
public static class UIHost
{
    internal static ManualLogSource? Logger;
    public static bool IsReady => VanillaAsset.IsReady;
    public static bool MapsReady { get; internal set; }
    public static event Action? Ready;
    public static void WhenReady(Action action) { if(IsReady) action(); else Ready+=action; }
    public static IEnumerator WhenMapsReady() { while(!MapsReady) yield return null; }
    internal static void AnnounceReady() { var actions=Ready; Ready=null; if(actions!=null) foreach(Action action in actions.GetInvocationList()) { try { action(); } catch(Exception e) { LogError(e); } } }
    public static void LogError(object error) => Logger?.LogError(error);
    private static UIRuntime? host;
    internal static void EnsureStarted()
    {
        if(host) return;
        host=UnityHelper.CreateObject<UIRuntime>("InnerContext.Runtime",null,new(0,0,0));
        UnityEngine.Object.DontDestroyOnLoad(host.gameObject);
    }
    public static void Shutdown() { if(host) UnityEngine.Object.Destroy(host.gameObject); host=null; Ready=null; }
}
public class UIRuntime : MonoBehaviour
{
    static UIRuntime() => ClassInjector.RegisterTypeInIl2Cpp<UIRuntime>();
    public static UIRuntime Instance { get; private set; } = null!;
    private MouseOverPopup? popup;
    private MouseOverPopup Popup => popup ? popup! : popup = UnityHelper.CreateObject<MouseOverPopup>("InnerContext.Tooltip", transform, new(0,0,0));
    private readonly List<(GameObject root,PassiveButton? close)> windows=new();
    private sealed record Sticker(GUIWidget Widget,VVector2 Position,Func<bool> Dead,Func<bool> Visible) { public MetaScreen? Screen; }
    private readonly List<Sticker> stickers=new();
    private bool initializing;
    private float nextAttempt;
    public bool HasSomeUI => windows.Any(w=>w.root && w.root.activeInHierarchy);
    public PassiveUiElement? HelpRelatedObject => popup ? popup.RelatedObject : null;
    public void Awake() { Instance=this; }
    public void Update()
    {
        if(!UIHost.IsReady && !initializing && Time.unscaledTime >= nextAttempt)
        {
            nextAttempt = Time.unscaledTime + 1f;
            try { if(VanillaAsset.TryInitialize()) { initializing=true; popup=UnityHelper.CreateObject<MouseOverPopup>("InnerContext.Tooltip",transform,new(0,0,0)); UIHost.AnnounceReady(); Coroutines.Start(LoadMaps()); } }
            catch(Exception ex) { UIHost.LogError(ex); }
        }
        windows.RemoveAll(w=>!w.root);
        var visibleWindows = windows.Where(w => w.root.activeInHierarchy).ToArray();
        for (int i = 0; i < visibleWindows.Length; i++)
        {
            var root = visibleWindows[i].root.transform;
            var camera = UnityHelper.FindCamera(root.gameObject.layer);
            if (!camera) continue;
            float nearest = camera.nearClipPlane + 1f;
            float farthest = Mathf.Max(nearest, camera.farClipPlane - 1f);
            float depth = Mathf.Clamp(250f, nearest, farthest);
            float spacing = Mathf.Min(30f, (depth - nearest) / (visibleWindows.Length + 1));
            var local = camera.transform.InverseTransformPoint(root.position);
            local.z = depth - i * spacing;
            root.position = camera.transform.TransformPoint(local);
            if (visibleWindows[i].close) visibleWindows[i].close!.gameObject.SetActive(i == visibleWindows.Length - 1);
        }
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            var top=windows.LastOrDefault(w=>w.root && w.root.activeInHierarchy);
            if(top.root) { if(top.close) top.close.OnClick.Invoke(); else UnityEngine.Object.Destroy(top.root); }
            HideHelpWidget();
        }
        foreach(var sticker in stickers.ToArray())
        {
            if(sticker.Dead()) { if(sticker.Screen) sticker.Screen.CloseScreen(); stickers.Remove(sticker); continue; }
            bool visible=sticker.Visible();
            if(!sticker.Screen && visible) { var camera=UnityHelper.FindCamera(LayerExpansion.GetUILayer()); if(!camera) continue; sticker.Screen=MetaScreen.GenerateScreen(new(7,4),camera.transform,new(sticker.Position.x,sticker.Position.y,-50),BackgroundSetting.Off,false,false); sticker.Screen.SetWidget(sticker.Widget,new VVector2(.5f,.5f),out _); }
            if(sticker.Screen) sticker.Screen.transform.parent.gameObject.SetActive(visible);
        }
    }
    private IEnumerator LoadMaps() { yield return VanillaAsset.LoadMaps(); UIHost.MapsReady=true; }
    public void RegisterUI(GameObject root, PassiveButton? close) { if(!windows.Any(w=>w.root==root)) windows.Add((root,close)); }
    public void CloseAllUI() { foreach(var w in windows) if(w.root) UnityEngine.Object.Destroy(w.root); windows.Clear(); HideHelpWidget(); }
    public void SetHelpWidget(PassiveUiElement? related,GUIWidget? widget,bool followMouseCursor=false) { Popup.SetWidget(related,widget,followMouseCursor); }
    public void SetHelpWidget(PassiveUiElement? related,IMetaWidgetOld? widget) { Popup.SetWidgetOld(related,widget); }
    public void HideHelpWidget() { if(popup) popup.SetWidget(null,null); }
    public void HideHelpWidgetIf(PassiveUiElement? related) { if(popup && popup.RelatedObject==related) HideHelpWidget(); }
    public void ShowSticker(GUIWidget widget,float duration,VVector2 position) { float until=Time.time+duration; ShowSticker(widget,position,()=>Time.time>=until,()=>true); }
    public void ShowSticker(GUIWidget widget,VVector2 position,Func<bool> dead,Func<bool> predicate) => stickers.Add(new(widget,position,dead,predicate));
    public void OnDestroy() { CloseAllUI(); foreach(var s in stickers) if(s.Screen) s.Screen.CloseScreen(); if(popup) UnityEngine.Object.Destroy(popup.gameObject); stickers.Clear(); }
}
[HarmonyPatch(typeof(MainMenuManager),nameof(MainMenuManager.Start))]
internal static class MainMenuAssetPatch { private static void Postfix() => UIHost.EnsureStarted(); }

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CanMove), MethodType.Getter)]
internal static class ModalMovementPatch
{
    private static void Postfix(PlayerControl __instance, ref bool __result)
    {
        if (__instance == PlayerControl.LocalPlayer && UIOptions.BlockPlayerMovement && UIRuntime.Instance && UIRuntime.Instance.HasSomeUI)
            __result = false;
    }
}
