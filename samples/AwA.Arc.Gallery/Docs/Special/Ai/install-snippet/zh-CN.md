---
title: "SDK 安装引导卡片"
summary: "带弹簧滑动框架标签、三步竖向引导、行高预留语法高亮代码与密钥动态擦入（支持脱敏遮蔽）的 SDK 快速接入卡片。"
---

<Demo name="Interactive 3-step SDK quickstart" />

## 何时使用

`InstallSnippet` 将 SDK 接入体验浓缩为一张“30 秒快速上手”卡片。顶部平滑滑动的框架标签（`Node.js`、`Python`、`Go`、`cURL`、`.NET` 或自定义栈）用于选择技术栈，垂直轨道上的三个编号步骤（**Install**、**Add your key**、**Ship**）依次引导开发者完成包安装、密钥配置与首次调用。支持 JS 包管理的框架会在步骤 1 自动提供 `npm`、`pnpm`、`yarn` 与 `bun` 切换；点击 **Generate key** 时，新生成的密钥会原地擦入所有 `{{key}}` 占位位置。各代码区自动按最长片段预留高度，切换框架绝不引发布局抖动。

- **多语言 SDK 快速入门**：在同一张卡片内覆盖多种后端与前端语言，无需为每种栈单独建文档页。
- **注册后首屏引导与空白仪表板**：将 API Key 创建与可复制的运行代码结合在一起，加速用户触发首条事件。
- **开发者工具落地页**：利用内置 `InstallSnippetSimulation` 演示密钥，无需真实后端即可展示低门槛接入流程。

## 何时不用

- **仅需展示单段代码而无引导步骤**：请使用 [Code block](/arc/code-block) 或 [Copy button](/arc/copy-button)。
- **支持实时传参并查看真实响应的 API 调试台**：请构建交互式 API Playground。
- **查看、轮换与吊销现有生产密钥**：请使用 [Provider keys](/arc/provider-keys)。
- **普通信息分页切换**：请使用 [Tabs](/arc/tabs)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Special.Ai

<InstallSnippet Title="Get started in 30 seconds"
                Description="Three steps to your first event."
                Version="v2.4.0"
                KeyPlaceholder="YOUR_API_KEY"
                SelectedFramework="node"
                AsyncKeyGenerator="@CreateApiKeyAsync"
                OnStepCopied="@HandleStepCopied" />
```

### C# 编程式用法

```csharp
@using AwA.Arc.Special.Ai

