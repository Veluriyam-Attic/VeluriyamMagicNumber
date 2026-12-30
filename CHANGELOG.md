# Changelog

## 1.0.0

- 仓库、NuGet 包、解决方案和程序集统一使用 `VeluriyamMagicNumber` 命名。
- 新增 `MagicNumberAttribute`，通过 `[MagicNumber(typeof(ItemID))]` 标记参数对应的 ID 类型。
- `MagicNumberAttribute` 使用独立命名空间 `VeluriyamMagicNumber`，使用它的文件需要手动添加 `using VeluriyamMagicNumber;`。
- 新增 Roslyn Analyzer，在方法调用处识别整数魔法数字和匹配的公开 ID 常量。
- 新增 Code Fix，通过 Visual Studio 快速操作替换为对应常量。
- 支持不同 ID 类型、重复数值的多个常量选项、命名参数、可选参数、`params` 参数和批量修复。
- 支持负数、十六进制和二进制整数数字字面量。
- 提供 NuGet 包、可运行示例、中文使用文档和 GitHub Release 自动上传工作流。
