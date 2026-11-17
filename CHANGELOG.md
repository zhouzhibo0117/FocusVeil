# Changelog

## 1.4.1 — 2026-11-17

- Prevent tray hover tooltips from triggering a full-screen dimming transition.
- Read per-window application IDs to keep Chrome web apps separate from browser windows.

## 1.4.0 — 2026-11-17

- Add per-app highlight rules, selectable from running apps or executable files.
- Add adjustable outward edge feathering with cached alpha surfaces for window motion.
- Preserve existing preferences when migrating settings to schema 2.
- Add localized feature illustrations to both READMEs.

## 1.3.1 — 2026-11-16

- Align typography with installed Windows interface fonts and tune navigation, section, and page title hierarchy.
- Open the settings window at its minimum dimensions.

## 1.3.0 — 2026-11-16

- 调整文本布局、字重和间距。
- 删除宣传式界面文案；说明改为可悬停、可键盘打开的“？”提示。
- 保存状态反映实际结果；保存失败恢复不会清除渲染错误。渲染失败后禁用启用控制。
- 修复带 UTF-8 BOM 的配置读取，增加原子替换备份和较新 schema 只读保护。
- 原生回调改为事件队列，合并位置事件并限制积压；补充拖动结束遗漏时的恢复。
- 修复初始化失败清理和渲染错误订阅时机；分离锁屏与休眠状态。
- 进程缓存改用单调时钟；暂停时跳过无效的遮挡计算。
- 按职责拆分源码和测试；统一 Windows 编译配置，增加 CI、结构检查、贡献文档和包校验文件。
- 发布检查使用 .NET 10，增加 Windows 32/64 位测试、Visual Studio 项目构建和便携包独立校验；CI 依赖固定到提交版本。
- 便携包使用跨平台 ZIP 路径，并由 Linux CI 复验 Windows 生成的发行包。

## 1.2.0

- 增加跟随系统、浅色和深色主题。
- 修复托盘与系统浮层处理，增加恢复动画边界校验。
- 支持原生窗口区域与 Windows 11 圆角裁剪。

## 1.1.0

- 使用独立 STA 渲染线程，合并拖动更新。
- 增加 WPF 设置界面与中英切换。

## 1.0.0

- 当前窗口 / 同应用高亮、调暗强度、多屏、托盘与全局快捷键。
