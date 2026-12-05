# 资源管理器

一个使用 **C# / WinForms** 开发的 Windows 文件管理工具，界面参考 Windows 资源管理器，支持多标签、收藏、文件名搜索、系统图标和路径导航。

项目地址：<https://github.com/zhenggong1981/FileManager>

## 主要功能

- **多标签管理**
  - 新建、关闭、切换标签
  - 标签重命名
  - 前进、后退、返回上级目录
  - 可设置当前活动标签始终置顶
- **地址栏导航**
  - 按 `盘符 › 文件夹` 形式显示完整路径
  - 点击路径节点跳转
  - 当前目录下拉显示子文件夹
  - 上级节点下拉显示同级文件夹
  - 磁盘显示卷标，例如“本地磁盘 (D:)”
- **系统图标**
  - 标签页、地址栏菜单、文件列表均使用对应系统图标
  - 支持 Windows 自定义文件夹图标
  - 列表和网格视图分别使用 16px、32px 图标
- **文件搜索**
  - 搜索框位于窗口底部状态栏上方，与地址栏分离
  - 按文件名搜索，支持 `*`、`?` 通配符
  - 忽略大小写
  - 可选择是否包含子目录
  - 后台递归搜索，支持取消
  - 跳过无权限目录和 Junction / Symbolic Link，避免循环
- **收藏夹**
  - 收藏常用文件夹
  - 已收藏项目显示灰色状态
  - 可配置双击收藏文件夹时在新标签中打开
- **Windows 行为适配**
  - 跟随系统的隐藏项目设置
  - 系统开启/关闭隐藏项目后自动刷新
  - 搜索同样跳过隐藏目录
- **排序与视图**
  - 点击列表头按名称、修改日期、类型、大小等字段排序
  - 再次点击同一列切换升序 / 降序
  - 列表、网格、缩略图三种视图循环切换
  - 缩略图视图显示文件内容预览：常见图片直接解码，其他格式（PDF、视频、3mf 等）通过 Windows Shell 获取与资源管理器一致的缩略图，无缩略图时回退系统图标
- **其他**
  - 双击文件默认使用系统关联程序打开
  - Ctrl+C / Ctrl+V 复制粘贴，Delete 移入回收站（二次确认、支持多选、同名自动使用“ - 副本”后缀）
  - 右键菜单同样提供复制、粘贴、删除、重命名；搜索和收藏视图也支持复制、删除、重命名
  - F2 或右键「重命名」修改文件/文件夹名称；文件默认保留扩展名，重名或非法名称会提示且不覆盖原项目
  - 重命名后自动同步已打开标签页与收藏路径
  - 文件支持鼠标拖放：拖到标签页文件夹、当前列表中的文件夹或外部资源管理器；也可从外部拖入文件，同名自动使用“ - 副本”
  - 同目录内拖放按移动处理，不生成副本；跨目录仍按复制处理
  - 拖到文件夹自身或其子目录会被阻止；拖入后自动刷新并选中新项目
  - 文件大小、修改日期、类型显示
  - 复制路径；双击默认使用系统关联程序打开
  - 标签宽度自适应
  - 自动保存标签、收藏和界面设置

## 运行环境

- Windows 10 / Windows 11
- [.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/11.0)
- Visual Studio 2022 / 2026（开发时推荐，需支持 .NET 11）

## 构建与运行

### 使用 Visual Studio

1. 克隆仓库：

   ```bash
   git clone https://github.com/zhenggong1981/FileManager.git
   ```

2. 打开 `FileManagerWinForms.sln`。
3. 将启动项目设置为 `FileManagerWinForms`。
4. 按 `F5` 运行。

### 使用命令行

```bash
dotnet restore
dotnet build -c Release
dotnet run --project FileManagerWinForms.csproj
```

发布目录：

```text
bin/Release/net11.0-windows/
```

## 快捷键

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl + N` | 新建标签 |
| `Ctrl + W` | 关闭当前标签 |
| `Ctrl + Tab` | 切换到下一个标签 |
| `Ctrl + Shift + Tab` | 切换到上一个标签 |
| `Alt + ←` | 后退 |
| `Alt + →` | 前进 |
| `Ctrl + L` | 编辑完整路径 |
| `Ctrl + F` | 聚焦搜索框 |
| `Ctrl + D` | 收藏 / 取消收藏 |
| `Ctrl + ,` | 打开设置 |
| `F5` | 刷新当前目录或重新搜索 |
| `F2` | 重命名选中的文件或文件夹 |
| `Esc` | 清空搜索并退出搜索模式 |

## 设置项

点击左侧栏底部的“设置”可配置：

- 双击收藏夹文件夹时在新标签中打开
- 允许双击标签栏空白处切换标签宽度自适应
- 当前活动标签始终显示在最上方

设置自动保存到：

```text
%LOCALAPPDATA%\ZiyuanFileExplorer\state.json
```

## 项目结构

```text
FileManager/
├── FileManagerWinForms.csproj
├── FileManagerWinForms.sln
├── Program.cs
├── MainForm.cs
├── MainForm.Designer.cs
├── MainForm.resx
├── SettingsForm.cs
├── SettingsForm.Designer.cs
├── PreviewForm.cs
├── PreviewForm.Designer.cs
├── InputDialog.cs
├── InputDialog.Designer.cs
├── TabListBox.cs
├── FileSearch.cs
├── FileOperations.cs
├── RenameForm.cs
├── RenameForm.Designer.cs
├── SystemIcons.cs
├── Models.cs
├── Properties/
│   ├── Resources.resx
│   └── Resources.Designer.cs
└── Resources/
```

所有窗体均采用 `.cs + .Designer.cs` 设计器结构，可在 Visual Studio 设计器中直接拖放调整。

## 技术说明

- 目标框架：`net11.0-windows`
- UI 框架：Windows Forms
- 状态序列化：`System.Text.Json`
- 系统图标：`SHGetFileInfo`
- 文件搜索：后台任务 + `CancellationToken`
- 防闪烁：ListView 双缓冲 + 仅重绘悬停行；标签栏局部重绘 + 字体缓存
- 无第三方运行时依赖

## 许可证

本项目使用 [MIT License](LICENSE)。

Copyright (c) 2026 茂强 郑
