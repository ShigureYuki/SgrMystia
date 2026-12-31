using System;
using System.Collections.Generic;
using System.Linq;
using DEYU.AdpUISystem.LogicalCollection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SgrMystia.Multiplayer;
using SgrMystia.Network;
using SgrMystia.Patch;
using Common.UI.EscapeUtility;
using SgrYuki.Utils;
using Object = UnityEngine.Object;
using static SgrMystia.UI.OverlayUi;

namespace SgrMystia.UI;

internal static partial class RoomMenu
{
    private static readonly Color Ink = new(.31f, .13f, .09f), Red = new(.58f, .16f, .11f), Tea = new(.12f, .33f, .26f);
    private static readonly Vector2 TopLeft = new(0, 1);
    private static Sprite buttonArt, paper;
    private static UIButtonSimple native;
    private static Image launcher, shade;
    private static RectTransform sheet;
    private static TextMeshProUGUI hint, badge, roomStatus;
    private static TMP_InputField field;
    private static readonly List<(Image Image, Action Run)> choices = new();
    private static int selected, closed = -1, opened, clicked = -1;
    private static float next;
    private static Vector2 mouse;
    private static bool stick;
    private static Common.UI.Scene scene;
    public static bool Visible => tab != null || shade != null && shade.gameObject.activeSelf;
    public static bool BlocksInput => Visible && (tab == null || @field != null && @field.isFocused || back != null) || Time.frameCount == closed;
    private static bool EscapeMenu => EscRoomTabPatch.Menu != null && EscRoomTabPatch.Menu.IsPanelOpened;
    private static EscConfigPannel tab;

    internal static void EnterTab(EscConfigPannel panel)
    {
        tab = panel;
        Fill(panel.GetComponent<RectTransform>(), 235, 105, 335, 88);
        Open();
    }

    internal static void ExitTab(EscConfigPannel panel)
    {
        if (tab != panel) return;
        tab = null;
        Hide();
    }
    private static GameObject previousSelection;
    private static EventSystem events;
    private static bool navigation;
    private static bool installed;

    private static void InstallTitle()
    {
        var menu = Object.FindObjectOfType<MainScene.UI.MainMenuPannel>();
        if (menu == null || menu.ExitBtn == null || menu.m_AllBtns == null) return;
        var previous = menu.ExitBtn.transform.parent.Find("Coop-Title");
        if (previous != null) { native = previous.GetComponent<UIButtonSimple>(); installed = true; return; }
        native = Object.Instantiate(menu.ExitBtn, menu.ExitBtn.transform.parent);
        native.name = "Coop-Title";
        native.CleanOnSubmitCallback();
        var label = native.GetComponentInChildren<TextMeshProUGUI>();
        foreach (var c in label.GetComponents<Behaviour>())
            if (c.GetIl2CppType().Name.StartsWith("MultiLanguage")) c.enabled = false;
        label.text = "多人联机";
        buttonArt = native.GetComponent<Image>().sprite;
        native.SetOnSubmitCallback((Action)Open);
        menu.m_AllBtns.AddChild(native);
        installed = true;
    }

