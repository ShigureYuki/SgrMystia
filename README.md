# SgrMystia

**SgrMystia** 是一个为游戏《[东方夜雀食堂](https://store.steampowered.com/app/1584090/)》开发的**联机 Mod**。它的目标很简单：

> 让原本只能单人游玩的夜雀食堂，真正“热闹”起来。

通过 SgrMystia，您可以与朋友一同经营食堂、同步行动与操作，共同应对顾客需求，将原本的单机体验扩展为协作式的联机玩法。

一个服务器对应一个房间。主菜单、读档、白天探索、备菜、夜间营业、结算和次日沿用同一连接。每位玩家使用自己的存档，加入房间无需对齐存档进度。剧情期间暂停部分玩法同步，跨场景保持连接不代表共享存档。

## 联机版构建和使用

本分支以 [MetaMystia 37a7d28](https://github.com/MetaMikuAI/MetaMystia/tree/37a7d2835a3408d0976f7365caaf3c4245faf2fe) 为基础，保留 SgrMystia 的插件 GUID、原有七个 DLC 注册接口和 `IsDLCInitialized`。运行时不扫描资源包，不注册自定义符卡。更新检查读取本仓库的 GitHub Releases。皮肤服务地址和令牌默认留空。

- 目标游戏为 RELEASE 4.4.0e，使用 BepInEx Unity IL2CPP x64 6.0.0-be.788。安装后需要对应版本的 `core` 和 `interop`。将 `SgrMystia.local.props.example` 复制为 `SgrMystia.local.props`，填写本机 BepInEx 路径。
- 使用 .NET 10 SDK 和 .NET 6 运行时。打开 `SgrMystia.sln`，或执行 `dotnet build SgrMystia.sln -c Release`。主项目位于 `src/SgrMystia.Mod`。默认只输出到各项目的 bin 目录。
- 游戏关闭后使用 `src/SgrMystia.Mod/bin/Release/SgrMystia-v2.0.0-rc.2.dll`，同一插件只保留一份。联机协议已改为 2。所有参与者和独立服务端须使用同一套新构建。
- 在游戏控制台用 `/mp start` 启动联机，其他玩家用 `/mp connect <地址> [端口]` 连接。默认端口为 40815。`/mp play` 连接本机。也可以用 `dotnet run --project src/SgrMystia.Server -c Release` 启动独立服务端。
- 夜间营业时用 `/call pot <UID>` 让指定队友眩晕 10 秒。DLC 扩展在连接前完成注册，连接中新增的资源会在下次连接时同步。

## 从菜单联机

1. 在标题画面选择「多人联机」。同名时先修改昵称。游戏中按 ESC，点「联机」标签或用 Q / E 切页。也可通过联机按钮或默认键 F6 打开面板，F6 可在原版按键设置中修改。
2. **局域网**由一人选择「联机设置」确定端口和人数，再点「创建本地房间」。队友点「局域网搜索」选择房间。搜索使用 UDP 40816，可关闭「允许局域网发现」。若广播受限，可从「房间地址」复制同网段地址直接加入。
3. **独立服务器**由所有人点「加入服务器」，输入域名或 IP，可附端口，如 `192.168.1.20:40815`。第一位玩家为房主。最近五个成功连接的地址保存在本机，可在「最近连接」清空。断线后等房主重新开放，再点「重新连接」。
4. 房间中选择「返回游戏」保持连接，分别使用原版继续或日记读档。成员列表会显示日期、DLC 或资源包差异，供查看。白天可传送到队友，跨地图前需打开过地图。原版前往营业、选店、备菜、结算与保存流程不变。联机菜单不会暂停夜间营业。
5. 菜单可用鼠标或方向键操作。手柄用 Select 打开，方向键或左摇杆选择，A 确认，B 返回，X 聚焦输入框。输入新地址、昵称仍需文本输入，也可粘贴地址。主机退出会结束整个房间。

进度显示需要配套的新客户端和服务端。协议 2 旧服可能无法转发日期和剧情状态。控制台仍可选用。

## 单房间联机

局域网由一人执行 `/mp start`。公网可在有公网地址的机器上运行独立服务端，所有玩家从游戏主动连接服务器，无需为玩家的家庭网络做端口转发。

独立服务端可直接解压 Release 中的 Server ZIP，无需游戏文件。自行构建使用 `dotnet publish src/SgrMystia.Server -c Release -p:StandaloneServer=true -p:UseAppHost=false --artifacts-path .tmp/standalone`，发布目录与客户端分开。

1. 在装有 ASP.NET Core 6 运行时的服务器上进入解压目录，运行 `dotnet SgrMystia.Server.dll 40815 16`。参数分别为 TCP 端口和人数上限。默认监听所有 IPv4 地址，可用 `MM_GAME_ADDRESS` 调整。按需放行游戏端口，管理接口无需对公网开放。
2. 房主先执行 `/mp connect <服务器地址> 40815`，其他人执行同一命令。首位加入者为房主，建议在服务器防火墙限制可加入的来源。主菜单和自由白天允许加入，加载、备菜、营业及结算期间等待下一次开放。
3. `/mp status` 查看成员，`/mp leave` 或 `/mp disconnect` 退出。房主离开时全员断开，独立服务端继续等待下一组连接。服务端控制台输入 `stop` 停止。
4. 白天用 `/tp <UID、玩家名或角色名>` 传送，跨图需先开过地图。普通营业按 2、3、4、5 人及以上分别为 9、11、13、15 分钟。调试热键 F8 向随机队友扔锅，F9 尝试关店，F10 打开本机 Web 调试器。启动统计配置 `MetricsEndpoint` 默认留空关闭，启用时使用随机会话 ID。

## 自定义内容与助手

- 自定义内容由 MystiaExpansion 加载和校验。双方应在连接前完成加载。Sgr 接收扩展包标签和版本、道具、食材、料理、酒水、食谱、稀客和服装 ID。版本差异会提示，缺少对应服装时使用默认造型。服务器不分发素材。安装 SgrMystiaAssistant 时保留其顾客离桌统计。
- [自定义内容验收清单](tests/runtime/cases/scheduler.md) 覆盖白天、营业、结算和次日。MystiaExpansion 处理官方 ResourceExample 0.14.4 的道具、礼物信箱、独立符卡、特效、对话动作和任务排程。[双客户端验证记录](docs/coop-acceptance.md) 区分实机已覆盖的操作和仍需验收的内容。
- 两个配套项目单独构建时传入 `-p:DeployToGame=false` 可避免自动复制到游戏目录。更新三件套时请使用同一轮构建，勿以文件版本号判断协议兼容性。

## 采用上游补丁

在同级 MetaMystia 仓库更新后执行 `python Tools/upstream.py`。默认比较上述基线和本地上游 HEAD。用 `--base <提交> --head <提交>` 可选择区间。工具只检查 src 和 tests，输出 present、ready、review 三类。新增、删除、分叉和扩展加载代码需人工评估。另查版本、构建、文档和授权变更。

在 Git Bash 中运行 `python Tools/upstream.py --patch > obj/meta.patch` 可生成已通过路径、基线和适用性检查的候选补丁。审阅后使用 `git apply --check obj/meta.patch`，确认无误再执行 `git apply obj/meta.patch`。独立维护插件标识、单房间协议、扩展接口和本地配置。分段采用后记录下一次比较的基线。

## 验证

运行 `python Tools/check.py`，并对 `tests/` 下的各个测试项目执行 `dotnet run --project <项目目录> -c Release`。执行 `dotnet run --project Tools/icf -c Release -- check <模组 DLL> <BepInEx 目录>` 可对照上游版本的折叠表检查 Hook。

## 鸣谢

- 第一原作：**ZUN@上海アリス幻樂団**
- 第二原作：**[东方夜雀食堂 / Touhou Mystia’s Izakaya](https://store.steampowered.com/app/1584090/)**
