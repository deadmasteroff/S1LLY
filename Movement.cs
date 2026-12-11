// s1lly v1.5.7 - Movement.cs: movement mod effects
using UnityEngine;
using UnityEngine.XR;

namespace S1LLYMenu
{
    // ------------------------------------------------------------------
    // Movement.cs - all Movement mods live here.
    // Add a new Movement mod: add it in Mods.cs, then add an
    // if (IsEnabled("Name")) block below. It runs every frame.
    // ------------------------------------------------------------------
    public partial class Plugin
    {
        private bool loggedPlayerNull;
        private void ApplyMovementMods(object player)
        {
            if (player == null)
            {
                // Tell the user in the log WHY movement mods do
                // nothing, instead of failing silently.
                if (!loggedPlayerNull && (IsEnabled("Speed Boost") || IsEnabled("Super Jump") || IsEnabled("Moon Jump") || IsEnabled("Fly") || IsEnabled("Long Arms") || IsEnabled("No Clip")))
                {
                    Logger.LogInfo("[s1lly] Movement mod ON but Player is null - join a Modded room first, movement needs Player");
                    loggedPlayerNull = true;
                }
                return;
            }
            loggedPlayerNull = false;

            // v1.5.4 FIX: old code was else-if, so Speed Boost +
            // Super Jump could never stack, and one mod on blocked
            // the others. Now take the strongest of the ones on.
            float jumpSpeed = defaultMaxJumpSpeed;
            float jumpMult = defaultJumpMultiplier;
            if (IsEnabled("Speed Boost")) { jumpSpeed = Mathf.Max(jumpSpeed, 9.5f); jumpMult = Mathf.Max(jumpMult, 1.5f); }
            if (IsEnabled("Super Jump")) { jumpSpeed = Mathf.Max(jumpSpeed, 12f); jumpMult = Mathf.Max(jumpMult, 2f); }
            if (IsEnabled("Moon Jump")) { jumpSpeed = Mathf.Max(jumpSpeed, 10f); jumpMult = Mathf.Max(jumpMult, 1.8f); }
            if (IsEnabled("Super Speed")) { jumpSpeed = Mathf.Max(jumpSpeed, 13f); jumpMult = Mathf.Max(jumpMult, 2.2f); }
            SetPlayerFloat(player, "maxJumpSpeed", jumpSpeed);
            SetPlayerFloat(player, "jumpMultiplier", jumpMult);

            if (IsEnabled("Long Arms"))
                SetPlayerFloat(player, "maxArmLength", 3.5f);
            else if (IsEnabled("Short Arms"))
                SetPlayerFloat(player, "maxArmLength", 0.5f);
            else
                SetPlayerFloat(player, "maxArmLength", defaultMaxArmLength);

            if (IsEnabled("Ice Physics"))
                SetPlayerFloat(player, "defaultSlideFactor", 0.20f);
            else if (IsEnabled("Slide Boost"))
                SetPlayerFloat(player, "defaultSlideFactor", 0.12f);
            else
                SetPlayerFloat(player, "defaultSlideFactor", defaultSlideFactor);

            bool noClip = IsEnabled("No Clip");
            Collider bodyCol = GetPlayerCollider(player, "bodyCollider");
            if (bodyCol != null)
                bodyCol.enabled = !noClip;
            Collider headCol = GetPlayerCollider(player, "headCollider");
            if (headCol != null)
                headCol.enabled = !noClip;

            // Gravity - No Gravity wins, then Low, then High.
            // Moon Jump also uses low gravity.
            Rigidbody rb = GetPlayerRigidbody(player);
            if (IsEnabled("No Gravity"))
            {
                Physics.gravity = Vector3.zero;
                if (rb != null) rb.useGravity = false;
            }
            else if (IsEnabled("Low Gravity") || IsEnabled("Moon Jump"))
            {
                Physics.gravity = new Vector3(0f, -3f, 0f);
                if (rb != null && !IsEnabled("Fly")) rb.useGravity = true;
            }
            else if (IsEnabled("High Gravity"))
            {
                Physics.gravity = new Vector3(0f, -20f, 0f);
                if (rb != null && !IsEnabled("Fly")) rb.useGravity = true;
            }
            else
            {
                Physics.gravity = defaultGravity;
                if (rb != null && !IsEnabled("Fly")) rb.useGravity = true;
            }

            // Giant / Tiny - scale the player. Works on the Transform,
            // not on Player fields, so it works even if Player fields
            // are renamed in this game version.
            Transform pt = GetPlayerTransform(player);
            if (pt != null)
            {
                if (IsEnabled("Giant Mode")) pt.localScale = Vector3.one * 2f;
                else if (IsEnabled("Tiny Mode")) pt.localScale = Vector3.one * 0.5f;
                else pt.localScale = Vector3.one;
            }

            // Slow / Fast Motion - Time.timeScale, no Player needed.
            if (IsEnabled("Slow Motion")) Time.timeScale = 0.5f;
            else if (IsEnabled("Fast Motion")) Time.timeScale = 2f;
            else Time.timeScale = 1f;

            // Fly - hold RIGHT trigger to fly where you look,
            // release to hover. Uses the Rigidbody, not Player fields.
            if (IsEnabled("Fly") && rb != null && Camera.main != null)
            {
                rb.useGravity = false;
                float trig = TriggerValue(XRNode.RightHand);
                if (trig > 0.3f)
                    rb.velocity = Camera.main.transform.forward * 8f;
                else
                    rb.velocity = Vector3.zero;
            }
        }
    }
}
