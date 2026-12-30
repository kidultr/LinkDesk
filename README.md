<div align="center">
<img src="docs/icon.png" width="76" alt="LinkDesk">

# LinkDesk · 硬链接助手

在 Windows 的多个项目文件夹里共用一份文件，需要单独编辑时再分离。

[下载 Windows 便携版](https://github.com/kidultr/LinkDesk/releases/latest) · [配置 Arke](#arke) · [反馈问题](https://github.com/kidultr/LinkDesk/issues)

Windows 10 / 11 · 本地 NTFS · C# / WinForms · 简体中文
</div>

![LinkDesk 文件操作主面板](docs/home.png)

## 什么时候用

假设三个项目都要引用同一本产品手册。把手册以硬链接放进各自的目录，每个项目里都能直接打开它，磁盘上只保留一份内容。要给其中一个项目加批注，先在那个目录里选择 **转为独立文件**。

> [!IMPORTANT]
> 硬链接不是备份。通过任一路径原地修改文件，其他路径也会看到修改。有些软件会在保存时替换整个文件，导致链接分离。重要文件请先备份，不确定时先用样本测试。只在自己信任、访问权限相同的目录之间使用。

## 第一次使用

1. 在 [Releases](https://github.com/kidultr/LinkDesk/releases/latest) 下载 `LinkDesk-v2.2.0-Windows.zip`，解压到可写的固定目录。程序未签名，可对照发布页的 SHA-256 校验下载包。
2. 双击 `LinkDesk.exe`，点击左下角 **运行自测**。自测使用程序目录下的临时样本。
3. 在 Windows 资源管理器中复制一个测试文件，进入同一 NTFS 分区的另一个文件夹，按 `Ctrl + Alt + V`。
4. 选中新建的文件，按 `Ctrl + Alt + I` 检查路径。试着将它转为独立文件，再检查一次。

| 操作 | 资源管理器快捷键 | 作用 |
| --- | --- | --- |
| 粘贴为硬链接 | `Ctrl + Alt + V` | 从剪贴板读取文件，同名跳过，保留普通粘贴键 |
| 查看硬链接关系 | `Ctrl + Alt + I` | 列出所选文件的所有硬链接路径 |
| 转为独立文件 | `Ctrl + Alt + D` | 确认后仅分离所选路径，需先关闭编辑器并留足副本空间 |

快捷键需要助手在托盘运行，且 Windows 资源管理器位于前台。小批量快捷键粘贴可直接执行，超过 10 项或检测到多标签页时会请求确认。仅支持本地固定 NTFS 分区上的普通文件，不支持跨盘、文件夹、网络共享或经重解析点访问的路径。

## 右键菜单与托盘

在 **设置** 中安装 Windows 右键菜单。Windows 11 上可在“显示更多选项”中找到。关闭主窗口后，双击托盘链环图标可以重新打开。登录启动默认关闭，快捷键开关仅对本次运行有效。

<details>
<summary>查看设置页</summary>

![LinkDesk 设置页](docs/prefs.png)

</details>

<a id="arke"></a>

### Arke 自定义命令

在 Arke 的右键菜单设置里添加以下命令。把示例路径换成自己的程序位置，保留双引号和花括号。使用 Arke 自定义命令无需先安装 Windows 菜单。

| 名称 | 生效位置 | 命令 |
| --- | --- | --- |
| 粘贴为硬链接 | 文件夹空白处 | `"C:\Tools\LinkDesk\LinkDesk.exe" paste {dir}` |
| 查看硬链接关系 | 单个文件 | `"C:\Tools\LinkDesk\LinkDesk.exe" list {file}` |
| 转为独立文件 | 单个文件 | `"C:\Tools\LinkDesk\LinkDesk.exe" split {file}` |

同时安装两种菜单时，Arke 的“更多选项”可能额外列出 Windows 菜单项。

## 更新和卸载

- **更新**　等任务结束，从托盘退出程序，再将新版放回原路径。移动 EXE 会影响已注册的菜单和登录启动项。
- **卸载**　在设置中关闭登录启动、卸载 Windows 菜单，移除自行添加的 Arke 命令，退出程序后删除程序文件。已经创建的硬链接仍然有效。

## 从源码构建

在 64 位 Windows 的本地 NTFS 可写目录中，使用 PowerShell 和 .NET Framework 4.x 自带的 C# 编译器运行以下命令。

```powershell
git clone https://github.com/kidultr/LinkDesk.git
cd LinkDesk
.\build.ps1
```

输出为 `build-2.2\LinkDesk.exe`。脚本依次运行界面检查、硬链接样本测试和独立副本检查。测试覆盖同名冲突、文件锁定、分离后编辑和删除单个路径等情形。

核心实现见 [LinkDesk.cs](LinkDesk.cs)，主面板见 [MainPanel.cs](MainPanel.cs)。仓库已包含图标，只有重新生成图标时才需要 Python 和 Pillow。

[更新记录](CHANGELOG.md) · [提交问题](https://github.com/kidultr/LinkDesk/issues) 时请注明系统版本、操作入口和复现步骤，截图请遮盖私人路径及项目名称。
