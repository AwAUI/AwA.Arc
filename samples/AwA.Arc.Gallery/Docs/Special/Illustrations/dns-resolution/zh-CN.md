---
title: "DNS resolution"
summary: "浏览器向递归解析器查询域名，解析器从根服务器逐级问到权威名称服务器、按 TTL 缓存结果，并在下次查询时直接命中缓存返回。"
---

<Demo name="DnsResolution" />

## 何时使用

`DnsResolution` 演示从用户输入域名到获得 IP 地址之间发生的全过程。浏览器首先向递归解析器发起查询；解析器在本地缓存未命中时，从顶层开始逐级询问：先由根服务器指向顶级域（`.dev`）服务器，再由顶级域服务器指向该域名的权威名称服务器，最终由权威服务器返回 IP 地址及存活时间（`TimeToLive`）。解析器将答案写入缓存后返回给浏览器；当再次收到相同查询时，即可在一次往返内直接从缓存作答。数据包沿贝塞尔曲线在节点间穿梭，同时实时消息日志与往返次数、耗时读数同步更新。图中的地址与耗时均仅作示意。

- **网络文档与交互课程**：在“域名如何解析”教程中分步拆解递归解析与权威解析的协作过程。
- **主机、CDN 与域名注册商产品页**：配合 DNS 缓存、递归解析或边缘路由文案提供动态示意图。
- **故障排查与 TTL 说明指南**：直观展示为什么修改 DNS 记录后，在 `TimeToLive` 到期前解析器仍会返回旧的缓存记录。

## 何时不用

- **真实域名解析或实时拨测监控**：`DnsResolution` 不发起真实网络查询；真实查询日志或拨测数据请使用 [Table](/arc/table) 展示。
- **复杂记录类型排查（MX、TXT、CNAME）**：该图解专注于单次地址查询流程；真实域名所有权或记录配置校验请使用 [Domain verify](/arc/domain-verify)。
- **同屏放置多个自动播放图解**：每个播放中的组件都会由 `UIClock` 驱动重绘；建议每页只保留一个自动播放实例，其余设为 `AutoPlay="false"`。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题与 Special 视觉组件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

未配置属性时，`DnsResolution` 默认查询示例域名 `docs.lumen-garden.dev`，解析结果为文档保留地址 `203.0.113.42`（TTL `300s`），并在随后演示一次缓存命中的重复查询。

```xml
@using AwA.Arc.Special

<DnsResolution Domain="status.paper-kite.io"
               Address="198.51.100.7"
               TimeToLive="60"
               IsRepeatLookupShown="false"
               IsLooping="true" />
```

在 C# 中可通过 `OnStepChanged`（或 `StepChanged` 事件）、`OnFinished` 与 `OnReady` 监听章节切换或外部控制播放：

```csharp
using AwA.Arc.Special;

var dns = new DnsResolution
{
    Title = "Looking up the status page",
    Domain = "status.paper-kite.io",
    Address = "198.51.100.7",
    TimeToLive = 60,
    AutoPlay = false,
    OnStepChanged = step => Console.WriteLine($"Entered chapter: {step}"),
    OnFinished = () => Console.WriteLine("Lookup finished"),
};
```

### 章节流程

| 章节 | 发生的过程 |
| --- | --- |
| `Query` | 浏览器发出查询，递归解析器检查缓存后未命中（`CacheEmpty`）。 |
| `Root` | 根服务器将解析器指引至对应的顶级域服务器（如 `.dev`）。 |
| `Tld` | 顶级域服务器进一步指引至该域名的权威名称服务器（`ns1.` 拼上域名最后两段）。 |
| `Authoritative` | 权威名称服务器返回目标 `Address` 与 `TimeToLive`。 |
| `Answer` | 解析器将记录存入缓存、开启 TTL 倒计时，并把地址交还浏览器。 |
| `Cached` | 当 `IsRepeatLookupShown` 为 `true` 时，第二次相同查询直接命中缓存，一次往返即完成响应。 |

每个章节均在停顿点收尾，因此调用 `StepForward()`（或点击单步按钮）会精确前进一个章节。`Domain` 至少需包含两段标签（例如 `example.dev`），`TimeToLive` 会被限制在 `0..604800` 秒范围内。

### 播放控制、倍速与本地化

- **命令式方法**：通过 `OnReady` 获取实例后，可调用 `Play()`、`Pause()`、`StepForward()`、`Restart()` 或 `SetSpeed(double)`（`0` 到 `4`）。
- **页脚控件**：包含播放/暂停、单步前进、重新开始按钮以及 `0.5×` / `1×` / `2×` 分段倍速控件（可通过 `AreControlsVisible = false` 隐藏）。
- **多语言定制**：通过 `DnsResolutionLabels` 替换节点名称、状态词、日志模板与读数标签，通过 `DnsResolutionPlaybackLabels` 替换按钮文案。

### 组合属性与设计令牌

所有 AwA.Arc 控件均支持标准的 AwAUI 组合挂钩：`Class` 合并根节点工具类，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

组件引用的设计令牌包括：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

