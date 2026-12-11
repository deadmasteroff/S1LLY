// s1lly v1.5.7 - Visual.cs: visual mod effects, self-contained FPS / PC Overlay / Crosshair
using UnityEngine;

namespace S1LLYMenu
{
    // ------------------------------------------------------------------
    // Visual.cs - all Visual mods live here. 8 Visual mods, ALL wired:
    //   FOV Boost     - camera FOV 100 (default 60)
    //   Full Bright   - ambient light white, intensity 2
    //   Night Vision  - ambient light green, intensity 1.5
    //   Rainbow Hands - hand colour cycles through the rainbow
    //   FPS Display   - small white "FPS: 72" TextMesh on the camera
    //   PC Overlay    - TextMesh HUD: s1lly, FPS, mods ON, position
    //   Crosshair     - white + in the centre of your view
    //   Hide HUD      - hides the PC Overlay (not the FPS counter)
    // Add a new Visual mod: add it in Mods.cs, then add an
    // if (IsEnabled("Name")) block below. It runs every frame.
    // No OnGUI anywhere - PC Overlay / Crosshair use TextMesh on the
    // camera, like the FPS counter, so they cannot eat Enter / clicks.
    // ------------------------------------------------------------------
    public partial class Plugin
    {
        // Visual state lives HERE in Visual.cs now - NOT in Plugin.cs.
        // That was the bug: if you replaced Visual.cs but not Plugin.cs,
        // Visual.cs used fields Plugin.cs didn't have, and you got
        // "The name 'fpsCounterObject' does not exist in the current
        // context". Now Visual.cs is self-contained. Plugin.cs just
        // calls CleanupVisuals() in OnDisable() - it never touches
        // these field names directly.
        private GameObject fpsCounterObject;
        private TextMesh fpsText;
        private float fpsTimer;
        private int fpsFrames;
        private GameObject pcOverlayObject;
        private TextMesh pcOverlayText;
        private float pcFpsTimer;
        private int pcFpsFrames;
        private GameObject crosshairObject;
        private TextMesh crosshairText;

        private void CleanupVisuals()
        {
            if (fpsCounterObject != null) { Destroy(fpsCounterObject); fpsCounterObject = null; fpsText = null; }
            if (pcOverlayObject != null) { Destroy(pcOverlayObject); pcOverlayObject = null; pcOverlayText = null; }
            if (crosshairObject != null) { Destroy(crosshairObject); crosshairObject = null; crosshairText = null; }
        }

        private void ApplyVisualMods()
        {
            // FOV Boost
            if (Camera.main != null)
                Camera.main.fieldOfView = IsEnabled("FOV Boost") ? 100f : defaultFOV;

            // Full Bright vs Night Vision vs Dark Mode.
            // Dark Mode wins if it is on - it is the opposite of Full Bright.
            if (IsEnabled("Dark Mode"))
            {
                RenderSettings.ambientIntensity = 0.2f;
                RenderSettings.ambientLight = Color.black;
            }
            else if (IsEnabled("Full Bright"))
            {
                RenderSettings.ambientIntensity = 2f;
                RenderSettings.ambientLight = Color.white;
            }
            else if (IsEnabled("Night Vision"))
            {
                RenderSettings.ambientIntensity = 1.5f;
                RenderSettings.ambientLight = new Color(0.3f, 1f, 0.3f);
            }
            else
            {
                RenderSettings.ambientIntensity = 1f;
                RenderSettings.ambientLight = Color.white;
            }

            // Rainbow Hands: cycle hand colour
            if (IsEnabled("Rainbow Hands") && GorillaTagger.Instance != null)
            {
                Color c = Color.HSVToRGB((Time.time * 0.2f) % 1f, 1f, 1f);
                SetHandColor(GorillaTagger.Instance.leftHandTransform, c);
                SetHandColor(GorillaTagger.Instance.rightHandTransform, c);
            }

            // Big / Small / Invisible Hands - use the hand Transforms
            // directly, no Player fields, so they always work.
            if (GorillaTagger.Instance != null)
            {
                ApplyHandSize(GorillaTagger.Instance.leftHandTransform);
                ApplyHandSize(GorillaTagger.Instance.rightHandTransform);
                ApplyHandVisible(GorillaTagger.Instance.leftHandTransform);
                ApplyHandVisible(GorillaTagger.Instance.rightHandTransform);
            }

            UpdateFPSCounter();
            UpdatePCOverlayAndCrosshair();
        }

        private static Font GetMenuFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }

        private static void SetupTextMesh(TextMesh text, Font font)
        {
            if (text == null || font == null)
                return;
            text.font = font;
            MeshRenderer mr = text.GetComponent<MeshRenderer>();
            if (mr != null && font.material != null)
                mr.material = font.material;
        }

