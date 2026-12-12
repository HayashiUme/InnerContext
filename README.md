# InnerContext

InnerContext packages Nebula UI code as a BepInEx plugin that other Among Us mods can reference. The UI code comes from `NebulaPluginNova/Modules/MetaWidget`, `Modules/MetaScreen.cs`, `Utilities/SpriteLoader.cs`, and the associated Virial interfaces. The project includes the new `GUIWidget`, the legacy `MetaWidgetOld`, `MetaScreen`, and `HudGrid`. TitlePart is omitted.

## Referencing from another project

Build the NuGet package with `dotnet pack InnerContext/InnerContext.csproj -c Release -o packages`. Add the resulting `packages` directory as a NuGet source, then add the package reference below. The consuming project also needs compile-time references to BepInEx IL2CPP, Reactor, and the game assemblies. See `InnerContext.Example.csproj` for package versions. Install `InnerContext.dll` in `BepInEx/plugins` at runtime.

```xml
<ItemGroup>
  <PackageReference Include="InnerContext" Version="1.0.0-dev" />
</ItemGroup>
```

Declare `[BepInDependency(InnerContext.InnerContextPlugin.Id)]` on the plugin class. Create UI on the Unity main thread. `UIHost.IsReady` indicates that game UI resources have initialized, and `UIHost.WhenReady` registers a callback for initialization. The current scene also needs a UI camera when creating a window.

```csharp
using InnerContext.Compat;
using InnerContext.Media;
using InnerContext.Runtime;
using InnerContext.Text;
using InnerContext.UI;
using GUI = InnerContext.Media.GUI;

public static class MyPanel
{
    public static void Open()
    {
        if (!UIHost.IsReady) return;
        var window = MetaScreen.OpenWindow(new Vector2(6f, 3f));
        var gui = GUI.API;
        var text = gui.GetAttribute(AttributeParams.StandardBaredBoldNonFlexible);
        var content = gui.VerticalHolder(GUIAlignment.Center,
            gui.RawText(GUIAlignment.Center, text, "Hello"),
            gui.VerticalMargin(0.2f),
            gui.RawButton(GUIAlignment.Center, text, "Close", button => window.CloseScreen()));
        window.SetWidget(content, new Vector2(0.5f, 0.5f), out _);
    }
}
```

`OpenWindow` uses a modern background and the UI camera. `GenerateWindow` retains the interface for specifying the parent, position, background, and mask. Use `StandardBared*` text attributes for unmasked windows, and set `AsMaskedButton = false` when directly creating an unmasked modern button. `UIOptions.BlockPlayerMovement` controls movement while a window is open and defaults to `true`.

The source is based on [Nebula-Public](https://github.com/Dolly1016/Nebula-Public). The project is distributed under the GPL-3.0 `LICENSE` in this repository.
