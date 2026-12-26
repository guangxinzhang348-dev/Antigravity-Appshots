# Antigravity Appshots | 应用画面快捷附加

[English](README.en.md) · MIT License · Windows x64 · v1.0.0

一个独立的 Windows 托盘助手，按 **Scroll Lock (ScrLk)** 将当前应用窗口截为 PNG，并尝试把截图附加到 Google Antigravity Desktop 的消息输入框。不自动发送消息，不需要 API Key，不修改 Antigravity 安装文件。

## 功能

- **窗口截图**：使用 Windows 原生 PrintWindow API 捕获前台窗口。原始 PNG 存在本机，不读取其他窗口或整屏作为兜底。
- **快捷附加**：默认尝试一次剪贴板图片粘贴，只处理唯一识别出的 Antigravity 消息输入框；输入框、焦点、选区或剪贴板状态不明确时停止，不自动发送。
- **可访问性文字**：托盘菜单可选开启；通过 Windows UI Automation 采集窗口信息和有限的可见控件文字。默认关闭，生成同名 TXT，尽可能追加到草稿。
- **本地记录**：截图与可选 TXT 保存至 `%LOCALAPPDATA%\AntigravityAppshots-Public\Captures`，托盘可直接打开目录。
- **开机自启**：当前 Windows 用户可随时启用或关闭；新安装默认关闭，不需要管理员权限。
- **独立实现**：只使用 Windows/.NET Framework 提供的接口，不包含也不调用 Codex 原生引擎、脚本或私有协议。

## 快速开始

1. 在本仓库下载 [AntigravityAppshots.exe](bin/AntigravityAppshots.exe)，下载后可用 [SHA256SUMS.txt](SHA256SUMS.txt) 核对。
2. 双击启动，在 Windows 系统托盘找到本工具。程序未做 Authenticode 签名，可审阅源码并自行编译。不要关闭 Windows 安全保护。
3. 打开 Antigravity 并切换到要截取的应用，在不按其他修饰键的情况下按 Scroll Lock。
4. 检查 Antigravity 草稿中的附件是否已经出现，确认后自行发送。如果自动附加被安全检查跳过，可从截图目录手动拖入 PNG / TXT。
5. 从托盘菜单选择退出。若快捷键被其他工具占用，先退出占用该快捷键的程序。

## 自行编译

Windows x64，PowerShell，Windows .NET Framework 4.x C# 编译器：

```powershell
.\build.ps1
$p = Start-Process .\bin\AntigravityAppshots.exe -ArgumentList '--self-test' -PassThru -Wait
$p.ExitCode
```

自检退出码 0 表示合成窗口截图、空黑图拒绝、控件名称和 UI Automation 文字读取均通过；`--probe-target` 仅读取目标窗口和输入框识别状态（0 识别，20 未找到唯一窗口，21 未找到唯一输入框，22 检查异常）。

## 隐私和兼容性

- 程序本身无网络、遥测、登录或 API 调用，只有用户按下快捷键才会捕获。截图、可访问性文字、标题可能包含私人信息；发送前请查看草稿，避免捕获敏感窗口。
- UIA 采集跳过被标记为密码的控件及不可见控件，不读取普通编辑控件的值，但不能保证附件内无敏感内容。Windows 剪贴板历史也可能保留临时数据；剪贴板仅尽力恢复。
- PNG 保留本地捕获尺寸；目标平台可能压缩附件。本工具不保证模型收到原始分辨率。
- GPU 游戏、最小化窗口、受保护内容或不支持 PrintWindow 的应用可能无法捕获，黑色空图会拒绝。不实现 Codex 的原生窗口飞入动画。
- 自动附加只支持默认安装路径下、唯一可见且可访问的 Antigravity 窗口。遇到未识别 UI、非空选区、多个窗口、焦点切换或不支持的剪贴板格式会跳过；不重复粘贴。程序不能确认图片已被目标接收，需用户检查。
- 本版本在 Windows x64 使用合成窗口进行自检；真实 Antigravity 端附加效果需按实际版本验证。
- 截图文件不会自动删除，请手动管理保存目录。

## License

MIT。非官方独立工具，与 Google、OpenAI 不存在官方隶属或背书关系。相关产品名称及商标归各自权利人。

