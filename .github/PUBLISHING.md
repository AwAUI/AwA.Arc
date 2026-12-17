# 发布 NuGet

仓库使用 **NuGet.org Trusted Publishing**（GitHub OIDC）发布，不保存长期 API key。
工作流：[`publish.yml`](workflows/publish.yml)。

## 一次性配置

### 1. 在 nuget.org 添加 Trusted Publishing 策略

登录 nuget.org → 右上角用户名 → **Trusted Publishing** → **Add a new policy**，填写：

| 字段 | 值 |
|---|---|
| Policy Owner | `AwAUI` 组织（或拥有这些包的账号；必须与包的 owner 一致） |
| Repository Owner | `AwAUI` |
| Repository | `AwA.Arc` |
| Workflow File | `publish.yml`（只写文件名，不带 `.github/workflows/`） |
| Environment | 留空 |

如果策略里可以配置 scope / 包匹配模式，请设为 `*` 或至少包含 `AwAUI.Arc.*`，否则首次发布新包会被拒绝。
工作流不使用 GitHub Environment，因此策略里的 Environment 必须留空。

### 2. 设置仓库变量

```sh
gh variable set NUGET_USER --repo AwAUI/AwA.Arc --body "<你的 nuget.org 用户名>"
```

`NUGET_USER` 是 nuget.org 的**账号名（profile name）**，不是邮箱；即使 Policy Owner 选择 `AwAUI` 组织，
这里也必须填写创建该策略的个人账号，而不是组织名。
工作流运行时 `NuGet/login@v1` 会把 GitHub OIDC token 换成 1 小时有效的临时 API key；
仓库里不需要、也不应该添加 `NUGET_API_KEY` secret。

## 发布

推荐通过 GitHub Release：

1. 打 tag，例如 `v0.1.0` 或 `v0.2.0-preview.1`；
2. 以该 tag 创建并发布 Release；
3. `Publish NuGet` 工作流会打包并推送到 nuget.org。

也可以手动触发：

- Actions → **Publish NuGet** → Run workflow，填写 `version`；
- 勾选 `dry_run` 只打包并上传 artifact，不推送。

## AwAUI 依赖

AwA.Arc 的所有库、示例与测试通过 NuGet `PackageReference` 引用 `AwAUI.*`，版本集中管理在 [`Directory.Packages.props`](../Directory.Packages.props) 中。

升级 AwAUI 依赖时，先确认目标版本已发布到 nuget.org，再更新 [`Directory.Packages.props`](../Directory.Packages.props) 中的 `AwAUI.*` 版本号并验证构建与测试。

版本号覆盖使用 `-p:ArcPackageVersion`（AwA.Arc 与 AwAUI 版本线相互独立）。

## 包清单

发布工作流从 `AwA.Arc.slnx` 筛出所有 `src/` 库项目逐个打包（不构建 samples/tests），
包括 `AwAUI.Arc`、`AwAUI.Arc.Core`、`AwAUI.Arc.Pro`、`AwAUI.Arc.Blocks.*`、`AwAUI.Arc.StreamMark.*`、
`AwAUI.Arc.Themes.*` 等全部组件包。

NuGet 包 ID 使用 `AwAUI.Arc*` 前缀；程序集名与 C# 命名空间仍为 `AwA.Arc*`，因此这是包发布标识迁移，
不是源码命名空间迁移。

## 包元数据

公共元数据在 [`build/Packaging.props`](../build/Packaging.props) 与
[`Directory.Build.props`](../Directory.Build.props)：

- 图标：`build/package-icon.png`（128×128，与 AwAUI 包同一品牌图标）；
- README：项目自带 `README.md` 时打包它，否则打包仓库根 `README.md`；
- 符号包：`.snupkg` 与 `.nupkg` 一起推送；
- 许可证：`MIT`（`PackageLicenseExpression`）；
- 输出目录 `artifacts/packages`。

本地验证：

```sh
dotnet pack src/AwA.Arc.Core/AwA.Arc.Core.csproj -c Release -p:ArcPackageVersion=0.1.0-test
unzip -l artifacts/packages/AwAUI.Arc.Core.0.1.0-test.nupkg
```
