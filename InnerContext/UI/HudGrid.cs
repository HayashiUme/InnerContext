using GUI = InnerContext.Media.GUI;
using Il2CppInterop.Runtime.Injection;
using HarmonyLib;
using ILifespan = InnerContext.Compat.ILifespan;
using InnerContext.Runtime;
using InnerContext.Utilities;
using UnityEngine;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;

namespace InnerContext.UI;

/// <summary>
/// Nebula-compatible HUD button layout. The layout algorithm is source-derived; game-owned
/// HudManager buttons are attached at HudManager.Start, while add-ons register HudContent.
/// </summary>
public sealed class HudGrid : MonoBehaviour
{
    private static readonly List<Il2CppArgument<HudContent>>[] contents = { new(), new() };
    private static int nextSubPriority;
    private Transform buttonsHolder = null!;
    private Transform staticButtonsHolder = null!;
    private bool lastSmallHud;
    private readonly bool[] contentsOccupyMultipleLines = { false, false };
    public static HudGrid? Instance { get; private set; }
    public static Func<bool> SmallHudProvider { get; set; } = () => false;
    public static Func<bool> MapOpenProvider { get; set; } = () => false;
    public static Func<int> ButtonArrangementProvider { get; set; } = () => 0;
    public static Func<bool> MeetingProvider { get; set; } = () => MeetingHud.Instance || ExileController.Instance;
    public static bool UseSmallerHud => SmallHudProvider();
    public IReadOnlyList<bool> ContentsOccupyMultipleLines => contentsOccupyMultipleLines;

    static HudGrid() => ClassInjector.RegisterTypeInIl2Cpp<HudGrid>();

    public static HudGrid? Attach(HudManager? manager = null)
    {
        manager ??= HudManager.Instance;
        if (!manager) return null;
        var found = manager.GetComponent<HudGrid>();
        return found ? found : manager.gameObject.AddComponent<HudGrid>();
    }

    public void Awake()
    {
        Instance = this;
        var manager = GetComponent<HudManager>();
        if (!manager) { enabled = false; return; }
        var buttonParent = manager.UseButton.transform.parent;
        buttonParent.localPosition = Vector3.zero;
        buttonParent.name = "Buttons";
        var arrange = buttonParent.GetComponent<GridArrange>(); if (arrange) Destroy(arrange);
        var aspect = buttonParent.GetComponent<AspectPosition>(); if (aspect) Destroy(aspect);
        buttonsHolder = buttonParent;
        staticButtonsHolder = CreateObject("StaticButtons", buttonParent.parent, new Vector3(0, 0, -90f)).transform;

        HudContent AddVanilla(GameObject obj, int priority)
        {
            var content = obj.GetComponent<HudContent>() ?? obj.AddComponent<HudContent>();
            content.SetPriority(priority);
            content.ActiveFunc = () => obj.activeSelf && !MapOpenProvider();
            RegisterContentToRight(content);
            return content;
        }
        AddVanilla(manager.UseButton.gameObject, 1000);
        AddVanilla(manager.PetButton.gameObject, 1000);
        AddVanilla(manager.ImpostorVentButton.gameObject, 997);
        AddVanilla(manager.ReportButton.gameObject, 999);
        AddVanilla(manager.SabotageButton.gameObject, 998);
        AddVanilla(manager.KillButton.gameObject, -1).MarkAsKillButtonContent();
        if (manager.ImpostorVentButton.cooldownTimerText && manager.KillButton.cooldownTimerText)
            manager.ImpostorVentButton.cooldownTimerText = Instantiate(manager.KillButton.cooldownTimerText, manager.ImpostorVentButton.transform);
    }

    private static GameObject CreateObject(string name, Transform? parent, Vector3 position)
    {
        var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.localPosition = position;
        if (parent) obj.layer = parent.gameObject.layer;
        return obj;
    }

    private void UpdateHudSize()
    {
        lastSmallHud = UseSmallerHud;
        var scale = lastSmallHud ? new Vector3(.72f, .72f, 1) : Vector3.one;
        buttonsHolder.localScale = scale; staticButtonsHolder.localScale = scale;
    }

    public void LateUpdate()
    {
        if (UseSmallerHud != lastSmallHud) UpdateHudSize();
        contentsOccupyMultipleLines[0] = contentsOccupyMultipleLines[1] = false;
        for (int side = 0; side < 2; side++)
        {
            contents[side].RemoveAll(c => !c.Value);
            contents[side].Sort((a,b) => { var n = b.Value.Priority - a.Value.Priority; return n == 0 ? a.Value.SubPriority - b.Value.SubPriority : n; });
            if (contents[side].Count == 0) continue;
            bool killPosArranged = false; int row = 0, column = 0;
            bool Shown(HudContent c) => c.IsActive && (!MeetingProvider() || (c.gameObject.activeInHierarchy && c.IsStaticContent));
            for (int i = 0; i < contents[side].Count; i++)
            {
                var item = contents[side][i].Value;
                if (!Shown(item)) continue;
                if (row > 0) contentsOccupyMultipleLines[side] = true;
                if (item.ShouldBeInLastLine)
                {
                    var remaining = contents[side].Skip(i).Select(c => c.Value).Where(Shown).ToArray();
                    if (remaining.Length <= 3 - column)
                    {
                        foreach (var c in remaining) c.CurrentPos = new(column++, row);
                    }
                    else if (remaining.Length == 1) remaining[0].CurrentPos = new(column, row);
                    else
                    {
                        float width = 3 - column - 1, div = remaining.Length - 1;
                        if (width < .1f) width = Mathf.Min(div, 3) * .1f;
                        for (int j = 0; j < remaining.Length; j++) remaining[j].CurrentPos = new(column + width * j / div, row);
                    }
                    break;
                }
                if (!killPosArranged && item.MarkedAsKillButtonContent) { killPosArranged = true; item.CurrentPos = new(0, 1); continue; }
                item.CurrentPos = new(column, row);
                if (column < 2 && !item.OccupiesLine) column++;
                else { row++; column = row == 1 && killPosArranged ? 1 : 0; }
            }
        }
    }

