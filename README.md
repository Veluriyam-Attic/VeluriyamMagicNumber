# VeluriyamMagicNumber

一个独立的 Roslyn 分析器 NuGet 包，用于 Terraria / tModLoader 的 C# 项目。

给方法参数加上 `[MagicNumber(typeof(ItemID))]` 后，调用该方法时传入的整数魔法数字会被识别，并可在 Visual Studio 中按 `Ctrl + .` 替换为对应的 ID 常量。

> 本仓库独立于 VeluriyamLib 主模组。包内已经包含 `MagicNumberAttribute`、Analyzer 和 Code Fix，不需要修改 VeluriyamLib，也不需要安装 VSIX。Analyzer 只参与编写代码和编译，不会进入游戏运行时或 `.tmod`。

## 功能

- 用 `[MagicNumber(typeof(ItemID))]` 指定参数对应的 ID 类型。
- 调用方法并传入整数文字时，查找该 ID 类型中数值相同的公开常量。
- 提供 `Ctrl + .` 快速修复，例如把 `9` 替换为 `ItemID.Wood`。
- 支持 `ItemID`、`TileID`、`NPCID`、`BuffID`、`ProjectileID` 以及其他包含公开常量的 ID 类型，无需修改分析器。
- 同一数值对应多个常量时，分别列出每个替换选项。
- 支持命名参数、可选参数、`params` 参数，以及一次调用中的多个已标记参数。
- 只替换当前参数，保留其他参数、顺序、注释和格式。
- 当前文件已引入对应命名空间时使用短名称；否则自动使用能编译的完整限定名称。
- 支持 Visual Studio 批量修复（Fix All）。
- 未标记 `[MagicNumber]` 的参数、找不到匹配常量的数字不会产生提示。

## 安装

### 从 GitHub Release 下载

1. 在本仓库的 **Releases** 页面下载 `VeluriyamMagicNumber.1.0.0.nupkg`。
2. 把下载的 `.nupkg` 放进一个文件夹，例如 `D:\NuGet\VeluriyamMagicNumber`。
3. 在要使用功能的模组项目目录执行：

```powershell
dotnet add package VeluriyamMagicNumber --version 1.0.0 --source "D:\NuGet\VeluriyamMagicNumber"
```

也可以在 Visual Studio 的 **工具 → 选项 → NuGet 包管理器 → 程序包源** 中添加这个文件夹，再从该源安装 `VeluriyamMagicNumber`。

安装后，项目文件会多出：

```xml
<ItemGroup>
    <PackageReference Include="VeluriyamMagicNumber" Version="1.0.0" />
</ItemGroup>
```

不需要添加 `<Analyzer>`，也不需要把任何 DLL 写进 `build.txt`。

### 从 nuget.org 安装（发布到 nuget.org 后）

```powershell
dotnet add package VeluriyamMagicNumber --version 1.0.0
```

或者在项目文件中写入上面的 `PackageReference`。如果只从 GitHub Release 下载，记得按上一节把下载文件夹加入包源。

## 使用

### 1. 标记参数

```csharp
using Terraria.ID;
using VeluriyamMagicNumber;

namespace MyMod;

public static class MyRecipeApi
{
    public static Recipe AddIngredient(
        [MagicNumber(typeof(ItemID))] int itemID,
        int stack = 1)
    {
        // 这里写方法原本的实现
    }

    public static void SetTile(
        [MagicNumber(typeof(TileID))] int tileID)
    {
        // 这里写方法原本的实现
    }
}
```

`MagicNumberAttribute` 由 NuGet 包内的程序集提供，命名空间是 `VeluriyamMagicNumber`，与 VeluriyamLib 主模组的命名空间分开。

需要在每个使用 `[MagicNumber]` 的文件顶部手动添加 using：

```csharp
using VeluriyamMagicNumber;
```

或者使用完整限定写法：

```csharp
[VeluriyamMagicNumber.MagicNumber(typeof(ItemID))] int itemID
```

包不会自动添加全局 using。

特性名称完整写法是 `MagicNumberAttribute`，C# 允许省略 `Attribute` 后缀，所以写 `[MagicNumber(...)]` 即可。

### 2. 在调用处使用快速修复

先写普通调用：

```csharp
MyRecipeApi.AddIngredient(9, 5);
```

把光标放到 `9` 上，按 `Ctrl + .`，选择：

```text
使用 ItemID.Wood
```

代码会变成：

```csharp
MyRecipeApi.AddIngredient(ItemID.Wood, 5);
```

同样：

```csharp
MyRecipeApi.AddIngredient(2);
MyRecipeApi.SetTile(0);
```

分别可以得到：

```csharp
MyRecipeApi.AddIngredient(ItemID.DirtBlock);
MyRecipeApi.SetTile(TileID.Dirt);
```

### 3. 其他写法

命名参数：

