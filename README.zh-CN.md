# FocusVeil · 轻幕

[English](README.md) · 简体中文

Windows 窗口调暗工具。

## 功能

- 高亮当前窗口，或当前应用的全部窗口。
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

## 构建

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build.ps1
```

输出为 `dist/FocusVeil.exe`。测试和打包见[贡献指南](CONTRIBUTING.md)。

## 许可

[MIT](LICENSE)
