---
title: "对话框"
summary: "居中模态对话层，自带遮罩背板、Arc 面板圆角与弹簧入场动效。"
---

<Demo name="Short Form" />

## 何时使用

`Dialog` 用于需要用户明确完成输入或确认的关键中断任务，例如新建记录、编辑短表单或确认破坏性删除。

- **创建 / 编辑短表单**：字段数量较少时避免跳离当前上下文页面。
- **不可逆操作确认**：清晰说明影响范围，并将 `Danger` 确认按钮与 `Secondary` 取消按钮配对排列。

## 何时不用

- **复杂长表单或需要边看背景页面边操作**：使用 [Drawer](/arc/drawer)。
- **移动端底部手势面板**：使用 [Bottom sheet](/arc/bottom-sheet)。
- **轻量锚定菜单或字段级提示**：使用 [Popover](/arc/popover) 或 [Tooltip](/arc/tooltip)。

## 用法

```bash
dotnet add package AwAUI.Arc
```

```xml
@using AwA.Arc

<Dialog Open="@_open.Value" OpenChanged="@(v => _open.Value = v)">
    <DialogContent>
        <DialogHeader>
            <DialogTitle>编辑成员</DialogTitle>
            <DialogDescription>更新展示名称与角色权限。</DialogDescription>
        </DialogHeader>
        <DialogFooter>
            <Button Variant="ButtonVariant.Secondary" OnClick="@(_ => _open.Value = false)">取消</Button>
            <Button Variant="ButtonVariant.Primary" OnClick="@(_ => Save())">保存</Button>
        </DialogFooter>
    </DialogContent>
</Dialog>
```

## 无障碍与键盘

- 支持 `Escape` 键关闭对话框与焦点管理。
- 始终提供清晰的标题与取消入口。

## API 参考

Public properties and callbacks on `Dialog`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultOpen` | `bool` | `false` | Initial open state when uncontrolled. |
| `Modal` | `bool` | `true` | Traps focus and blocks pointer interaction with background elements. |
| `Open` | `bool?` | `null` | Controlled open state; omit for uncontrolled DialogTrigger toggling. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the dialog opens or dismisses via backdrop, Escape, or DialogClose. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |

## 源码

- `src/AwA.Arc.Primitives/Overlays/Dialog.cs`
- NuGet 包：`AwAUI.Arc`
