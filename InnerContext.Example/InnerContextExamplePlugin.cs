using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using InnerContext.Compat;
using InnerContext.Media;
using InnerContext.Runtime;
using InnerContext.Text;
using InnerContext.UI;
using InnerContext.Utilities;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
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
    public override bool Unload() { harmony?.UnpatchSelf(); ExampleUpperRightButtons.Close(); ExamplePanel.Close(); return base.Unload(); }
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

    public static bool IsOpen => window;

    public static void OpenOrToggle()
    {
        if (window) { Close(); return; }
        if (!UIHost.IsReady) { UIHost.LogError("InnerContext UI assets are not ready yet; retry shortly."); return; }
        window = MetaScreen.OpenWindow(new VVector2(8.2f, 4.6f));
        window.SetWidget(BuildPage(0), new VVector2(.5f, .5f), out _);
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
            var tabAttribute = new TextAttribute(api.GetAttribute(AttributeParams.StandardBaredBoldNonFlexible))
            { Size = new InnerContext.Compat.Size(1.55f, .5f) };
            tabs[i] = new GUIModernButton(GUIAlignment.Center, tabAttribute, new RawTextComponent(titles[i]))
            {
                AsMaskedButton = false,
                SelectedDefault = active == tab,
                OnClick = clickable => { if (window) window.SetWidget(BuildPage(tab), new VVector2(.5f, .5f), out _); }
            };
        }
        var tabRow=api.HorizontalHolder(GUIAlignment.Center,tabs,.62f);
        var headingAttribute=new TextAttribute(api.GetAttribute(AttributeParams.StandardBaredBoldLeftNonFlexible))
        { Size=new InnerContext.Compat.Size(7.2f,.58f) };
        var bodyAttribute=new TextAttribute(api.GetAttribute(AttributeParams.StandardBaredLeftNonFlexible))
        { Size=new InnerContext.Compat.Size(7.2f,.52f), Wrapping=true };
        return api.VerticalHolder(GUIAlignment.Center,7.4f,
            new GUIButtonGroup(tabRow),
            api.VerticalMargin(.24f),
            api.RawText(GUIAlignment.Left,headingAttribute,titles[active]),
            api.RawText(GUIAlignment.Left,bodyAttribute,details[active]),
            api.RawText(GUIAlignment.Left,bodyAttribute,secondary[active]));
    }
}

/// <summary>Creates a Nebula-style upper-right row for the lobby HUD.</summary>
internal static class ExampleUpperRightButtons
{
    private static UpperRightButtons? row;
    private static HudManager? owner;
    private static PassiveButton? friendsButton;
    private static PassiveButton? mapButton;
    private static PassiveButton? settingsButton;
    private static PassiveButton? chatButton;

    public static void Update()
    {
        var hud = HudManager.Instance;
        if (!LobbyBehaviour.Instance || !PlayerControl.LocalPlayer || !hud || !hud.UICamera)
        {
            Close();
            return;
        }

        if (!row || owner != hud)
        {
            Close();
            row = UpperRightButtons.Create(hud);
            owner = hud;
            row.AddButton(100, 0, ExamplePanel.OpenOrToggle, selected: () => ExamplePanel.IsOpen);
        }

        var friends = hud.GetComponentInChildren<FriendsListButton>();
        Register(ref friendsButton, friends && friends.Button ? friends.Button.GetComponent<PassiveButton>() : null, 0);
        Register(ref mapButton, hud.MapButton, 1);
        Register(ref settingsButton, hud.SettingsButton ? hud.SettingsButton.GetComponent<PassiveButton>() : null, 5);
        Register(ref chatButton, hud.Chat ? hud.Chat.chatButton : null, 10);
    }

    private static void Register(ref PassiveButton? registered, PassiveButton? button, int priority)
    {
        if (registered || !button || !row) return;
        row.RegisterExisting(button, priority);
        registered = button;
    }

    public static void Close()
    {
        if (row) UnityEngine.Object.Destroy(row.gameObject);
        row = null;
        owner = null;
        friendsButton = null;
        mapButton = null;
        settingsButton = null;
        chatButton = null;
    }
}

[HarmonyPatch(typeof(ControllerManager),nameof(ControllerManager.Update))]
internal static class ControllerManagerExamplePatch
{
    private static void Postfix(ControllerManager __instance)
    {
        try
        {
            ExampleUpperRightButtons.Update();
            if (!LobbyBehaviour.Instance || !PlayerControl.LocalPlayer) { ExamplePanel.Close(); return; }
            if (Input.GetKeyDown(KeyCode.K) && !TextField.AnyoneValid &&
                !(HudManager.Instance && HudManager.Instance.Chat && HudManager.Instance.Chat.IsOpenOrOpening))
                ExamplePanel.OpenOrToggle();
        }
        catch(Exception error) { InnerContextExamplePlugin.PluginLog.LogError(error); }
    }
}
