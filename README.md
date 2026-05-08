# SetProcPriorityAffinity

Windows 服务，自动为指定进程设置 CPU 优先级和相关性（CPU Affinity）。

## 使用方式

### 1. 配置规则

编辑 [cleancpu.config.json](cleancpu.config.json)，添加你想要自动设置的进程：

```json
{
  "rules": [
    {
      "processName": "chrome.exe",
      "priorityClass": "BelowNormal",
      "affinityMask": "0x0F",
      "enabled": false
    }
  ],
  "enableStartupSweep": true
}
```

## 运行原理

服务采用**事件驱动**模式，不是定时轮询，不消耗 CPU。

```
进程启动 → Windows 发出 WMI 事件 → SetProcPriorityAffinity 收到通知
    ↓
匹配 cleancpu.config.json 中的规则
    ↓
匹配成功？ → 是 → 立即设置优先级和 CPU 亲和性 → 记录日志
    ↓
    否 → 跳过，不做任何操作
```

关键行为：
- **实时响应** — 基于 WMI `Win32_ProcessStartTrace`，进程一启动就触发，没有轮询间隔
- **一次设置** — 只在新进程启动时设置，设置后不再重复检查或修正
- **启动扫描** — 服务启动时（`enableStartupSweep: true`），会扫描一次当前已运行的进程并应用规则
- **热重载** — 修改配置文件无需重启服务，但更改只对新启动的进程生效

**规则字段说明：**

| 字段 | 说明 |
|------|------|
| `processName` | 进程名称，带或不带 `.exe` 后缀均可，不区分大小写 |
| `priorityClass` | 优先级：`Idle`、`BelowNormal`、`Normal`、`AboveNormal`、`High`、`RealTime` |
| `affinityMask` | CPU 亲和掩码（十六进制），每个 bit 代表一个逻辑处理器（线程）。如 `0xFFF` 表示使用全部 12 个线程（见下方说明） |
| `enabled` | 是否启用此规则 |

### 2. 以控制台模式测试（无需安装服务）

```powershell
cd g:\source\clean_cpu
dotnet run
```

启动后，打开一个已在配置中的进程（如记事本），观察控制台输出的日志，确认规则正常应用。

### 3. 发布

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -o .\publish
```

### 4. 安装为 Windows 服务

以**管理员身份**打开 PowerShell，然后执行：

```powershell
Start-Service SetProcPriorityAffinity      # 启动服务
Stop-Service SetProcPriorityAffinity       # 停止服务
```

### 5. 卸载服务

以**管理员身份**打开 PowerShell：

```powershell
.\Scripts\uninstall.ps1
```

### 6. 查看日志

- 控制台模式：日志直接输出到终端
- 服务模式：在"事件查看器 → Windows 日志 → 应用程序"中查看，来源为 `SetProcPriorityAffinity`

### 7. 修改配置

编辑 `cleancpu.config.json` 后无需重启服务，配置会自动热重载。修改仅对新启动的进程生效，已运行的进程不受影响。

## CPU 亲和掩码计算

亲和掩码是一个**二进制位图**，每个 bit 代表一个逻辑处理器（超线程/核心线程）。以你的 6 核 12 线程 CPU 为例：

```
位:  11 10  9  8  7  6  5  4  3  2  1  0
     │  │  │  │  │  │  │  │  │  │  │  │
     │  │  │  │  │  │  │  │  │  │  │  └─ 线程 0
     │  │  │  │  │  │  │  │  │  │  └──── 线程 1
     │  │  │  │  │  │  │  │  │  └─────── 线程 2
     │  │  │  │  │  │  │  │  └────────── 线程 3
     │  │  │  │  │  │  │  └───────────── 线程 4
     │  │  │  │  │  │  └──────────────── 线程 5
     │  │  │  │  │  └─────────────────── 线程 6
     │  │  │  │  └────────────────────── 线程 7
     │  │  │  └───────────────────────── 线程 8
     │  │  └──────────────────────────── 线程 9
     │  └─────────────────────────────── 线程 10
     └────────────────────────────────── 线程 11
```

**常用掩码示例：**

| 用途 | 二进制 | 十六进制 |
|------|--------|----------|
| 全部 12 个线程 | `1111 1111 1111` | `0xFFF` |
| 前 6 个线程（0-5） | `0011 1111` | `0x3F` |
| 后 6 个线程（6-11） | `1111 1100 0000` | `0xFC0` |
| 仅线程 0-3 | `0000 0000 1111` | `0xF` |
| 仅线程 0-1 | `0000 0000 0011` | `0x3` |
| 仅偶数线程（0,2,4,6,8,10） | `0101 0101 0101` | `0x555` |
| 仅奇数线程（1,3,5,7,9,11） | `1010 1010 1010` | `0xAAA` |
| 线程 0-3 + 8-11 | `1111 0000 1111` | `0xF0F` |

**计算方法：** 你可以用计算器或 PowerShell 来算：

```powershell
# 要使用线程 0,1,2,3,8,9,10,11，对应的 bit 位置为：
# 0b1100_0011_1111
# 转十六进制：
PS> "0x" + [Convert]::ToString(0b110000111111, 16)
0xF0F
```

## 注意事项

- 安装服务需要**管理员权限**
- 部分系统进程/受保护进程无法设置，服务会跳过并记录日志
- `RealTime` 优先级请谨慎使用，可能导致系统不稳定
- 支持超过 64 个逻辑处理器的系统（需使用 P/Invoke 跨处理器组设置，当前版本基于 `Process.ProcessorAffinity`，受限于单个处理器组）
