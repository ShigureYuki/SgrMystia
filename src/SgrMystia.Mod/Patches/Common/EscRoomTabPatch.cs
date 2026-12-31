using System;
using Common.UI.EscapeUtility;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using SgrMystia.UI;
using Object = UnityEngine.Object;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SgrMystia.Patch;

[HarmonyPatch]
internal static class EscRoomTabPatch
{
    private const string RoomInstance = "EscMenu_Coop(Clone)";
    private static readonly Vector2 TabOffset = new(144, 0);
    internal const EscMainPannel.GoToSpecificType Room = (EscMainPannel.GoToSpecificType)3;
    internal static EscMainPannel Menu { get; private set; }
    private static DEYU.AdpUISystem.LogicalCollection.UIButtonToggle roomTab;

    [HarmonyPostfix, HarmonyPatch(typeof(EscMainPannel), nameof(EscMainPannel.OnPostPanelInitialize))]
    private static void Append(EscMainPannel __instance)
    {
        var menu = __instance;
        var impl = menu.m_Impl;
        if (Menu == menu) return;
        int index = impl.m_AllBtns.Length;
        var parent = menu.BindingBtn.transform.parent;
        var tab = Object.Instantiate(menu.BindingBtn, parent);
        tab.CleanOnSubmitCallback();
        bool switching = false;
        void Select()
        {
            if (switching || impl.m_CurrentSelectedPanel == index) return;
            switching = true;
            try { impl.GotoPanel(index); }
            finally { switching = false; }
        }
        tab.SetOnSubmitCallback((Action)Select);
        tab.add_OnToggleOn((UnityAction)Select);
        tab.name = "Coop-Tab";
        tab.transform.SetSiblingIndex(menu.BindingBtn.transform.GetSiblingIndex() + 1);
        // 原版标签的标题和选中图在独立图层，克隆按钮后要重新绑定视觉事件。
        var texts = parent.parent.Find("TabTexts");
        var title = Object.Instantiate(texts.Find("BindingTitle").GetComponent<TextMeshProUGUI>(), texts);
        title.name = "Coop-TitleText";
        title.rectTransform.anchoredPosition += TabOffset;
        foreach (var c in title.GetComponents<Behaviour>())
            if (c.GetIl2CppType().Name.StartsWith("MultiLanguage")) c.enabled = false;
        title.text = "联机";
        title.raycastTarget = false;
        var next = parent.parent.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "TopPageInput");
        var tabs = parent.GetComponent<RectTransform>();
        tabs.sizeDelta += TabOffset;
        tabs.anchoredPosition += TabOffset / 2;
        next.GetComponent<HorizontalLayoutGroup>().spacing += TabOffset.x;
        var active = Object.Instantiate(texts.GetComponentsInChildren<Image>(true)
            .First(x => x.sprite != null && x.sprite.name == "NoteBook_Tab_Profile"), texts);
        active.rectTransform.anchoredPosition += TabOffset;
        active.transform.SetSiblingIndex(title.transform.GetSiblingIndex());
        active.raycastTarget = false;
        active.enabled = false;
        tab.m_OnToggleUpdateVisual = new();
        tab.m_OnToggleUpdateVisualReversed = new();
        tab.m_OnToggleOnVisual = new();
        tab.m_OnToggleOffVisual = new();
        tab.add_OnToggleUpdateVisual((UnityAction<bool>)(value => active.enabled = value));

        // 使用原版缓冲面板模板。仅副本跳过设置项的初始化、读取和写回。
        var holder = new GameObject("Coop-Template");
        holder.SetActive(false);
        holder.transform.SetParent(menu.transform, false);
        var panel = Object.Instantiate(menu.ConfigPannel, holder.transform);
        panel.name = "EscMenu_Coop";
        for (int i = 0; i < panel.transform.childCount; i++)
            panel.transform.GetChild(i).gameObject.SetActive(false);
        impl.m_EnumMapping.Add(Room, index);
        impl.m_AllBtns = impl.m_AllBtns.Append(tab).ToArray();
        impl.m_AllSubPanels = impl.m_AllSubPanels.Append(panel.gameObject).ToArray();
        roomTab = tab;
        Menu = menu;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(EscConfigPannel), nameof(EscConfigPannel.OnPanelInitialize))]
    private static bool Initialize(EscConfigPannel __instance) => __instance.name != RoomInstance;

    [HarmonyPrefix, HarmonyPatch(typeof(EscConfigPannel), nameof(EscConfigPannel.OnPanelOpen))]
    private static bool Open(EscConfigPannel __instance)
    {
        if (__instance.name != RoomInstance) return true;
        foreach (var button in Menu.m_Impl.m_AllBtns)
            button.UpdateToggleStatusSilent(button == roomTab);
        RoomMenu.EnterTab(__instance);
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(EscConfigPannel), nameof(EscConfigPannel.OnPanelClose))]
    private static bool Close(EscConfigPannel __instance)
    {
        if (__instance.name != RoomInstance) return true;
        roomTab.UpdateToggleStatusSilent(false);
        RoomMenu.ExitTab(__instance);
        return false;
    }
}
