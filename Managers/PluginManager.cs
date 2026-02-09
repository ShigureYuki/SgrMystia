using System;
using System.Collections.Concurrent;
using Common.UI;
using Il2CppInterop.Runtime;
using SgrYuki;
using SgrYuki.Utils;
using UnityEngine;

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
    private const int FontSize = 16;

    public static InGameConsole Console { get; private set; }
    public static Debugger.WebDebugger Debugger = null;
    private bool isTextVisible = true;
    private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
    // public static bool DEBUG => Plugin.ConfigDebug.Value;
    public static bool DEBUG => true;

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
            GUI.Label(new Rect(10, Screen.height - height + FontSize, 600, height), text, LabelStyle);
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
                var g = WorkSceneManager.GetRandomGuestInDesk();
                WorkSceneManager.RandomizeGuestOrderFood(g);
                WorkSceneManager.RandomizeGuestOrderBev(g);
                Log.LogWarning($"F5 pressed");
            }
            if (Input.GetKeyDown(KeyCode.F8))
            {
                var clientid = MpManager.Peers.Keys.GetRandomOne();
                FloatingTextHelper.ShowFloatingTextOnMainThread(MpManager.Peers[clientid], "被丢进了锅里", Network.CookPartnerAction.StunDuration);
                Notify.ShowExternOnMainThread($"你把 {MpManager.GetIdentifierCHS(clientid)} 丢进了锅里！");
                Network.CookPartnerAction.Send(clientid);
            }

            if (Input.GetKeyDown(KeyCode.F9))
            {
                WorkSceneManager.CloseIzakayaIfPossible();
            }
            if (Input.GetKeyDown(KeyCode.F10))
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
