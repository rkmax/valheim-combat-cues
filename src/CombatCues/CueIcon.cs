using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace CombatCues;

/// <summary>
/// The cue above the player's head: a shield (parry) or a curved arrow (roll) on a dark disc, dim while
/// warning, then a short pulse to full size and opacity when it is time to press. Lives on the enemy HUD
/// canvas and is placed in EnemyHud.LateUpdate, after the camera has moved.
/// </summary>
[HarmonyPatch(typeof(EnemyHud), "LateUpdate")]
internal static class CueIcon
{
    private const int TextureSize = 96;
    private const float HeadLift = 0.45f;   // Metres above the top of the player.
    private const float WarnAlpha = 0.5f;
    private const float PulseScale = 1.2f;
    private const float BackingAlpha = 0.45f;

    private static RectTransform _rect;
    private static Image _backing, _icon, _notch;
    private static Sprite _shield, _arrow;

    private static void Postfix(EnemyHud __instance)
    {
        Player p = Player.m_localPlayer;
        Camera cam = Utils.GetMainCamera();
        if (Cue.Phase == CuePhase.None || p == null || cam == null || Hud.IsUserHidden() || !Ensure(__instance))
        {
            Hide();
            return;
        }
        Vector3 screen = cam.WorldToScreenPointScaled(p.GetTopPoint() + Vector3.up * HeadLift);
        if (screen.z <= 0.5f) // Behind the camera, or first person.
        {
            Hide();
            return;
        }

        bool now = Cue.Phase == CuePhase.Now;
        float sincePulse = Time.time - Cue.FlashTime;
        bool pulsing = now && sincePulse < Plugin.PulseMs.Value / 1000f;
        float size = Plugin.IconSize.Value * (pulsing ? PulseScale : 1f);
        Color color = Cue.Action == CueAction.Parry ? Plugin.ParryColor.Value : Plugin.RollColor.Value;
        float alpha = now ? 1f : WarnAlpha;

        _rect.sizeDelta = new Vector2(size, size);
        _rect.position = new Vector3(screen.x, screen.y, 0f);
        _icon.sprite = Cue.Action == CueAction.Parry ? _shield : _arrow;
        _icon.color = new Color(color.r, color.g, color.b, alpha);
        _backing.color = new Color(0f, 0f, 0f, BackingAlpha * alpha);
        UpdateNotch(p, cam, alpha);
        if (!_rect.gameObject.activeSelf)
            _rect.gameObject.SetActive(true);
    }

    /// <summary>Turns the pointer toward the current threat, as seen from the camera; hidden when it has no usable direction.</summary>
    private static void UpdateNotch(Player p, Camera cam, float alpha)
    {
        bool show = false;
        if (Plugin.ShowDirection.Value && Cue.Current is Threat t && SourcePosition(t, out Vector3 from))
        {
            Vector3 d = from - p.transform.position, f = cam.transform.forward;
            float angle = Bearing.Degrees(d.x, d.z, f.x, f.z);
            if (!float.IsNaN(angle))
            {
                _notch.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle); // Clockwise from up.
                _notch.color = new Color(1f, 1f, 1f, alpha);
                show = true;
            }
        }
        if (_notch.enabled != show)
            _notch.enabled = show;
    }

    private static bool SourcePosition(Threat t, out Vector3 pos)
    {
        pos = default;
        if (t.Source is Projectile proj && proj != null)
            pos = proj.transform.position;
        else if (t.Attacker != null)
            pos = t.Attacker.transform.position;
        else
            return false;
        return true;
    }

    private static void Hide()
    {
        if (_rect != null && _rect.gameObject.activeSelf)
            _rect.gameObject.SetActive(false);
    }

    private static bool Ensure(EnemyHud hud)
    {
        if (_rect != null)
            return true;
        if (hud.m_hudRoot == null)
            return false;
        _shield = ToSprite(Icons.Shield(TextureSize), "CombatCues_Shield");
        _arrow = ToSprite(Icons.RollArrow(TextureSize), "CombatCues_Roll");

        var root = new GameObject("CombatCues_Cue", typeof(RectTransform));
        _rect = (RectTransform)root.transform;
        _rect.SetParent(hud.m_hudRoot.transform, false);
        _rect.SetAsLastSibling();
        _backing = AddImage(_rect, "Backing", ToSprite(Disc(TextureSize), "CombatCues_Disc"), 1.35f);
        _icon = AddImage(_rect, "Icon", _shield, 1f);
        _notch = AddImage(_rect, "Notch", ToSprite(Pointer(TextureSize), "CombatCues_Pointer"), 1.35f);
        root.SetActive(false);
        return true;
    }

    private static Image AddImage(RectTransform parent, string name, Sprite sprite, float scale)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f - scale * 0.5f, 0.5f - scale * 0.5f);
        rt.anchorMax = new Vector2(0.5f + scale * 0.5f, 0.5f + scale * 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Soft-edged white disc; tinted dark and translucent as the icon's backing.</summary>
    private static byte[] Disc(int size)
    {
        var px = new byte[size * size * 4];
        float c = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) / c;
                int i = (y * size + x) * 4;
                px[i] = px[i + 1] = px[i + 2] = 255;
                px[i + 3] = (byte)(255f * Mathf.Clamp01((1f - d) * 4f)); // Fades over the outer quarter.
            }
        return px;
    }

    /// <summary>White triangle on the top edge of the backing disc, tip up; the image is rotated to aim it.</summary>
    private static byte[] Pointer(int size)
    {
        var px = new byte[size * size * 4];
        float c = size * 0.5f, tip = 0.98f * c, bottom = 0.78f * c;
        const int N = 4; // Samples per pixel side, for smooth edges.
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hit = 0;
                for (int sy = 0; sy < N; sy++)
                    for (int sx = 0; sx < N; sx++)
                    {
                        float u = x + (sx + 0.5f) / N - c, v = y + (sy + 0.5f) / N - c;
                        if (v >= bottom && v <= tip && Mathf.Abs(u) <= tip - v)
                            hit++;
                    }
                int i = (y * size + x) * 4;
                px[i] = px[i + 1] = px[i + 2] = 255;
                px[i + 3] = (byte)(255 * hit / (N * N));
            }
        return px;
    }

    private static Sprite ToSprite(byte[] raw, string name)
    {
        var tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
        };
        var pixels = new Color32[TextureSize * TextureSize];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(raw[i * 4], raw[i * 4 + 1], raw[i * 4 + 2], raw[i * 4 + 3]);
        tex.SetPixels32(pixels);
        tex.Apply(true);
        return Sprite.Create(tex, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f));
    }
}
