using BepInEx.Unity.IL2CPP.Utils;
using MetaMystia;
using TMPro;
using UnityEngine;

namespace SgrYuki;

public static class FloatingTextHelper
{
    private static GameObject MakeFloatingText(Transform parent, string text)
    {
        var go = new GameObject("FloatingText");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, 1.6f, 0);

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        tmp.fontMaterial.EnableKeyword("OUTLINE_ON");      // 描边
        tmp.outlineColor = Color.black;
        tmp.outlineWidth = 0.075f;                         // 描边粗细，范围 0~1

        return go;
    }

    [OnMainThread]
    private static void ShowFloatingText(ref GameObject oldObject, MonoBehaviour mono, string text, float duration)
    {
        if (mono == null)
        {
            return;
        }
        if (oldObject != null)
        {
            Object.Destroy(oldObject);
        }
        oldObject = MakeFloatingText(mono.transform, text);
        mono.StartCoroutine(FadeAndDestroy(oldObject.GetComponent<TextMeshPro>(), duration));
    }

    [OnMainThread]
    private static void ShowFloatingText(PeerManager peer, string text, float duration)
    {
        ShowFloatingText(ref peer.FloatingText, peer.GetCharacterUnit(), text, duration);
    }

    [OnMainThread]
    public static void ShowFloatingTextSelf(string text, float duration)
    {
        ShowFloatingText(ref MystiaManager.FloatingText, MystiaManager.GetCharacterUnit(), text, duration);
    }

    private static System.Collections.IEnumerator FadeAndDestroy(TextMeshPro tmp, float duration)
    {
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            yield return null;
        }

        float fade = 0f;
        while (fade < 1f)
        {
            fade += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, fade / 1f);

            var c = tmp.color;
            c.a = alpha;
            tmp.color = c;

            yield return null;
        }

        if (tmp != null && tmp.gameObject != null)
        {
            Object.Destroy(tmp.gameObject);
        }
    }

    public static void ShowFloatingTextOnMainThread(PeerManager peer, string Message, float duration = 5f)
    {
        PluginManager.Instance.RunOnMainThread(() => ShowFloatingText(peer, Message, duration));
    }

    public static void ShowFloatingTextSelfOnMainThread(string Message, float duration = 5f)
    {
        PluginManager.Instance.RunOnMainThread(() => ShowFloatingTextSelf(Message, duration));
    }

    public static void RemoveFloatingTextOnMainThread(PeerManager peer)
    {
        PluginManager.Instance.RunOnMainThread(() => Object.Destroy(peer.FloatingText));
    }
}