    public void RegisterContentToLeft(Il2CppArgument<HudContent> content) => RegisterContent(content, true);
    public void RegisterContentToRight(Il2CppArgument<HudContent> content) => RegisterContent(content, false);
    public void RegisterContent(Il2CppArgument<HudContent> content, bool toLeft)
    {
        var target = contents[toLeft ? 0 : 1];
        if (!target.Any(c => c.Value == content.Value)) target.Add(content);
        content.Value.SetSide(toLeft);
        if (content.Value.IsStaticContent && staticButtonsHolder) content.Value.transform.SetParent(staticButtonsHolder, true);
    }
    internal int NextSubPriority() => nextSubPriority++;

    public static HudContent InstantiateContent(string name, bool isLeftSide = true, bool occupiesLine = false, bool asKillButtonContent = false, bool isStaticContent = false)
    {
        var parent = Instance ? Instance.buttonsHolder : HudManager.Instance ? HudManager.Instance.KillButton.transform.parent : null;
        if (!parent) throw new InvalidOperationException("HudGrid is not available until HudManager.Start.");
        var obj = CreateObject(name, parent, Vector3.zero);
        var content = obj.AddComponent<HudContent>(); content.OccupiesLine = occupiesLine; content.IsStaticContent = isStaticContent; content.MarkAsKillButtonContent(asKillButtonContent);
        Instance?.RegisterContent(new Il2CppArgument<HudContent>(content), isLeftSide); content.UpdateSubPriority();
        return content;
    }

    public static Transform InstantiateStretchContent(ILifespan lifespan, string name, bool isLeftSide, bool occupiesLine)
    {
        var holder = InstantiateContent(name, isLeftSide, occupiesLine, false, true);
        var lifespanHook = holder.gameObject.AddComponent<ScriptBehaviour>();
        lifespanHook.UpdateHandler += () => { if (lifespan.IsDeadObject && holder) Destroy(holder.gameObject); };
        var adjust = CreateObject("Adjust", holder.transform, Vector3.zero).transform;
        var behaviour = adjust.gameObject.AddComponent<ScriptBehaviour>();
        behaviour.UpdateHandler += () =>
        {
            if (MeetingProvider()) { adjust.localScale = new(.65f,.65f,1); adjust.localPosition = new(-.45f,-.37f,0); }
            else { adjust.localScale = Vector3.one; adjust.localPosition = Vector3.zero; }
        };
        return adjust;
    }
}

public sealed class HudContent : MonoBehaviour
{
    private int priority, subPriority;
    private bool isLeftSide, dirty = true, onKillButtonPos, shouldBeInLastLine;
    private Vector3 targetPosition;
    public Vector2 CurrentPos { get; set; }
    public bool OccupiesLine;
    public bool IsStaticContent;
    public bool ShouldBeInLastLine { get => !OccupiesLine && shouldBeInLastLine; set => shouldBeInLastLine = value; }
    public Func<bool>? ActiveFunc;
    public bool IsActive => ActiveFunc?.Invoke() ?? gameObject.activeSelf;
    public bool IsLeftSide => isLeftSide;
    public int Priority => (OccupiesLine ? 20000 : onKillButtonPos ? 10000 : 0) + priority;
    public int SubPriority => subPriority;
    public bool MarkedAsKillButtonContent => onKillButtonPos;

    static HudContent() => ClassInjector.RegisterTypeInIl2Cpp<HudContent>();
    private static float EdgeY => HudGrid.UseSmallerHud ? -(3f/.72f-.65f) : -(3f-.7f);
    private static float EdgeX => (HudGrid.UseSmallerHud ? 3f/.72f : 3f) * (float)Screen.width / Mathf.Max(1, Screen.height) - (HudGrid.UseSmallerHud ? .67f : .8f);
    public Vector3 ToLocalPos
    {
        get
        {
            var p = new Vector3((EdgeX-CurrentPos.x)*(isLeftSide?-1:1), EdgeY+CurrentPos.y, CurrentPos.x*.05f);
            int arrangement = HudGrid.ButtonArrangementProvider();
            if (!HudGrid.MeetingProvider() && ((arrangement == 1 && isLeftSide) || arrangement == 2)) p.y += .85f;
            return p;
        }
    }
    public HudContent SetPriority(int value) { priority=value; return this; }
    public HudContent UpdateSubPriority() { subPriority=HudGrid.Instance?.NextSubPriority() ?? 0; return this; }
    public void MarkAsKillButtonContent(bool mark=true) => onKillButtonPos=mark;
    public void SetSide(bool left) => isLeftSide=left;
    public void OnDisable() { CurrentPos=new(-1,-1); dirty=true; }
    public void Start() { CurrentPos=new(-1,-1); }
    public void LateUpdate()
    {
        if (CurrentPos.x < 0) return;
        targetPosition = ToLocalPos;
        if (dirty) { transform.localPosition=targetPosition; dirty=false; }
        else transform.localPosition += (targetPosition-transform.localPosition)*(Time.deltaTime*5.2f);
    }
}




/// <summary>Automatically installs Nebula-style grid placement when the vanilla HUD starts.</summary>
[HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
internal static class HudGridInitializationPatch
{
    private static void Postfix(HudManager __instance)
    {
        try { HudGrid.Attach(__instance); }
        catch (Exception error) { UIHost.LogError(error); }
    }
}
