# InkBall · Dot 桌面助手

<p align="center">
  <img src="docs/Dot.png" alt="Dot 头像" width="156" height="156">
</p>

**InkBall**（窗口标题为「小黑球」）是一个悬浮在 Windows 桌面上的 Agent 启动器。默认头像是根据所提供的 Dot 截图重新绘制的云朵形象。单击头像即可打开输入条，把问题、截图或语音转写交给本机已配置的 Agent。

默认使用当前 Windows 用户的 Codex CLI 登录。也可以切换到 Claude Code、Ollama、OpenAI 兼容接口、自定义 HTTP Agent、命令行 Agent / Harness，以及 ACP Agent。

完整操作步骤、各连接方式的填写说明和数据路径见 [使用说明.md](使用说明.md)。

## 可以做什么

- **打开对话**：单击 Dot，或按 `Ctrl + Alt + 空格`。按住头像拖动可改位置。右键头像或托盘图标可退出。程序只运行一个实例，再次启动会唤起输入条。
- **截图提问**：`Ctrl + Alt + S` 或输入框右侧的框选图标进入截图。单击蓝色区域选取内容，也可以按住左键拖动精确框选。右键或 `Esc` 取消。选区只在本地预览；也可在输入框里用 `Ctrl + V` 粘贴剪贴板图片，或把图片、文本文件拖进对话窗口。
- **语音输入**：点击麦克风，或按 `Ctrl + Alt + V` 开始录音，再次操作结束。程序调用本机 FFmpeg 录音和 Whisper `small` 模型转写，识别文本会先放回输入框供修改，不会自动发送。本版没有内置语音通话，可在输入框中使用 Windows 自带的 `Win + H` 听写。
- **发送与停止**：`Enter` 发送，`Shift + Enter` 换行。发送后按方块停止。`Esc` 收起对话，生成会继续。「翻译」和「解释」会填入问题。鼠标悬停消息可复制；回复旁可朗读。
- **切换 Agent 与模型**：点击聊天顶部的 Agent 名称，或右键 Dot，选择已发现的 Agent、模型和思考强度（自动、关闭、低、中、高、很高、最大）。各 Agent 的历史分开，未发送的草稿和选图会随切换保留。
- **更换头像**：右键 → 更换头像，可选 Dot、小白球、小黑球，或导入自己的图片。导入图片以居中正方形裁剪并以圆形显示。
- **管理 Agent**：右键菜单可扫描本机命令行 Agent / Harness、添加或配置 Agent、检查当前 Agent，以及把当前对话导出为桌面上的 Markdown 文件。

## 可以驱动哪些 Agent

程序支持这些连接方式：

| 连接方式 | 说明 |
| --- | --- |
| Codex CLI | 使用本机登录，调用 `codex exec`。默认只读沙箱和临时会话；可在设置中改为允许修改工作区。思考强度默认高，会传给 `model_reasoning_effort`。 |
| Claude Code CLI | 使用本机登录，关闭内置工具和会话持久化。需要支持 `stream-json` 的 CLI。 |
| Ollama | 使用本机 HTTP 服务。默认地址 `http://127.0.0.1:11434`，本机预设模型 `qwen2.5:0.5b`，并启用 Windows 本地 OCR。 |
| OpenAI 兼容接口 | 填写含 `/v1` 的基础地址或完整 `/chat/completions` 端点以及模型名，可填 Bearer 密钥。使用非流式 Chat Completions。 |
| 自定义 HTTP Agent | 对完整 POST 地址发送 JSON，返回纯文本或带有 `reply`、`output`、`text` 字段的 JSON。不支持 SSE。 |
| 命令行 Agent / Harness | 直接启动可执行文件，不经过 Shell。参数模板支持 `{prompt}`、`{model}`、`{reasoning}`、`{permission}` 和 `{image}`。 |
| ACP Agent / Harness | 通过 Agent Client Protocol 的 stdio 连接。通常参数填写 `--acp`。 |

启动时会自动发现本机的 GitHub Copilot CLI 和 Grok Build CLI，右键菜单可以重新扫描。其他 CLI 可在「添加 Agent」中选择「命令行 Agent / Harness」，填入可执行文件和模板。命令行程序需要有非交互、单次提示模式，并把回答输出到标准输出。只有桌面 GUI、没有 CLI、ACP 或 HTTP/API 的应用，不能被通用程序直接驱动。

这样可以接入 Copilot CLI、Grok Build CLI、Aider、Goose、OpenCode、Qwen、DeepSeek CLI，以及其他支持单次提示的 Harness。

## 运行要求

- 64 位 Windows，并安装 [.NET 8 Windows 桌面运行时](https://dotnet.microsoft.com/download/dotnet/8.0)。
- 使用 Codex 或 Claude Code 时，需要先安装并登录对应 CLI。本机调用不等于离线运行。
- 使用 Ollama 时，需要先启动本机 Ollama 服务。
- 使用语音输入时，需要本机已安装 FFmpeg 和 Whisper，并能在常见安装路径或 `PATH` 中找到。Whisper 首次运行可能需要几秒加载模型。没有检测到麦克风时，程序会显示具体提示。
- 开启本机识字后，程序通过 Windows PowerShell 调用系统 OCR，把图片内容以识别文字形式提交。

本仓库当前提供源码。请按下一节编译得到 `InkBall.exe` 后再运行。

## 从源码编译

需要 Windows 版 .NET 8 SDK 和 `win-x64` 桌面目标包。项目没有额外 NuGet 依赖。

在包含 `InkBall.csproj` 的目录执行：

```powershell
dotnet publish -c Release -o publish
```

编译完成后，运行 `publish` 目录中的 `InkBall.exe`。适用于已安装 .NET 8 Windows 桌面运行时的 64 位 Windows。

## 数据与隐私

- 用户配置、位置和导入的头像保存在 `%LOCALAPPDATA%\InkBall\settings.json`。API Key 使用 Windows DPAPI 按当前用户保护。
- 按发送才会把问题、选图和该 Agent 最近最多六轮文本交给所选服务。各 Agent 的对话会保存在 `%LOCALAPPDATA%\InkBall\sessions`，每个 Agent 最多保留最近 20 轮。
- 命令行适配器会在 `%LOCALAPPDATA%\InkBall\runs` 下创建独立临时目录，正常结束后清理。语音录音会在 `%LOCALAPPDATA%\InkBall\voice` 中创建临时 WAV，转写完成后删除。
- 应用没有设置开机启动。服务端及命令行工具自身的数据保留设置独立生效。

更完整的说明见 [使用说明.md](使用说明.md)。

## 许可证

本项目使用 [MIT License](LICENSE)。
