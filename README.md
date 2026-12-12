# InnerContext

InnerContext 将 Nebula 的 UI 代码整理为可供其他 Among Us 模组引用的 BepInEx 插件。UI 源码来自 `NebulaPluginNova/Modules/MetaWidget`、`Modules/MetaScreen.cs`、`Utilities/SpriteLoader.cs` 和相关 Virial 接口。该项目包含新版 `GUIWidget`、旧版 `MetaWidgetOld`、`MetaScreen` 和 `HudGrid`。TitlePart 功能按要求省略。

项目使用 PNG 和游戏提供的 UI 预制资源，不加载 AssetBundle。`InnerContext.dll` 不依赖 Nebula 或 GMIA 的程序集。

## 编译和运行示例

```powershell
dotnet restore InnerContext.slnx
dotnet build InnerContext.slnx -c Release --no-restore
```

将 `InnerContext/bin/Release/net6.0/InnerContext.dll` 和 `InnerContext.Example/bin/Release/net6.0/InnerContext.Example.dll` 放入 `BepInEx/plugins`。运行环境需要 BepInEx IL2CPP 和 Reactor，并与项目引用的游戏程序集版本匹配。

进入 Lobby，点击右上角示例按钮打开窗口，再次点击按钮、按 K、Escape 或关闭按钮可关闭。也可以按 K 打开窗口。示例会将好友、地图、设置和聊天按钮加入同一右上角按钮行。四个 Tab 使用 Nebula 的现代按钮和按钮组，点击会更新文字。聊天或本库文本框处于输入状态时 K 不触发。示例窗口通过 UI 摄像头定位，打开时默认阻止玩家移动。

## 其他项目引用

项目引用示例如下。消费者项目还需要自己的 BepInEx IL2CPP、Reactor 和游戏程序集编译引用，包版本可参照 `InnerContext.Example.csproj`。

```xml
<ItemGroup>
  <ProjectReference Include="..\InnerContext\InnerContext.csproj" />
</ItemGroup>
```

在插件类上声明 `[BepInDependency(InnerContext.InnerContextPlugin.Id)]`。UI 必须在 Unity 主线程创建。`UIHost.IsReady` 表示游戏 UI 资源已初始化，`UIHost.WhenReady` 可以注册初始化完成回调，创建窗口时当前场景还需要有 UI 摄像头。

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

`OpenWindow` 使用现代背景和 UI 摄像头，`GenerateWindow` 保留调用方指定父级、位置、背景与遮罩的原有接口。未使用遮罩的窗口应使用 `StandardBared*` 文本属性；直接创建现代按钮时也可设置 `AsMaskedButton = false`。`UIOptions.BlockPlayerMovement` 控制窗口打开时的移动限制，默认值为 `true`。

## 右上角按钮示例

`InnerContext.Example/UpperRightButtons.cs` 在示例插件中实现 Nebula 风格的右上角按钮行，使用示例程序集内嵌的两张 PNG。`InnerContextExamplePlugin.cs` 在 Lobby 中创建按钮行，将现有按钮加入排列，并通过示例按钮打开面板。`UpperRightButtons` 的实现属于示例项目，其他项目可以参考该代码，使用 InnerContext 的图片加载和 UI API 实现自己的按钮。

## 图片和其他控件

`InnerContext.Media.Image` 与 `MultiImage` 表示图片，`InnerContext.Utilities.SpriteLoader` 支持嵌入资源、磁盘、流和分割图片；嵌入消费者程序集的图片应通过带 `Assembly` 参数的重载指定程序集。现代按钮、滚动视图、动态滚动、图片、文本输入、框架与百分比背景位于 `InnerContext.UI`。旧版窗口组件也在 `InnerContext.UI`。`HudGrid.Attach(hud)` 可由消费者显式启用 Nebula 式 HUD 排列，它会调整原生 HUD 按钮。翻译可以通过 `UIOptions.TranslationProvider` 接入。

## 需要外部资源的特殊功能

普通窗口、示例和右上角按钮使用各自项目内的 PNG 和游戏现有资源。Nebula 的部分特殊功能原本确实依赖 AssetBundle，当前没有这些资源时存在以下限制。

- 旧版地图 Widget 的 `MetaWidgetOld.Image.AsMapImage` 调用 `NebulaAsset.GetMapSprite`，需要通过 `NebulaAsset.MapSpriteProvider` 提供最终 Sprite。Nebula 在 `NebulaPluginNova/NebulaAsset.cs` 的 `Load` 和 `GetMapSprite` 中读取地图预制件，再按子对象和 mask 合成。资源名是 `SkeldDivMap`、`MIRADivMap`、`PolusDivMap`、`AirshipDivMap`、`FungleDivMap`、`FungleDivMapLab`、`FungleDivMapModified`、`FungleDivMapModifiedLab`、`FungleDivMapMidnight`、`FungleDivMapMidnightLab`、`FungleDivMapPoisoned`、`FungleDivMapPoisonedLab`。这些是分层预制件，若要还原 mask 行为，需要每个子层图片及其顺序、相对位置；一张合并 PNG 只能显示固定状态。
- `MetaScreen.SetBackImage(..., grayout: true)` 原本使用名为 `Sprites-White` 的 shader。可通过 `NebulaAsset.WhiteShader` 提供等效 shader；未设置时背景仍显示，但不会应用该效果。shader 无法仅靠解出 PNG 还原。
- `AssetTextureLoader` 原本按名称从 bundle 读取纹理，现由 `NebulaAsset.TextureProvider` 提供。普通 PNG 建议直接使用资源或文件图片加载器。

源码基于 Nebula-Public / NebulaPluginNova 和 NebulaAPI，项目按仓库中的 GPL-3.0 `LICENSE` 分发。
