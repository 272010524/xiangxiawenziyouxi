# 仙途修真 · 微信文字游戏后台

C# WPF 桌面程序 + 内置 HTTP 回调服务，对接 Hook（`hook回调与demo`）实现群聊指令与自动回复。

## 快速开始

### 1. 环境

- Windows 10+
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### 2. 编译

```powershell
cd d:\xiuxian
dotnet build Xiuxian.sln -c Release
```

输出：`src\Xiuxian.Desktop\bin\Release\net8.0-windows\`

### 3. 运行

1. 先启动 **Xiuxian.exe**（会自动监听 `http://127.0.0.1:5000/api/recvMsg`）
2. 用 inject 登录微信（界面可「复制 Inject 命令」），确保 `http_callback_url` 指向本机 5000
3. 群内发送：`菜单` / `ping` / `注册`

### 4. 部署到其他电脑

复制整个输出目录，**必须包含 `data` 文件夹**：

```
Xiuxian.exe
data/
  assets/config/appsettings.json
  ephemeral/logs/
```

修改 `data/assets/config/appsettings.json` 中的 inject 路径。

## 文档

| 文档 | 说明 |
|------|------|
| [docs/技术架构方案.md](docs/技术架构方案.md) | 架构、模块、分期 |
| [修仙微信机器人-产品设计文档.md](修仙微信机器人-产品设计文档.md) | 玩法与指令（来自构思） |

## 解决方案结构

```
src/Xiuxian.Desktop      WPF 主程序 + 日志 UI
src/Xiuxian.WeChat       Hook 回调 / 发送
src/Xiuxian.Game.*       游戏模块（按领域拆分）
src/Xiuxian.Infrastructure 日志、路径、连接监控
data/assets/             配置与构思 JSON（可后台编辑）
```

## 当前版本

**v2.1.0** — 发布包：`releases/v2.1.0/`（最新 · 乐园 / 跑环全量 / 终局境界）

**v2.0.0** — 发布包：`releases/v2.0.0/`（**里程碑**）

```powershell
.\scripts\publish.ps1   # 编译并输出到 releases/v{版本}/
```

变更记录见 [CHANGELOG.md](CHANGELOG.md)。

## 当前进度

- [x] v0.1.0 Hook 收发、日志 UI、基础菜单
- [x] v0.2.0 SQLite 玩家、地图历练打坐、属性升级
- [x] v0.3.0 挖矿采药、炼丹锻造、精力
- [x] v0.4.0 副本、跑环（精简）
- [x] v0.5.0 潜能、元婴探索仙缘、红名基础
- [x] v0.6.0 仙盟、论道、日常签到
- [x] v0.7.0 镇倭塔、法宝、昆仑山
- [x] v0.8.0 灵宠、钓鱼、挑战 BOSS、图鉴
- [x] v0.9.0 征伐、道侣、比武场
- [x] v1.0.0 排位3V3、困难副本、征伐组队
- [x] v1.1.0 心法、征伐令、困难副本技能
- [x] v1.2.0 心法完整、征伐组队 UI、困难副本回合
- [x] v1.3.0 洞府灵阵、灵脉争夺
- [x] v1.4.0 洞府种植、专精技能
- [x] v1.5.0 体质觉醒、领域神技
- [x] v1.6.0 道果、五行灵根技能
- [x] v1.7.0 师徒、延时令
- [x] v1.8.0 洗练、附灵
- [x] v1.9.0 仙气、移动 CD
- [x] v2.1.0 数字乐园、跑环100环、终局281–360
- [x] v2.0.0 **里程碑** 贵族、结婚；P0–P3 玩法齐
