<img width="1069" height="715" alt="屏幕截图 2026-12-12 202518" src="https://github.com/user-attachments/assets/206074ae-f300-4eae-80e9-906a4509b235" />
<img width="1077" height="722" alt="屏幕截图 2026-12-12 202512" src="https://github.com/user-attachments/assets/81c7be49-d2ea-4659-b6e0-c56940e54686" />

# 专注番茄钟 PomodoroFocus

一款基于 **C# / WinUI 3（Windows App SDK 2.7）+ .NET 10** 的功能丰富的番茄工作法桌面计时器。
采用 MVVM 架构（CommunityToolkit.Mvvm），未打包（unpackaged）自包含部署，**双击 exe 即可运行，无需安装任何运行时**。

## 功能一览

### 计时
- 专注 / 短休息 / 长休息三阶段自动流转，圆环倒计时动画
- 开始、暂停/继续、重置、跳过当前阶段、手动切换阶段
- 长休息间隔可配置（默认每 4 个番茄一次长休息），周期圆点直观显示进度
- 可设置专注结束自动休息、休息结束自动开始下一轮专注
- 关闭/重启后自动恢复未完成的计时（暂停态快照恢复）
- 迷你窗口模式，适合放在屏幕角落

### 任务
- 任务清单：新增、编辑、完成、删除，支持预估番茄数
- 指定“当前计时任务”，完成番茄自动累计到任务
- 已完成任务自动沉底

### 统计
- 今日番茄数、今日专注时长、本周番茄、累计番茄与总时长
- 连续打卡天数、已完成任务数、每日目标达成率
- 近 7 天番茄数柱状图，所有数据本地持久化

### 提醒与系统集成
- 三种内置提示音（清脆三音 / 悠扬钟声 / 数码蜂鸣），音量可调，支持试听
- 系统托盘图标：左键恢复窗口、右键菜单（开始暂停/退出）、气泡通知、任务栏闪烁提醒
- 全局快捷键：`Ctrl+Alt+P` 开始/暂停、`Ctrl+Alt+S` 跳过、`Ctrl+Alt+R` 重置（可关闭）
- 窗口始终置顶、关闭最小化到托盘、开机后启动即最小化
- 浅色 / 深色 / 跟随系统主题
- 数据导出为 JSON 备份、从备份导入、一键清空专注记录

## 运行环境

- Windows 10 1809（build 17763）及以上 / Windows 11，x64
- 运行“直接运行版”不需要预装 .NET（已自包含 .NET 10 与 Windows App Runtime）
- 从源码构建需要：.NET 10 SDK、Visual Studio 2022（17.12+，含“Windows 应用程序开发”工作负载）或更高版本（本机在 VS 2026 上同样验证通过）

## 目录结构

```
PomodoroFocus/
├── PomodoroFocus.sln
├── README.md
├── scripts/
│   └── generate-assets.ps1      # 重新生成应用图标与提示音
└── src/PomodoroFocus/
    ├── App.xaml(.cs)            # 应用入口、服务组装、生命周期
    ├── MainWindow.xaml(.cs)     # 导航外壳、托盘交互、迷你模式
    ├── Assets/                  # 应用图标与 wav 提示音
    ├── Models/                  # 设置、任务、专注记录、聚合数据
    ├── Services/                # 计时引擎、JSON 存储、托盘互操作、声音、主题
    ├── ViewModels/              # Main/Timer/Tasks/Stats/Settings 视图模型
    ├── Views/                   # 计时器、任务、统计、设置四个页面
    └── Converters/              # XAML 值转换器
```

## 如何直接运行

打开压缩包中的 `直接运行版/PomodoroFocus.exe` 即可。
数据保存在 `%LOCALAPPDATA%\PomodoroFocus\data.json`，卸载（删除文件夹）不会留下注册表项。

## 从源码构建

### Visual Studio

1. 双击 `PomodoroFocus.sln`
2. 顶部配置选择 `Debug | x64` 或 `Release | x64`
3. F5 调试运行，或 Ctrl+B 生成

### 命令行

```powershell
# 调试构建
dotnet build src\PomodoroFocus\PomodoroFocus.csproj -p:Platform=x64 -c Debug

# 生成自包含绿色发布包（输出在 bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\publish）
dotnet publish src\PomodoroFocus\PomodoroFocus.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64
```

## 说明

- 应用为 unpackaged 形态，不写注册表、不需要管理员权限、不做 MSIX 签名，拷贝整个发布文件夹即可在其他 Win10/11 x64 机器运行。
- 若机器开启了“全局快捷键”但与其他软件冲突，可在“设置 → 提醒”中关闭。
