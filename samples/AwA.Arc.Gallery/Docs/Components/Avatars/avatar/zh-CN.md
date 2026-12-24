---
title: "头像"
summary: "带确定性 OKLCH 色彩映射、图片支持、自动或显式首字母回退以及右下角在线状态点的圆形身份标识。"
---

<Demo name="Status" />

## 何时使用

`Avatar` 使用圆形头像图片（`Src`）或根据 `Name` 在 OKLCH 色彩空间中确定性着色的 1–2 个首字母字符来标识个人、团队成员或 AI 智能体。它是一种只读展示原语，常放置在页头、表格行、审计日志与评论旁，帮助用户在阅读文字前快速识别人物身份。

- **工单与商机表格中的负责人列**：在姓名旁放置 `Small` 尺寸头像，让操作员在密集队列中一眼识别归属人。
- **团队名录与客服控制台在线状态**：配合 `Status`（`PresenceStatus.Online`、`Away`、`Busy`、`Offline`）直观展示值班工程师或客服人员当前是否在线。
- **尚无个人照片的登录用户页头**：在管理后台顶栏使用 `ControlSize.Medium` 或 `ControlSize.Large` 展示高对比度、色彩稳定的首字母头像。
- **机器人或自定义代号标识**：通过 `Initials`（如 `"AI"`）显式指定展示字符，同时保留 `Name` 作为无障碍 `aria-label`。

## 何时不用

- **在紧凑空间内展示多位成员并折叠超出人数**：请使用 [头像组](/arc/avatar-group)，或使用面向实时协作光标与动态列表的 [在线成员堆叠](/arc/presence-stack)。
- **需要点击打开账号设置、切换工作区或退出登录菜单**：请使用内置焦点与菜单键盘导航的 [用户菜单](/arc/user-menu)。
- **非人物的业务状态或分类标签**：请使用 [徽标](/arc/badge)（如 `Live`、`Draft`、`Failed`），或使用独立的 [状态点](/arc/status-dot) 展示服务健康度。
- **需要选择、裁剪或上传个人头像**：请使用 [头像上传](/arc/avatar-upload)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-4">
    <Avatar Name="Maya Lin" Status="@PresenceStatus.Online" />
    <Avatar Name="Devon Park" Status="@PresenceStatus.Away" />
    <Avatar Name="Nora Sato" Status="@PresenceStatus.Busy" />
    <Avatar Name="Liam Brooks" Status="@PresenceStatus.Offline" />
    <Avatar Name="Arc Bot" Initials="AI" Size="@ControlSize.Large" />
</div>
```

### 编程式 C# 用法

```csharp
using AwA.Arc;

var avatar = new Avatar
{
    Name = "Maya Lin",
    Src = "/images/maya.webp",
    Size = ControlSize.Large,
    Status = PresenceStatus.Online,
};

