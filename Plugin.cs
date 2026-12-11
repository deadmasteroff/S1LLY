// s1lly v1.5.7 - Plugin.cs: Awake / Update / F1 / Y toggle, Input System F1 fix
using BepInEx;
using UnityEngine;
using UnityEngine.XR;
// NOTE: CommonUsages is fully qualified as UnityEngine.XR.CommonUsages below,
// because Unity 6000 also has UnityEngine.InputSystem.CommonUsages and
// plain 'CommonUsages' is ambiguous between the two.

namespace S1LLYMenu
{
    // ------------------------------------------------------------------
    // Plugin.cs - Awake / Update / F1 / Y only.
    // The GUI lives in Gui.cs, the mods live in Mods.cs / ModLogic.cs /
    // Movement.cs / Visual.cs. This file just starts the plugin,
    // shows / hides the menu, and runs the mods every frame.
    // ------------------------------------------------------------------
    [BepInPlugin("com.s1lly.publicmenu120", "s1lly", "1.5.7")]
    public partial class Plugin : BaseUnityPlugin
    {
        // v1.4.9 FIX: the old code had TWO flags - forceShow and
        // menuVisible, both starting true, and the menu showed if
        // EITHER was true. So pressing Y once could never hide it
        // (forceShow was still true), and pressing F1 once could
        // never hide it either (menuVisible was still true).
        // Only pressing BOTH hid it. Now there is ONE flag:
        // menuVisible, starting true so the menu auto-shows,
        // and Y / F1 both toggle that same flag.
        private bool loggedNoTagger;
        private bool loggedTaggerFound;
        private bool loggedUpdateRunning;

        // v1.4.6: NO HOLDING Y ANYMORE. Y is now a TOGGLE.
        // Press Y once = menu shows and STAYS. Press Y again = hides.
        // Same for F1 on keyboard. You never have to hold anything.
        private bool menuVisible = true;
        private bool prevYHeld;
        // v1.4.8 DIAGNOSTIC: menu didn't show even though Update
        // runs and the room was joined. Log the state every 5 sec
        // so we can see if Tagger is found, if BuildMenu runs,
        // and if the menu object exists after that.
        private float diagTimer;


        private int PageCount { get { return (mods.Count + PageSize - 1) / PageSize; } }

        private int EnabledCount
        {
            get
            {
                int count = 0;
                foreach (ModEntry m in mods)
                    if (m.Enabled) count++;
                return count;
            }
        }

        private static bool Pressed(XRNode node, InputFeatureUsage<bool> button)
        {
            return InputDevices.GetDeviceAtXRNode(node)
                .TryGetFeatureValue(button, out bool value) && value;
        }

        private void Awake()
        {
            // FIX for "Loading [s1lly] but no [s1lly] LOADED in the log":
            // Debug.Log can be filtered out of LogOutput.log, so log
            // with BepInEx's own Logger too - that ALWAYS shows up as
            // [Info : s1lly] in LogOutput.log. If you see that line,
            // Awake ran and the plugin actually started.
            Logger.LogInfo("[s1lly] LOADED - s1lly v1.5.7 - press Y (left) or F1 to toggle");
            Debug.Log("[s1lly] LOADED - s1lly v1.5.7 - press Y (left) or F1 to toggle");
        }

