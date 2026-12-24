---
title: "级联选择器"
summary: "多列逐级展开的层级选择器，支持路径拼接显示、点击或悬停展开以及一键清除。"
---

<Demo name="Playground" />

## 何时使用

`Cascader` 用于在固定层级的数据中逐级选择单个节点。打开触发器后显示第一级根节点列；点击或悬停父级选项会在右侧展开其子级列，选中终端叶子节点后提交值并在触发器中展示路径。当层级固定在 2 到 5 级且用户需要在每一级横向对比同级选项时，该控件最为合适。

- **省市区地址选择**：收货地址或账单表单中的省、市、区三级联动，将多级节点组合成单一地区编码。
- **商品目录分类**：电商后台或内容管理系统中的多级类目（如 `电子产品 / 手机 / 智能手机`）。
- **组织架构与团队指派**：在管理后台中依次缩小范围至事业部、部门与具体小组。
- **多级工单或资产归类**：每一级选项数量适中、需要直观浏览同级节点的分类场景。

## 何时不用

- **层级较深或需要跨级搜索与异步懒加载**：请使用 [树选择](/arc/tree-select)，支持保留祖先路径的实时过滤以及多选复选框。
- **只有单层列表**：简短固定列表请使用 [下拉选择](/arc/select)，需要输入搜索的长列表请使用 [组合框](/arc/combobox)。
- **在扁平集合中多选**：请使用 [多选](/arc/multi-select) 或 [标签组](/arc/chip-group)。
- **页面内常驻展示整棵树**：请使用 [树形视图](/arc/tree-view)，而非弹出式下拉面板。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与控件：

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

<Cascader Options="_regions"
          Value="@_region.Value"
          ValueChanged="v => _region.Value = v"
          Placeholder="选择地区..."
          PathSeparator=" / " />

@code {
    readonly State<string> _region = new("cn-sh-pd");
    readonly CascaderOption[] _regions =
    [
        new("cn", "中国", Children:
        [
            new("cn-sh", "上海", Children:
            [
                new("cn-sh-pd", "浦东新区"),
                new("cn-sh-ja", "静安区"),
            ]),
        ]),
        new("jp", "日本", Children:
        [
            new("jp-tyo", "东京", Children:
            [
                new("jp-tyo-sh", "涩谷区"),
            ]),
        ]),
    ];
}
```

### 编程式 C# 用法

```csharp
var cascader = new Cascader
{
    Options = regions,
    DefaultValue = "cn-sh-pd",
    ExpandTrigger = CascaderExpandTrigger.Hover,
    LeafOnly = false,
    ShowFullPath = true,
    PathSeparator = " › ",
    Size = ControlSize.Medium,
    ValueChanged = code => Console.WriteLine($"已选编码: {code}"),
    SelectedPathChanged = path => Console.WriteLine(string.Join(" / ", path.Select(n => n.Label))),
};
```

### 结构说明

1. **触发器**：占满容器宽度的组合框按钮（最小宽度 `200px`），展示格式化后的选中路径或 `Placeholder`、可选清除按钮（`IsClearable`）以及随展开状态旋转的下拉箭头。
2. **多列弹出层**：带 `20px` 圆角的悬浮面板，各层级列之间以细分割线分隔；每展开一级即在右侧新增一列可纵向滚动的列表（最小宽度 `168px`，最大高度 `280px`）。
3. **选项行**：最小高度 34 px，内置滑动高亮指示器（`ArcListHighlight`），父节点右侧显示向右箭头，已选节点显示勾选标记。

### 悬停展开与允许选择父节点

在默认配置下（`ExpandTrigger = CascaderExpandTrigger.Click` 且 `LeafOnly = true`），点击父节点只会展开下一级列，直到点击叶子节点才提交选择。将 `ExpandTrigger` 设为 `CascaderExpandTrigger.Hover` 可在指针悬停父级行时自动展开子级；将 `LeafOnly` 设为 `false` 则允许直接选中中间父节点（选中后菜单保持打开，方便继续深入下级）。

<Demo name="Hover expand & parent-selectable branches" />

### 自定义分隔符与禁用状态

当 `ShowFullPath` 为 `true`（默认）时，触发器会用 `PathSeparator`（默认为 `" / "`）拼接 `SelectedPath` 中的所有节点标签；将其设为 `false` 则仅显示最终选中节点的标签。你也可以自定义 `PathSeparator`（如 `" › "`）以匹配面包屑风格。单个 `CascaderOption` 可通过 `IsEnabled = false` 禁用选中与展开，设置 `Disabled = true` 则禁用整个触发器并降低至 50% 不透明度。

<Demo name="Custom separator & disabled state" />

### 尺寸与状态

- **`ControlSize`**：支持 `Small`、`Medium`（默认）和 `Large`，分别对应 `--arc-control-sm`、`--arc-control-md` 和 `--arc-control-lg` 高度预设。
- **受控与非受控**：传入 `Value` 与 `ValueChanged` 由外部接管状态，或使用 `DefaultValue` 让控件自行管理状态；每次变更都会通过 `SelectedPathChanged` 回调完整的 `IReadOnlyList<CascaderOption>` 路径。
- **一键清除**：当 `IsClearable` 为 `true` 且存在已选项时，右侧显示清除按钮，点击后无需展开菜单即可清空值与展开轨迹。

## 动效

- 弹出列面板使用 `animate-arc-menu-in` / `animate-arc-menu-out` 进出场动效，触发器箭头通过 `arc-chevron` 平滑旋转。
- 每一层级列各自维护独立的 `ArcListHighlight` 滑动高亮，随指针悬停或焦点移动在可用选项间平滑过渡。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧滑动与弹出过渡，**Reduced** 退化为短促淡入淡出，**Off** 立即切换。

## 无障碍与键盘

- 触发器带有 `role="combobox"`、`aria-expanded` 以及 `data-state`（`"open"` 或 `"closed"`）。
- 每个选项按钮带有 `role="option"` 与 `aria-selected`，禁用项带有 `disabled` 属性。
- 若控件旁没有可见表单标签，请通过 `Rest` 传入描述性的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space` / `ArrowDown` | 菜单关闭时打开级联列面板，并自动定位到当前已选路径。 |
| `Escape` | 关闭当前展开的面板并重置各列高亮状态。 |
| `Tab` / `Shift+Tab` | 在已展开列中的选项按钮之间移动焦点，或移出控件。 |

