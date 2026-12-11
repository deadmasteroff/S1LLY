// s1lly v1.5.7 - ModLogic.cs: ApplyMods dispatcher + Player reflection
using System.Reflection;
using UnityEngine;

namespace S1LLYMenu
{
    // ------------------------------------------------------------------
    // ModLogic.cs - ApplyMods() dispatcher + Player access.
    // Do NOT put a single mod's effect in here.
    // Put it in its category file, then call that file from ApplyMods().
    // Player is found by reflection, because direct
    // GorillaLocomotion.Player code does not compile against this
    // game's Assembly-CSharp.dll.
    // ------------------------------------------------------------------
    public partial class Plugin
    {
        private bool defaultsCaptured;
        private float defaultMaxJumpSpeed = 6.5f;
        private float defaultJumpMultiplier = 1.1f;
        private float defaultMaxArmLength = 1.5f;
        private float defaultSlideFactor = 0.03f;
        private Vector3 defaultGravity = new Vector3(0f, -9.81f, 0f);
        private float defaultFOV = 60f;

        private void ApplyMods()
        {
            object player = GetPlayerInstance();
            LogPlayerDiag(player);
            CaptureDefaults();
            ApplyMovementMods(player);
            ApplyVisualMods();
        }

        private static bool playerDiagLogged;
        private static System.Type FindPlayerType()
        {
            System.Type t = System.Type.GetType("GorillaLocomotion.Player, Assembly-CSharp");
            if (t != null) return t;
            // v1.5.4 FIX: the old code only tried Assembly-CSharp by
            // name. If the game moved Player, that returned null and
            // EVERY movement mod silently did nothing. Now scan all
            // loaded assemblies for GorillaLocomotion.Player.
            foreach (System.Reflection.Assembly asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                try { t = asm.GetType("GorillaLocomotion.Player"); if (t != null) return t; }
                catch { }
            }
            return null;
        }

        private static object GetPlayerInstance()
        {
            System.Type playerType = FindPlayerType();
            if (playerType == null)
                return null;
            PropertyInfo prop = playerType.GetProperty("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (prop == null)
                return null;
            try { return prop.GetValue(null, null); }
            catch { return null; }
        }

        private static bool PlayerHasFloat(object player, string name)
        {
            if (player == null) return false;
            System.Type t = player.GetType();
            if (t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) != null) return true;
            if (t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) != null) return true;
            return false;
        }

        private void LogPlayerDiag(object player)
        {
            if (playerDiagLogged) return;
            playerDiagLogged = true;
            // One line in the log so we can SEE if Player / its
            // fields exist in this game version, instead of guessing.
            Logger.LogInfo("[s1lly] Player check: instance=" + (player != null)
                + ", maxJumpSpeed=" + PlayerHasFloat(player, "maxJumpSpeed")
                + ", jumpMultiplier=" + PlayerHasFloat(player, "jumpMultiplier")
                + ", maxArmLength=" + PlayerHasFloat(player, "maxArmLength")
                + ", bodyCollider=" + (GetPlayerCollider(player, "bodyCollider") != null));
        }

        private static float GetPlayerFloat(object player, string fieldName, float fallback)
        {
            if (player == null)
                return fallback;
            System.Type t = player.GetType();
            FieldInfo f = t.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null)
            {
                try { return System.Convert.ToSingle(f.GetValue(player)); } catch { }
            }
            PropertyInfo pr = t.GetProperty(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (pr != null && pr.CanRead)
            {
                try { return System.Convert.ToSingle(pr.GetValue(player, null)); } catch { }
            }
            return fallback;
        }

        private static void SetPlayerFloat(object player, string fieldName, float value)
        {
            if (player == null)
                return;
            System.Type t = player.GetType();
            FieldInfo f = t.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null)
            {
                try { f.SetValue(player, value); return; } catch { }
            }
            PropertyInfo pr = t.GetProperty(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (pr != null && pr.CanWrite)
            {
                try { pr.SetValue(player, value, null); } catch { }
            }
        }

        private static Collider GetPlayerCollider(object player, string fieldName)
        {
            if (player == null)
                return null;
            System.Type t = player.GetType();
            FieldInfo f = t.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null)
            {
                try { return f.GetValue(player) as Collider; } catch { }
            }
            PropertyInfo pr = t.GetProperty(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (pr != null && pr.CanRead)
            {
                try { return pr.GetValue(player, null) as Collider; } catch { }
            }
            return null;
        }

        private static Transform GetPlayerTransform(object player)
        {
            Component c = player as Component;
            return c != null ? c.transform : null;
        }

        private static Rigidbody GetPlayerRigidbody(object player)
        {
            Component c = player as Component;
            return c != null ? c.GetComponent<Rigidbody>() : null;
        }

        private void CaptureDefaults()
        {
            if (defaultsCaptured)
                return;
            object player = GetPlayerInstance();
            if (player == null)
                return;
            defaultMaxJumpSpeed = GetPlayerFloat(player, "maxJumpSpeed", 6.5f);
            defaultJumpMultiplier = GetPlayerFloat(player, "jumpMultiplier", 1.1f);
            defaultMaxArmLength = GetPlayerFloat(player, "maxArmLength", 1.5f);
            defaultSlideFactor = GetPlayerFloat(player, "defaultSlideFactor", 0.03f);
            defaultGravity = Physics.gravity;
            if (Camera.main != null)
                defaultFOV = Camera.main.fieldOfView;
            defaultsCaptured = true;
        }

        private void RestoreAllMods()
        {
            object player = GetPlayerInstance();
            if (player != null)
            {
                SetPlayerFloat(player, "maxJumpSpeed", defaultMaxJumpSpeed);
                SetPlayerFloat(player, "jumpMultiplier", defaultJumpMultiplier);
                SetPlayerFloat(player, "maxArmLength", defaultMaxArmLength);
                SetPlayerFloat(player, "defaultSlideFactor", defaultSlideFactor);
                Transform pt = GetPlayerTransform(player);
                if (pt != null)
                    pt.localScale = Vector3.one;
                Collider body = GetPlayerCollider(player, "bodyCollider");
                if (body != null)
                    body.enabled = true;
                Collider head = GetPlayerCollider(player, "headCollider");
                if (head != null)
                    head.enabled = true;
                Rigidbody rb = GetPlayerRigidbody(player);
                if (rb != null)
                    rb.useGravity = true;
            }
            Physics.gravity = defaultGravity;
            Time.timeScale = 1f;
            // v1.5.4: reset hand size / visibility too
            if (GorillaTagger.Instance != null)
            {
                foreach (Transform h in new Transform[] { GorillaTagger.Instance.leftHandTransform, GorillaTagger.Instance.rightHandTransform })
                {
                    if (h == null) continue;
                    h.localScale = Vector3.one;
                    foreach (Renderer r in h.GetComponentsInChildren<Renderer>())
                        r.enabled = true;
                }
            }
            if (Camera.main != null)
                Camera.main.fieldOfView = defaultFOV;
            RenderSettings.ambientIntensity = 1f;
        }
    }
}
