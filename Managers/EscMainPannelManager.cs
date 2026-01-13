using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;
using DEYU.AdpUISystem.LogicalCollection; // UIButtonToggle
using DEYU.AdpUISystem.PanelCollection;   // UISubPanel<T>
using Common.UI.EscapeUtility;            // EscMainPannel
using HarmonyLib;
using Il2CppInterop.Runtime;
using SgrYuki.Utils;
namespace MetaMystia;


// 文件：ModEscTab_Clone.cs
[HarmonyPatch(typeof(EscMainPannel))]
[AutoLog]
public static partial class EscMainPannel_OnPostPanelInitialize_Patch
{
    [HarmonyPatch(nameof(EscMainPannel.OnPostPanelInitialize))]
    [HarmonyPostfix]
    public static void OnPostPanelInitialize_Postfix(EscMainPannel __instance)
    {
        try
        {
            Log.LogWarning("OnPostPanelInitialize_Postfix called");
            // ModTabInjector.EnsureInjected2(__instance);
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogError("[Mod] Inject Mod tab failed: " + ex);
        }
    }

    [HarmonyPatch(nameof(EscMainPannel.GetData), MethodType.Getter)]
    [HarmonyPostfix]
    public static void GetData_Postfix(EscMainPannel __instance, 
        Il2CppSystem.Collections.Generic.IEnumerable<Il2CppSystem.ValueTuple<
            EscMainPannel.GoToSpecificType, UIButtonToggle, UISubPanel<EscMainPannel>>> __result)
    {
        Log.LogWarning("GetData_Postfix called");
        // var action = (Il2CppSystem.ValueTuple<EscMainPannel.GoToSpecificType, UIButtonToggle, UISubPanel<EscMainPannel>> a) => Log.Warning(a.ToString());
        // var il2action = action.ToIl2cppAction();
        // __result.ForEachEnumerable(il2action);
        // Log.LogWarning(__result.GetType().ToString());
        // ShigureYuki.DiagnosticUtils.LogAllProperties(__result);
    }
}

public class EscModPanel : UISubPanel<EscMainPannel>
{
    public UIButtonToggle TestButton = new();

    public override void OnPanelOpen()
    {
        base.OnPanelOpen();
    }

    public override void OnPanelClose()
    {
        base.OnPanelClose();
    }

    public override void OnPanelInitialize()
    {
        base.OnPanelInitialize();
    }

    public override void OnPanelDestroyed()
    {
        base.OnPanelDestroyed();
    }

}


static class ModTabInjector
{
    private const string ModBtnName = "ModBtn_ByMod";
    private const string ModPanelName = "ModPanel_ByMod";
    private static bool injectedOnce = false;

