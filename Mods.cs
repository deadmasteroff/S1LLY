// s1lly v1.5.7 - Mods.cs: 29-mod list (17 Movement + 12 Visual)
using System.Collections.Generic;

namespace S1LLYMenu
{
    // ------------------------------------------------------------------
    // Mods.cs - THE MOD LIST. Add / remove / rename mods ONLY here.
    // To add a mod:
    //   new ModEntry("My Mod Name", "Movement"),
    // Category must match the file that will run it:
    //   Movement / Visual
    // Then add the effect in that category file, e.g. Movement.cs:
    //   if (IsEnabled("My Mod Name")) { ... }
    // This file is what defines ModEntry - if you build without it
    // you get "The type or namespace name 'ModEntry' could not be
    // found". Make sure S1LLYMenu.csproj includes Mods.cs.
    // ------------------------------------------------------------------
    public partial class Plugin
    {
        private class ModEntry
        {
            public string Name;
            public string Category;
            public bool Enabled;

            public ModEntry(string name, string category)
            {
                Name = name;
                Category = category;
                Enabled = false;
            }
        }

        // 29 mods - 17 Movement + 12 Visual
        private readonly List<ModEntry> mods = new List<ModEntry>
        {
            // ---- Movement - logic in Movement.cs ----
            new ModEntry("Speed Boost", "Movement"),
            new ModEntry("Super Jump", "Movement"),
            new ModEntry("Moon Jump", "Movement"),
            new ModEntry("Long Arms", "Movement"),
            new ModEntry("Short Arms", "Movement"),
            new ModEntry("Low Gravity", "Movement"),
            new ModEntry("High Gravity", "Movement"),
            new ModEntry("No Clip", "Movement"),
            new ModEntry("Slide Boost", "Movement"),
            new ModEntry("Fly", "Movement"),
            new ModEntry("Super Speed", "Movement"),
            new ModEntry("Giant Mode", "Movement"),
            new ModEntry("Tiny Mode", "Movement"),
            new ModEntry("No Gravity", "Movement"),
            new ModEntry("Slow Motion", "Movement"),
            new ModEntry("Fast Motion", "Movement"),
            new ModEntry("Ice Physics", "Movement"),
            // ---- Visual - logic in Visual.cs ----
            new ModEntry("FOV Boost", "Visual"),
            new ModEntry("Full Bright", "Visual"),
            new ModEntry("Night Vision", "Visual"),
            new ModEntry("Rainbow Hands", "Visual"),
            new ModEntry("FPS Display", "Visual"),
            new ModEntry("PC Overlay", "Visual"),
            new ModEntry("Crosshair", "Visual"),
            new ModEntry("Hide HUD", "Visual"),
            new ModEntry("Dark Mode", "Visual"),
            new ModEntry("Big Hands", "Visual"),
            new ModEntry("Small Hands", "Visual"),
            new ModEntry("Invisible Hands", "Visual"),
        };
    }
}
