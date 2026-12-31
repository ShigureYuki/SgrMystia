# SgrMystia

和朋友一起经营[《东方夜雀食堂》](https://store.steampowered.com/app/1584090/)。白天一起探索，傍晚选店备菜，夜里分工做饭、上菜。打烊结算后可以留在同一个房间继续下一天。

**[下载客户端 v2.0.0-rc.2](https://github.com/ShigureYuki/SgrMystia/releases/download/v2.0.0-rc.2/SgrMystia-v2.0.0-rc.2.dll) · [独立服务端 ZIP](https://github.com/ShigureYuki/SgrMystia/releases/download/v2.0.0-rc.2/SgrMystia.Server-v2.0.0-rc.2.zip) · [更新说明](https://github.com/ShigureYuki/SgrMystia/releases/tag/v2.0.0-rc.2)**

当前为预发布版。每位玩家使用自己的存档，**加入房间无需对齐存档进度**。剧情期间部分玩法同步会暂停。房主离开后房间结束。

## 安装

1. 每位玩家准备 Windows x64 版游戏（RELEASE 4.4.0e）和 BepInEx Unity IL2CPP 6.0.0-be.788。首次安装 BepInEx 后先启动一次游戏，等主菜单出现再退出。
2. 将 `SgrMystia-v2.0.0-rc.2.dll` 放入游戏目录下的 `BepInEx/plugins`。升级时将旧版 DLL 移出插件目录及其子目录。
3. 启动游戏，标题画面应出现「多人联机」。局域网开房只需客户端。所有玩家与独立服务端建议使用同一版，旧版协议 2 服务端可能无法转发日期和剧情状态。

### 可选插件

| 插件 | 用途 |
| --- | --- |
| [MystiaExpansion v1.1.0-rc.2](https://github.com/ShigureYuki/MystiaExpansion/releases/tag/v1.1.0-rc.2) | 加载自定义料理、稀客、符卡、剧情和任务等内容 |
| [SgrMystiaAssistant v1.0.1-rc.2](https://github.com/ShigureYuki/SgrMystiaAssistant/releases/tag/v1.0.1-rc.2) | 营业时显示顾客相关提示 |

使用自定义内容时，每位玩家安装 MystiaExpansion，并将相同版本的资源包 ZIP 原样放入游戏根目录的 `ResourceEx` 文件夹。可以从[官方示例包 ResourceExample 0.14.4](https://github.com/MetaMystia/MetaMystia-ResourceExample/releases/tag/v0.14.4)开始。每个包只保留一个版本，服务器不分发素材。

## 从菜单联机

标题画面选择「多人联机」，游戏中按 **ESC → 联机** 或 **F6**。在主菜单或白天自由活动时可以加入房间。遇到昵称重复，先点「修改昵称」。

| 场景 | 房主 | 队友 |
| --- | --- | --- |
| 同一局域网 | 点「创建本地房间」 | 点「局域网搜索」，选择房间 |
| 已有独立服务器 | 先点「加入服务器」，输入域名或 IP 和端口 | 从同一入口连接相同地址 |

- **搜不到房间**时，房主从「房间地址」复制局域网地址，队友点「加入服务器」粘贴，例如 `192.168.1.20:40815`。默认游戏端口为 TCP 40815，局域网发现使用 UDP 40816。
- **加入后**点「返回游戏」保持连接。在标题画面可以各自使用「继续」或日记读档。成员详情会显示日期、DLC 和资源包差异。白天可传送到队友，跨地图前需打开过地图。打开联机菜单不会暂停营业。
- **中途断线**后，等房间重新开放，再点「重新连接」。可以从「最近连接」选择最近五个成功连接的地址。
- **手柄**用 Select 打开菜单，方向键或左摇杆选择，A 确认，B 返回，X 聚焦输入框。键盘可用 Q / E 切换 ESC 标签页，F6 可在原版按键设置中修改。

## 部署独立服务端

一台服务端对应一个房间。部署在有公网地址的机器上时，所有玩家主动连接该服务器，家里的电脑无需配置端口转发。服务器无需安装游戏或 BepInEx。

1. 安装 ASP.NET Core Runtime 6.0，解压服务端 ZIP 到可写目录。
2. 在解压目录运行 `dotnet SgrMystia.Server.dll 40815 16`。两个参数分别为 TCP 端口和人数上限。默认监听所有 IPv4 地址，可用环境变量 `MM_GAME_ADDRESS` 调整。
3. 按需放行游戏端口，建议限制可连接的来源，不要公开管理接口。第一位加入的玩家为房主。房主离开后服务端继续等待下一组玩家，控制台输入 `stop` 可停止服务端。

<details>
<summary>可选控制台命令与调试快捷键</summary>

- `/mp start` 创建房间，`/mp connect <地址> [端口]` 加入，`/mp play` 连接本机。
- `/mp status` 查看成员，`/mp leave` 或 `/mp disconnect` 退出。
- 白天用 `/tp <UID、玩家名或角色名>` 传送，夜间用 `/call pot <UID>` 让指定队友眩晕 10 秒。
- 普通营业时长按 2、3、4、5 人及以上分别为 9、11、13、15 分钟。F8 向随机队友扔锅，F9 尝试关店，F10 打开本机 Web 调试器。

</details>

## 参与开发

SgrMystia 独立维护，当前重构以 [MetaMystia 37a7d28](https://github.com/MetaMikuAI/MetaMystia/tree/37a7d2835a3408d0976f7365caaf3c4245faf2fe) 为基础，保留 SgrMystia 的插件 GUID、原有七个 DLC 注册接口和 `IsDLCInitialized`。运行时不扫描资源包，不注册自定义符卡。更新检查读取本仓库的 GitHub Releases。皮肤服务地址和令牌默认留空。

- 使用 .NET 10 SDK 和 .NET 6 运行时。复制 [SgrMystia.local.props.example](SgrMystia.local.props.example) 为 `SgrMystia.local.props`，填写包含 `core` 和 `interop` 的 BepInEx 路径。
- 打开 `SgrMystia.sln` 或运行 `dotnet build SgrMystia.sln -c Release`。客户端默认输出到 `src/SgrMystia.Mod/bin/Release`。单独构建配套插件时可传入 `-p:DeployToGame=false` 避免复制到游戏目录。
- 构建独立服务端使用 `dotnet publish src/SgrMystia.Server -c Release -p:StandaloneServer=true -p:UseAppHost=false --artifacts-path .tmp/standalone`。
- 扩展在连接前完成注册，连接期间新增的资源在下次连接时同步。启动统计配置 `MetricsEndpoint` 默认留空关闭。
- [客人状态机](docs/reference/guest-fsm.md) · [双人实机验收记录](docs/coop-acceptance.md) · [自定义内容验收清单](tests/runtime/cases/scheduler.md)

### 采用上游补丁

在同级 MetaMystia 仓库更新后执行 `python Tools/upstream.py`。默认比较上述基线和本地上游 HEAD。用 `--base <提交> --head <提交>` 可选择区间。工具只检查 src 和 tests，输出 present、ready、review 三类。新增、删除、分叉和扩展加载代码需人工评估。另查版本、构建、文档和授权变更。

在 Git Bash 中运行 `python Tools/upstream.py --patch > obj/meta.patch` 可生成已通过路径、基线和适用性检查的候选补丁。审阅后使用 `git apply --check obj/meta.patch`，确认无误再执行 `git apply obj/meta.patch`。独立维护插件标识、单房间协议、扩展接口和本地配置。分段采用后记录下一次比较的基线。

### 验证

运行 `python Tools/check.py`，并对 `tests/` 下的各个测试项目执行 `dotnet run --project <项目目录> -c Release`。执行 `dotnet run --project Tools/icf -c Release -- check <模组 DLL> <BepInEx 目录>` 可对照上游版本的折叠表检查 Hook。

## 鸣谢

- 第一原作：**ZUN@上海アリス幻樂団**
- 第二原作：**[东方夜雀食堂 / Touhou Mystia’s Izakaya](https://store.steampowered.com/app/1584090/)**
