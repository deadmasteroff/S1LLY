// s1lly v1.5.7 - Gui.cs: menu / buttons / pages / purple-white theme
using System.Collections.Generic;
using UnityEngine;

namespace S1LLYMenu
{
    // ------------------------------------------------------------------
    // Gui.cs - THE GUI FILE. All menu / button / page code lives here.
    //   Plugin.cs  - Awake / Update / F1 / Y, calls TryBuildMenu() here
    //   Gui.cs     - THIS file: BuildMenu, buttons, < PREV / NEXT >,
    //                purple + white theme, touch detection
    //   Mods.cs    - the 10-mod list
    //   ModLogic.cs / Movement.cs / Visual.cs - the mod effects
    //
    // To change how the menu looks: edit ONLY this file.
    //   - Button size: the 0.22f / 0.05f in BuildMenu()
    //   - Colours: Purple / ButtonOff / ButtonOn / TextOff / TextOn below
    //   - How many per page: PageSize below (8 = 2 pages for 10 mods)
    // To change what a button does: edit Mods.cs + Movement.cs / Visual.cs,
    // not this file.
    // ------------------------------------------------------------------
    public partial class Plugin
    {
        private const int PageSize = 8;

        // Purple + white theme - no magenta, green, cyan, or yellow
        private static readonly Color Purple = new Color(0.55f, 0.2f, 0.95f);
        private static readonly Color ButtonOff = new Color(0.55f, 0.2f, 0.95f);
        private static readonly Color ButtonOn = Color.white;
        private static readonly Color TextOff = Color.white;
        private static readonly Color TextOn = new Color(0.55f, 0.2f, 0.95f);

        private readonly List<GameObject> buttons = new List<GameObject>();
        private readonly List<TextMesh> buttonLabels = new List<TextMesh>();

        private GameObject menu;
        private GameObject prevButton;
        private GameObject nextButton;
        private GameObject disconnectButton;
        private GameObject pointerCircle;
        private GameObject desktopPointer;
        private TextMesh statusText;
        private TextMesh fpsLabel;
        private float menuFpsTimer;
        private int menuFpsFrames;
        private float nextPress;
        private int page;

        private static GameObject CreateCube(Transform parent, Vector3 size, Color color)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(parent, false);
            cube.transform.localScale = size;
            Renderer renderer = cube.GetComponent<Renderer>();
            if (renderer == null)
                return cube;
            Shader shader = Shader.Find("GorillaTag/UberShader");
            if (shader != null)
                renderer.material.shader = shader;
            if (renderer.material != null)
                renderer.material.color = color;
            return cube;
        }

        private void TryBuildMenu()
        {
            try
            {
                Logger.LogInfo("[s1lly] Building menu...");
                BuildMenu();
                Logger.LogInfo("[s1lly] Building menu DONE - menu=" + (menu != null) + ", buttons=" + buttons.Count);
            }
            catch (System.Exception ex)
            {
                // v1.4.9: log the failure with BepInEx Logger too, not
                // just Debug.LogError - Debug.Log can be filtered out
                // of LogOutput.log, which is why a failed BuildMenu
                // left LOADED, no menu, and no error line before.
                Logger.LogError("[s1lly] BuildMenu FAILED: " + ex.GetType().Name + ": " + ex.Message);
                Debug.LogError("[s1lly] BuildMenu FAILED: " + ex.GetType().Name + ": " + ex.Message);
                if (menu != null)
                    Destroy(menu);
                menu = null;
                statusText = null;
                prevButton = null;
                nextButton = null;
                disconnectButton = null;
                fpsLabel = null;
                DestroyPointerCircle();
                DestroyDesktopPointer();
                buttons.Clear();
                buttonLabels.Clear();
            }
        }

        private static void SetTextFont(TextMesh text, Font font)
        {
            if (text == null || font == null)
                return;
            text.font = font;
            MeshRenderer mr = text.GetComponent<MeshRenderer>();
            if (mr != null && font.material != null)
                mr.material = font.material;
        }