var initialsOnly = new Avatar
{
    Name = "Arc Assistant",
    Initials = "AI",
    Size = ControlSize.Medium,
};
```

## 示例

### 尺寸与显式首字母

`Avatar` 支持 `ControlSize.Small`（32 px）、`ControlSize.Medium`（40 px，默认）和 `ControlSize.Large`（48 px）三种直径预设，字号与右下角状态点尺寸均按比例同步缩放；传入 `Initials` 可覆盖由 `Name` 自动推导的字母。

<Demo name="Sizes & Explicit Initials" />

## 结构与状态

1. **根容器框**（`role="img"`）：使用 `rounded-pill` 裁剪为正圆，内部放置图片或根据 `Name` / `Initials` 通过 FNV-1a 哈希确定的 OKLCH 配色底板（自动适配浅色与深色外观）。
2. **头像图片**（`Src`）：当 `Src` 非空时以 `object-cover` 铺满容器，并将 `Name ?? Initials ?? "Avatar"` 作为图片 `Alt`。
3. **首字母回退**：最多显示两个大写字符。多词姓名取首尾词首字母（如 `"Maya Lin"` → `"ML"`），单词姓名取前两个字符（如 `"Ada"` → `"AD"`），未提供名称时回退为 `"?"`。
4. **状态圆点**（`data-slot="arc-avatar-status"`）：当 `Status != PresenceStatus.None` 时渲染在右下角（`bottom-0 right-0`），外围带 `ring-2 ring-surface` 描边环以与头像主体清晰分隔。

### 变体与尺寸

| 尺寸 | 直径 | 首字母字号 | 状态圆点尺寸 |
| --- | --- | --- | --- |
| `ControlSize.Small` | 32 px（`size-8`） | `text-xs` | 10 px（`size-2.5`） |
| `ControlSize.Medium` | 40 px（`size-10`） | `text-sm` | 12 px（`size-3`） |
| `ControlSize.Large` | 48 px（`size-12`） | `text-base` | 14 px（`size-3.5`） |

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器上，`Rest` 通过 `[CaptureUnmatchedAttributes]` 透传未匹配属性。

### 设计令牌

本组件及其主题样式引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 无障碍与键盘

- **图像语义角色**：根节点设置 `role="img"`，并将 `aria-label` 设为 `Name ?? Initials ?? "Avatar"`。
- **装饰性状态点**：`data-slot="arc-avatar-status"` 圆点带有 `aria-hidden="true"`，避免读屏器重复播报图形；若在线状态影响业务判断，请在相邻文本中写明状态描述。
- **非聚焦展示原语**：`Avatar` 本身不参与键盘 Tab 焦点序列；若需交互操作请使用 [用户菜单](/arc/user-menu) 或将其包入 [按钮](/arc/button)。

## 响应式与性能说明

- **尺寸恒定对齐**：`Avatar` 不会随文本折行或撑宽，直径严格跟随 `ControlSize`，确保表格多行头像和状态点始终对齐。
- **零网络首字母渲染**：不传入 `Src` 时直接渲染轻量的 OKLCH 色彩字母节点，在大型虚拟化列表中无图片解码开销。

## API 参考

`Avatar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Initials` | `string?` | `null` | 可选的显式 1–2 个首字母字符，设置后覆盖由 `Name` 自动推导的结果。 |
| `Name` | `string?` | `null` | 完整显示名称，用于 `aria-label`、首字母回退及确定性 OKLCH 色相计算。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 头像直径预设（`Small` 32 px、`Medium` 40 px、`Large` 48 px）。 |
| `Src` | `string?` | `null` | 可选头像图片 URI、资源名或本地文件路径。 |
| `Status` | `PresenceStatus` | `PresenceStatus.None` | 右下角在线状态圆点（`None`、`Online`、`Away`、`Busy`、`Offline`）。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `ControlSize`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑型 32 px 直径头像（`size-8`）。 |
| `Medium` | `1` | 标准 40 px 直径头像（`size-10`，默认）。 |
| `Large` | `2` | 醒目型 48 px 直径头像（`size-12`）。 |

### `PresenceStatus`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 不显示状态圆点。 |
| `Online` | `1` | 在线可用状态，使用 `bg-success` 渲染。 |
| `Away` | `2` | 暂时离开状态，使用 `bg-warning` 渲染。 |
| `Busy` | `3` | 忙碌/请勿打扰状态，使用 `bg-danger` 渲染。 |
| `Offline` | `4` | 离线/已登出状态，使用 `bg-muted` 渲染。 |

## 相关组件

- [头像组](/arc/avatar-group)：带表面描边与自动 `+N` 溢出计数的重叠头像堆叠。
- [在线成员堆叠](/arc/presence-stack)：带活动状态光环、悬停浮标与可展开 `+N` 成员列表的实时协作头像组。
- [用户菜单](/arc/user-menu)：点击可打开个人资料、工作区切换与登出操作的账号头像触发器。
- [徽标](/arc/badge)：支持 7 种语义变体与可选状态圆点的紧凑药丸标签。
- [状态点](/arc/status-dot)：带区分度几何形状、呼吸光晕与宽度弹性变形标签的独立状态标记。

## 源码

- `src/AwA.Arc.Primitives/Avatars/Avatar.cs`
- NuGet 包：`AwAUI.Arc`
