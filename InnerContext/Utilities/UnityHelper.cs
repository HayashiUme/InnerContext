using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine.Events;
using Reactor.Utilities;
using Reactor.Utilities.Extensions;
namespace InnerContext.Utilities;

public static class LayerExpansion
{
    public static int GetUILayer() => LayerMask.NameToLayer("UI");
}
public static class UnityHelper
{
    public static GameObject CreateObject(string name, Transform? parent, VVector3 position, out Transform transform, int? layer = null)
    {
        var obj = new GameObject(name); transform = obj.transform;
        transform.SetParent(parent, false); transform.localPosition = position; transform.localScale = Vector3.one;
        obj.layer = layer ?? (parent ? parent.gameObject.layer : LayerExpansion.GetUILayer()); return obj;
    }
    public static GameObject CreateObject(string name, Transform? parent, VVector3 position, int? layer = null) => CreateObject(name, parent, position, out _, layer);
    public static T CreateObject<T>(string name, Transform? parent, VVector3 position, int? layer = null) where T : Component => CreateObject(name, parent, position, layer).AddComponent<T>();
    public static T CreateObject<T>(string name, Transform? parent, VVector3 position, out GameObject obj, int? layer = null) where T : Component { obj = CreateObject(name,parent,position,layer); return obj.AddComponent<T>(); }
    public static T CreateObject<T>(string name, Transform? parent, VVector3 position, out GameObject obj, out Transform transform, int? layer = null) where T : Component { obj = CreateObject(name,parent,position,out transform,layer); return obj.AddComponent<T>(); }
    public static SpriteRenderer CreateSpriteRenderer(string name, Transform? parent, Vector3 position, int? layer = null) { var r = CreateObject<SpriteRenderer>(name,parent,position,layer); r.sortingGroupOrder = 10; return r; }
    public static T? FindAsset<T>(string name) where T : Il2CppObjectBase
    {
        foreach(var asset in UnityEngine.Object.FindObjectsOfTypeIncludingAssets(Il2CppType.Of<T>()))
            if(asset && asset.name == name) return asset.Cast<T>();
        return null;
    }
    public static T MarkDontUnload<T>(this T obj) where T : UnityEngine.Object { if (obj is GameObject || obj is Component) UnityEngine.Object.DontDestroyOnLoad(obj); obj.hideFlags |= HideFlags.DontUnloadUnusedAsset | HideFlags.HideAndDontSave; return obj; }
    public static Camera? FindCamera(int layer)
    {
        if (layer == LayerExpansion.GetUILayer() && HudManager.Instance && HudManager.Instance.UICamera)
            return HudManager.Instance.UICamera;
        return Camera.allCameras.FirstOrDefault(c => c && c.enabled && (c.cullingMask & (1 << layer)) != 0);
    }
    public static Vector3 ScreenToWorldPoint(Vector3 p, int layer) => FindCamera(layer)?.ScreenToWorldPoint(p) ?? p;
    public static Vector3 WorldToScreenPoint(Vector3 p, int layer) => FindCamera(layer)?.WorldToScreenPoint(p) ?? p;
    public static PassiveButton SetUpButton(this GameObject obj, bool withSound = false, SpriteRenderer? buttonRenderer = null, VColor? defaultColor = null, VColor? selectedColor = null) => SetUpButton(obj,withSound,buttonRenderer != null ? new[]{buttonRenderer} : Array.Empty<SpriteRenderer>(),defaultColor,selectedColor);
    public static PassiveButton SetUpButton(this GameObject obj, bool withSound, SpriteRenderer[] renderers, VColor? defaultColor = null, VColor? selectedColor = null)
    {
        var b = obj.AddComponent<PassiveButton>(); b.OnClick = new(); b.OnMouseOver = new(); b.OnMouseOut = new();
        if (withSound) { b.OnClick.AddListener((UnityAction)VanillaAsset.PlaySelectSE); b.OnMouseOver.AddListener((UnityAction)VanillaAsset.PlayHoverSE); }
        var normal = defaultColor?.ToUnityColor() ?? UnityEngine.Color.white; var selected = selectedColor?.ToUnityColor() ?? UnityEngine.Color.green;
        foreach (var r in renderers) r.color = normal;
        b.OnMouseOut.AddListener((UnityAction)(() => { foreach(var r in renderers) if(r) r.color = normal; }));
        b.OnMouseOver.AddListener((UnityAction)(() => { foreach(var r in renderers) if(r) r.color = selected; })); return b;
    }
    public static void AddListener(this UnityEngine.UI.Button.ButtonClickedEvent e, Action action) => e.AddListener((UnityAction)action);
    public static void AddListener(this UnityEvent e, Action action) => e.AddListener((UnityAction)action);
    public static bool IsPiled(this PassiveButton button) => PassiveButtonManager.Instance && PassiveButtonManager.Instance.currentOver == button;
    public static void SetBothOrder(this SpriteRenderer renderer, int order) { renderer.sortingOrder=order; renderer.sortingGroupOrder=order; }
}
public static class RuntimeExtensions
{
    public static bool AsBoolFast(this UnityEngine.Object? obj) => obj != null && obj;
    public static Vector3 GetPositionFast(this Transform t) => t.position;
    public static Vector3 AsVector3(this Vector2 v, float z) => new(v.x,v.y,z);
    public static void Do<T>(this IEnumerable<T> source, Action<T> action) { foreach(var item in source) action(item); }
    public static byte[] ReadBytes(this Stream stream) { using var memory = new MemoryStream(); stream.CopyTo(memory); return memory.ToArray(); }
    public static IEnumerator WaitAsCoroutine(this Task task) { while(!task.IsCompleted) yield return null; task.GetAwaiter().GetResult(); }
    public static void StartOnScene(this IEnumerator routine) => Coroutines.Start(routine);
    public static string Bold(this string value) => "<b>"+value+"</b>";
    public static string Italic(this string value) => "<i>"+value+"</i>";
    public static void UseRoleIcon(this TMP_Text text) { if(UIOptions.RoleIconAsset) text.spriteAsset = UIOptions.RoleIconAsset; }
}