        private void BuildMenu()
        {
            menu = new GameObject("s1lly");
            // v1.5.5: menu was too big - scale the whole menu to
            // 0.7 (medium). Every button / label shrinks together,
            // layout and touch distances stay the same in code.
            menu.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // v1.5.2 layout, like AviatorGT in the screenshot but
            // purple/white: Disconnect on top, title, FPS under it,
            // page label, buttons, < > arrows on the SIDES.
            disconnectButton = CreateCube(menu.transform, new Vector3(0.22f, 0.05f, 0.01f), Purple);
            disconnectButton.transform.localPosition = new Vector3(0f, 0.26f, 0f);
            Collider dcCollider = disconnectButton.GetComponent<Collider>();
            if (dcCollider != null) Destroy(dcCollider);
            CreateNavLabel(font, disconnectButton.transform.localPosition, "Disconnect");

            GameObject statusObject = new GameObject("Status");
            statusObject.transform.SetParent(menu.transform, false);
            statusObject.transform.localPosition = new Vector3(0f, 0.19f, -0.01f);
            statusText = statusObject.AddComponent<TextMesh>();
            SetTextFont(statusText, font);
            statusText.text = "s1lly - " + mods.Count + " MODS - " + EnabledCount + " ON";
            statusText.anchor = TextAnchor.MiddleCenter;
            statusText.fontSize = 36;
            statusText.characterSize = 0.0018f;
            statusText.color = Color.white;

            // v1.5.5 FIX: FPS and Page were two separate lines only
            // 0.035 apart, but the text is ~0.10 tall, so they printed
            // on top of each other and the top of the menu was garbled
            // (see screenshot). Now ONE line: FPS + Page together.
            GameObject fpsObject = new GameObject("MenuFPS");
            fpsObject.transform.SetParent(menu.transform, false);
            fpsObject.transform.localPosition = new Vector3(0f, 0.12f, -0.01f);
            fpsLabel = fpsObject.AddComponent<TextMesh>();
            SetTextFont(fpsLabel, font);
            fpsLabel.text = "FPS: -- | PAGE " + (page + 1) + "/" + PageCount;
            fpsLabel.anchor = TextAnchor.MiddleCenter;
            fpsLabel.fontSize = 36;
            fpsLabel.characterSize = 0.0018f;
            fpsLabel.color = Color.white;
            int startIndex = page * PageSize;

            int endIndex = Mathf.Min(startIndex + PageSize, mods.Count);
            for (int i = startIndex; i < endIndex; i++)
            {
                int localIndex = i - startIndex;
                ModEntry mod = mods[i];
                GameObject button = CreateCube(menu.transform, new Vector3(0.22f, 0.05f, 0.01f), mod.Enabled ? ButtonOn : ButtonOff);
                button.transform.localPosition = new Vector3(0f, -0.06f * localIndex + 0.03f, 0f);
                Collider buttonCollider = button.GetComponent<Collider>();
                if (buttonCollider != null)
                    Destroy(buttonCollider);
                buttons.Add(button);
                GameObject label = new GameObject("Label");
                label.transform.SetParent(menu.transform, false);
                label.transform.localPosition = button.transform.localPosition + Vector3.back * 0.01f;
                TextMesh text = label.AddComponent<TextMesh>();
                SetTextFont(text, font);
                text.text = mod.Name;
                text.anchor = TextAnchor.MiddleCenter;
                text.fontSize = 56;
                text.characterSize = 0.003f;
                text.color = mod.Enabled ? TextOn : TextOff;
                buttonLabels.Add(text);
            }

            prevButton = CreateCube(menu.transform, new Vector3(0.05f, 0.30f, 0.01f), Purple);
            prevButton.transform.localPosition = new Vector3(-0.17f, -0.20f, 0f);
            Collider prevCollider = prevButton.GetComponent<Collider>();
            if (prevCollider != null) Destroy(prevCollider);
            nextButton = CreateCube(menu.transform, new Vector3(0.05f, 0.30f, 0.01f), Purple);
            nextButton.transform.localPosition = new Vector3(0.17f, -0.20f, 0f);
            Collider nextCollider = nextButton.GetComponent<Collider>();
            if (nextCollider != null) Destroy(nextCollider);
            CreateBigLabel(font, prevButton.transform.localPosition, "<");
            CreateBigLabel(font, nextButton.transform.localPosition, ">");
        }

