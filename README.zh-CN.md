# FocusVeil · 轻幕

[English](README.md) · 简体中文

Windows 窗口调暗工具。

![FocusVeil 功能概览：窗口高亮、应用规则与柔化边缘](docs/images/overview.zh-CN.svg)

## 功能

- 高亮当前窗口，或当前应用的全部窗口。
- 应用规则与可调柔化边缘。
- 可调调暗强度、多显示器支持、全屏自动暂停。
- 托盘控制与全局快捷键。
- 中英切换，支持浅色、深色和跟随系统主题。

## 使用

需要 Windows 10 / 11 和 .NET Framework 4.8。

解压便携包，运行 `FocusVeil.exe`，保留同目录下的 `FocusVeil.exe.config`。

点击托盘图标打开设置，右键打开菜单。关闭设置窗口后，应用继续在托盘运行。

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl + Alt + D` | 启用 / 暂停 |
| `Ctrl + Alt + ↑` | 调暗强度增加 5% |
| `Ctrl + Alt + ↓` | 调暗强度减少 5% |

设置保存在 `%LOCALAPPDATA%\FocusVeil\`。

在「应用规则」中添加运行中的应用或 EXE，可覆盖高亮范围、始终保留其可见窗口明亮，或在它处于活动状态时暂停遮罩。「柔化边缘」从窗口边界向外渐变，设为 0 使用硬边。

## 构建

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build.ps1
```

输出为 `dist/FocusVeil.exe`。测试和打包见[贡献指南](CONTRIBUTING.md)。

## 许可

[MIT](LICENSE)
