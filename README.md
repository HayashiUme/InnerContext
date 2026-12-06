# InnerContext

InnerContext is an API which Imitate to Official UI Style

## UI surface

- `InnerContext.Media.GUI` and `GUIWidget` — A composable text, buttons, images, fields, scrolling, framing, layout, and replaceable views.
- `InnerContext.UI.MetaScreen` — screen/window generation, modern/legacy backgrounds, masks, close controls and widget replacement.
- `InnerContext.UI.HudGrid` / `HudContent` — A prefab-backed HUD content placement; the grid attaches when `HudManager.Start` runs. Register or create content through `HudGrid` after the in-game HUD exists.
- `InnerContext.Utilities.SpriteLoader` and `Image` — lazy embedded, disk, stream, divided and expandable sprite loaders. For a consumer assembly's embedded resource, pass `typeof(MyPlugin).Assembly` to `SpriteLoader.FromResource(...)`, `DividedSpriteLoader.FromResource(...)`, or `DividedExpandableSpriteLoader.FromResource(...)`. Resource names must be their manifest names (usually `RootNamespace.Folder.File.png`).
- `InnerContext.Runtime.UIHost` — readiness/lifetime hooks. Use `UIHost.WhenReady(...)` before creating widgets/screens; use `UIHost.WhenMapsReady()` before APIs that need asynchronously loaded map assets. Configure optional localization and providers via `UIOptions`.

## Minimal consumer example

```csharp
using InnerContext.Compat;
using InnerContext.Media;
using InnerContext.Runtime;
using InnerContext.Text;
using InnerContext.UI;

UIHost.WhenReady(() =>
{
    var screen = MetaScreen.GenerateWindow(
        new Vector2(6f, 4f), null, new Vector3(0, 0, -20),
        withBlackScreen: true, closeOnClickOutside: true,
        background: BackgroundSetting.Modern);
    var gui = GUI.API;
    var content = gui.VerticalHolder(GUIAlignment.Center, 5.5f,
        gui.RawText(GUIAlignment.Center, gui.GetAttribute(AttributeParams.StandardBold), "Hello"),
        gui.RawButton(GUIAlignment.Center, gui.GetAttribute(AttributeParams.Standard), "Close", _ => screen.CloseScreen()));
    screen.SetWidget(content, out _);
});
```

## Credits
**[Nebula]**(https://github.com/Dolly1016/Nebula-Public) This project was split off from Nebula as a standalone project. The code has been reworked and exposed as an API so that any mod can use it.