# SlideTimer 1.1.0-beta

[下载单文件安装器 SlideTimer-Setup.exe](https://github.com/05ZYT30/SlideTimer/releases/download/v1.1.0-beta/SlideTimer-Setup.exe)  ·  Windows PowerPoint 桌面版

保存并关闭 PowerPoint，双击安装器，选「是」安装或更新。重新运行选「否」卸载。无需下载源码。此测试版未签名，请核对来源并遵守设备安全策略。

SHA-256: E97979365B002AC3EA77F34EC6B0706DEFF861059175E122129766525B69B5E6

开发者可在 Windows PowerShell 运行 .\Build.ps1 生成安装器。以下 ZIP 步骤仅适用于源码安装。

Windows PowerPoint 分组倒计时 / Section countdown for desktop PowerPoint

**这是测试发布包，而不是已经经过 Windows PowerPoint 实机验收或数字签名的正式版本。** 
包含完整源代码、Windows 本地编译安装程序、卸载程序和计时内核测试。安装无需 Visual Studio、第三方下载、网络连接、VBA 宏或管理员权限（组织策略可能例外）。

[English](README_EN.md) · [MIT License](LICENSE)

点击「计时设置 → + 自定义」，选择起始页、结束页和时长。例如第 3–5 页输入 02:45，共享 165 秒。添加后点击「应用配置」，按 Ctrl+S 保存。支持 1 秒至 99:59:59。

## 1. 安装

1. 将整个 ZIP 解压到一个本地目录，不能只取出 Install.cmd。
2. 保存并关闭所有 PowerPoint 窗口；不要在放映中安装。
3. 双击 `Install.cmd`。脚本使用 Windows .NET Framework 自带 C# 编译器生成 AnyCPU DLL，运行内核测试，写入当前用户的 COM 注册表，并检查当前安装程序进程位数的 COM 激活。
4. 看到 Installed 提示后，重新打开 PowerPoint。中文系统中选项卡名为「放映计时」，其他系统中为 SlideTimer。
5. 安装包可以保留用于更新或卸载。

目标环境：Windows 10/11，桌面版 Microsoft PowerPoint 2016/2019/2021/Microsoft 365（32/64 位），.NET Framework 4.8，Windows PowerShell 5.1。上述为设计目标，尚未进行实机兼容性认证。不支持 macOS、Web/iPad PowerPoint、WPS、ARM 原生 Office（未验证）。

安装属于当前用户，不会更改 Office 宏安全设置，不会运行网络下载，且不需要登录任何账号。CMD 使用本进程范围的 PowerShell ExecutionPolicy Bypass 运行随包提供的明确脚本，不修改系统策略。如果组织策略或安全软件不允许加载未签名 COM 加载项，不要关闭安全防护，请联系 IT。本版无数字签名，安装前可检查源代码。

## 2. 使用

- 打开任意普通 .pptx 文件，点击「放映计时 → 计时设置」。
- 点「+ 5 分钟」添加一组，把起始和结束页修改为 3、5。
- 点「+ 3 分钟」添加第二组，把起始和结束页同时修改为 7。
- 可以添加更多组（最多 100 组）。双击或单击单元格修改数值；输入 `5` 表示 5 分钟，`03:00` 表示 3 分钟，`00:00:15` 表示 15 秒。
- 默认提前变红时间为 0，即只在 00:00 变红；设为 30 则提前 30 秒变红。
- 调整计时字号、浅色/深色背景；点击「应用配置」，按 Ctrl+S 保存 PPT。
- 使用正常 F5 或 Shift+F5 放映，也可点击「开始放映」。无需专用宏。

首次试用建议用 10 页的测试文稿。正常行为：

| 页码 | 显示 |
|---|---|
| 1–2 | 无 |
| 3–5 | 共享 05:00；同组前后翻页不会重置 |
| 6 | 无 |
| 7 | 新的 03:00 |
| 8–10 | 无 |

超时保持红色 00:00，不会自行换页。离开组再返回会重新计时；两组即使相邻且时长相同，仍然独立计时。退出放映重新开始会重置。黑屏/白屏和切换到其他应用时隐藏浮层，时间继续流逝。页码按演示文稿实际幻灯片顺序（不是自定义页码或节标题）计算。增删、重排幻灯片后请重新检查配置。

## 3. 分享

将这个 ZIP 原样发送给其他 Windows PowerPoint 用户。每个用户在自己的计算机上安装一次，就能使用插件配置任何演示文稿。计时数据保存在 PPT 的自定义 Tags 中，配置会随保存后的普通 .pptx 一起交付；收件人需要安装 SlideTimer 才会显示浮层。没有安装插件的电脑可以照常阅读和放映 PPT，但不会显示计时器。

本版未签名。已通过核心测试，仍需在不同 Office 版本及双屏环境验证。

## 4. 注意事项

计时器采用 Windows 原生不抢焦点浮层（overlay），锚定到放映窗口的幻灯片区域右上角，不写入幻灯片形状，不改变静态演示内容，也不会进入 PDF/图片导出。这样无需依赖 PowerPoint 实时刷新幻灯片形状。

- 首选单屏全屏放映。投影/扩展屏和演讲者视图应在正式报告前实测，浮层设计目标为观众屏幕，不保证演讲者本机预览也有。
- 共享整个观众屏幕通常可看到浮层；Teams/Zoom 等软件仅共享 PowerPoint 应用窗口或 PowerPoint Live 时，可能看不到独立窗口。
- 如系统识别不到 PowerPoint 放映窗口类名，计时器会安全隐藏，而不是弹到其他应用上。该窗口识别及高 DPI、多屏、窗口放映尚需实机验证。
- 同时只支持一次放映。若同时存在两场放映，会隐藏浮层。
- 本版使用约 200ms UI 轮询；极快的瞬间跨组翻页可能未被捕获。Office 界面阻塞期间渲染可能暂停，解除阻塞后按单调时钟刷新。
- 重新打开、关闭或移动文稿前先保存。配置不包含 PPT 正文，不会传输任何数据，错误日志只在本地。
- 放映窗口右上角需要留出适量空白，避免遮挡幻灯片正文。

## 5. 插件未出现或计时不显示

- 确保安装成功，PowerPoint 已完全退出再打开，而不是在浏览器中。
- PowerPoint → 文件 → 选项 → 加载项 → 管理：COM 加载项 → 转到，查看 SlideTimer 是否被勾选。
- 如果被 Office 列为禁用项，可查看其禁用原因；仅在你信任程序且组织允许时重新启用。不建议更改全局信任中心或安全策略。
- 打开计时设置，确认没有页码越界、重叠；应用后保存。
- 用 F5 单屏全屏播放第 3 页，测试是否出现计时；如果没有，尝试关闭演讲者视图。
- 日志：`%LOCALAPPDATA%\SlideTimer\SlideTimer.log`（如未产生错误可能不存在）。
- 安装注册异常时保留终端错误文字和日志反馈。安装前先关闭 PowerPoint。

## 6. 卸载

保存并退出 PowerPoint，双击 `Uninstall.cmd`。它仅移除 SlideTimer 的当前用户 COM 注册及安装 DLL，不删除你的 PPT、PPT 内计时配置或其他加载项。可选择手动删除插件本地日志。

## 7. 开发与验证

```text
SlideTimer/
  Install.cmd / Install.ps1     本地编译与当前用户安装
  Uninstall.cmd / Uninstall.ps1 卸载
  src/
    AddIn.cs                    Ribbon、COM 连接、PPT Tags、放映轮询
    Interop.cs                  COM 接口定义、Win32 窗口定位
    SettingsForm.cs             中英文 WinForms 配置窗口
    TimerCore.cs                配置验证、分组和独立计时
    Overlay.cs                  不抢焦点的倒计时浮层
  tests/CoreTests.cs            计时核心测试（安装时自动运行）
  ACCEPTANCE.md                 Windows 实机验收清单
  README.md
  README_EN.md
```

配置窗口依据 Windows UI culture 在中文和英文间选择。安装过程会编译全部 C# 源代码，在注册前运行测试，注册后检查 COM 激活；如果编译或测试失败，不写入注册表。PowerPoint 内 Ribbon 回调、Tags、放映浮层必须另行实机验收。开发环境不含 Windows/Office，因此本发布包的 C# 编译与这些内核测试尚未在该环境执行。安装脚本是下一步验证途径。

参考接口：
- Microsoft Learn, Office COM add-ins: https://learn.microsoft.com/en-us/previous-versions/office/troubleshoot/office-developer/office-com-add-in-using-visual-c
- Ribbon extensibility: https://learn.microsoft.com/en-us/dotnet/api/microsoft.office.core.iribbonextensibility
- PowerPoint SlideShowWindow: https://learn.microsoft.com/en-us/office/vba/api/powerpoint.slideshowwindow
- PowerPoint Tags.Name: https://learn.microsoft.com/en-us/office/vba/api/powerpoint.tags.name
