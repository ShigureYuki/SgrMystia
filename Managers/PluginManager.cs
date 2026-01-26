using System;
using System.Collections.Concurrent;
using Common.UI;
using Il2CppInterop.Runtime;
using UnityEngine;
using GameData.Profile.SchedulerNodeCollection;
using GameData.Profile;
using GameData.Core.Collections;
using GameData.CoreLanguage;
using HarmonyLib;
using SgrYuki.Utils;

namespace MetaMystia;

[AutoLog]
public partial class PluginManager : MonoBehaviour
{
    public static PluginManager Instance { get; private set; }

    private const string ChangePluginNameCommand = "ChangePluginNameCommand";
    private const int ChangePluginNameCommandInterval = 120;
    private readonly string[] PluginNames = [MyPluginInfo.PLUGIN_NAME, "ShigureMystia"];
    private static string PluginName = MyPluginInfo.PLUGIN_NAME;
    private static string LoadedLabel(string pluginName) => $"{pluginName} v{MpManager.ModVersion} loaded";
    public static string Label => LoadedLabel(PluginName);
    private static readonly GUIStyle LabelStyle = new()
    {
        fontSize = FontSize,
        normal = { textColor = Color.white }
    };
    private const int FontSize = 20;

    public static InGameConsole Console { get; private set; }
    public static Debugger.WebDebugger Debugger = null;
    private bool isTextVisible = true;
    private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
    public const bool DEBUG = true;
    public const bool OTHER_DEBUG = false;
    public const bool DetachConsoleAfterLoad = !DEBUG;

    public static int Count = 0;

    public PluginManager(IntPtr ptr) : base(ptr)
    {
        if (Instance != null)
        {
            Log.LogWarning($"Another instance of PluginManager already exists! Destroying this one.");
            Destroy(this);
            return;
        }
        Instance = this;
    }

    internal static GameObject Create(string name)
    {
        var gameObject = new GameObject(name);
        DontDestroyOnLoad(gameObject);

        gameObject.AddComponent(Il2CppType.Of<PluginManager>());

        return gameObject;
    }

    private void Awake()
    {
        Console = new InGameConsole();
        CommandScheduler.EnqueueInterval(
            commandId: ChangePluginNameCommand,
            intervalSeconds: ChangePluginNameCommandInterval,
            execute: () => PluginName = PluginNames.GetRandomOne()
        );
        // MpManager.Start();
    }

    private void OnGUI()
    {
        Console?.OnGUI();

        if (isTextVisible)
        {
            var info = new System.Text.StringBuilder();
            info.AppendLine(Label);
            info.AppendLine(MpManager.GetBriefStatus());
            var text = info.ToString();
            float height = LabelStyle.CalcHeight(new GUIContent(text), 600);
            GUI.Label(new Rect(10, Screen.height - height, 600, height), text, LabelStyle);
        }
    }

