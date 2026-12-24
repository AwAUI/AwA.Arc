---
title: "可展开卡片 (ExpandableCard)"
summary: "点击标题栏即可平滑展开与收起详情正文的 Arc 卡片容器。"
---

<Demo name="Default" />

## 何时使用

`ExpandableCard` 是一张带完整表面样式的卡片，整个标题栏作为切换触发器，点击后在其下方展开或收起详情面板。标题、可选状态徽章与摘要描述在收起时依然清晰可见，因此卡片列表既能保持高扫读效率，又允许用户按需查看详情。

- **部署记录与 Webhook 日志**：在标题栏展示事件名称、请求地址摘要和 HTTP 状态 `Badge`，将耗时、请求头或报错堆栈收起在正文中按需展开。
- **环境密钥与安全策略设置**：将生产环境密钥分组或权限策略排列为紧凑卡片，展开后查看具体变量说明或审计备注。
- **订单与物流状态卡片**：标题显示订单号、状态标签与预计送达时间，正文中列出商品明细与物流单号。
- **套餐与订阅明细**：标题展示套餐价格与计费周期，展开后呈现包含的席位、限额与服务条款。

## 何时不用

- **多个互斥的问答或分组列表**：需要以紧凑分隔线组织列表并协调单项/多项展开时，请使用[手风琴 (Accordion)](/arc/accordion)。
- **无需隐藏详情的静态卡片**：内容应始终保持可见时，请使用[卡片 (Card)](/arc/card)。
- **需要逐张划走或撤销的审阅队列**：请使用[卡片堆叠 (CardStack)](/arc/card-stack)。
- **带复杂校验与保存操作栏的记录编辑**：请使用[抽屉 (Drawer)](/arc/drawer)、[对话框 (Dialog)](/arc/dialog)或[记录编辑器 (RecordEditor)](/arc/record-editor)，不要将完整表单塞进可折叠卡片中。
- **只需限制显示行数的段落或富内容块**：请使用[可展开文本](/arc/expandable-text)或[可展开内容](/arc/expandable-content)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex w-full max-w-xl flex-col gap-3">
    <ExpandableCard Title="Webhook 投递日志"
                    Description="POST https://api.arc.design/v1/hooks/deploy"
                    Badge="200 OK"
                    DefaultExpanded="true">
        <text class="text-sm text-secondary">118 ms 内送达 eu-west-1，已完成 HMAC-SHA256 签名校验。</text>
    </ExpandableCard>
    <ExpandableCard Title="环境变量密钥"
                    Description="4 个作用域为生产环境的加密变量"
                    Badge="已保护">
        <text class="text-sm text-secondary">密钥在容器启动时注入，并在构建日志中自动脱敏。</text>
    </ExpandableCard>
</div>
```

### C# 代码用法

```csharp
using AwA.Arc;

var detailsOpen = new State<bool>(false);

