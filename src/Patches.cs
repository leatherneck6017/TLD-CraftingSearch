using HarmonyLib;
using Il2Cpp;

namespace CraftingSearch.src
{
    [HarmonyPatch(typeof(Panel_Crafting))]
    internal static class Panel_Crafting_Patches
    {
        private static bool _wasTyping;
        private static bool _pendingTabFocus;

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Panel_Crafting.Enable), [typeof(bool), typeof(bool)])]
        private static bool Enable_Prefix(bool enable)
        {
            if (!enable && SearchBarUI.IsTyping)
            {
                return false;
            }
            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(Panel_Crafting.Enable), [typeof(bool), typeof(bool)])]
        private static void Enable_Postfix(Panel_Crafting __instance, bool enable)
        {
            if (enable)
            {
                SearchBarUI.AttachTo(__instance);
                SearchCache.BeginWarm(__instance);
            }
            else
            {
                NameSearch.SetNativeInputLock(false);
                NameSearch.RestoreDetailRoots();
                _wasTyping = false;
                SearchBarUI.Clear();
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(Panel_Crafting.ApplyFilter))]
        private static void ApplyFilter_Prefix() => NameSearch.RestoreDetailRoots();

        [HarmonyPostfix]
        [HarmonyPatch(nameof(Panel_Crafting.ApplyFilter))]
        private static void ApplyFilter_Postfix(Panel_Crafting __instance)
        {
            NameSearch.ApplySearchFilter(__instance);
        }

        [HarmonyPrefix]
        [HarmonyPatch("Update")]
        private static bool Update_Prefix(Panel_Crafting __instance)
        {
            var searchInput = SearchBarUI.SearchInput;

            if (_pendingTabFocus)
            {
                _pendingTabFocus = false;
                if (searchInput != null && __instance != null && __instance.IsEnabled())
                {
                    searchInput.isSelected = true;
                    if (UICamera.currentCamera != null || UICamera.mainCamera != null)
                    {
                        UICamera.selectedObject = searchInput.gameObject;
                    }
                    SearchBarUI.SyncPlaceholderFontSize();
                }
            }

            if (searchInput != null && __instance != null && __instance.IsEnabled() &&
                KeyBlock.Down(UnityEngine.KeyCode.Tab))
            {
                if (!searchInput.isSelected)
                {
                    searchInput.isSelected = true;
                    _pendingTabFocus = true;
                    if (UICamera.currentCamera != null || UICamera.mainCamera != null)
                    {
                        UICamera.selectedObject = searchInput.gameObject;
                    }
                }
                else
                {
                    searchInput.isSelected = false;
                    _pendingTabFocus = false;
                    if (UICamera.selectedObject == searchInput.gameObject)
                    {
                        UICamera.selectedObject = null;
                    }
                }

                SearchBarUI.SyncPlaceholderFontSize();
            }

            // UIInput rewrites the label when it loses focus (e.g. clicking a blueprint), so keep the style synced
            if (searchInput != null)
                SearchBarUI.SyncPlaceholderFontSize();

            bool isTyping = SearchBarUI.IsTyping;
            if (isTyping != _wasTyping)
            {
                _wasTyping = isTyping;
                NameSearch.SetNativeInputLock(isTyping);
            }

            if (isTyping)
            {
                if (KeyBlock.Down(UnityEngine.KeyCode.Escape) ||
                    KeyBlock.Down(UnityEngine.KeyCode.Return) ||
                    KeyBlock.Down(UnityEngine.KeyCode.KeypadEnter))
                {
                    if (SearchBarUI.SearchInput != null)
                    {
                        SearchBarUI.SearchInput.isSelected = false;
                    }
                    SearchBarUI.SyncPlaceholderFontSize();
                }
            }

            return true;
        }
    }
}