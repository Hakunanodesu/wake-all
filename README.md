# Wake All

配置软件启动组合，通过桌面右键菜单一次性打开整组软件。

## 功能

- 在主界面创建多个启动组合，从开始菜单勾选软件加入（也可浏览其他 `.exe` / `.lnk`）
- 每个软件可单独勾选「允许重复启动」；未勾选时若进程已在运行则跳过
- 保存后同步到桌面空白处右键：**Wake All → 组合 → 启动全部 / 各软件**
- 点击某个组合可展开查看其中软件；「启动全部」一次性打开整组，也可只开其中一个
- 「打开 Wake All」可回到配置界面；也可卸载右键菜单（不删配置）

## 要求

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)（开发与本地运行）

## 开发运行

```powershell
dotnet run --project src/WakeAll
```

## 发布

```powershell
dotnet publish src/WakeAll -c Release -r win-x64 --self-contained false -o publish
```

运行 `publish\WakeAll.exe`。配置保存在 `%AppData%\WakeAll\config.json`。

发布后请用发布目录中的 `WakeAll.exe` 打开一次并点击「保存并同步右键菜单」，确保右键命令指向该路径。

## 用法

1. 启动 Wake All
2. 左侧新建组合，右侧添加要一起打开的软件
3. 点击「保存并同步右键菜单」
4. 在桌面空白处右键 → **Wake All** → 选择组合 → **启动全部** 或其中某个软件

## CLI

```text
WakeAll.exe                      # 打开配置界面
WakeAll.exe launch <id>          # 静默启动指定组合（右键「启动全部」使用）
WakeAll.exe launch-app <id> <n>  # 静默启动组合中第 n 个软件（从 0 起）
```

## 项目结构

```text
wake-all/
  WakeAll.slnx
  src/WakeAll/              # WPF 主程序
  README.md
```
