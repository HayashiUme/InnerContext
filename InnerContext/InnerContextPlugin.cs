using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Reactor;
using Reactor.Networking;
using Reactor.Networking.Attributes;
using Reactor.Utilities;

namespace InnerContext;

[BepInAutoPlugin]
[BepInProcess("Among Us.exe")]
[BepInDependency(ReactorPlugin.Id)]
[ReactorModFlags(ModFlags.None)]
public partial class InnerContextPlugin : BasePlugin
{
    public Harmony Harmony { get; } = new(Id);

    public override void Load()
    {
        UIHost.Logger = Log;
        Harmony.PatchAll();
        UIHost.EnsureStarted();
        ReactorCredits.Register<InnerContextPlugin>(location => location is ReactorCredits.Location.MainMenu);
    }

    public override bool Unload()
    {
        UIHost.Shutdown();
        Harmony.UnpatchSelf();
        return base.Unload();
    }
}