new ExpandableCard
{
    Title = "Pro 套餐",
    Description = "每月 ¥24 · 按年计费",
    Badge = "使用中",
    Expanded = detailsOpen.Value,
    ExpandedChanged = open => detailsOpen.Value = open,
    Class = "w-full max-w-xl",
    Children =
    [
        new Div
        {
            Class = "flex flex-col gap-1.5 text-sm text-secondary",
            Children =
            [
                new Text("无限项目与协作者。"),
                new Text("全年版本历史记录与 4 小时内响应的优先支持。"),
            ],
        },
    ],
};
```

## 结构与状态

### 结构组成

1. **卡片表面**：应用 `rounded-surface border border-border bg-surface shadow-resting` 与 `overflow-hidden`，确保标题栏悬停背景严格贴合卡片圆角。
2. **标题栏按钮**（`<button type="button">`）：撑满整行（`px-5 py-4`），悬停时过渡至 `bg-surface-muted/60`，并在键盘聚焦时显示 `focus-visible` 焦点环。
3. **标题与徽章行**：渲染 `Title`（`text-sm font-semibold text-foreground`）及可选胶囊 `Badge`（`rounded-pill bg-surface-muted px-2.5 py-0.5 text-xs font-medium text-secondary`）；当 `Description` 非空时在其下方展示摘要行（`text-xs leading-relaxed text-secondary`）。
4. **指示箭头**：右侧 18 px 的 `ChevronDown` 图标（`arc-chevron`），展开时从弱化色切换为前景色并旋转 180°。
5. **详情正文**（`ArcSpringDisclosure`）：将 `Children` 包裹在带有 `border-t border-border-subtle px-5 py-4` 的 `role="region"` 容器内。

### 受控与非受控状态

- 当外部工具栏、列表筛选器或视图模型需要控制展开状态时，传入 `Expanded` + `ExpandedChanged`。
- 若由卡片自行管理状态，使用 `DefaultExpanded="true"` 让关键项（如失败的部署记录）在加载时即处于展开状态。

### 最佳实践

- 保持 `Title` 与 `Description` 简短明了，使卡片列能一眼扫读；用 `Badge` 承载 `"200 OK"`、`"已保护"` 等短状态标签。
- 同一列表中的卡片建议统一是否提供 `Description`，避免各卡片标题栏高度参差不齐。
- 不要把每位用户都必须完成的关键操作隐藏在默认收起的卡片正文中。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 正文通过 `ArcSpringDisclosure` 结合 `ArcSpring.Smooth` 弹簧平滑开合，中途反向点击也能从当前高度自然过渡，同时 18 px 箭头旋转 180°。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧开合与旋转动画；**Reduced** 回退为无空间位移的短时淡入淡出；**Off** 立即完成状态切换。

## 无障碍与键盘

- 标题触发器是原生 `<button type="button">`，维护 `aria-expanded`（`"true"` / `"false"`）并通过 `aria-controls` 指向正文区域 ID。
- 详情正文带有 `role="region"` 与指向标题按钮的 `aria-labelledby`；收起时设置 `aria-hidden="true"` 与 `pointer-events-none`，确保隐藏内部控件不可点击。
- 若标题栏使用纯图标或非文本内容，请通过 `Rest` 传入清晰的 `aria-label`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 聚焦卡片标题按钮；卡片展开后可继续进入正文内的可聚焦控件 |
| `Enter` / `Space` | 焦点位于标题按钮时，切换卡片的展开与收起状态 |

## API 参考

`ExpandableCard` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Badge` | `string?` | `null` | 可选的紧凑胶囊徽章，显示在 `Title` 旁。 |
| `DefaultExpanded` | `bool` | `false` | 非受控模式下的初始展开状态。 |
| `Description` | `string?` | `null` | 可选摘要行，以次要文字显示在 `Title` 下方。 |
| `Expanded` | `bool?` | `null` | 受控展开状态，需与 `ExpandedChanged` 配合使用。 |
| `Title` | `string` | `""` | 显示在可点击标题栏中的主标题。 |
| `ExpandedChanged` | `Action<bool>?` | `null` | 卡片展开或收起时触发，回调参数为新的布尔状态。 |
| `Children` | `NodeList?` | `null` | 渲染在可折叠正文区域中的详细内容子节点。 |
| `Class` | `string?` | `null` | 合并到卡片根容器的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |

## 相关组件

- [手风琴](/arc/accordion)：支持单项或多项展开的折叠区块列表，配有旋转指示箭头与简洁分隔线。
- [卡片](/arc/card)：无需折叠详情时的静态表面卡片容器。
- [可展开文本](/arc/expandable-text)：支持内联“Show more / Show less”切换的长文本预览。
- [可展开内容](/arc/expandable-content)：带底部渐隐遮罩与切换按钮的富内容行数限制容器（`ExpandableClamp`）。
- [滚动区域](/arc/scroll-area)：支持纵向、横向或双向滚动的受限溢出视口。
- [可调整面板](/arc/resizable-panels)：带键盘无障碍抓手的双窗格可拖拽分栏布局。

## 源码

- `src/AwA.Arc.Primitives/Expand/ExpandableCard.cs`
- NuGet 包：`AwAUI.Arc`