## 响应式行为

- **宽布局（`≥ 520px`，`WideWidth`）**：根服务器、顶级域服务器与权威服务器在递归解析器右侧竖向排成一列。
- **窄布局（`< 520px`）**：三台上游服务器移至解析器下方排成一行，并缩小节点标签以适配可用宽度。
- **尺寸与内边距**：卡片最大宽度 `760px`；内边距在 `≥ 560px` 时为 `24px`，`420px–559px` 时为 `20px`，`< 420px` 时收紧为 `16px`；低于 `420px` 时隐藏 `"Speed"` 文本标签（保留控件无障碍名称）。

## 动效

- 基于 AwAUI 的 `UIClock` 驱动并在单一 `DrawingSurface` 上绘制，零 DOM 重建；卡片滚出视口时自动停止时钟推进。
- 在 **Full** 动效下，带柔光拖尾的数据包沿每条贝塞尔曲线飞行 `0.9s`，当前节点亮起强调色光环，日志行上浮 `6px` 并在 `240ms` 内淡入，查询耗时在 `0.5s` 内递增计数，缓存命中时边框闪烁提示。
- 在 **Reduced** 或 **Off** 动效下（或设置 `MotionLevelOverride = ArcMotionLevel.Reduced`），卡片打开即呈结束态；点击重播或单步时，各章节原地切换，不播放数据包飞行动画。

## 无障碍与键盘

- 卡片根节点采用以 `Title` 命名的 `role="group"`，绘图舞台使用 `role="img"` 并通过动态 `aria-label` 汇总最新消息和两项读数。
- 礼貌型实时区域仅在用户主动单步、暂停或重启时朗读当前章节说明，自动播放期间保持安静。
- 颜色并非唯一信号：消息日志明确写出发送方、接收方与消息内容，状态栏也同时配有图标和文字（`Ready`、`Resolving`、`Paused`、`Resolved`）。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在播放/暂停、单步前进、重新开始与速度分段控件间切换焦点 |
| `Enter` / `Space` | 激活当前聚焦的播放控制按钮 |
| `ArrowLeft` / `ArrowRight` | 在速度控件上切换 `0.5×`、`1×` 与 `2×` |
| `Home` / `End` | 在速度控件上直接跳至 `0.5×` 或 `2×` |

## API 参考

