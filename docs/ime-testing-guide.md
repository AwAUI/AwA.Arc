# CJK & IME Composition Testing Guide

This document describes the automated IME test coverage in `AwA.Arc` and the manual verification checklist for real OS desktop IMEs that cannot be driven deterministically inside headless CI runners.

## 1. Automated CI Coverage (Fake `TextInputMethod` / `ITextInputClient` Routing)

Automated tests attach a recording `TextInputMethod` to `UIRoot.Input.TextInputMethod` and drive the platform-facing `ITextInputClient` composition callbacks (`SetComposition`, candidate/caret updates, `Commit`, cancel via empty composition) alongside `RawKeyEvent` dispatch:

| Component | Test Suite | Covered Flows |
| --- | --- | --- |
| `AwA.Arc.Input` | `tests/AwA.Arc.Tests/ImeCompositionCoverageTests.cs` | Start, multiple candidate/caret updates, `Enter` submit guard during composition, single-occurrence commit, cancel/reset, focus & selection invariants. |
| `AwA.Arc.Textarea` | `tests/AwA.Arc.Tests/ImeCompositionCoverageTests.cs` | Multiline preedit start/update/commit, single-occurrence commit without clobbering prior lines, cancel/reset, focus preservation. |
| `AwA.Arc.CodeEditor` | `tests/AwA.Arc.Tests/ImeCompositionCoverageTests.cs`, `CodeEditorTests.cs`, `UnicodeEditorTests.cs` | Custom `ITextInputClient` binding on focus, preedit start/update/caret-rect progression, shortcut & navigation suppression (`Enter`, `Tab`, `ArrowLeft`, `Ctrl/Cmd+A/C/V/Z`, `Escape`), exact single commit, cancel/reset. |
| `AwA.Arc.DataGrid` (Text & Multiline inline editors) | `tests/AwA.Arc.Productivity.Tests/DataGridImeCompositionTests.cs` | Inline editor auto-focus + `TextInputMethod` client attachment, preedit start/update/draft-vs-store isolation, `Escape`/`Tab`/`Enter`/`Ctrl/Cmd+Enter`/`Ctrl/Cmd+Z/A` guards during composition, exact single commit to draft then store, cancel/reset, grid focus restoration. |
| `AwA.Arc.TerminalView` | `tests/AwA.Arc.MediaAndProtocol.Tests/TerminalTests.cs` | Platform `TextInputMethod` binding, preedit caret tracking, raw `KeyDown` suppression, single UTF-8 commit, blur reset. |

## 2. Manual Real-OS IME Verification Checklist

Headless CI cannot open native OS candidate windows or inject real Cocoa (`NSTextInputClient`) / Win32 (`WM_IME_COMPOSITION`) / Wayland-X11 (`IBus`/`Fcitx5`) events. Before major releases touching text input, run `samples/AwA.Arc.Gallery.Desktop` and verify the following matrix manually:

### Environments

- **macOS (arm64)**: macOS 15+ with built-in **Simplified Chinese — Pinyin (简体拼音)**
- **Windows 11 (x64)**: **Microsoft Pinyin (微软拼音)**
- **Linux (Ubuntu 24.04+)**: **IBus Intelligent Pinyin** or **Fcitx5 Pinyin**

### Steps & Expected Results (repeat for `Input`, `Textarea`, `CodeEditor`, and `DataGrid` Text / Multiline cells)

1. **Candidate window placement**: Click into the control, switch to Pinyin IME, type `zhongwen`.
   - Expected: OS candidate popup appears anchored near the caret (never at `(0, 0)`), underlined preedit displays inline, and no duplicate Latin characters leak into the value.
2. **Candidate navigation & selection**: Press `ArrowDown` / `ArrowRight` / `Space` / digit `1` while the candidate window is open.
   - Expected: Candidate list updates without moving grid selection, submitting forms, or inserting extra characters.
3. **Commit CJK text**: Press `Space` or `1` to commit `中文`.
   - Expected: `中文` appears **exactly once**; caret sits immediately after `中文`; in `DataGrid`, store value remains unchanged until `Enter` (Text) or `Ctrl/Cmd+Enter` (Multiline).
4. **Commit raw English from IME**: Type `hello` in Pinyin mode and press `Enter`.
   - Expected: `hello` commits once into the draft without prematurely closing or submitting the `DataGrid` editor or form.
5. **Cancel composition**: Type `quxiao` and press `Escape` once.
   - Expected: Preedit disappears, prior content remains intact, and in `DataGrid` the inline editor remains open (a *second* `Escape` cancels the cell edit and returns focus to the grid).
6. **Focus change during composition**: Type `ceshi` and click outside the editor.
   - Expected: Preedit is cleanly finalized or cleared with no lingering underline or orphaned candidate window.
