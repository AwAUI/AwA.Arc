---
title: "表单与表单项 (Form & FormItem)"
summary: "结构化表单容器与 FormItem 字段包装器，提供标签、必填星号与校验错误提示。"
---

<Demo name="Preview" />

## 何时使用

`Form` 与 `FormItem` 用于以统一间距和排版组织多个输入控件、选择器、开关与提交按钮。`Form` 会统一拦截内部 `<button type="submit">` 的点击以及单行输入框中的 `Enter` 按键，触发 `OnSubmit` 回调；`FormItem` 负责展示标签、必填星号、辅助说明与错误提示行。

- **注册、登录与个人资料表单**：以稳定的垂直间距（`gap-5`）编排姓名、邮箱、角色和简介字段，配合清晰的 `*` 必填标识与内联红色错误提示。
- **结账与工作区设置页**：将 `FormItem.For` 与子控件的 `Id` 绑定，点击标签即可聚焦对应控件，并在 `role="alert"` 区域即时呈现前端或服务端校验错误。
- **弹窗与抽屉内的表单**：在覆盖层中承载紧凑表单，让用户在文本框按 `Enter` 或点击主提交按钮时统一执行校验与提交。

## 何时不用

- **需要自动关联 `aria-describedby`、实时字数统计（`MaxLength`）或成功确认态的单个字段**：请使用[表单字段 (FormField)](/arc/form-field)（或[字段 (Field)](/arc/field)）。
- **包含表头、明细行、自动汇总与脏检查的主从单据编辑**：请使用[记录编辑器 (RecordEditor)](/arc/record-editor)。
- **逐项属性检查与编辑对象配置**：请使用[属性网格 (PropertyGrid)](/arc/property-grid)。
- **需要分步骤完成的复杂流程**：请使用[多步表单 (MultiStepForm)](/arc/multi-step-form)。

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

<Form OnSubmit="HandleSubmit" class="w-full max-w-md">
    <FormItem Label="姓名" For="demo-name" Required="true" Error="@_nameError.Value">
        <Input Id="demo-name"
               Value="@_name.Value"
               Invalid="@(!string.IsNullOrEmpty(_nameError.Value))"
               ValueChanged="v => { _name.Value = v; _nameError.Value = null; }" />
    </FormItem>

    <FormItem Label="工作邮箱"
              For="demo-email"
              Required="true"
              Description="用于接收构建通知与版本发布摘要。"
              Error="@_emailError.Value">
        <Input Id="demo-email"
               Value="@_email.Value"
               Invalid="@(!string.IsNullOrEmpty(_emailError.Value))"
               ValueChanged="v => { _email.Value = v; _emailError.Value = null; }" />
    </FormItem>

    <div class="flex items-center gap-2.5 pt-1">
        <Button Variant="ButtonVariant.Primary" type="submit">保存资料</Button>
        <Button Variant="ButtonVariant.Secondary" OnClick="_ => Reset()">清空</Button>
    </div>
</Form>
```

### C# 代码用法

```csharp
using AwA.Arc;

var name = new State<string>("Alex Rivera");
var nameError = new State<string?>((string?)null);

void HandleSubmit()
{
    nameError.Value = string.IsNullOrWhiteSpace(name.Value) ? "请输入姓名。" : null;
}

