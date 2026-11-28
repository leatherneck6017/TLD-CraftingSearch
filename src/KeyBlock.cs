using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace CraftingSearch
{
    // other mods and some game checks read keys with InputManager / Input.GetKeyDown, which keep
    // running even with Rewired maps off. these prefixes return false while our search box is
    // focused. UIInput takes its text from OnGUI events, so typing still works. our own key
    // checks go through Down, which skips the block.
    internal static class KeyBlock
    {
        private static bool _bypass;
        private static int _blockFrame = -1;

        private static bool IsSearchFocused
        {
            get
            {
                var input = SearchBarUI.SearchInput;
                return input != null && (UIInput.selection == input || input.isSelected);
            }
        }

        // stay blocked for the rest of the frame after unfocus so Escape/Enter don't also
        // close the crafting panel or fire a game action in the same Update
        private static bool Blocked
        {
            get
            {
                if (_bypass)
                    return false;
                if (IsSearchFocused)
                {
                    _blockFrame = Time.frameCount;
                    return true;
                }
                return _blockFrame == Time.frameCount;
            }
        }

        internal static bool Down(KeyCode key)
        {
            _bypass = true;
            try { return Input.GetKeyDown(key); }
            finally { _bypass = false; }
        }

        private static bool Prefix(ref bool __result)
        {
            if (!Blocked)
                return true;
            __result = false;
            return false;
        }

        internal static void Apply(HarmonyLib.Harmony harmony)
        {
            var prefix = new HarmonyMethod(AccessTools.Method(typeof(KeyBlock), nameof(Prefix)));
            int failed = 0;
            string firstFailure = null;

            void TryPatch(MethodInfo method)
            {
                if (method == null)
                    return;
                try
                {
                    harmony.Patch(method, prefix: prefix);
                }
                catch (System.Exception ex)
                {
                    failed++;
                    if (firstFailure == null)
                        firstFailure = $"{method.DeclaringType?.Name}.{method.Name}: {ex.Message}";
                }
            }

            foreach (var method in typeof(InputManager).GetMethods(
                BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (IsInputPoll(method))
                    TryPatch(method);
            }

            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), [typeof(KeyCode)]));
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKey), [typeof(KeyCode)]));
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKeyUp), [typeof(KeyCode)]));
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), [typeof(string)]));
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKey), [typeof(string)]));
            TryPatch(AccessTools.Method(typeof(Input), nameof(Input.GetKeyUp), [typeof(string)]));

            if (failed > 0)
            {
                MelonLogger.Warning(
                    $"[CraftingSearch] Couldn't patch {failed} input method(s) (e.g. {firstFailure}); " +
                    "keys may reach the game or other mods while typing.");
            }
        }

        private static bool IsInputPoll(MethodInfo method)
        {
            if (method == null || method.IsSpecialName || method.ReturnType != typeof(bool))
                return false;

            string name = method.Name;
            if (name.IndexOf("Mouse", System.StringComparison.Ordinal) >= 0)
                return false;
            if (name == "GetKeycodeCanBeBound" || name == "GetApplicationHasFocus" || name == "GetGamepadEnabled")
                return false;

            return name is "GetKeyDown" or "GetKey" or "GetKeyUp"
                or "GetInputActionPressed" or "GetInputActionReleased" or "GetInputActionHeld"
                || name.EndsWith("Pressed") || name.EndsWith("Released") || name.EndsWith("Held")
                || name.EndsWith("HeldDown") || name.EndsWith("Down") || name.EndsWith("Up");
        }
    }
}
