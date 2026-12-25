**简体中文** · [English](README.en.md)

# QuickText

> Windows 托盘速贴：常用文本 / 图片，几键贴到光标处

常驻托盘。邮箱、签名、模板、回复、提示词、Skills、图片等存一次，在**任意输入框**里搜拼音或打缩写，贴到光标处。

- 单文件绿色版，**无账号**；启动检查更新默认开启（可关），AI 生成为可选联网
- 数据是本地 **JSON**，可放同步盘；明文存储，机密请用密码管理器
- 深色 / 浅色 / 跟随系统；**18 种界面语言**；设置即时生效

![QuickText 高效文本与提示词管理工具](docs/images/QuickText高效文本管理工具.png)

## 下载

官网：[rockyflux.github.io/QuickText](https://rockyflux.github.io/QuickText/) · **[⬇ 下载最新版](https://github.com/rockyflux/QuickText/releases)** — Windows x64；绿色版与安装版并存。

| 文件 | 前提 | 说明 |
| --- | --- | --- |
| `QuickText-<版本>-win-x64.zip` | 无 | **拿不准就下这个**（解压即用） |
| `QuickText-<版本>-win-x64-setup.exe` | 无 | 安装向导（默认可改路径的当前用户安装；可选所有用户） |
| `QuickText-<版本>-win-x64-needs-dotnet10.zip` | 已装 [.NET 10 桌面运行时](https://dotnet.microsoft.com/download/dotnet/10.0) | 体积更小 |
| `QuickText.exe` | 同上 | 无 zip，点开即用或覆盖更新 |

未签名：SmartScreen 点**更多信息 → 仍要运行**。

或用 [Scoop](https://scoop.sh)：

```powershell
scoop bucket add rockyflux https://github.com/rockyflux/scoop-bucket
scoop install rockyflux/quicktext
```

## 上手

1. 双击 `QuickText.exe`（托盘常驻，首次带示例库）
2. `F1` 呼出完整搜索面板 → 搜拼音 / 名称 → 回车，贴到光标处；或 `Alt+/` 在输入光标附近呼出快捷搜索面板
3. 托盘右键打开**管理**维护条目；**设置**改热键、主题、语言等

同一库还可：打缩写触发**文本指令**、用 `{变量}` 做模板、开启**剪贴板历史**（默认 `Ctrl+Shift+V`）、在管理器里用 **AI 生成**起草条目。

## 能力一览

- **搜索**：名称 / 拼音 / 缩写 / 正文；分类浏览；收藏与最近常用
- **内容**：文本与图片；按条目启用变量占位符；可选代码语法高亮
- **扩展**：文本指令、剪贴板历史（文本、3 天 / 默认 100 条，最多 300）、Skills 导入、AI 生成（自备 Key）
- **数据**：本地 JSON、导出/导入备份、每日自动备份、便携模式（数据跟 exe 走）

## 构建

根目录运行 `build.bat`（菜单：编译 / 测试 / 冒烟 / 打包 / 安装包；也可 `build.bat 1`…`9` 直接选）。安装包需本机已装 [Inno Setup 6](https://jrsoftware.org/isinfo.php)。或：

```bash
dotnet build QuickText.sln -c Debug
dotnet test  tests/QuickText.Core.Tests/QuickText.Core.Tests.csproj
dotnet run  --project src/QuickText.App
dotnet publish src/QuickText.App -c Release -p:PublishProfile=win-x64                 # 自带运行时
dotnet publish src/QuickText.App -c Release -p:PublishProfile=win-x64-needs-dotnet10  # 需已装 .NET 10 桌面运行时
```

需要 .NET 10 SDK。仅 Windows。