`DnsResolution` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Address` | `string` | `"203.0.113.42"` | 权威服务器返回的示例 IP 地址。 |
| `AreControlsVisible` | `bool` | `true` | 是否显示页脚的播放与倍速控件。 |
| `AutoPlay` | `bool` | `true` | Full 动效下挂载后是否自动开始播放。 |
| `Domain` | `string` | `"docs.lumen-garden.dev"` | 演示查询的域名（至少需包含两段标签）。 |
| `IsLooping` | `bool` | `false` | 结束后等待 4 秒是否自动循环重播。 |
| `IsRepeatLookupShown` | `bool` | `true` | 末尾是否展示第二次直接命中缓存的查询。 |
| `Labels` | `DnsResolutionLabels` | `DnsResolutionLabels` | 节点名称、状态词与日志消息的本地化配置。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 按实例覆盖主题动效等级（如 `ArcMotionLevel.Reduced`）。 |
| `PlaybackLabels` | `DnsResolutionPlaybackLabels` | `DnsResolutionPlaybackLabels` | 播放、暂停、重播、单步与重启按钮的文本集合。 |
| `Speed` | `double` | `1` | 故事时钟倍率（`0` 到 `4`）。 |
| `TimeToLive` | `int` | `300` | 模拟缓存存活时间（秒，限制在 `0..604800`）。 |
| `Title` | `string` | `"DNS resolution"` | 卡片标题及分组无障碍名称。 |
| `OnFinished` | `Action?` | `null` | 每次查询流程播放结束时触发。 |
| `OnReady` | `Action<DnsResolution>?` | `null` | 挂载完成时触发并传出组件实例，便于命令式控制。 |
| `OnSpeedChanged` | `Action<double>?` | `null` | 用户切换页脚倍速控件时触发。 |
| `OnStepChanged` | `Action<DnsResolutionStep>?` | `null` | 故事进入新章节（含 `Done`）时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `CanStep` | `bool` | `—` | 只读属性，当前是否可执行 `StepForward()`。 |
| `EffectiveSpeed` | `double` | `—` | 只读属性，当前生效的播放倍速。 |
| `IsFinished` | `bool` | `—` | 只读属性，流程是否已到达 `Done`。 |
| `IsPlaying` | `bool` | `—` | 只读属性，当前是否正在播放。 |
| `IsStepping` | `bool` | `—` | 只读属性，是否正在执行单章推进。 |
| `Step` | `DnsResolutionStep` | `—` | 只读属性，当前所处的故事章节。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整动效：包含贝塞尔数据包飞行、节点光环与计数递增动画。 |
| `Reduced` | `1` | 减弱动效：打开即呈完成态，章节切换原地生效且不绘制飞行包。 |
| `Off` | `2` | 关闭动效：所有章节与状态变化瞬时完成。 |

### `DnsResolutionLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Ready` | `string` | `"Ready"` | 开始前的页眉状态文本。 |
| `Resolving` | `string` | `"Resolving"` | 播放或单步期间的页眉状态文本。 |
| `Paused` | `string` | `"Paused"` | 暂停时的页眉状态文本。 |
| `Resolved` | `string` | `"Resolved"` | 流程结束后的页眉状态文本。 |
| `Speed` | `string` | `"Speed"` | 倍速分段控件前方的文本标签及无障碍名称。 |
| `Client` | `string` | `"Browser"` | 客户端节点名称。 |
| `Resolver` | `string` | `"Recursive resolver"` | 递归解析器节点名称。 |
| `ResolverNote` | `string` | `—` | 递归解析器节点下方的副标题说明。 |
| `Root` | `string` | `"Root server"` | 根名称服务器节点名称。 |
| `Tld` | `string` | `—` | 顶级域服务器节点名称。 |
| `Authoritative` | `string` | `—` | 权威名称服务器节点名称。 |
| `Cache` | `string` | `"Cache"` | 缓存面板标题。 |
| `CacheEmpty` | `string` | `—` | 尚无缓存记录时缓存面板内的占位文本。 |
| `RoundTrips` | `string` | `"Round trips"` | 往返次数读数标签。 |
| `LookupTime` | `string` | `"Lookup time"` | 模拟耗时读数标签。 |
| `Ask` | `Func<string, string>` | `—` | 接收域名的查询消息格式化函数。 |
| `NotCached` | `string` | `—` | 缓存未命中时的解析器说明文本。 |
| `FoundInCache` | `string` | `—` | 缓存命中时的解析器说明文本。 |
| `ReferToTld` | `Func<string, string>` | `—` | 根服务器转介消息格式化函数（参数为顶级域，如 `".dev"`）。 |
| `ReferToZone` | `Func<string, string>` | `—` | TLD 转介消息格式化函数（参数为权威服务器主机名）。 |

### `DnsResolutionPlaybackLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Play` | `string` | `"Play"` | 就绪或暂停状态下播放按钮文本。 |
| `Pause` | `string` | `"Pause"` | 播放期间暂停按钮文本。 |
| `Replay` | `string` | `"Play again"` | 流程结束后的重播按钮文本。 |
| `Step` | `string` | `"Next step"` | 单章前进按钮文本。 |
| `Restart` | `string` | `"Restart"` | 重新开始按钮文本。 |

### `DnsResolutionStep` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Ready` | `0` | 尚未发起首次查询的初始静止状态。 |
| `Query` | `1` | 浏览器向递归解析器发出查询且缓存未命中。 |
| `Root` | `2` | 根服务器将解析器引向顶级域名称服务器。 |
| `Tld` | `3` | 顶级域服务器将解析器引向域名的权威名称服务器。 |
| `Authoritative` | `4` | 权威服务器返回 IP 地址与存活时间（TTL）。 |
| `Answer` | `5` | 解析器将记录写入缓存并返回给浏览器。 |
| `Cached` | `6` | 第二次相同查询直接从解析器缓存返回结果。 |
| `Done` | `7` | 整个解析演示流程结束。 |
| `ClientQuery` | `100` | 向后兼容的旧版枚举别名，对应客户端发起查询。 |
| `CacheMiss` | `101` | 向后兼容的旧版枚举别名，对应解析器缓存未命中。 |
| `RootQuery` | `102` | 向后兼容的旧版枚举别名，对应向根服务器查询。 |
| `RootReferral` | `103` | 向后兼容的旧版枚举别名，对应根服务器返回转介。 |
| `TldQuery` | `104` | 向后兼容的旧版枚举别名，对应向顶级域服务器查询。 |
| `TldReferral` | `105` | 向后兼容的旧版枚举别名，对应顶级域服务器返回转介。 |
| `AuthQuery` | `106` | 向后兼容的旧版枚举别名，对应向权威服务器查询。 |
| `AuthAnswer` | `107` | 向后兼容的旧版枚举别名，对应接收权威应答。 |
| `CacheStore` | `108` | 向后兼容的旧版枚举别名，对应将应答写入缓存。 |
| `ClientAnswer` | `109` | 向后兼容的旧版枚举别名，对应向客户端返回结果。 |
| `RepeatCached` | `110` | 向后兼容的旧版枚举别名，对应重复查询命中缓存。 |

## 相关组件

- [Payment flow](/arc/payment-flow)：展示多方银行卡授权与清算流程的动态图解。
- [Multi-region failover](/arc/multi-region-failover)：演示跨区域健康检测与流量切换的故障转移图解。
- [Data flow](/arc/data-flow)：展示事件流经多级处理管线的动态流向图。
- [Domain verify](/arc/domain-verify)：交互式域名 DNS 记录校验流程组件。

## 源码

- `src/AwA.Arc.Special.Visuals/Illustrations/DnsResolution.cs`
- NuGet 包：`AwAUI.Arc.Special`