    private void Update()
    {
        UpdateRunOnMainThreadQueue();

        Console?.Update();

        if (Input.GetKeyDown(KeyCode.Backslash))
        {
            isTextVisible = !isTextVisible;
            Log.LogMessage($"Toggled text visibility: " + isTextVisible);
        }

        if (DEBUG)
        {
            if (Input.GetKeyDown(KeyCode.F5))
            {
                Notify.Show("Count: {Count++}");
            }
            if (Input.GetKeyDown(KeyCode.F6))
            {
                Notify.ShowExtern("这是一个很长很长的文本这是一个很长很长的文本这是一个很长很长的文本这是一个很长很长的文本这是一个很长很长的文本这是一个很长很长的文本这是一个很长很长的文本这是一个很长很长的文本");
            }
            if (Input.GetKeyDown(KeyCode.F7))
            {
                Notify.ShowExtern($"Count: {Count++}");
            }
            if (Input.GetKeyDown(KeyCode.F8))
            {
                var clientid = MpManager.Peers.Keys.GetRandomOne();
                FloatingTextHelper.ShowFloatingTextOnMainThread(MpManager.Peers[clientid].GetCharacterUnit(), "被丢进了锅里", CookPartnerAction.StunDuration);
                Notify.ShowExternOnMainThread($"你把 {MpManager.GetIdentifierCHS(clientid)} 丢进了锅里！");
                CookPartnerAction.Send(clientid);
            }
            if (Input.GetKeyDown(KeyCode.F9))
            {
                WorkSceneManager.CloseIzakayaIfPossible();
            }
            if (Input.GetKeyDown(KeyCode.F11))
            {
                Debugger ??= new Debugger.WebDebugger();
                Debugger?.Start();
            }

            if (Input.GetKeyDown(KeyCode.RightBracket) || Input.GetKeyDown(KeyCode.KeypadDivide))
            {
                _ = MpManager.ConnectToPeerAsync("192.168.1.39", 40815); // 这是 SgrYuki 的主机，测试用
            }
            if (Input.GetKeyDown(KeyCode.P))
            {
                _ = MpManager.ConnectToPeerAsync("101.70.156.105", 10716); // 这是 SgrYuki 的主机，测试用
            }
            if (Input.GetKeyDown(KeyCode.KeypadMultiply))
            {
                MpManager.Start(MpManager.ROLE.Host);
            }
            if (Input.GetKeyDown(KeyCode.KeypadMinus))
            {
                MpManager.Stop();
            }

            if (OTHER_DEBUG)
            {
                if (Input.GetKeyDown(KeyCode.F1))
                {

                }
                if (Input.GetKeyDown(KeyCode.F2))
                {
                    if (!GameData.RunTime.Common.RunTimeStorage.Recipes.Contains(9000))
                    {
                        GameData.RunTime.Common.RunTimeStorage.Recipes.Add(9000);
                        Log.Warning($"Added test recipe to RunTimeStorage.Recipes");
                    }
                }
                if (Input.GetKeyDown(KeyCode.F3))
                {
                    // string preNode = "Main_1_BeastForest_008-Event";
                    // DataBaseScheduler.allNodes[preNode].postEvents.AddItem(preNode);

                    // 注册 trigger
                    var trigger = new SchedulerNode.Trigger();
                    trigger.triggerType = SchedulerNode.Trigger.TriggerType.KizunaCheckPoint;
                    trigger.triggerId = "_Daiyousei";

                    var eventNode = ScriptableObject.CreateInstance<EventNode>();
                    eventNode.name = "MetaMystia_Kizuna__Daiyousei_LV1_Upgrade_001_Event";
                    eventNode.label = "MetaMystia_Kizuna__Daiyousei_LV1_Upgrade_001_Event";
                    eventNode.debugLabel = "大妖精测试";
                    eventNode.scheduledEvent = new SchedulerNode.ScheduledEvent()
                    {
                        trigger = trigger
                    };

                    eventNode.rewards = new EventNode.Reward[]
                    {
                    new EventNode.Reward()
                    {
                        rewardId = "_Daiyousei",
                        rewardType = SchedulerNode.Reward.RewardType.GiveItem,
                        objectType = SchedulerNode.Reward.ObjectType.Recipe,
                        rewardIntArray = new int[] { 11000 }
                    }
                    };
                    eventNode.missionType = SchedulerNode.SchedulerType.Kitsuna;
                    eventNode.postMissionsAfterPerformance.AddItem("MetaMystia_Kizuna__Daiyousei_LV1_Upgrade_002_Mission");
                    var _ = DataBaseScheduler.allNodes.TryAdd("MetaMystia_Kizuna__Daiyousei_LV1_Upgrade_001_Event", eventNode);
                    Log.Warning($"Added test event node for Daiyousei bond level up. Success: {_}");

                    var missionNode = ScriptableObject.CreateInstance<MissionNode>();
                    missionNode.name = "MetaMystia_Kizuna__Daiyousei_LV1_Upgrade_002_Mission";
                    missionNode.label = "MetaMystia_Kizuna__Daiyousei_LV1_Upgrade_002_Mission";
                    missionNode.missionFailedAction = MissionNode.MissionFailedAction.None;
                    missionNode.sender = "_Daiyousei";
                    missionNode.reciever = "_Daiyousei";
                    missionNode.rewards = new MissionNode.Reward[]
                    {
                    new MissionNode.Reward()
                    {
                        rewardType = SchedulerNode.Reward.RewardType.GiveItem,
                        objectType = SchedulerNode.Reward.ObjectType.Recipe,
                        rewardIntArray = new int[] { 11000 }
                    }
                    };
                    missionNode.finishCondition = new MissionNode.FinishCondition[]
                    {
                    new MissionNode.FinishCondition()
                    {
                        conditionType = MissionNode.FinishCondition.ConditionType.ServeInWork,
                        sellableType = Sellable.SellableType.Food,
                        label = "_Daiyousei",
                        amount = 11000,
                        // product = new Product(
                        //     productType: Product.ProductType.Food,
                        //     productId: 9000,
                        //     productAmount: 1,
                        //     productLabel: "Test Food"
                        // )
                    }
                    };
                    missionNode.missionType = SchedulerNode.SchedulerType.Kitsuna;

                    DataBaseScheduler.allNodes.TryAdd("MetaMystia_Kizuna__Daiyousei_LV1_Upgrade_002_Mission", missionNode);


                    Log.Warning($"Adding test event and mission for Daiyousei bond level up.");

                    GameData.CoreLanguage.Collections.DataBaseLanguage.Missions.TryAdd(
                        "MetaMystia_Kizuna__Daiyousei_LV1_Upgrade_002_Mission",
                        new LanguageBase("【title】请大妖精尝尝 TestFood 吧", "【description】请大妖精尝尝 TestFood 吧")
                    );
                }
                if (Input.GetKeyDown(KeyCode.F4))
                {
                    var scheduledEvents = GameData.RunTime.Common.RunTimeScheduler.scheduledEvents;
                    scheduledEvents[-1].Add("MetaMystia_Kizuna__Daiyousei_LV1_Upgrade_001_Event");
                    Log.Warning($"Injected event into RunTimeScheduler cache for trigger -1");
                }
                if (Input.GetKeyDown(KeyCode.F5))
                {
                    // 强制触发任务 - 成功 -> missionNode 构造测试成功
                    GameData.RunTime.Common.RunTimeScheduler.StartMission("_Kizuna_Daiyousei_LV1_Upgrade_001_Mission");
                    GameData.RunTime.Common.RunTimeScheduler.StartMission("_Kizuna_Koakuma_LV1_Upgrade_001_Mission");
                    GameData.RunTime.Common.RunTimeScheduler.StartMission("_Kizuna_FlandreScarlet_LV1_Upgrade_001_Mission");
                    GameData.RunTime.Common.RunTimeScheduler.StartMission("_Kizuna_YagokoroEirin_LV1_Upgrade_001_Mission");
                    GameData.RunTime.Common.RunTimeScheduler.StartMission("_Kizuna_Shinki_LV1_Upgrade_001_Mission");
                }
            }
        }
    }

    private void UpdateRunOnMainThreadQueue()
    {
        while (_mainThreadQueue.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Log.LogError($"Error executing on main thread: {e.Message}\n{e.StackTrace}");
            }
        }
    }

    public void RunOnMainThread(Action action) => _mainThreadQueue.Enqueue(action);

    private void FixedUpdate()
    {
        CommandScheduler.Tick();

        switch (MpManager.LocalScene)
        {
            case Scene.DayScene:
                MpManager.PeerList.ForEach((peer) => peer.OnFixedUpdate());
                break;
            case Scene.WorkScene:
                MpManager.PeerList.ForEach((peer) => peer.OnFixedUpdate());
                break;
            default:
                break;
        }
    }

    private void OnDestroy()
    {
    }
}