    private static Image Art(string name, Transform parent, Sprite sprite, Color fallback, bool raycast)
    {
        var image = Box(name, parent, sprite != null ? Color.white : fallback, sprite != null ? 0 : 12, raycast);
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.4f;
        }
        return image;
    }

    private static TextMeshProUGUI Caption(Transform parent, string text, float size, Color color, bool center = false)
    {
        var t = Label("Text", parent, size, color);
        t.richText = false;
        t.text = text;
        t.alignment = center ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Ellipsis;
        Fill(t.rectTransform, 9, 0, 9, 0);
        return t;
    }

    private static TextMeshProUGUI Line(string text, int y, int x = 76, int w = 948, int size = 32, bool center = false)
    {
        var label = Caption(sheet, text, size, Ink, center);
        Place(label.rectTransform, TopLeft, new(x, -y), new(w, Math.Max(57, size * 2)));
        return label;
    }

    private static void Bind(Image image, Action action, bool menu = true)
    {
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        var nav = Navigation.defaultNavigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;
        void Invoke()
        {
            if (clicked == Time.frameCount || image == null || !image.gameObject.activeInHierarchy) return;
            clicked = Time.frameCount;
            action();
        }
        button.onClick.AddListener((UnityAction)Invoke);
        if (menu) choices.Add((image, Invoke));
    }

    private static TextMeshProUGUI Option(string id, string text, int x, int y, int w, Action action, int h = 76)
    {
        var bg = Art("Coop-" + id, sheet, buttonArt, new(1, .81f, .52f), true);
        Place(bg.rectTransform, TopLeft, new(x, -y), new(w, h));
        var label = Caption(bg.transform, text, 32, Ink, true);
        Bind(bg, action);
        return label;
    }

    private static void Edit(string id, string value, int y, int limit = 255)
    {
        var box = Box("Coop-" + id, sheet, new Color(.99f, .94f, .8f, .92f), 8, true);
        Place(box.rectTransform, TopLeft, new(87, -y), new(926, 78));
        var area = Node("Viewport", box.transform);
        Fill(area, 18, 4, 18, 4);
        area.gameObject.AddComponent<RectMask2D>();
        var text = Caption(area, "", 36, Ink);
        field = box.gameObject.AddComponent<TMP_InputField>();
        field.transition = Selectable.Transition.None;
        field.textViewport = area;
        field.textComponent = text;
        field.fontAsset = OverlayUi.Font;
        field.pointSize = 36;
        field.lineType = TMP_InputField.LineType.SingleLine;
        field.characterLimit = limit;
        field.richText = false;
        field.onFocusSelectAll = true;
        field.restoreOriginalTextOnEscape = false;
        field.text = value;
    }

    private static void EnsureUi()
    {
        if (shade != null) return;
        if (paper == null)
            foreach (var im in Resources.FindObjectsOfTypeAll<Image>())
                if (im.sprite != null && im.sprite.name == "PanelBG_01") { paper = im.sprite; break; }
        launcher = Art("Coop-Entry", Root, buttonArt, new(.98f, .8f, .55f), true);
        badge = Caption(launcher.transform, "多人联机", 31, Ink, true);
        Bind(launcher, Open, false);
        shade = Box("Coop-Backdrop", Root, new Color(.09f, .04f, .08f, .66f), 0, true);
        Fill(shade.rectTransform, 0, 0, 0, 0);
        shade.gameObject.SetActive(false);
    }

    private static void Layout(string title)
    {
        if (sheet != null) { sheet.gameObject.SetActive(false); Object.Destroy(sheet.gameObject); }
        roomStatus = null;
        choices.Clear();
        selected = 0;
        field = null;
        sheet = tab != null ? Node("Coop-Sheet", tab.transform)
            : Art("Coop-Sheet", shade.transform, paper, new(1, .88f, .7f), true).rectTransform;
        Place(sheet, new(.5f, .5f), Vector2.zero, new(1100, 790));
        if (tab != null)
        {
            var area = tab.GetComponent<RectTransform>().rect;
            sheet.localScale = Vector3.one * Mathf.Min(area.width / 1100, area.height / 790);
        }
        Line(title, 39, 80, 940, 46, true).color = Red;
        var bar = Box("Divider", sheet, new Color(.45f, .21f, .1f, .35f));
        Place(bar.rectTransform, TopLeft, new(88, -140), new(924, 3));
        hint = Line("", 600, 86, 930, 28, true);
        hint.color = Red;
        hint.enableWordWrapping = true;
        hint.rectTransform.sizeDelta = new(930, 83);
        Line("方向键选择    ·    J / A 确认    ·    K / B 返回    ·    Tab 编辑", 690, 80, 940, 25, true);
    }

    private static void Open()
    {
        if (tab == null && EscapeMenu)
        {
            if (Panel.TopPanelName != "EscMenu_EscPannel(Clone)")
                EscRoomTabPatch.Menu.GotoPanel(EscRoomTabPatch.Room);
            return;
        }
        if (!EnsureCreated(true) || tab == null && (Visible || InGameConsole.IsOpen || closed == Time.frameCount)) return;
        EnsureUi();
        events = tab == null ? EventSystem.current : null;
        if (events != null)
        {
            previousSelection = events.currentSelectedGameObject;
            navigation = events.sendNavigationEvents;
            events.sendNavigationEvents = false;
        }
        scene = GameFlow.LocalScene;
        opened = Time.frameCount;
        launcher.gameObject.SetActive(false);
        shade.gameObject.SetActive(tab == null);
        shade.transform.SetAsLastSibling();
        Home();
    }

    private static void Close()
    {
        if (tab != null) { tab.ClosePanel(); return; }
        Hide();
    }

    private static void Hide()
    {
        if (field != null) field.DeactivateInputField();
        field = null;
        if (sheet != null) { sheet.gameObject.SetActive(false); Object.Destroy(sheet.gameObject); sheet = null; }
        choices.Clear();
        if (shade != null) shade.gameObject.SetActive(false);
        if (events != null)
        {
            events.sendNavigationEvents = navigation;
            events.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
        }
        events = null;
        previousSelection = null;
        closed = Time.frameCount;
        StopSearch();
    }

    private static void NavigationInput()
    {
        if (opened == Time.frameCount) return;
        var keyboard = Keyboard.current;
        var pad = Gamepad.current;
        bool editing = field != null && field.isFocused;
        if (keyboard?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true || !editing && keyboard?.kKey.wasPressedThisFrame == true)
        {
            if (editing) field.DeactivateInputField(); else Back();
            return;
        }
        if (editing)
        {
            if (keyboard?.tabKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
                field.DeactivateInputField();
            return;
        }
        Vector2 now = Input.mousePosition;
        bool moved = now != mouse;
        mouse = now;
        if (Input.GetMouseButtonDown(0) && field != null && IsPointerOver(field.GetComponent<RectTransform>()))
        { field.ActivateInputField(); return; }
        Vector2 dir = pad?.leftStick.ReadValue() ?? Vector2.zero;
        int delta = 0;
        if (!stick && dir.sqrMagnitude > .36f) delta = Math.Abs(dir.x) > Math.Abs(dir.y) ? Math.Sign(dir.x) : -Math.Sign(dir.y);
        stick = dir.sqrMagnitude > .36f;
        if (keyboard?.downArrowKey.wasPressedThisFrame == true || keyboard?.rightArrowKey.wasPressedThisFrame == true || keyboard?.sKey.wasPressedThisFrame == true || keyboard?.dKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true) delta = 1;
        if (keyboard?.upArrowKey.wasPressedThisFrame == true || keyboard?.leftArrowKey.wasPressedThisFrame == true || keyboard?.wKey.wasPressedThisFrame == true || keyboard?.aKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true) delta = -1;
        if ((keyboard?.tabKey.wasPressedThisFrame == true || pad?.buttonWest.wasPressedThisFrame == true) && field != null) { field.ActivateInputField(); return; }
        if (choices.Count == 0) return;
        selected = (selected + delta + choices.Count) % choices.Count;
        for (int i = 0; i < choices.Count; i++)
        {
            var choice = choices[i];
            if ((moved || Input.GetMouseButtonDown(0)) && IsPointerOver(choice.Image.rectTransform))
            {
                selected = i;
                if (Input.GetMouseButtonDown(0)) { choice.Run(); return; }
            }
        }
        for (int i = 0; i < choices.Count; i++)
            choices[i].Image.color = i == selected ? new Color(1f, 1f, .94f) : new Color(.88f, .77f, .7f);
        if (keyboard?.enterKey.wasPressedThisFrame == true || keyboard?.jKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
            choices[selected].Run();
    }

    public static void Update()
    {
        try
        {
            if (Time.unscaledTime >= next)
            {
                next = Time.unscaledTime + .24f;
                if (GameFlow.LocalScene == Common.UI.Scene.MainScene && (!installed || native == null) && Panel.TopPanelName?.StartsWith("MainMenuPannel") == true)
                    InstallTitle();
                if (GameFlow.LocalScene != Common.UI.Scene.MainScene) installed = false;
                Tick();
            }
            if (GameFlow.LocalScene is Common.UI.Scene.EmptyScene or Common.UI.Scene.LoadScene || GameFlow.LocalScene != scene && Visible)
            { if (Visible) Close(); if (launcher != null) launcher.gameObject.SetActive(false); return; }
            if (InGameConsole.IsOpen) { if (launcher != null) launcher.gameObject.SetActive(false); return; }
            if ((field == null || !field.isFocused) && (Hotkeys.RoomMenu.WasPressedThisFrame() || Gamepad.current?.selectButton.wasPressedThisFrame == true))
            { if (Visible) Close(); else Open(); return; }
            if (Visible)
            {
                if (tab != null && (sheet == null || !sheet.gameObject.activeSelf)) Open();
                else NavigationInput();
                return;
            }
            bool show = !EscapeMenu && GameFlow.LocalScene != Common.UI.Scene.MainScene && !GameFlow.InStory && (GameSession.IsInRoom || GameFlow.CanJoin);
            if (show && EnsureCreated(true))
            {
                EnsureUi();
                launcher.gameObject.SetActive(true);
                if (GameFlow.Stage == GameStage.Preparation)
                    Place(launcher.rectTransform, new(1, 0), new(-18, 22), new(210, 66));
                else
                    Place(launcher.rectTransform, new(.5f, 1), new(0, -8), new(210, 66));
                if (IsPointerOver(launcher.rectTransform) && Input.GetMouseButtonDown(0)) Open();
            }
            else if (launcher != null) launcher.gameObject.SetActive(false);
        }
        catch (Exception ex)
        {
            if (Visible) Close();
            Log.Error($"Room menu: {ex}");
            next = Time.unscaledTime + 3;
        }
    }

    public static void Dispose() { if (Visible) Close(); StopSearch(); beacon?.Dispose(); beacon = null; }
}