        private void CreateNavLabel(Font font, Vector3 buttonPos, string labelText)
        {
            GameObject label = new GameObject("NavLabel");
            label.transform.SetParent(menu.transform, false);
            label.transform.localPosition = buttonPos + Vector3.back * 0.01f;
            TextMesh text = label.AddComponent<TextMesh>();
            SetTextFont(text, font);
            text.text = labelText;
            text.anchor = TextAnchor.MiddleCenter;
            text.fontSize = 48;
            text.characterSize = 0.0022f;
            text.color = Color.white;
        }

        private void CreateBigLabel(Font font, Vector3 buttonPos, string labelText)
        {
            GameObject label = new GameObject("NavLabel");
            label.transform.SetParent(menu.transform, false);
            label.transform.localPosition = buttonPos + Vector3.back * 0.01f;
            TextMesh text = label.AddComponent<TextMesh>();
            SetTextFont(text, font);
            text.text = labelText;
            text.anchor = TextAnchor.MiddleCenter;
            text.fontSize = 72;
            text.characterSize = 0.004f;
            text.color = Color.white;
        }

        private void RebuildMenu()
        {
            if (menu != null)
                Destroy(menu);
            menu = null;
            statusText = null;
            prevButton = null;
            nextButton = null;
            disconnectButton = null;
            fpsLabel = null;
            buttons.Clear();
            buttonLabels.Clear();
            BuildMenu();
        }

        private void UpdateStatus()
        {
            if (statusText != null)
                statusText.text = "s1lly - " + mods.Count + " MODS - " + EnabledCount + " ON";
        }

        // v1.5.3: pointer circle on the right hand.
        // A normal local GameObject - it is NOT networked, so
        // only YOU can see it, other players in the room cannot.
        // It sits exactly where CheckPresses() reads the hand,
        // so touching a button with the circle presses it.
        private void UpdatePointerCircle(Vector3 handPosition, bool show)
        {
            if (!show)
            {
                if (pointerCircle != null)
                    pointerCircle.SetActive(false);
                return;
            }
            if (pointerCircle == null)
            {
                pointerCircle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pointerCircle.name = "s1llyPointer";
                pointerCircle.transform.localScale = new Vector3(0.025f, 0.025f, 0.025f);
                Collider c = pointerCircle.GetComponent<Collider>();
                if (c != null) Destroy(c);
                Renderer r = pointerCircle.GetComponent<Renderer>();
                if (r != null)
                {
                    Shader s = Shader.Find("GorillaTag/UberShader");
                    if (s != null) r.material.shader = s;
                    if (r.material != null) r.material.color = Color.white;
                }
            }
            pointerCircle.SetActive(true);
            pointerCircle.transform.position = handPosition;
        }

        private void DestroyPointerCircle()
        {
            if (pointerCircle != null)
                Destroy(pointerCircle);
            pointerCircle = null;
        }

        // v1.5.7: DESKTOP (WalkSim / PC) pointer - a little white
        // arrow made of two cubes, so it never depends on a font
        // glyph. It is a normal local GameObject, only you see it.
        // It follows your mouse on the menu plane, and left-clicking
        // presses the button under it (via CheckPresses, same as VR).
        private void UpdateDesktopPointer(Vector3 worldPos, bool show)
        {
            if (!show)
            {
                if (desktopPointer != null)
                    desktopPointer.SetActive(false);
                return;
            }
            if (desktopPointer == null)
            {
                desktopPointer = new GameObject("s1llyDesktopArrow");
                GameObject arm1 = CreateCube(desktopPointer.transform, new Vector3(0.03f, 0.006f, 0.002f), Color.white);
                arm1.transform.localPosition = new Vector3(0.008f, 0.008f, 0f);
                arm1.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                GameObject arm2 = CreateCube(desktopPointer.transform, new Vector3(0.03f, 0.006f, 0.002f), Color.white);
                arm2.transform.localPosition = new Vector3(0.008f, -0.008f, 0f);
                arm2.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            }
            desktopPointer.SetActive(true);
            desktopPointer.transform.position = worldPos;
            if (Camera.main != null)
                desktopPointer.transform.rotation = Quaternion.LookRotation(Camera.main.transform.forward);
        }

        private void DestroyDesktopPointer()
        {
            if (desktopPointer != null)
                Destroy(desktopPointer);
            desktopPointer = null;
        }