```csharp
MyRecipeApi.AddIngredient(stack: 5, itemID: 9);
// Ctrl + . 后：
MyRecipeApi.AddIngredient(stack: 5, itemID: ItemID.Wood);
```

同一数值有多个常量时：

```csharp
public static class MyID
{
    public const int First = 77;
    public const int Second = 77;
}

public static void UseId([MagicNumber(typeof(MyID))] int id)
{
}

UseId(77);
```

快速操作中会列出 `使用 MyID.First` 和 `使用 MyID.Second`，由你选择。

没有加 `[MagicNumber]` 的参数不会分析：

```csharp
public static void Unmarked(int value)
{
}

Unmarked(9); // 没有提示
```

## 当前支持范围

目前识别的是整数数字字面量，包括负数、十六进制和二进制写法，例如 `9`、`-1`、`0x9`、`0b1001`，以及用括号包起来的同类写法。

目前还不会分析以下写法：

```csharp
const int id = 9;
MyRecipeApi.AddIngredient(id);      // const 变量暂时不处理
MyRecipeApi.AddIngredient(4 + 5);   // 算术表达式暂时不处理
```

也不分析构造函数调用。

## 包内有什么

```text
lib/netstandard2.0/VeluriyamMagicNumber.Attributes.dll
    → MagicNumberAttribute，供项目编译时引用
analyzers/dotnet/cs/VeluriyamMagicNumber.Analyzers.dll
    → DiagnosticAnalyzer + CodeFixProvider，供 IDE 和编译器加载
```

包不包含 VeluriyamLib、Terraria 或 tModLoader 的程序集；分析器通过 Roslyn 语义模型读取当前项目中解析到的类型和常量。

## 示例项目

仓库内的 `samples/VeluriyamMagicNumber.Sample` 是一个不依赖 tModLoader 的控制台示例。它用最小的 `ItemID`、`TileID` 桩类型模拟游戏常量，并通过本仓库生成的本地 NuGet 包引用功能。

```powershell
# 先生成 NuGet 包到 artifacts 文件夹
dotnet pack pack/VeluriyamMagicNumber.Package/VeluriyamMagicNumber.Package.csproj -c Release

# 还原、编译并运行示例
dotnet run --project samples/VeluriyamMagicNumber.Sample/VeluriyamMagicNumber.Sample.csproj
```

用 Visual Studio 打开示例项目，把光标放到 `Program.cs` 中的 `9`、`0` 或 `2` 上按 `Ctrl + .`，就能看到替换建议。真正在 tModLoader 模组中使用时，请删除示例里的 `TerrariaIds.cs` 桩文件，直接使用游戏提供的 `Terraria.ID` 类型。

## 开发与打包

需要 .NET 8 SDK 或更高版本。

```powershell
dotnet build VeluriyamMagicNumber.sln -c Release
dotnet test tests/VeluriyamMagicNumber.Tests/VeluriyamMagicNumber.Tests.csproj -c Release
dotnet pack pack/VeluriyamMagicNumber.Package/VeluriyamMagicNumber.Package.csproj -c Release
```

生成的包位于 `artifacts/VeluriyamMagicNumber.1.0.0.nupkg`。仓库根目录的 `NuGet.Config` 把 `artifacts` 作为本地包源，示例项目通过它还原本仓库的包。

打包项目位于 `pack/VeluriyamMagicNumber.Package`。修改发布版本时，记得同步 `Version`、示例项目的 `PackageReference` 版本和 Release 的 tag。

## 发布到 GitHub Release

仓库包含 `.github/workflows/release.yml`。在 GitHub 上 **Publish release** 后，工作流会自动：

1. 运行全部测试；
2. 以 Release 的 tag 作为 NuGet 版本重新打包（例如 tag `v1.0.0` 生成 `VeluriyamMagicNumber.1.0.0.nupkg`）；
3. 把 `.nupkg` 上传到该 Release 的 Assets。

发布的 tag 应使用 `v1.0.0` 这种格式。Publish 完成后，Release 页面就能直接下载 NuGet 包。

如果以后要上传到 nuget.org，可以在得到 API Key 后手动执行：

```powershell
dotnet nuget push artifacts\VeluriyamMagicNumber.1.0.0.nupkg --api-key <API_KEY> --source https://api.nuget.org/v3/index.json
```

## 目录结构

```text
src/
  VeluriyamMagicNumber.Attributes/      MagicNumberAttribute
  VeluriyamMagicNumber.Analyzers/       DiagnosticAnalyzer + CodeFixProvider
tests/
  VeluriyamMagicNumber.Tests/ 分析器和代码修复测试
pack/
  VeluriyamMagicNumber.Package/ NuGet 打包项目
samples/
  VeluriyamMagicNumber.Sample/ 可运行的示例
.github/workflows/release.yml   GitHub Release 自动打包上传
```

## 许可证

GPL-2.0-only，详见 [LICENSE](LICENSE)。