    public static void EnsureInjected(EscMainPannel inst)
    {
        if (injectedOnce) return;

        if (inst == null)
        {
            Debug.LogWarning("[Mod] EscMainPannel instance null");
            return;
        }

        try
        {
            Debug.Log("[Mod] EnsureInjected start.");

            // 1. 尝试使用已知字段
            Transform btnParent = inst.ConfigBtn?.transform?.parent;
            Transform panelParent = inst.ConfigPannel?.transform?.parent;

            UIButtonToggle configBtnCandidate = inst.ConfigBtn;
            GameObject configPanelCandidateGo = inst.ConfigPannel?.gameObject;

            // 2. fallback 查找
            if (btnParent == null || panelParent == null)
            {
                Debug.Log("[Mod] Fields null — doing fallback search in EscMainPannel children.");
                var toggles = inst.GetComponentsInChildren<UIButtonToggle>(true);
                Debug.Log($"[Mod] Found {toggles.Length} UIButtonToggle(s) under EscMainPannel.");

                // 匹配按钮文本
                foreach (var t in toggles)
                {
                    string txt = null;
                    var tmp = t.GetComponentInChildren<TMP_Text>(true);
                    if (tmp != null) txt = tmp.text;
                    else
                    {
                        var ut = t.GetComponentInChildren<UnityEngine.UI.Text>(true);
                        if (ut != null) txt = ut.text;
                    }

                    if (!string.IsNullOrEmpty(txt))
                    {
                        txt = txt.Trim();
                        if (txt.IndexOf("设置", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("Config", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("音量", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("选项", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            configBtnCandidate = t;
                            btnParent = t.transform.parent;
                            Debug.Log($"[Mod] Matched button text '{txt}' as config button.");
                            break;
                        }
                    }
                }

                if (btnParent == null && toggles.Length > 0)
                {
                    configBtnCandidate = toggles[0];
                    btnParent = toggles[0].transform.parent;
                    Debug.Log($"[Mod] No name match; fallback to first toggle as button template: '{toggles[0].name}'.");
                }

                // 查找 panel 根节点（包含关键词文本）
                Transform foundPanelRoot = null;
                var rects = inst.GetComponentsInChildren<RectTransform>(true);
                foreach (var r in rects)
                {
                    var textChild = r.GetComponentInChildren<TMP_Text>(true);
                    if (textChild != null)
                    {
                        var s = (textChild.text ?? "").Trim();
                        if (s.IndexOf("音效", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("音乐", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("校准", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("Calibration", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("Volume", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("设置", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            foundPanelRoot = r.transform;
                            Debug.Log($"[Mod] Found potential panel root by text '{s}' at '{GetTransformPath(r.transform)}'.");
                            break;
                        }
                    }
                }

                if (foundPanelRoot != null)
                {
                    panelParent = foundPanelRoot.parent;
                    configPanelCandidateGo = foundPanelRoot.gameObject;
                }
                else
                {
                    foreach (var r in rects)
                    {
                        if (r == inst.transform) continue;
                        if (r.GetComponent<CanvasGroup>() != null || r.childCount >= 2)
                        {
                            panelParent = r.parent;
                            configPanelCandidateGo = r.gameObject;
                            Debug.Log($"[Mod] Fallback panel candidate: {GetTransformPath(r.transform)}");
                            break;
                        }
                    }
                }
            }

            // 检查
            if (btnParent == null || panelParent == null)
            {
                Debug.LogWarning("[Mod] Still can't find button/panel parents — abort mod tab injection.");
                Debug.LogWarning($"[Mod] btnParent={(btnParent == null ? "NULL" : GetTransformPath(btnParent))}, panelParent={(panelParent == null ? "NULL" : GetTransformPath(panelParent))}");
                return;
            }

            if (btnParent.Find(ModBtnName) != null || panelParent.Find(ModPanelName) != null)
            {
                Debug.Log("[Mod] Mod tab already exists, skipping injection.");
                injectedOnce = true;
                return;
            }

            // 模板准备
            var srcBtnGo = configBtnCandidate != null ? configBtnCandidate.gameObject : inst.ConfigBtn?.gameObject;
            if (srcBtnGo == null)
            {
                Debug.LogWarning("[Mod] No button template available even after fallback.");
                return;
            }

            var srcPanelGo = configPanelCandidateGo ?? inst.ConfigPannel?.gameObject;
            if (srcPanelGo == null)
            {
                Debug.LogWarning("[Mod] No panel template available even after fallback.");
                return;
            }

            // 克隆按钮并把 RectTransform/scale/锚点复制过去，避免错位
            var modBtnGo = GameObject.Instantiate(srcBtnGo, btnParent, false);
            modBtnGo.name = ModBtnName;
            CopyRectTransform(srcBtnGo.transform as RectTransform, modBtnGo.transform as RectTransform);
            NormalizeTransform(modBtnGo.transform);

            // 设置文本
            var tmpText = modBtnGo.GetComponentInChildren<TMP_Text>(true);
            if (tmpText != null) tmpText.text = "Mod";
            else
            {
                var ut = modBtnGo.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (ut != null) ut.text = "Mod";
            }

            // 克隆面板并隐藏，复制 RectTransform
            var modPanelGo = GameObject.Instantiate(srcPanelGo, panelParent, false);
            modPanelGo.name = ModPanelName;
            CopyRectTransform(srcPanelGo.transform as RectTransform, modPanelGo.transform as RectTransform);
            NormalizeTransform(modPanelGo.transform);
            modPanelGo.SetActive(false);

            // 找 content 容器（放我们要的控件）
            Transform content = FindContentContainer(modPanelGo.transform);
            if (content == null)
            {
                var cgo = new GameObject("ModContent", Il2CppType.Of<RectTransform>());
                cgo.transform.SetParent(modPanelGo.transform, false);
                var rt = cgo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0, 1);
                content = cgo.transform;
            }
            else
            {
                for (int i = content.childCount - 1; i >= 0; --i)
                    UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            }

            // 获取/创建用于垂直布局的容器（可能是 content 本身，或是新建的子容器）
            var (containerGo, layout) = GetOrCreateVerticalLayoutContainer(content);
            if (containerGo == null)
            {
                Debug.LogError("[Mod] Failed to create/find container for mod content.");
                return;
            }

            // 我们需要把实际内容创建在 containerGo 下（若 layout 在子容器中）
            Transform itemsParent = containerGo != null ? containerGo.transform : content;

            if (layout == null)
            {
                Debug.LogWarning("[Mod] VerticalLayoutGroup unavailable — will use manual layout after creation.");
            }
            else
            {
                var ctRt = containerGo.GetComponent<RectTransform>();
                if (ctRt != null)
                {
                    ctRt.anchorMin = new Vector2(0f, 1f);
                    ctRt.anchorMax = new Vector2(1f, 1f);
                    ctRt.pivot = new Vector2(0f, 1f);
                    ctRt.anchoredPosition = Vector2.zero;
                    ctRt.sizeDelta = Vector2.zero;
                }
            }

            // content 自适应
            var fitter = content.gameObject.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
            if (fitter != null)
            {
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            // 创建输入框和按钮，注意 parent 用 itemsParent
            var inputField = CloneExistingInputField(srcPanelGo, itemsParent) ?? CreateBasicTMPInput(itemsParent, "ModInput");
            Button sampleButton = srcPanelGo.GetComponentInChildren<Button>(true);
            if (sampleButton != null)
            {
                CreateButtonFromTemplate(itemsParent, sampleButton.gameObject, "Mod Btn A", new Action(() => OnModButtonClicked("A", inputField)));
                CreateButtonFromTemplate(itemsParent, sampleButton.gameObject, "Mod Btn B", new Action(() => OnModButtonClicked("B", inputField)));
                CreateButtonFromTemplate(itemsParent, sampleButton.gameObject, "Mod Btn C", new Action(() => OnModButtonClicked("C", inputField)));
            }
            else
            {
                CreateBasicButton(itemsParent, "Mod Btn A", new Action(() => OnModButtonClicked("A", inputField)));
                CreateBasicButton(itemsParent, "Mod Btn B", new Action(() => OnModButtonClicked("B", inputField)));
                CreateBasicButton(itemsParent, "Mod Btn C", new Action(() => OnModButtonClicked("C", inputField)));
            }

            // 绑定点击（先尝试原生绑定/反射绑定，失败则创建 overlay 按钮）
            bool hooked = TryBindClickToObject(modBtnGo, () =>
            {
                // 高亮视觉
                ManualSelectTabVisual(modBtnGo);
                // 显示面板（隐藏同级其它面板）
                ShowOnlyPanel(modPanelGo, panelParent);
            });
            if (!hooked)
            {
                Debug.LogWarning("[Mod] Binding click failed; overlay fallback may have been attempted.");
            }

            Debug.Log("[Mod] Mod tab injected successfully (fallback path).");
            injectedOnce = true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Mod] EnsureInjected exception: {ex}");
            // 不设置 injectedOnce = true 以便下次重试
        }
    }

    public static void EnsureInjected2(EscMainPannel inst)
    {
        if (injectedOnce) return;

        if (inst == null)
        {
            Debug.LogWarning("[Mod] EscMainPannel instance null");
            return;
        }

        try
        {
            Debug.Log("[Mod] EnsureInjected start.");

            // 1. 尝试使用已知字段
            Transform btnParent = inst.ConfigBtn?.transform?.parent;
            Transform panelParent = inst.ConfigPannel?.transform?.parent;

            var panelObj = new GameObject(ModPanelName);
            var newPanel = panelObj.AddComponent<EscModPanel>();
            panelObj.transform.SetParent(inst.gameObject.transform, false);

            // UIButtonToggle configBtnCandidate = inst.ConfigBtn;
            UIButtonToggle configBtnCandidate = newPanel.TestButton;
            // GameObject configPanelCandidateGo = inst.ConfigPannel?.gameObject;
            GameObject configPanelCandidateGo = newPanel.gameObject;

            // 2. fallback 查找
            if (btnParent == null || panelParent == null)
            {
                Debug.Log("[Mod] Fields null — doing fallback search in EscMainPannel children.");
                var toggles = inst.GetComponentsInChildren<UIButtonToggle>(true);
                Debug.Log($"[Mod] Found {toggles.Length} UIButtonToggle(s) under EscMainPannel.");

                // 匹配按钮文本
                foreach (var t in toggles)
                {
                    string txt = null;
                    var tmp = t.GetComponentInChildren<TMP_Text>(true);
                    if (tmp != null) txt = tmp.text;
                    else
                    {
                        var ut = t.GetComponentInChildren<UnityEngine.UI.Text>(true);
                        if (ut != null) txt = ut.text;
                    }

                    if (!string.IsNullOrEmpty(txt))
                    {
                        txt = txt.Trim();
                        if (txt.IndexOf("设置", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("Config", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("音量", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("选项", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            configBtnCandidate = t;
                            btnParent = t.transform.parent;
                            Debug.Log($"[Mod] Matched button text '{txt}' as config button.");
                            break;
                        }
                    }
                }

                if (btnParent == null && toggles.Length > 0)
                {
                    configBtnCandidate = toggles[0];
                    btnParent = toggles[0].transform.parent;
                    Debug.Log($"[Mod] No name match; fallback to first toggle as button template: '{toggles[0].name}'.");
                }

                // 查找 panel 根节点（包含关键词文本）
                Transform foundPanelRoot = null;
                var rects = inst.GetComponentsInChildren<RectTransform>(true);
                foreach (var r in rects)
                {
                    var textChild = r.GetComponentInChildren<TMP_Text>(true);
                    if (textChild != null)
                    {
                        var s = (textChild.text ?? "").Trim();
                        if (s.IndexOf("音效", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("音乐", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("校准", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("Calibration", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("Volume", StringComparison.OrdinalIgnoreCase) >= 0
                            || s.IndexOf("设置", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            foundPanelRoot = r.transform;
                            Debug.Log($"[Mod] Found potential panel root by text '{s}' at '{GetTransformPath(r.transform)}'.");
                            break;
                        }
                    }
                }

                if (foundPanelRoot != null)
                {
                    panelParent = foundPanelRoot.parent;
                    configPanelCandidateGo = foundPanelRoot.gameObject;
                }
                else
                {
                    foreach (var r in rects)
                    {
                        if (r == inst.transform) continue;
                        if (r.GetComponent<CanvasGroup>() != null || r.childCount >= 2)
                        {
                            panelParent = r.parent;
                            configPanelCandidateGo = r.gameObject;
                            Debug.Log($"[Mod] Fallback panel candidate: {GetTransformPath(r.transform)}");
                            break;
                        }
                    }
                }
            }

            // 检查
            if (btnParent == null || panelParent == null)
            {
                Debug.LogWarning("[Mod] Still can't find button/panel parents — abort mod tab injection.");
                Debug.LogWarning($"[Mod] btnParent={(btnParent == null ? "NULL" : GetTransformPath(btnParent))}, panelParent={(panelParent == null ? "NULL" : GetTransformPath(panelParent))}");
                return;
            }

            if (btnParent.Find(ModBtnName) != null || panelParent.Find(ModPanelName) != null)
            {
                Debug.Log("[Mod] Mod tab already exists, skipping injection.");
                injectedOnce = true;
                return;
            }

            // 模板准备
            var srcBtnGo = configBtnCandidate != null ? configBtnCandidate.gameObject : inst.ConfigBtn?.gameObject;
            if (srcBtnGo == null)
            {
                Debug.LogWarning("[Mod] No button template available even after fallback.");
                return;
            }

            var srcPanelGo = configPanelCandidateGo ?? inst.ConfigPannel?.gameObject;
            if (srcPanelGo == null)
            {
                Debug.LogWarning("[Mod] No panel template available even after fallback.");
                return;
            }

            // 克隆按钮并把 RectTransform/scale/锚点复制过去，避免错位
            var modBtnGo = GameObject.Instantiate(srcBtnGo, btnParent, false);
            modBtnGo.name = ModBtnName;
            CopyRectTransform(srcBtnGo.transform as RectTransform, modBtnGo.transform as RectTransform);
            NormalizeTransform(modBtnGo.transform);

            // 设置文本
            var tmpText = modBtnGo.GetComponentInChildren<TMP_Text>(true);
            if (tmpText != null) tmpText.text = "Mod";
            else
            {
                var ut = modBtnGo.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (ut != null) ut.text = "Mod";
            }

            // 克隆面板并隐藏，复制 RectTransform
            var modPanelGo = GameObject.Instantiate(srcPanelGo, panelParent, false);
            modPanelGo.name = ModPanelName;
            CopyRectTransform(srcPanelGo.transform as RectTransform, modPanelGo.transform as RectTransform);
            NormalizeTransform(modPanelGo.transform);
            modPanelGo.SetActive(false);

            // 找 content 容器（放我们要的控件）
            Transform content = FindContentContainer(modPanelGo.transform);
            if (content == null)
            {
                var cgo = new GameObject("ModContent", Il2CppType.Of<RectTransform>());
                cgo.transform.SetParent(modPanelGo.transform, false);
                var rt = cgo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0, 1);
                content = cgo.transform;
            }
            else
            {
                for (int i = content.childCount - 1; i >= 0; --i)
                    UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            }

            // 获取/创建用于垂直布局的容器（可能是 content 本身，或是新建的子容器）
            var (containerGo, layout) = GetOrCreateVerticalLayoutContainer(content);
            if (containerGo == null)
            {
                Debug.LogError("[Mod] Failed to create/find container for mod content.");
                return;
            }

            // 我们需要把实际内容创建在 containerGo 下（若 layout 在子容器中）
            Transform itemsParent = containerGo != null ? containerGo.transform : content;

            if (layout == null)
            {
                Debug.LogWarning("[Mod] VerticalLayoutGroup unavailable — will use manual layout after creation.");
            }
            else
            {
                var ctRt = containerGo.GetComponent<RectTransform>();
                if (ctRt != null)
                {
                    ctRt.anchorMin = new Vector2(0f, 1f);
                    ctRt.anchorMax = new Vector2(1f, 1f);
                    ctRt.pivot = new Vector2(0f, 1f);
                    ctRt.anchoredPosition = Vector2.zero;
                    ctRt.sizeDelta = Vector2.zero;
                }
            }

            // content 自适应
            var fitter = content.gameObject.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
            if (fitter != null)
            {
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            // 创建输入框和按钮，注意 parent 用 itemsParent
            var inputField = CloneExistingInputField(srcPanelGo, itemsParent) ?? CreateBasicTMPInput(itemsParent, "ModInput");
            Button sampleButton = srcPanelGo.GetComponentInChildren<Button>(true);
            if (sampleButton != null)
            {
                CreateButtonFromTemplate(itemsParent, sampleButton.gameObject, "Mod Btn A", new Action(() => OnModButtonClicked("A", inputField)));
                CreateButtonFromTemplate(itemsParent, sampleButton.gameObject, "Mod Btn B", new Action(() => OnModButtonClicked("B", inputField)));
                CreateButtonFromTemplate(itemsParent, sampleButton.gameObject, "Mod Btn C", new Action(() => OnModButtonClicked("C", inputField)));
            }
            else
            {
                CreateBasicButton(itemsParent, "Mod Btn A", new Action(() => OnModButtonClicked("A", inputField)));
                CreateBasicButton(itemsParent, "Mod Btn B", new Action(() => OnModButtonClicked("B", inputField)));
                CreateBasicButton(itemsParent, "Mod Btn C", new Action(() => OnModButtonClicked("C", inputField)));
            }

            // 绑定点击（先尝试原生绑定/反射绑定，失败则创建 overlay 按钮）
            bool hooked = TryBindClickToObject(modBtnGo, () =>
            {
                // 高亮视觉
                ManualSelectTabVisual(modBtnGo);
                // 显示面板（隐藏同级其它面板）
                ShowOnlyPanel(modPanelGo, panelParent);
            });
            if (!hooked)
            {
                Debug.LogWarning("[Mod] Binding click failed; overlay fallback may have been attempted.");
            }

            Debug.Log("[Mod] Mod tab injected successfully (fallback path).");
            injectedOnce = true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Mod] EnsureInjected exception: {ex}");
            // 不设置 injectedOnce = true 以便下次重试
        }
    }

    #region helpers

    private static void CopyRectTransform(RectTransform src, RectTransform dst)
    {
        if (src == null || dst == null) return;
        dst.anchorMin = src.anchorMin;
        dst.anchorMax = src.anchorMax;
        dst.pivot = src.pivot;
        dst.anchoredPosition = src.anchoredPosition;
        dst.sizeDelta = src.sizeDelta;
        dst.localScale = src.localScale;
    }

    private static void NormalizeTransform(Transform t)
    {
        if (t == null) return;
        t.localScale = Vector3.one;
    }

    private static (GameObject container, VerticalLayoutGroup layout) GetOrCreateVerticalLayoutContainer(Transform content)
    {
        if (content == null)
        {
            Debug.LogError("[Mod] content is null in GetOrCreateVerticalLayoutContainer");
            return (null, null);
        }

        var go = content.gameObject;
        var existingVertical = go.GetComponent<VerticalLayoutGroup>();
        if (existingVertical != null)
        {
            Debug.Log("[Mod] Found existing VerticalLayoutGroup on content.");
            return (go, existingVertical);
        }

        var anyLayout = go.GetComponent<LayoutGroup>();
        if (anyLayout != null)
        {
            Debug.Log($"[Mod] Found existing LayoutGroup on content: {anyLayout.GetType().FullName}. Will create child container instead.");

            var container = new GameObject("ModTabContainer", Il2CppType.Of<RectTransform>());
            var ct = container.transform;
            ct.SetParent(content, false);

            var rt = container.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 0f);
            container.transform.localScale = Vector3.one;

            var layout = container.AddComponent<VerticalLayoutGroup>();
            if (layout == null)
            {
                Debug.LogError("[Mod] AddComponent<VerticalLayoutGroup> returned null on child container. Falling back to manual layout.");
                return (container, null);
            }

            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 6f;

            var fitter = container.AddComponent<ContentSizeFitter>();
            if (fitter != null)
            {
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            }

            return (container, layout);
        }

        Debug.Log("[Mod] No existing LayoutGroup found on content. Will add VerticalLayoutGroup to content.");
        var newLayout = go.AddComponent<VerticalLayoutGroup>();
        if (newLayout == null)
        {
            Debug.LogError("[Mod] AddComponent<VerticalLayoutGroup> returned null on content. Falling back to manual layout.");
            return (go, null);
        }

        newLayout.childAlignment = TextAnchor.UpperLeft;
        newLayout.childControlWidth = true;
        newLayout.childControlHeight = true;
        newLayout.childForceExpandWidth = false;
        newLayout.childForceExpandHeight = false;
        newLayout.spacing = 6f;

        return (go, newLayout);
    }

    private static void ManualVerticalLayout(Transform container, float spacing = 6f)
    {
        if (container == null) return;
        float y = 0f;
        for (int i = 0; i < container.childCount; i++)
        {
            var child = container.GetChild(i);
            var rt = child as RectTransform ?? child.GetComponent<RectTransform>();
            if (rt == null) continue;

            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, -y);

            float h = rt.sizeDelta.y;
            if (h <= 0f) { h = 24f; rt.sizeDelta = new Vector2(rt.sizeDelta.x, h); }
            y += h + spacing;
        }
    }

    static Transform FindContentContainer(Transform panelRoot)
    {
        var tryNames = new[] { "Content", "Viewport", "Body", "Container", "PanelBody" };
        foreach (var n in tryNames)
        {
            var t = panelRoot.Find(n);
            if (t != null) return t;
        }

        var rects = panelRoot.GetComponentsInChildren<RectTransform>(true);
        foreach (var r in rects)
        {
            if (r != panelRoot) return r.transform;
        }
        return null;
    }

    static TMP_InputField CloneExistingInputField(GameObject srcPanel, Transform parent)
    {
        if (srcPanel == null) return null;
        var input = srcPanel.GetComponentInChildren<TMP_InputField>(true);
        if (input == null) return null;
        var go = GameObject.Instantiate(input.gameObject, parent, false);
        go.name = "Mod_ClonedInput";
        var cloned = go.GetComponent<TMP_InputField>();
        return cloned;
    }

    static TMP_InputField CreateBasicTMPInput(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600, 56);

        var img = go.AddComponent<Image>();
        img.raycastTarget = true;

        var input = go.AddComponent<TMP_InputField>();

        var textGO = new GameObject("Text");
        textGO.transform.SetParent(go.transform, false);
        var text = textGO.AddComponent<TextMeshProUGUI>();
        text.fontSize = 24;
        input.textComponent = text;

        var phGO = new GameObject("Placeholder");
        phGO.transform.SetParent(go.transform, false);
        var ph = phGO.AddComponent<TextMeshProUGUI>();
        ph.text = "输入…";
        ph.fontSize = 24;
        ph.color = new Color(1, 1, 1, 0.5f);
        input.placeholder = ph;

        return input;
    }

    static void CreateButtonFromTemplate(Transform parent, GameObject template, string label, UnityAction cb)
    {
        var go = GameObject.Instantiate(template, parent, false);
        go.name = label;
        // 复制 RectTransform 大小
        CopyRectTransform(template.transform as RectTransform, go.transform as RectTransform);

        var tmp = go.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) tmp.text = label;
        else
        {
            var ut = go.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (ut != null) ut.text = label;
        }

        var btn = go.GetComponentInChildren<Button>(true);
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(cb);
            return;
        }

        // 反射尝试绑定自定义 Toggle-like 的点击事件
        var comps = go.GetComponentsInChildren<Component>(true);
        foreach (var comp in comps)
        {
            var tname = comp.GetType().Name;
            if (tname.IndexOf("Toggle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                tname.IndexOf("Button", StringComparison.OrdinalIgnoreCase) >= 0 ||
                tname.IndexOf("UIButton", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var mi = comp.GetType().GetMethod("AddOnClickListener", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?? comp.GetType().GetMethod("AddListener", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?? comp.GetType().GetMethod("AddOnClick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (mi != null)
                {
                    try
                    {
                        // 尝试多种 delegate 类型（System.Action / UnityAction / Il2CppSystem.Action）
                        try { mi.Invoke(comp, new object[] { new Action(() => cb.Invoke()) }); return; } catch { }
                        try { mi.Invoke(comp, new object[] { new Action(() => cb.Invoke()) }); return; } catch { }
                        try
                        {
                            var ilAction = new Action(() => cb.Invoke()).ToIl2cppAction();
                            mi.Invoke(comp, new object[] { ilAction });
                            return;
                        }
                        catch { }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[Mod] Reflection invoke AddOnClickListener failed: {ex}");
                    }
                }
            }
        }

        // 最后回退：在合适位置创建 overlay button（避免与现有 Selectable 冲突）
        CreateOverlayButtonForObject(go, cb);
    }

    static void CreateBasicButton(Transform parent, string label, UnityAction cb)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(300, 48);

        var img = go.AddComponent<Image>();
        img.raycastTarget = true;

        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(cb);

        var txtGo = new GameObject("Text");
        txtGo.transform.SetParent(go.transform, false);
        var t = txtGo.AddComponent<TextMeshProUGUI>();
        t.text = label;
        t.fontSize = 24;
        t.alignment = TextAlignmentOptions.Left;
        var tr = t.rectTransform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(8, 0); tr.offsetMax = Vector2.zero;
    }

    static void ShowOnlyPanel(GameObject wantShow, Transform panelParent)
    {
        for (int i = 0; i < panelParent.childCount; i++)
        {
            var c = panelParent.GetChild(i).gameObject;
            c.SetActive(c == wantShow);
        }
    }

    static void OnModButtonClicked(string id, TMP_InputField input)
    {
        var text = input != null ? input.text : string.Empty;
        Debug.Log($"[Mod] Button {id} clicked. Input='{text}'");
    }

    // TryBind：优先原生/反射，全部失败则创建 overlay 子对象（透明 Image + Button）保证可点
    private static bool TryBindClickToObject(GameObject go, Action cb)
    {
        if (go == null) return false;

        // 1) Unity Button
        try
        {
            var btn = go.GetComponentInChildren<Button>(true);
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(new Action(cb));
                return true;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Mod] TryBind: Button check failed: {ex}");
        }

        // 2) Unity Toggle
        try
        {
            var tog = go.GetComponentInChildren<Toggle>(true);
            if (tog != null)
            {
                tog.onValueChanged.RemoveAllListeners();
                tog.onValueChanged.AddListener(new Action<bool>((isOn) => { if (isOn) cb(); }));
                return true;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Mod] TryBind: Toggle check failed: {ex}");
        }

        // 3) 反射查找自定义 AddOnClickListener / AddListener
        try
        {
            var comps = go.GetComponentsInChildren<Component>(true);
            foreach (var comp in comps)
            {
                var mi = comp.GetType().GetMethod("AddOnClickListener", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                         ?? comp.GetType().GetMethod("AddListener", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                         ?? comp.GetType().GetMethod("AddOnClick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (mi != null)
                {
                    // 尝试几种 delegate 类型
                    try
                    {
                        mi.Invoke(comp, new object[] { new Action(cb) });
                        return true;
                    }
                    catch { }
                    try
                    {
                        mi.Invoke(comp, new object[] { new Action(cb) });
                        return true;
                    }
                    catch { }
                    try
                    {
                        var a = DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(cb);
                        var ilAct = a;
                        mi.Invoke(comp, new object[] { ilAct });
                        return true;
                    }
                    catch { }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Mod] Reflection binding failed: {ex}");
        }

        // 4) 回退：创建 overlay button（避免与已有 Selectable 冲突）
        try
        {
            return CreateOverlayButtonForObject(go, new Action(cb));
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Mod] Overlay fallback failed: {ex}");
            return false;
        }
    }

    // 在目标对象上创建一个覆盖的透明子对象（Image + Button），用于接收点击
    private static bool CreateOverlayButtonForObject(GameObject target, UnityAction cb)
    {
        if (target == null) return false;

        // 如果 target 及其子对象已有一个可用 Button/Toggle 被识别，上层应该已经绑定了
        // 我们在 target 下创建 overlay，避免与原有 Selectable 冲突
        var overlay = new GameObject("ModBtnOverlay", Il2CppType.Of<RectTransform>());
        overlay.transform.SetParent(target.transform, false);
        overlay.transform.SetAsLastSibling(); // 放到最上层以接收点击

        var ort = overlay.GetComponent<RectTransform>();
        // 覆盖整个 target
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.pivot = new Vector2(0.5f, 0.5f);
        ort.anchoredPosition = Vector2.zero;
        ort.sizeDelta = Vector2.zero;
        overlay.transform.localScale = Vector3.one;

        // 透明 Image（用于接收射线）
        var img = overlay.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f); // fully transparent
        img.raycastTarget = true;

        var btn = overlay.AddComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(cb);

        return true;
    }

    // 高亮选中视觉：把 sibling 的 Image 色调/alpha 改成非选中状态
    private static void ManualSelectTabVisual(GameObject clicked)
    {
        if (clicked == null || clicked.transform.parent == null) return;
        var parent = clicked.transform.parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i).gameObject;
            var img = child.GetComponent<Image>();
            if (img != null)
            {
                if (child == clicked) img.color = Color.white;
                else img.color = new Color(1f, 1f, 1f, 0.6f);
            }
        }
    }

    private static void DumpInstanceFields(object instance)
    {
        if (instance == null)
        {
            Debug.Log("[Mod] DumpInstanceFields: instance is null.");
            return;
        }

        var t = instance.GetType();
        Debug.Log($"[Mod] Dumping fields for type {t.FullName}");

        var fields = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        foreach (var f in fields)
        {
            try
            {
                var val = f.GetValue(instance);
                string valDesc = val == null ? "NULL" : $"{val.GetType().FullName} (ToString: {val.ToString()})";
                Debug.Log($"[Field] {f.Name} = {valDesc}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Mod] Error reading field {f.Name}: {ex}");
            }
        }
    }

    private static string GetTransformPath(Transform t)
    {
        if (t == null) return "<null>";
        var path = t.name;
        var cur = t;
        while (cur.parent != null)
        {
            cur = cur.parent;
            path = cur.name + "/" + path;
        }
        return path;
    }

    #endregion
}