        private void UpdateFPSCounter()
        {
            if (!IsEnabled("FPS Display"))
            {
                if (fpsCounterObject != null)
                {
                    Destroy(fpsCounterObject);
                    fpsCounterObject = null;
                    fpsText = null;
                }
                fpsTimer = 0f;
                fpsFrames = 0;
                return;
            }
            if (Camera.main == null)
                return;
            if (fpsCounterObject == null)
            {
                fpsCounterObject = new GameObject("s1lly FPS");
                fpsCounterObject.transform.SetParent(Camera.main.transform, false);
                fpsCounterObject.transform.localPosition = new Vector3(-0.35f, 0.25f, 0.6f);
                fpsCounterObject.transform.localRotation = Quaternion.identity;
                fpsText = fpsCounterObject.AddComponent<TextMesh>();
                SetupTextMesh(fpsText, GetMenuFont());
                fpsText.text = "FPS: --";
                fpsText.anchor = TextAnchor.MiddleLeft;
                fpsText.fontSize = 42;
                fpsText.characterSize = 0.0025f;
                fpsText.color = Color.white;
                fpsTimer = 0f;
                fpsFrames = 0;
            }
            fpsFrames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.5f && fpsText != null)
            {
                int fps = Mathf.RoundToInt(fpsFrames / fpsTimer);
                fpsText.text = "FPS: " + fps;
                fpsTimer = 0f;
                fpsFrames = 0;
            }
        }

        private void UpdatePCOverlayAndCrosshair()
        {
            // Crosshair: white + in the centre, 0.6 m in front of camera
            if (IsEnabled("Crosshair"))
            {
                if (Camera.main == null)
                    return;
                if (crosshairObject == null)
                {
                    crosshairObject = new GameObject("s1lly Crosshair");
                    crosshairObject.transform.SetParent(Camera.main.transform, false);
                    crosshairObject.transform.localPosition = new Vector3(0f, 0f, 0.6f);
                    crosshairObject.transform.localRotation = Quaternion.identity;
                    crosshairText = crosshairObject.AddComponent<TextMesh>();
                    SetupTextMesh(crosshairText, GetMenuFont());
                    crosshairText.text = "+";
                    crosshairText.anchor = TextAnchor.MiddleCenter;
                    crosshairText.fontSize = 72;
                    crosshairText.characterSize = 0.003f;
                    crosshairText.color = Color.white;
                }
            }
            else if (crosshairObject != null)
            {
                Destroy(crosshairObject);
                crosshairObject = null;
                crosshairText = null;
            }

            // PC Overlay HUD - its OWN timer, not the FPS counter's
            if (!IsEnabled("PC Overlay") || IsEnabled("Hide HUD"))
            {
                if (pcOverlayObject != null)
                {
                    Destroy(pcOverlayObject);
                    pcOverlayObject = null;
                    pcOverlayText = null;
                }
                return;
            }
            if (Camera.main == null)
                return;
            if (pcOverlayObject == null)
            {
                pcOverlayObject = new GameObject("s1lly PC Overlay");
                pcOverlayObject.transform.SetParent(Camera.main.transform, false);
                pcOverlayObject.transform.localPosition = new Vector3(-0.35f, 0.12f, 0.6f);
                pcOverlayObject.transform.localRotation = Quaternion.identity;
                pcOverlayText = pcOverlayObject.AddComponent<TextMesh>();
                SetupTextMesh(pcOverlayText, GetMenuFont());
                pcOverlayText.text = "s1lly";
                pcOverlayText.anchor = TextAnchor.MiddleLeft;
                pcOverlayText.fontSize = 36;
                pcOverlayText.characterSize = 0.0025f;
                pcOverlayText.color = Color.white;
                pcFpsTimer = 0f;
                pcFpsFrames = 0;
            }
            pcFpsFrames++;
            pcFpsTimer += Time.unscaledDeltaTime;
            if (pcFpsTimer >= 0.5f && pcOverlayText != null)
            {
                int fps = Mathf.RoundToInt(pcFpsFrames / pcFpsTimer);
                Vector3 p = Camera.main.transform.position;
                pcOverlayText.text =
                    "s1lly - " + mods.Count + " MODS - " + EnabledCount + " ON\n" +
                    "FPS: " + fps + "\n" +
                    "Pos: " + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0");
                pcFpsTimer = 0f;
                pcFpsFrames = 0;
            }
        }

        private void ApplyHandSize(Transform hand)
        {
            if (hand == null) return;
            if (IsEnabled("Big Hands")) hand.localScale = Vector3.one * 2f;
            else if (IsEnabled("Small Hands")) hand.localScale = Vector3.one * 0.5f;
            else hand.localScale = Vector3.one;
        }

        private void ApplyHandVisible(Transform hand)
        {
            if (hand == null) return;
            bool invisible = IsEnabled("Invisible Hands");
            foreach (Renderer r in hand.GetComponentsInChildren<Renderer>())
                r.enabled = !invisible;
        }

        private static void SetHandColor(Transform hand, Color color)
        {
            if (hand == null)
                return;
            Renderer r = hand.GetComponentInChildren<Renderer>();
            if (r != null && r.material != null)
                r.material.color = color;
        }
    }
}
