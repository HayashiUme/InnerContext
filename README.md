# InnerContext

InnerContext packages Nebula UI code as a BepInEx plugin that other Among Us mods can reference. The UI code comes from `NebulaPluginNova/Modules/MetaWidget`, `Modules/MetaScreen.cs`, `Utilities/SpriteLoader.cs`, and the associated Virial interfaces. The project includes the new `GUIWidget`, the legacy `MetaWidgetOld`, `MetaScreen`, and `HudGrid`. TitlePart is omitted.

The project uses PNG images and UI prefabs provided by the game. It does not load an AssetBundle. `InnerContext.dll` does not depend on Nebula or GMIA assemblies.

## Build and run the example

```powershell
dotnet restore InnerContext.slnx
dotnet build InnerContext.slnx -c Release --no-restore
```

Place `InnerContext/bin/Release/net6.0/InnerContext.dll` and `InnerContext.Example/bin/Release/net6.0/InnerContext.Example.dll` in `BepInEx/plugins`. The runtime requires BepInEx IL2CPP and Reactor, and a game version matching the referenced game assemblies.

In the lobby, click the example button in the upper-right corner to open the window. Click it again, press K or Escape, or use the close button to close it. K also opens the window. The example places the friends, map, settings, and chat buttons in the same upper-right row. Its four tabs use Nebula modern buttons and a button group, and clicking a tab updates the text. K is ignored while chat or an InnerContext text field is active. The window is positioned using the UI camera and blocks player movement by default while open.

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

## Upper-right button example

`InnerContext.Example/UpperRightButtons.cs` implements a Nebula-style upper-right button row in the example plugin, using two PNGs embedded in the example assembly. `InnerContextExamplePlugin.cs` creates the row in the lobby, adds the existing buttons, and opens the panel with the example button. Other projects can use this example as a reference when implementing their own buttons with InnerContext image loading and UI APIs.

## Images and other controls

`InnerContext.Media.Image` and `MultiImage` represent images. `InnerContext.Utilities.SpriteLoader` supports embedded resources, files, streams, and divided images. Use an overload with an `Assembly` parameter for images embedded in the consuming assembly. Modern buttons, scroll views, dynamic scrolling, images, text input, frames, percentage backgrounds, and legacy window components are in `InnerContext.UI`. Consumers can explicitly call `HudGrid.Attach(hud)` to enable Nebula-style HUD layout, which adjusts native HUD buttons. Integrate translations through `UIOptions.TranslationProvider`.

## Features requiring external resources

Regular windows, the example, and the upper-right buttons use PNGs embedded in their respective projects and existing game resources. Some Nebula features originally depended on AssetBundle resources, resulting in the following limitations.

- The legacy map widget `MetaWidgetOld.Image.AsMapImage` calls `NebulaAsset.GetMapSprite` and requires the resulting sprite from `NebulaAsset.MapSpriteProvider`. Nebula loads map prefabs in `Load` and `GetMapSprite` in `NebulaPluginNova/NebulaAsset.cs` and composes their children according to the mask. The asset names are `SkeldDivMap`, `MIRADivMap`, `PolusDivMap`, `AirshipDivMap`, `FungleDivMap`, `FungleDivMapLab`, `FungleDivMapModified`, `FungleDivMapModifiedLab`, `FungleDivMapMidnight`, `FungleDivMapMidnightLab`, `FungleDivMapPoisoned`, and `FungleDivMapPoisonedLab`. Reproducing the mask behavior requires each layer image, its order, and relative position. A single combined PNG can display only a fixed state.
- `MetaScreen.SetBackImage(..., grayout: true)` originally used the `Sprites-White` shader. An equivalent shader can be supplied through `NebulaAsset.WhiteShader`. Without one, the background still appears without the effect. Extracting a PNG alone cannot reproduce the shader.
- `AssetTextureLoader` originally loaded named textures from the bundle. It now uses `NebulaAsset.TextureProvider`. Regular PNGs can be loaded directly with resource or file image loaders.

The source is based on Nebula-Public / NebulaPluginNova and NebulaAPI. The project is distributed under the GPL-3.0 `LICENSE` in this repository.
