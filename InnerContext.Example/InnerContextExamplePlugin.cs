using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using InnerContext.Compat;
using InnerContext.Media;
using InnerContext.Runtime;
using InnerContext.Text;
using InnerContext.UI;
using UnityEngine;
using UnityEngine.Events;
using GUI = InnerContext.Media.GUI;
using VVector2 = InnerContext.Compat.Vector2;
using VVector3 = InnerContext.Compat.Vector3;

namespace InnerContext.Example;

[BepInAutoPlugin]
[BepInProcess("Among Us.exe")]
[BepInDependency(InnerContextPlugin.Id)]
public partial class InnerContextExamplePlugin : BasePlugin
{
    public static BepInEx.Logging.ManualLogSource PluginLog { get; private set; } = null!;
    private Harmony harmony = null!;
    public override void Load() { PluginLog = Log; harmony = new Harmony(Id); harmony.PatchAll(); }
    public override bool Unload() { harmony?.UnpatchSelf(); ExamplePanel.Close(); return base.Unload(); }
}

/// <summary>Demonstrates Nebula's new MetaScreen + GUIWidget API using four live tabs.</summary>
internal static class ExamplePanel
{
    private static MetaScreen? window;
    private static readonly string[] titles = { "Welcome", "Widgets", "Grid", "About" };
    private static readonly string[] details =
    {
        "This panel is built from Nebula's reusable GUI widgets.",
        "Text, buttons, images, fields and overlays are composable widgets.",
        "Use HorizontalHolder, VerticalHolder and Arrange for layout.",
        "InnerContext separates this UI system from Nebula's game logic."
    };
    private static readonly string[] secondary =
    {
        "Choose a tab above to replace both lines of content.",
        "Each widget is generated into a live Unity GameObject tree.",
        "HudGrid is the separate prefab-based in-game HUD layout API.",
        "This is a minimal consumer plugin referencing InnerContext.dll."
    };

    public static void OpenOrToggle()
    {
        InnerContextExamplePlugin.PluginLog.LogInfo("OpenOrToggle called");
        if(window && window.transform.parent && window.transform.parent.gameObject)
        {
            window.transform.parent.gameObject.SetActive(!window.transform.parent.gameObject.activeSelf);
            return;
        }
        if(!UIHost.IsReady) { UIHost.LogError("InnerContext UI assets are not ready yet; retry shortly."); return; }
        var camera=Camera.main;
        if(!camera) { UIHost.LogError("Cannot open the example panel because Camera.main is unavailable."); return; }
        // A HudManager parent is not camera-locked in the movable player scene. The game parents
        // camera-fixed minigames and panels to Camera.main.transform, so use the same coordinate space.
        window = MetaScreen.GenerateWindow(new VVector2(8.2f,4.6f),camera.transform,VVector3.Zero,false,true,true,BackgroundSetting.Modern,true);
        window.SetWidget(BuildPage(0),new VVector2(.5f,.5f),out _);
    }

    public static void Close()
    {
        if(window) window.CloseScreen();
        window=null;
    }

    private static GUIWidget BuildPage(int active)
    {
        var api=GUI.API;
        var tabs=new GUIWidget[titles.Length];
        for(var i=0;i<tabs.Length;i++)
        {
            var tab=i;
            var tabAttribute=new TextAttribute(api.GetAttribute(AttributeParams.StandardBoldNonFlexible)) { Size=new InnerContext.Compat.Size(1.55f,.5f) };
            tabs[i]=api.RawButton(GUIAlignment.Center,tabAttribute,titles[i],button=>
            {
                if(window) window.SetWidget(BuildPage(tab),new VVector2(.5f,.5f),out _);
            });
        }
        var tabRow=api.HorizontalHolder(GUIAlignment.Center,tabs,.62f);
        var headingAttribute=new TextAttribute(api.GetAttribute(AttributeParams.StandardBoldLeftNonFlexible))
        { Size=new InnerContext.Compat.Size(7.2f,.58f) };
        var bodyAttribute=new TextAttribute(api.GetAttribute(AttributeParams.StandardLeftNonFlexible))
        { Size=new InnerContext.Compat.Size(7.2f,.52f), Wrapping=true };
        var activeLabel=new TextAttribute(api.GetAttribute(AttributeParams.StandardBaredBoldNonFlexible));
        return api.VerticalHolder(GUIAlignment.Center,7.4f,
            tabRow,
            api.VerticalMargin(.24f),
            api.RawText(GUIAlignment.Left,activeLabel,$"TAB 0{active+1}  /  04"),
            api.RawText(GUIAlignment.Left,headingAttribute,titles[active]),
            api.RawText(GUIAlignment.Left,bodyAttribute,details[active]),
            api.RawText(GUIAlignment.Left,bodyAttribute,secondary[active]));
    }
}

[HarmonyPatch(typeof(ControllerManager),nameof(ControllerManager.Update))]
internal static class ControllerManagerExamplePatch
{
    private static void Postfix(ControllerManager __instance)
    {
        try
        {
            if ((Input.GetKeyDown(KeyCode.K))) ExamplePanel.OpenOrToggle();
        }
        catch(Exception error) { InnerContextExamplePlugin.PluginLog.LogError(error); }
    }
}