## API 参考

`Cascader` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<CascaderOption>` | `[]` | 展示在第一列的根级层级选项集合。 |
| `Value` | `string?` | `null` | 受控模式下的当前选中节点值。 |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始选中值。 |
| `ValueChanged` | `Action<string>?` | `null` | 选中值发生变化时触发的回调。 |
| `SelectedPathChanged` | `Action<IReadOnlyList<CascaderOption>>?` | `null` | 选中变化时触发，传出从根节点到当前节点的完整路径。 |
| `LeafOnly` | `bool` | `true` | 为 true 时仅叶子节点可提交选择，父节点只负责展开子级列。 |
| `ExpandTrigger` | `CascaderExpandTrigger` | `CascaderExpandTrigger.Click` | 控制父级展开方式：`Click`（点击）或 `Hover`（悬停）。 |
| `ShowFullPath` | `bool` | `true` | 为 true 时在触发器中显示完整拼接路径，为 false 时仅显示最终节点标签。 |
| `PathSeparator` | `string` | `" / "` | `ShowFullPath` 为 true 时各层级标签之间的分隔符。 |
| `IsClearable` | `bool` | `true` | 有选中项时在触发器右侧显示一键清除按钮。 |
| `Placeholder` | `string` | `"Select an option"` | 未选中任何选项时显示的占位文本。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 触发器高度与字号预设（`Small`、`Medium`、`Large`）。 |
| `Disabled` | `bool` | `false` | 禁用所有指针与键盘交互并降低触发器对比度。 |
| `Class` | `string?` | `null` | 合并到触发器根元素的附加 Tailwind 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至渲染根元素的未匹配特性集合。 |

## 配套类型

### `CascaderExpandTrigger`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Click` | `0` | 点击父级选项时展开下一级子列。 |
| `Hover` | `1` | 指针悬停到父级选项时自动展开下一级子列。 |

### `CascaderOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | 节点唯一标识值，选中后写入 `Value`。 |
| `Label` | `string` | `—` | 显示在菜单行与触发器路径中的文本标签。 |
| `IsEnabled` | `bool` | `true` | 控制该节点是否允许被选中或展开。 |
| `Children` | `IReadOnlyList<CascaderOption>?` | `null` | 可选的子节点列表，将在右侧下一列渲染。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸触发器高度（`--arc-control-sm`），适合工具栏。 |
| `Medium` | `1` | 标准表单触发器高度（`--arc-control-md`）。 |
| `Large` | `2` | 较大尺寸触发器高度（`--arc-control-lg`），适合突出表单项。 |

## 相关组件

- [树选择](/arc/tree-select)：支持单选/多选、级联三态复选框与祖先保留搜索的下拉树选择器。
- [下拉选择](/arc/select)：支持描边/幽灵触发器、选项描述与勾选标记的单级下拉选择器。
- [组合框](/arc/combobox)：支持实时输入过滤与键盘选择的可搜索下拉控件。
- [多选](/arc/multi-select)：单行内嵌可移除标签与 `+N` 折叠徽章的多选下拉控件。
- [标签组](/arc/chip-group)：平铺展示的单选或多选药丸筛选标签组。

## 源码

- `src/AwA.Arc.Primitives/Selects/Cascader.cs`
- NuGet 包：`AwAUI.Arc`