        // Mouse ray -> point on the menu plane. Returns false if the
        // mouse is not pointing at the menu at all.
        private bool MousePointOnMenu(Vector2 mouseScreenPos, out Vector3 worldPoint)
        {
            worldPoint = Vector3.zero;
            if (menu == null || Camera.main == null)
                return false;
            Ray ray = Camera.main.ScreenPointToRay(new Vector3(mouseScreenPos.x, mouseScreenPos.y, 0f));
            Plane plane = new Plane(menu.transform.forward, menu.transform.position);
            float dist;
            if (!plane.Raycast(ray, out dist) || dist <= 0f)
                return false;
            worldPoint = ray.GetPoint(dist);
            return true;
        }

        private void UpdateMenuFps()
        {
            if (fpsLabel == null)
                return;
            menuFpsFrames++;
            menuFpsTimer += Time.unscaledDeltaTime;
            if (menuFpsTimer >= 0.5f)
            {
                int fps = Mathf.RoundToInt(menuFpsFrames / menuFpsTimer);
                int si = page * PageSize;
                string cat = si < mods.Count ? mods[si].Category : "";
                fpsLabel.text = "FPS: " + fps + " | PAGE " + (page + 1) + "/" + PageCount + " - " + cat;
                menuFpsFrames = 0;
                menuFpsTimer = 0f;
            }
        }

        private void DisconnectFromRoom()
        {
            // Leave the current room, like AviatorGT's Disconnect.
            // PhotonNetwork via reflection, so a missing type can
            // never crash the menu - it just logs and does nothing.
            try
            {
                System.Type pn = System.Type.GetType("Photon.Pun.PhotonNetwork, Assembly-CSharp")
                    ?? System.Type.GetType("Photon.Pun.PhotonNetwork, PhotonUnityNetworking")
                    ?? System.Type.GetType("Photon.Pun.PhotonNetwork");
                if (pn == null)
                {
                    Logger.LogInfo("[s1lly] Disconnect: PhotonNetwork not found");
                    return;
                }
                System.Reflection.MethodInfo disconnect = pn.GetMethod("Disconnect", System.Type.EmptyTypes);
                if (disconnect != null)
                {
                    disconnect.Invoke(null, null);
                    Logger.LogInfo("[s1lly] Disconnect pressed");
                }
            }
            catch (System.Exception ex)
            {
                Logger.LogInfo("[s1lly] Disconnect failed: " + ex.Message);
            }
        }

        private void CheckPresses(Vector3 fingerPosition)
        {
            if (Time.time < nextPress)
                return;
            if (disconnectButton != null && Vector3.Distance(fingerPosition, disconnectButton.transform.position) <= 0.035f)
            {
                nextPress = Time.time + 0.5f;
                DisconnectFromRoom();
                return;
            }
            if (prevButton != null && Vector3.Distance(fingerPosition, prevButton.transform.position) <= 0.035f)
            {
                page = page <= 0 ? PageCount - 1 : page - 1;
                nextPress = Time.time + 0.4f;
                RebuildMenu();
                return;
            }
            if (nextButton != null && Vector3.Distance(fingerPosition, nextButton.transform.position) <= 0.035f)
            {
                page = page >= PageCount - 1 ? 0 : page + 1;
                nextPress = Time.time + 0.4f;
                RebuildMenu();
                return;
            }
            int startIndex = page * PageSize;
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i] == null)
                    continue;
                if (Vector3.Distance(fingerPosition, buttons[i].transform.position) > 0.035f)
                    continue;
                int modIndex = startIndex + i;
                if (modIndex < 0 || modIndex >= mods.Count)
                    continue;
                ModEntry mod = mods[modIndex];
                mod.Enabled = !mod.Enabled;
                Renderer renderer = buttons[i].GetComponent<Renderer>();
                if (renderer != null)
                    renderer.material.color = mod.Enabled ? ButtonOn : ButtonOff;
                if (i < buttonLabels.Count && buttonLabels[i] != null)
                    buttonLabels[i].color = mod.Enabled ? TextOn : TextOff;
                OnModToggled(mod);
                UpdateStatus();
                nextPress = Time.time + 0.5f;
                break;
            }
        }
    }
}