        // v1.5.0: DIAG never appeared in the log, even though
        // "Update running" did. That means Update() was throwing
        // right after the heartbeat, before DIAG, every frame -
        // most likely at GorillaTagger.Instance - and Unity was
        // swallowing it. So Update() is now just a wrapper that
        // catches ANY exception and logs it with Logger, so we
        // can finally see what it is. The real work is UpdateSafe().
        private void Update()
        {
            try { UpdateSafe(); }
            catch (System.Exception ex)
            {
                Logger.LogError("[s1lly] Update EXCEPTION: " + ex.GetType().Name + ": " + ex.Message);
                Debug.LogError("[s1lly] Update EXCEPTION: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private void UpdateSafe()
        {
            // Heartbeat: proves Update() is actually running, even
            // if F1 never reaches us. Search the log for this line.
            if (!loggedUpdateRunning)
            {
                Logger.LogInfo("[s1lly] Update running - menu will auto-show, Y is a toggle, no holding");
                loggedUpdateRunning = true;
            }

            // v1.5.1 ROOT CAUSE FIX: Gorilla Tag switched active Input
            // handling to the Input System package, so the old
            // Input.GetKeyDown(KeyCode.F1) threw InvalidOperationException
            // EVERY frame, killing Update() before DIAG / menu build.
            // Legacy UnityEngine.Input must NEVER be used here.
            // F1 is now read from the Input System keyboard instead.
            bool f1Pressed = false;
            try
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.f1Key.wasPressedThisFrame) f1Pressed = true;
            }
            catch { f1Pressed = false; }
            if (f1Pressed)
            {
                menuVisible = !menuVisible;
                Logger.LogInfo("[s1lly] F1 pressed, menuVisible = " + menuVisible);
                Debug.Log("[s1lly] F1 pressed, menuVisible = " + menuVisible);
            }

            if (GorillaTagger.Instance == null)
            {
                diagTimer += Time.deltaTime;
                if (!loggedNoTagger || diagTimer >= 5f)
                {
                    Logger.LogInfo("[s1lly] DIAG: Tagger is null, Camera.main=" + (Camera.main != null) + ", menu=" + (menu != null) + ", menuVisible=" + menuVisible);
                    loggedNoTagger = true;
                    diagTimer = 0f;
                }
                if (menuVisible && Camera.main != null)
                {
                    if (menu == null)
                        TryBuildMenu();
                    if (menu != null)
                    {
                        menu.transform.position = Camera.main.transform.position + Camera.main.transform.forward * 0.6f;
                        menu.transform.rotation = Quaternion.LookRotation(Camera.main.transform.forward);
                    }
                }
                else if (menu != null)
                {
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
                // v1.5.7 FIX: this branch used to 'return' here, so
                // ApplyMods() NEVER ran in the stump / main menu.
                // You could toggle a mod, the button turned white,
                // and nothing happened - because the code that applies
                // it only ran after GorillaTagger was found in a room.
                // Now ApplyMods runs here too. Visual mods work in the
                // stump; movement mods work as soon as Player exists.
                ApplyMods();
                return;
            }

            diagTimer += Time.deltaTime;
            if (!loggedTaggerFound || diagTimer >= 5f)
            {
                Logger.LogInfo("[s1lly] DIAG: In lobby - Tagger found, menu=" + (menu != null) + ", menuVisible=" + menuVisible);
                loggedTaggerFound = true;
                loggedNoTagger = false;
                diagTimer = 0f;
            }

            Transform leftHand = GorillaTagger.Instance.leftHandTransform;
            Transform rightHand = GorillaTagger.Instance.rightHandTransform;
            // v1.4.7 FIX: with WalkSim there is no real VR left hand.
            // GorillaTagger's leftHandTransform sits right at the
            // camera, so the menu was built at the camera and looked
            // like just a single circle on the PC screen.
            // If there is no valid VR hand device, always put the
            // menu 0.8m in front of the camera, facing it, so you
            // see the full purple/white list, not a circle.
            bool hasVRHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).isValid
                || InputDevices.GetDeviceAtXRNode(XRNode.RightHand).isValid;
            bool yHeld = Pressed(XRNode.LeftHand, UnityEngine.XR.CommonUsages.secondaryButton);
            // Y toggle: only fire on the press, not while holding
            if (yHeld && !prevYHeld)
            {
                menuVisible = !menuVisible;
                Logger.LogInfo("[s1lly] Y pressed, menuVisible = " + menuVisible);
            }
            prevYHeld = yHeld;

            if (menuVisible)
            {
                if (menu == null)
                    TryBuildMenu();
                if (menu != null)
                {
                    // v1.5.2 FIX: the old condition also had
                    // (!yHeld && Camera.main != null), and Y is a
                    // toggle now, so yHeld is false almost always -
                    // the menu ALWAYS went to the camera front, never
                    // to the hand, even in VR. Now: VR hand = menu
                    // on the left hand. No VR hand (WalkSim/PC) =
                    // menu 0.8m in front of the camera.
                    if (!hasVRHand || leftHand == null)
                    {
                        // WalkSim / PC: menu in front of the camera,
                        // further out (0.8m) so the whole list fits
                        menu.transform.position = Camera.main.transform.position + Camera.main.transform.forward * 0.8f;
                        menu.transform.rotation = Quaternion.LookRotation(Camera.main.transform.forward);
                    }
                    else
                    {
                        menu.transform.position = leftHand.position + Vector3.up * 0.15f;
                        Camera mainCamera = Camera.main;
                        if (mainCamera != null)
                        {
                            Vector3 direction = menu.transform.position - mainCamera.transform.position;
                            if (direction.sqrMagnitude > 0.0001f)
                                menu.transform.rotation = Quaternion.LookRotation(direction);
                        }
                    }
                    UpdateMenuFps();
                    // v1.5.3: small white circle on the RIGHT hand,
                    // only shown in VR when the menu is visible.
                    // You press buttons by touching them with it.
                    if (hasVRHand && rightHand != null)
                        UpdatePointerCircle(rightHand.position, true);
                    else
                        UpdatePointerCircle(Vector3.zero, false);
                    // v1.5.7: desktop - white arrow follows the mouse,
                    // left-click presses. Press Esc in WalkSim first
                    // to unlock the mouse, then move it over a button.
                    if (!hasVRHand)
                    {
                        Vector3 mp; bool mc;
                        if (DesktopMouse(out mp, out mc))
                        {
                            UpdateDesktopPointer(mp, true);
                            if (mc) CheckPresses(mp);
                        }
                        else
                            UpdateDesktopPointer(Vector3.zero, false);
                    }
                    else
                        UpdateDesktopPointer(Vector3.zero, false);
                    if (rightHand != null)
                        CheckPresses(rightHand.position);
                }
            }
            else if (menu != null)
            {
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

            ApplyMods();
        }

        // v1.5.7: desktop mouse, via the Input System (legacy
        // UnityEngine.Input throws in this game - never use it).
        // Returns true if the mouse is over the menu, with the world
        // point on the menu plane, and whether left-click was pressed.
        private bool DesktopMouse(out Vector3 worldPoint, out bool clicked)
        {
            worldPoint = Vector3.zero;
            clicked = false;
            try
            {
                var m = UnityEngine.InputSystem.Mouse.current;
                if (m == null || menu == null)
                    return false;
                clicked = m.leftButton.wasPressedThisFrame;
                return MousePointOnMenu(m.position.ReadValue(), out worldPoint);
            }
            catch { return false; }
        }

        private void OnDisable()
        {
            RestoreAllMods();
            CleanupVisuals();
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
            page = 0;
            foreach (ModEntry m in mods)
                m.Enabled = false;
        }

        private void OnModToggled(ModEntry mod)
        {
            Logger.LogInfo("[s1lly] " + mod.Name + " = " + (mod.Enabled ? "ON" : "OFF"));
            Debug.Log("[s1lly] " + mod.Name + " = " + (mod.Enabled ? "ON" : "OFF"));
        }

        private bool IsEnabled(string name)
        {
            foreach (ModEntry m in mods)
                if (m.Name == name)
                    return m.Enabled;
            return false;
        }

        private static float TriggerValue(XRNode node)
        {
            if (InputDevices.GetDeviceAtXRNode(node)
                .TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float value))
                return value;
            return 0f;
        }
    }
}