new Form
{
    Class = "w-full max-w-md",
    OnSubmit = HandleSubmit,
    Children =
    [
        new FormItem
        {
            Label = "姓名",
            For = "profile-name",
            Required = true,
            Error = nameError.Value,
            Children =
            [
                new Input
                {
                    Id = "profile-name",
                    Value = name.Value,
                    Invalid = !string.IsNullOrEmpty(nameError.Value),
                    ValueChanged = v => { name.Value = v; nameError.Value = null; },
                },
            ],
        },
        new Div
        {
            Class = "flex items-center gap-2.5 pt-1",
            Children =
            [
                new Button { Variant = ButtonVariant.Primary, Rest = new() { ["type"] = "submit" }, Children = [new Text("保存")] },
            ],
        },
    ],
};
```

## 结构与状态

### 结构组成

1. **表单容器**（`arc-form`）：渲染原生 `<form>` 元素并应用 `flex w-full flex-col gap-5`。点击内部 `<button type="submit">` 或在无修饰键状态下于 `<input>` 内按下 `Enter` 时，会调用 `PreventDefault()` 并触发 `OnSubmit`。
2. **表单项包装器**（`arc-form-item`）：`flex w-full flex-col gap-1.5` 容器，当 `Error` 非空时在根节点设置 `data-invalid="true"`。
3. **标签行**（`data-slot="arc-form-label"`）：渲染 `<label for="{For}">`（`text-sm font-medium`，报错时转为 `text-danger`）；若 `Required` 为 `true`，在旁附加 `aria-hidden="true"` 的红色 `*` 标记。
4. **控件插槽**：直接渲染 `FormItem.Children` 中的输入或选择控件（如 [Input](/arc/input)、[Select](/arc/select)、[Textarea](/arc/textarea) 或 [Checkbox](/arc/checkbox)）。
5. **辅助说明**（`data-slot="arc-form-description"`）：当 `Description` 非空时，在控件下方以 `text-xs text-secondary` 展示提示文字。
6. **错误提示行**（`data-slot="arc-form-error"`、`role="alert"`）：当 `Error` 非空时，以 `text-xs font-medium text-danger` 展示 `CircleAlert` 图标与错误文案。

### 校验与提交模式

- **配对 `For` 与 `Id`**：始终让 `FormItem.For` 与内部输入控件的 `Id` 保持一致，确保点击标签能准确聚焦控件。
- **输入即清除错误**：在子控件的 `ValueChanged` 回调中及时清空 `FormItem.Error` 与子控件的 `Invalid` 标记，避免用户修改后仍残留错误提示。
- **提交触发方式**：为主提交按钮设置 `type="submit"`，或同时配合按钮的 `OnClick` 与 `Form.OnSubmit`。

### 最佳实践

- 标签保持简洁并采用正常语序，末尾无需加冒号。
- 用 `Description` 提前说明格式或隐私用途，用 `Error` 给出明确的修正建议（例如 `"请输入形如 alex@company.com 的工作邮箱。"`）。
- 当字段超过 8 到 10 个时，建议按主题分组或改用分步/抽屉编排，避免单列表单过长。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- `Form` 与 `FormItem` 直接即时更新状态与错误行，不做额外空间位移，确保提交或修正输入时错误提示能够立即响应。

## 无障碍与键盘

- `Form` 渲染原生 `<form>` 地标元素；若同一视图包含多个表单，请通过 `Rest` 传入 `aria-label` 或 `aria-labelledby`。
- `FormItem` 通过 `<label for="{For}">` 关联控件，将装饰性 `*` 标记设为 `aria-hidden="true"`，并把校验消息置于 `role="alert"` 容器中以便屏幕阅读器即时播报。
- 当 `Error` 非空时，建议同步为子输入控件设置 `Invalid="true"` 或 `aria-invalid="true"`。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 按顺序在表单字段与操作按钮间移动焦点 |
| `Enter` | 在无修饰键的 `<input>` 中按下或聚焦 `<button type="submit">` 时触发表单 `OnSubmit` |

## API 参考

`Form` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OnSubmit` | `Action?` | `null` | 点击内部 `<button type="submit">` 或在 `<input>` 中按下 `Enter` 时触发。 |
| `Children` | `NodeList?` | `null` | 表单内部的 `FormItem`、布局容器与提交按钮。 |
| `Class` | `string?` | `null` | 合并到 `<form>` 根元素的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至 `<form>` 根元素的未匹配属性字典。 |

`FormItem` 公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | 显示在控件上方的字段标签文字。 |
| `For` | `string?` | `null` | 对应 `<label for="...">` 的目标控件 `Id`。 |
| `Description` | `string?` | `null` | 显示在控件下方的辅助说明文字。 |
| `Error` | `string?` | `null` | 校验错误文案；非空时标记 `data-invalid="true"` 并渲染 `role="alert"` 错误行。 |
| `Required` | `bool` | `false` | 是否在 `Label` 旁显示装饰性必填 `*` 号。 |
| `Children` | `NodeList?` | `null` | 渲染在表单项内的输入或选择控件节点。 |
| `Class` | `string?` | `null` | 合并到表单项容器的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至表单项根元素的未匹配属性字典。 |

## 相关组件

- [表单字段](/arc/form-field)：单字段包装器，自动绑定 `aria-describedby`、字符计数与成功状态。
- [记录编辑器](/arc/record-editor)：支持零反射对象绑定、明细行编辑、自动汇总、脏检查与异步保存的主从单据编辑器。
- [属性网格](/arc/property-grid)：无需手写表单布局即可按属性逐项编辑结构化对象。
- [多步表单](/arc/multi-step-form)：将长流程拆分为带校验的分步表单。

## 源码

- `src/AwA.Arc.Primitives/Forms/Form.cs`
- NuGet 包：`AwAUI.Arc`