var snippet = new InstallSnippet
{
    KeyPlaceholder = "YOUR_CONTOSO_KEY",
    Frameworks =
    [
        new InstallSnippetFramework("ruby", "Ruby", false, "", "", "", "")
        {
            Install = new InstallSnippetFile("Terminal", "gem install contoso-labs"),
            Key = new InstallSnippetFile(".env", "CONTOSO_KEY={{key}}"),
            Code = new InstallSnippetFile("app.rb", "client = Contoso::Client.new(api_key: ENV['CONTOSO_KEY'])\nclient.track('hello_world')"),
        },
        new InstallSnippetFramework("node", "Node.js", true, "contoso-sdk", "", "index.ts",
            "import { Contoso } from 'contoso-sdk';\nconst client = new Contoso('{{key}}');"),
    ],
    AsyncKeyGenerator = async cancellationToken =>
    {
        var key = await apiKeyService.CreateDemoKeyAsync(cancellationToken);
        return key.Secret;
    },
    OnStepCopied = (step, text) => Analytics.Track("onboarding_copy", step.ToString()),
};
```

当 `AsyncKeyGenerator`（或同步 `KeyGenerator`）返回密钥后，密钥会擦入步骤 2 与步骤 3；若抛出异常，步骤 2 下方会显示警示图标与异常原因，同时按钮切换为 **Try again**。未提供密钥生成器时，点击 **Generate key** 会生成带有明显演示前缀（`Simulation?.KeyPrefix`）的本地模拟密钥并明确播报不会发出网络请求。

### 结构组成

1. **标题栏**：展示 `Title`、`Description` 与右上角可选的 `Version` 版本号胶囊（为空时隐藏）。
2. **框架与包管理器标签**：支持 `Node.js`、`Python`、`Go`、`cURL`、`.NET`（或自定义 `Frameworks`）及 `0.24 s` 临界阻尼滑动高亮胶囊；当 `UsesJsPackageManager` 为 `true` 时，步骤 1 标题右侧额外展示 `npm`、`pnpm`、`yarn`、`bun` 选项卡。
3. **竖向编号步骤轨**：**Install**、**Add your key**、**Ship** 三步，每步复制成功后编号徽章平滑变形为强调色对勾。
4. **代码块与密钥栏**：按最长片段预留高度的 OKLCH 语法高亮代码表面、每步独立的 Copy → Check 变形按钮，以及步骤 2 的 **Generate key** / **Mask** / **Reveal** 操作与交叉淡化密钥状态行。

## 示例

### 已登录用户的预置密钥与掩码切换

传入已登录用户的 `ApiKey` 后，**Generate key** 按钮与创建提示会自动隐藏，同时提供 **Mask** / **Reveal** 按钮（`MaskApiKey` / `ToggleKeyMask()`）让用户在屏幕上安全遮蔽或明文核对密钥，而剪贴板复制始终保留完整未脱敏的密钥值。

<Demo name="Signed-in reader with pre-supplied & masked API key" />

### 紧凑与窄屏响应式布局

`InstallSnippet` 依据自身卡片宽度（或 `ContainerWidthOverride`）自适应调整：低于 `460 px`（`NarrowWidth`）时收紧卡片内边距并将 JS 包管理器标签切换为首字母缩写徽标（保留工具提示与读屏名称）；低于 `380 px`（`CompactWidth`）时框架标签隐藏图标并隐藏 `Version` 胶囊。超长代码行在各代码块内部横向滚动，绝不撑宽外层页面。

<Demo name="Compact & Narrow responsive cards" />

### 组合与外壳属性

所有 AwA.Arc 控件均共享 AwAUI 组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`OnCopied`、`OnFrameworkChanged`、`OnKeyGenerated`、`OnKeyGeneratedDetail`、`OnPackageManagerChanged`、`OnReady`、`OnStepCopied`）。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

所有保留的 `DrawingSurface` 图层由单一 `UIClock` 帧循环驱动，每帧零 DOM 重建，静止后零空闲计时器：

| 变化 | `Full`（完整） | `Reduced`（减弱） | `Off`（关闭） |
| --- | --- | --- | --- |
| 标签高亮胶囊 | 以无回弹 `0.24 s` 临界阻尼弹簧滑向选中标签 | 立即移动 | 立即移动 |
| 代码片段、文件名与说明 | 在固定预留高度槽位内交叉淡化（`100 ms` 出、`160 ms` 入且上移 `2 px`） | `120 ms` 交叉淡化，无位移 | 立即切换 |
| 生成密钥擦入 | 槽位平滑过渡到密钥长度，同时 `340 ms` 自左向右擦入密钥并 `240 ms` 淡去底色 | 密钥立即出现，保留底色淡去 | 立即出现 |
| 完成步骤徽章 | 编号淡出为强调色对勾 | `120 ms` 淡入对勾 | 立即切换 |

## 无障碍与键盘

- 框架与包管理器选项卡条均采用 `tablist` 与 `tab` 语义角色，支持游走 `Tab` 焦点与 `aria-selected`。
- 三个步骤构成有序列表，已复制步骤会播报完成状态并以对勾图标替代数字；失败状态同时展示警示图标与 **Try again**。
- 礼貌型实时区域（`aria-live="polite"`）播报框架切换、密钥生成（标明是否为模拟密钥）、错误及复制反馈；装饰性图标设置 `aria-hidden="true"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在当前选中的框架标签、包管理器标签、各步复制按钮、**Mask**/**Reveal** 与 **Generate key** 之间移动。 |
| `ArrowLeft` / `ArrowRight` | 在当前聚焦的选项卡组中循环切换上一项或下一项。 |
| `Home` / `End` | 跳至当前聚焦选项卡组的首项或末项。 |
| `Enter` / `Space` | 复制对应步骤代码、切换密钥遮蔽或触发生成密钥。 |

## API 参考

`InstallSnippet` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ApiKey` | `string?` | `null` | 可选预置 API 密钥（非空时自动隐藏 Generate key 按钮）。 |
| `CompactWidth` | `double` | `380` | 低于该宽度时隐藏框架标签图标与版本号胶囊。 |
| `ContainerWidthOverride` | `double?` | `null` | 可选固定容器宽度覆盖值，用于测试窄屏与紧凑断点。 |
| `Description` | `string` | `"Three steps to your first event."` | 显示在 `Title` 下方的简短副标题。 |
| `KeyPlaceholder` | `string` | `"YOUR_API_KEY"` | 尚未提供密钥前替换 `{{key}}` 的占位字符串。 |
| `Labels` | `InstallSnippetLabels` | `Default` | 所有可见文案与读屏播报文本的本地化配置。 |
| `MaskApiKey` | `bool` | `false` | 在展示的代码片段中脱敏遮蔽当前密钥（剪贴板复制仍保持明文）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | 单实例覆盖 `Full` / `Reduced` / `Off` 动效等级。 |
| `NarrowWidth` | `double` | `460` | 低于该宽度时收紧卡片内边距，包管理器标签切换为缩写徽标。 |
| `PackageManager` | `InstallSnippetPackageManager` | `Npm` | 步骤 1 使用的 JS 包管理器（`Npm`、`Pnpm`、`Yarn`、`Bun`）。 |
| `SelectedFramework` | `string?` | `"node"` | 当前选中的框架标签 id。 |
| `Simulation` | `InstallSnippetSimulation?` | `null` | 未设置 `Frameworks` 时使用的演示 SDK 框架与模拟密钥前缀。 |
| `Title` | `string` | `"Get started in 30 seconds"` | 卡片主标题文本。 |
| `Version` | `string?` | `"v2.4.0"` | 右上角 SDK 版本胶囊文本；为 `null` 或空时隐藏。 |
| `Frameworks` | `IReadOnlyList<InstallSnippetFramework>?` | `DefaultFrameworks` | 框架选项卡列表（默认含 `Node.js`、`Python`、`Go`、`cURL`、`.NET`）。 |
| `AsyncKeyGenerator` | `Func<CancellationToken, Task<string>>?` | `null` | 支持取消令牌与失败重试的异步密钥生成委托。 |
| `KeyGenerator` | `Func<string>?` | `null` | 可选的同步自定义密钥生成委托。 |
| `OnCopied` | `Action<string, string>?` | `null` | 复制任意步骤时触发，传入步骤键名（`"install"` / `"key"` / `"code"`）与文本。 |
| `OnFrameworkChanged` | `Action<string>?` | `null` | 用户切换框架标签时触发。 |
| `OnKeyGenerated` | `Action<string>?` | `null` | 生成新密钥后触发。 |
| `OnKeyGeneratedDetail` | `Action<string, bool>?` | `null` | 生成新密钥后触发，传入 `(key, isSimulated)`。 |
| `OnPackageManagerChanged` | `Action<InstallSnippetPackageManager>?` | `null` | 用户切换 JS 包管理器时触发。 |
| `OnReady` | `Action<InstallSnippet>?` | `null` | 组件挂载完成时触发，便于调用 `SelectFramework`、`CopyStep` 等方法。 |
| `OnStepCopied` | `Action<InstallSnippetStep, string>?` | `null` | 复制步骤代码时触发，传入 `InstallSnippetStep` 与剪贴板文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配属性字典。 |
| `CurrentKey` | `string?` | `只读` | 当前生效的密钥（`ApiKey` 或已生成密钥），未配置前为 `null`。 |
| `IsKeyMasked` | `bool` | `只读` | 当前密钥在界面上是否处于脱敏遮蔽状态。 |
| `KeyState` | `InstallSnippetKeyState` | `只读` | 当前密钥生成状态（`Idle`、`Generating`、`Ready`、`Failed`）。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧标签滑动、交叉淡化、密钥擦入与步骤对勾变形动画。 |
| `Reduced` | `1` | 减弱动效：短交叉淡化与密钥底色淡去，取消弹簧位移。 |
| `Off` | `2` | 关闭动效：标签切换、代码片段、密钥与步骤状态立即到位。 |

### `InstallSnippetFile` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `FileName` | `string?` | `—` | 代码块顶部显示的文件名或终端标签（如 `"Terminal"`、`".env"`）。 |
| `Code` | `string?` | `—` | 代码片段内容（支持 `{{key}}` 占位符替换）。 |
| `Description` | `string?` | `—` | 可选步骤说明，覆盖该步骤默认描述。 |
| `Language` | `string?` | `—` | 显式语法高亮语言标识；为 `null` 时按 `FileName` 自动推断。 |

### `InstallSnippetFramework` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 框架稳定唯一标识（如 `"node"`、`"python"`、`"go"`、`"curl"`、`"dotnet"`）。 |
| `Name` | `string` | `—` | 显示在框架选项卡条上的名称。 |
| `UsesJsPackageManager` | `bool` | `—` | 为 `true` 时在步骤 1 旁显示 `npm` / `pnpm` / `yarn` / `bun` 切换器。 |
| `PackageName` | `string` | `—` | 步骤 1 使用 JS 包管理器安装的包名（空格分隔）。 |
| `InstallCommand` | `string` | `—` | 未提供 `Install` 文件时使用的显式安装命令。 |
| `FileName` | `string` | `—` | 未提供 `Code` 文件时步骤 3 显示的文件名。 |
| `CodeTemplate` | `string` | `—` | 未提供 `Code` 文件时步骤 3 的代码模板（支持 `{{key}}`）。 |
| `Mark` | `SvgDocument?` | `—` | 可选 `24 × 24` 描边 SVG 图标；为 `null` 时使用已知 id 内置图标。 |
| `Install` | `InstallSnippetFile?` | `—` | `UsesJsPackageManager` 为 `false` 时的步骤 1 显式文件定义。 |
| `Key` | `InstallSnippetFile?` | `—` | 包含 `{{key}}` 占位符的步骤 2 显式文件定义。 |
| `Code` | `InstallSnippetFile?` | `—` | 发送首个请求或事件的步骤 3 显式文件定义。 |
| `PackagesDescription` | `string?` | `—` | 启用 JS 包管理器时步骤 1 的自定义说明文案。 |
| `Language` | `string?` | `—` | 步骤 3 显式高亮语言标识；为 `null` 时从 `FileName` 推断。 |

### `InstallSnippetKeyState` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Placeholder` | `0` | 尚未配置密钥（`Idle` 的兼容别名）。 |
| `Idle` | `0` | 尚未请求生成密钥，或宿主已直接提供 `ApiKey`。 |
| `Generating` | `1` | 密钥生成器委托正在异步执行中。 |
| `Ready` | `2` | 密钥已生成或预置并已填入代码片段。 |
| `Failed` | `3` | 密钥生成失败，按钮文案变为 `"Try again"`。 |

### `InstallSnippetLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `InstallTitle` | `string` | `—` | 步骤 1 标题（`"Install"`）。 |
| `KeyTitle` | `string` | `—` | 步骤 2 标题（`"Add your key"`）。 |
| `CodeTitle` | `string` | `—` | 步骤 3 标题（`"Ship"`）。 |
| `InstallDescription` | `string` | `—` | 片段未自定义说明时步骤 1 的默认提示。 |
| `KeyDescription` | `string` | `—` | 片段未自定义说明时步骤 2 的默认提示。 |
| `CodeDescription` | `string` | `—` | 片段未自定义说明时步骤 3 的默认提示。 |
| `Terminal` | `string` | `—` | 命令行安装指令的默认文件标签（`"Terminal"`）。 |
| `GenerateKey` | `string` | `—` | 尚未生成密钥时按钮文案。 |
| `NewKey` | `string` | `—` | 已有生成密钥后重新生成密钥的按钮文案。 |
| `TryAgain` | `string` | `—` | 密钥生成失败后的重试按钮文案。 |
| `MaskKey` | `string` | `—` | 密钥当前明文可见时遮蔽按钮文案。 |
| `RevealKey` | `string` | `—` | 密钥当前已遮蔽时显示明文按钮文案。 |
| `KeyHint` | `string` | `—` | 已接入真实生成器时步骤 2 代码下方的引导语。 |
| `SimulatedHint` | `string` | `—` | 未接入生成器时说明生成密钥仅为本地模拟的提示语。 |
| `Creating` | `string` | `—` | 异步生成密钥期间的状态提示。 |
| `Created` | `string` | `—` | 真实密钥写入片段后的状态提示。 |
| `CreatedSimulated` | `string` | `—` | 模拟密钥写入片段后的状态提示。 |
| `KeyError` | `string` | `—` | 密钥生成失败且异常无消息时的默认错误提示。 |
| `Frameworks` | `string` | `—` | 框架选项卡列表的无障碍名称。 |
| `PackageManagers` | `string` | `—` | 包管理器选项卡列表的无障碍名称。 |

### `InstallSnippetPackageManager` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Npm` | `0` | 生成 `npm install <packages>` 命令。 |
| `Pnpm` | `1` | 生成 `pnpm add <packages>` 命令。 |
| `Yarn` | `2` | 生成 `yarn add <packages>` 命令。 |
| `Bun` | `3` | 生成 `bun add <packages>` 命令。 |

### `InstallSnippetSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Frameworks` | `IReadOnlyList<InstallSnippetFramework>` | `—` | 按序排列的模拟框架选项卡（使用 `{{key}}` 占位）。 |
| `KeyPrefix` | `string` | `—` | 模拟生成密钥使用的前缀（如 `"demo_"`），明确区分于生产密钥。 |

### `InstallSnippetStep` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Install` | `0` | 步骤 1：包或 CLI 安装片段。 |
| `Key` | `1` | 步骤 2：包含 `{{key}}` 的密钥或环境变量配置片段。 |
| `Code` | `2` | 步骤 3：发送首次 API 调用或事件的精简示例片段。 |

## 相关组件

- [Code block](/arc/code-block)：带语法高亮与复制功能的单段代码展示块。
- [Copy button](/arc/copy-button)：用于复制单个值的轻量复制按钮。
- [Provider keys](/arc/provider-keys)：用于查看、遮蔽与轮换现有服务商密钥的管理视图。
- [Tabs](/arc/tabs)：用于常规内容切换的选项卡控件。

## 源码

- `src/AwA.Arc.Special.Growth/Ai/InstallSnippet.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`
