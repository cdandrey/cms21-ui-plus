using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

#if NET6_0_OR_GREATER
using Il2Cpp;
using Il2CppCMS;
using Il2CppCMS.Containers;
using Il2CppCMS.UI.Helpers;
using Il2CppCMS.UI.Logic;
using Il2CppCMS.UI.Windows;
using Il2CppInterop.Runtime;
#else
using CMS;
using CMS.Containers;
using CMS.UI.Helpers;
using CMS.UI.Logic;
using CMS.UI.Windows;
using UnhollowerBaseLib;
using UnhollowerRuntimeLib;
#endif

namespace Cms21UiPlus
{
    [HarmonyPatch]
    internal static class ShoppingListShopFilterFeature
    {
        private const string FilterRootName = "QShoppingListShopFilters";
        private const string FooterWindowId = "ShoppingList";
        private const string ResetHintId = "Hint_ShoppingListShopFilters";
        private const string SelectFilterHintId =
            "Hint_ShoppingListSelectShopFilter";
        private const string FilterIconDirectory =
            @"Mods\CMS21UIPlus\ShoppingListIndicators\";
        private const float ButtonSize = 20f;
        private const float ButtonSpacing = 28f;

        private static readonly Color32 EnabledColor =
            new Color32(255, 255, 255, 255);
        private static readonly Color32 DisabledColor =
            new Color32(155, 155, 155, 210);
        private static readonly ShopType[] FilterOrder = {
            ShopType.Main,
            ShopType.Body,
            ShopType.Tire,
            ShopType.Interior,
            ShopType.LicensePlate,
            ShopType.Gearbox,
            ShopType.Tuning,
            ShopType.BodyTuning,
            ShopType.Rims,
            ShopType.Electronics,
            ShopType.Community,
            ShopType.Addons,
        };
        private enum FilterKind
        {
            Repairability,
            Quality,
            Tuning,
            Owned,
            Shop,
        }

        private static readonly FilterKind[] ButtonOrder = {
            FilterKind.Repairability, FilterKind.Quality,
            FilterKind.Tuning, FilterKind.Owned, FilterKind.Shop,
        };
        private static readonly Dictionary<FilterKind, Image> Buttons =
            new Dictionary<FilterKind, Image>();
        private static readonly RepairSpecializationFilterState Specializations =
            new RepairSpecializationFilterState();
        private static readonly RepairSpecializationFilterState ShopFilters =
            new RepairSpecializationFilterState();
        private static PartFilterCriteria criteria = new PartFilterCriteria();
        private static Sprite shopIcon;
        private static readonly Sprite[] FilterSprites =
            new Sprite[FilterOrder.Length];
        private static readonly Dictionary<string, ShopType> ShopNameToType =
            new Dictionary<string, ShopType>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, int> ItemShopMaskCache =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly Dictionary<string, int> ExactItemShopMaskCache =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly PropertyInfo PartPropertyShopNameProperty =
            AccessTools.Property(typeof(PartProperty), "ShopName");
        private static readonly FieldInfo PartPropertyShopNameField =
            AccessTools.Field(typeof(PartProperty), "ShopName");

        private static ShopListWindow activeWindow;
        private static GameObject filterRoot;
        private static bool shopNamesInitialized;

        private static bool IsEnabled {
            get {
                return Main.SettingsEntry != null &&
                    Main.SettingsEntry.Value.addImprovedShoppingList;
            }
        }

        [HarmonyPatch(typeof(ShopListWindow), nameof(ShopListWindow.Show))]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void ShowPostfix(ShopListWindow __instance,
            bool __result)
        {
            if (!__result || !IsEnabled || __instance == null)
                return;

            try {
                activeWindow = __instance;
                ResetFilterState(__instance);
                ApplyFilters(__instance);
                CreateFilterUi(__instance);
                CreateResetHint(__instance);
            } catch (Exception exception) {
                ModLogger.Log(
                    "[ShoppingList] Failed to initialize shop filters." +
                    Environment.NewLine + exception,
                    Types.LoggingLevels.Warning);
            }
        }

        [HarmonyPatch(typeof(ShopListWindow), nameof(ShopListWindow.Hide))]
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        private static void HidePrefix(ShopListWindow __instance)
        {
            if (__instance == null || __instance != activeWindow)
                return;

            DestroyResetHint();
            DestroyFilterUi();
            activeWindow = null;
        }

        [HarmonyPatch(typeof(ShopListWindow), "FillItems")]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void FillItemsPostfix(ShopListWindow __instance)
        {
            if (!IsEnabled || __instance == null ||
                __instance != activeWindow)
                return;

            ShoppingListTwoColumnNavigationFeature.RefreshRowsNow(__instance);
        }

        [HarmonyPatch(typeof(ShopListWindow), "HandleInput")]
        [HarmonyPostfix]
        private static void HandleInputPostfix(ShopListWindow __instance)
        {
            if (!IsEnabled || __instance == null ||
                __instance != activeWindow || !IsAltPressed())
                return;

            ResetFilters(__instance);
        }

        internal static int GetVisibleItemCount(ShopListWindow window)
        {
            if (!IsEnabled || window == null || window != activeWindow)
                return window != null && window.items != null
                    ? window.items.Count : 0;

            return ShoppingListBackend.DisplayCount;
        }

        internal static bool IsFiltering(ShopListWindow window)
        {
            return IsEnabled && window != null &&
                window == activeWindow && HasActiveFilters();
        }

        internal static bool RefreshFromBackend(ShopListWindow window)
        {
            if (!IsEnabled || window == null || window != activeWindow)
                return false;

            ApplyFilters(window);
            return true;
        }

        private static void CreateResetHint(ShopListWindow window)
        {
            if (window == null || window.uiDescription == null)
                return;

            const int FilterHintRow = 1;
            const int SelectFilterHintOrder = 2;
            const int ResetFilterHintOrder = 4;

            WindowFooterHintController.RequestNativeHint(
                new WindowFooterHintController.NativeHintRequest {
                    WindowId = FooterWindowId,
                    WindowRoot = window.transform,
                    HintRoot = window.uiDescription.transform,
                    HintId = SelectFilterHintId,
                    Keys = new string[] { "MouseLeft" },
                    Text = ModLocalization.Get("LOC_SetFilterAction"),
                    Action = null,
                    OnlyHandleMouseClickInput = true,
                    Row = FilterHintRow,
                    AllowAutomaticRowWrap = false,
                    ExtendFooterBackground = true,
                    Order = SelectFilterHintOrder,
                    Profile = WindowFooterHintController
                        .NativeFooterProfile.Automatic,
                });
            WindowFooterHintController.RequestNativeHint(
                new WindowFooterHintController.NativeHintRequest {
                    WindowId = FooterWindowId,
                    WindowRoot = window.transform,
                    HintRoot = window.uiDescription.transform,
                    HintId = ResetHintId,
                    Keys = new string[] { "LeftAlt" },
                    Text = ModLocalization.Get("LOC_ResetFiltersAction"),
                    Action = new Action(delegate {
                        if (activeWindow != null)
                            ResetFilters(activeWindow);
                    }),
                    OnlyHandleMouseClickInput = true,
                    Row = FilterHintRow,
                    AllowAutomaticRowWrap = false,
                    ExtendFooterBackground = true,
                    Order = ResetFilterHintOrder,
                    Profile = WindowFooterHintController
                        .NativeFooterProfile.Automatic,
                });
        }

        private static void DestroyResetHint()
        {
            WindowFooterHintController.RemoveHint(
                FooterWindowId, SelectFilterHintId);
            WindowFooterHintController.RemoveHint(
                FooterWindowId, ResetHintId);
        }

        private static void ResetFilterState(ShopListWindow window)
        {
            criteria = new PartFilterCriteria();
            Specializations.Reset();
            ShopFilters.Reset();
            bool filterCurrentShop = Main.SettingsEntry != null &&
                Main.SettingsEntry.Value.filterShoppingListByCurrentShopOnOpen &&
                window != null && window.isShopActive && window.canSearchInShop &&
                window.shopWindow != null &&
                window.shopWindow.gameObject != null &&
                window.shopWindow.gameObject.activeInHierarchy;
            if (!filterCurrentShop)
                return;

            int filterIndex = GetFilterIndex(
                window.shopWindow.currentShopType);
            if (filterIndex >= 0)
                ShopFilters.SetMode(1 << filterIndex,
                    RepairSpecializationQuickFilterMode.RequiredOnly);
        }

        private static void CreateFilterUi(ShopListWindow window)
        {
            DestroyFilterUi();
            if (window == null)
                return;

#if NET6_0_OR_GREATER
            filterRoot = new GameObject(FilterRootName,
                typeof(RectTransform));
#else
            Il2CppReferenceArray<Il2CppSystem.Type> rootTypes =
                new Il2CppReferenceArray<Il2CppSystem.Type>(1);
            rootTypes[0] = Il2CppType.Of<RectTransform>();
            filterRoot = new GameObject(FilterRootName, rootTypes);
#endif
            filterRoot.transform.SetParent(window.transform, false);
            filterRoot.layer = window.gameObject.layer;
            filterRoot.transform.SetAsLastSibling();

            RectTransform rootRect =
                filterRoot.GetComponent<RectTransform>();
            float totalWidth = ButtonSize +
                (ButtonOrder.Length - 1) * ButtonSpacing;
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(1f, 0.5f);
            rootRect.anchoredPosition = new Vector2(
                GetHeaderRightX(window), GetHeaderY(window));
            rootRect.sizeDelta = new Vector2(totalWidth, ButtonSize);
            rootRect.localScale = Vector3.one;

            Transform sourceGrid = FindNativeShopGrid(window.transform.parent);
            if (shopIcon == null)
                shopIcon = GetShopMenuIcon();
            for (int i = 0; i < ButtonOrder.Length; i++) {
                FilterKind kind = ButtonOrder[i];
                QuickFilterMenuOption[] options = CreateMenu(window, kind, sourceGrid);
                Sprite sprite = kind == FilterKind.Shop ? shopIcon : options[0].Sprite;
                Buttons[kind] = CreateFilterButton(rootRect, kind, i, sprite, options);
            }

            UpdateMatrixButtonVisuals();
            filterRoot.SetActive(true);
        }

        private static QuickFilterMenuOption[] CreateMenu(ShopListWindow window,
            FilterKind kind, Transform sourceGrid)
        {
            switch (kind) {
                case FilterKind.Repairability:
                    return InventoryFilterManager.CreateRepairabilityQuickFilterMenu(
                        mode => {
                            if (window != activeWindow)
                                return;
                            criteria.RepairabilityMode = mode;
                            MatrixChanged(window);
                        },
                        () => criteria.RepairabilityMode, Specializations,
                        () => MatrixChanged(window));
                case FilterKind.Quality:
                    return InventoryFilterManager.CreateQualityQuickFilterMenu(
                        mode => {
                            if (window != activeWindow)
                                return;
                            criteria.QualityMode = mode;
                            ApplyFilters(window);
                        });
                case FilterKind.Tuning:
                    return InventoryFilterManager.CreateTuningQuickFilterMenu(
                        mode => {
                            if (window != activeWindow)
                                return;
                            criteria.TuningMode = mode;
                            ApplyFilters(window);
                        },
                        InventoryIconProvider.GetNativeTuningIcon(window.transform.root));
                case FilterKind.Owned:
                    return InventoryFilterManager.CreateOwnedQuickFilterMenu(
                        mode => {
                            if (window != activeWindow)
                                return;
                            criteria.OwnedMode = mode;
                            ApplyFilters(window);
                        });
                default:
                    return CreateShopFilterMenu(sourceGrid, ShopFilters,
                        () => MatrixChanged(window));
            }
        }

        private static Image CreateFilterButton(RectTransform parent,
            FilterKind kind, int buttonIndex, Sprite sprite,
            QuickFilterMenuOption[] options)
        {
            string name = "ShoppingListFilter_" + kind;
#if NET6_0_OR_GREATER
            GameObject buttonObject = new GameObject(name,
                typeof(RectTransform));
#else
            Il2CppReferenceArray<Il2CppSystem.Type> componentTypes =
                new Il2CppReferenceArray<Il2CppSystem.Type>(1);
            componentTypes[0] = Il2CppType.Of<RectTransform>();
            GameObject buttonObject = new GameObject(name, componentTypes);
#endif
            buttonObject.transform.SetParent(parent, false);
            buttonObject.layer = parent.gameObject.layer;
            buttonObject.transform.localScale = Vector3.one;

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(
                buttonIndex * ButtonSpacing, 0f);
            rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

            Image image = buttonObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = DisabledColor;
            image.preserveAspect = true;
            image.raycastTarget = true;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            InventoryFilterManager.RegisterQuickFilterMenu(button, options);
            buttonObject.SetActive(true);
            return image;
        }

        internal static QuickFilterMenuOption[] CreateShopFilterMenu(
            Transform sourceGrid, RepairSpecializationFilterState state, Action changed)
        {
            var options = new List<QuickFilterMenuOption>();
            for (int column = 0; column < FilterOrder.Length; column++) {
                int bit = 1 << column;
                Sprite sprite = GetFilterSprite(sourceGrid, FilterOrder[column], column);
                InventoryFilterManager.AddTriStateFilterMatrixColumn(
                    options, column, sprite, state, bit, changed);
            }
            return options.ToArray();
        }

        internal static Sprite GetShopMenuIcon()
        {
            UnityEngine.Object resource = Resources.Load(
                "Sprites/PieMenu/tablet", Il2CppType.Of<Sprite>());
            return resource != null ? resource.TryCast<Sprite>() : null;
        }

        private static float GetHeaderRightX(ShopListWindow window)
        {
            const float HeaderHorizontalMargin = 10f;
            const float FallbackX = 391f;
            if (window != null) {
                Transform background = window.transform.Find("BG");
                RectTransform backgroundRect = background != null
                    ? background.GetComponent<RectTransform>() : null;
                if (backgroundRect != null)
                    return backgroundRect.anchoredPosition.x +
                        backgroundRect.rect.xMax - HeaderHorizontalMargin;
            }
            return FallbackX;
        }

        private static float GetHeaderY(ShopListWindow window)
        {
            const float FallbackY = 28.6f;
            if (window != null) {
                Transform label = window.transform.Find("MainLabel");
                RectTransform labelRect = label != null
                    ? label.GetComponent<RectTransform>() : null;
                if (labelRect != null)
                    return labelRect.anchoredPosition.y;
            }
            return FallbackY;
        }

        internal static Transform FindNativeShopGrid(Transform root)
        {
            if (root == null)
                return null;
            Transform shop = root.Find("Shop");
            Transform shopSelection = shop != null
                ? shop.Find("ShopSelectionMenu") : null;
            return shopSelection != null
                ? shopSelection.Find("ShopsGrid") : null;
        }

        private static Sprite GetFilterSprite(Transform sourceGrid,
            ShopType shopType, int buttonIndex)
        {
            if (buttonIndex >= 0 && buttonIndex < FilterSprites.Length) {
                Sprite cached = FilterSprites[buttonIndex];
                if (cached != null && cached.texture != null)
                    return cached;
                FilterSprites[buttonIndex] = null;

                string fileName = GetFilterIconFileName(shopType);
                if (!string.IsNullOrEmpty(fileName)) {
                    string path = FilterIconDirectory + fileName;
                    if (System.IO.File.Exists(path)) {
                        try {
                            FilterSprites[buttonIndex] =
                                TextureLoader.LoadSpriteFromFile(path, false);
                        } catch (Exception exception) {
                            ModLogger.Log(
                                "[ShoppingList] Failed to load filter icon " +
                                fileName + "." + Environment.NewLine + exception,
                                Types.LoggingLevels.Warning);
                        }
                    }
                }

                if (FilterSprites[buttonIndex] != null &&
                    FilterSprites[buttonIndex].texture != null)
                    return FilterSprites[buttonIndex];
            }

            return GetShopSprite(sourceGrid, shopType);
        }

        private static string GetFilterIconFileName(ShopType shopType)
        {
            switch (shopType) {
                case ShopType.Main:
                    return "SL_Main.png";
                case ShopType.Body:
                    return "SL_Body.png";
                case ShopType.Tire:
                    return "SL_Tires.png";
                case ShopType.Interior:
                    return "SL_Interior.png";
                case ShopType.LicensePlate:
                    return "SL_LicensePlate.png";
                case ShopType.Gearbox:
                    return "SL_Gearbox.png";
                case ShopType.Tuning:
                    return "SL_Tuning.png";
                case ShopType.BodyTuning:
                    return "SL_BodyTuning.png";
                case ShopType.Rims:
                    return "SL_Rims.png";
                case ShopType.Electronics:
                    return "SL_Electronics.png";
                case ShopType.Community:
                    return "SL_Community.png";
                case ShopType.Addons:
                    return "SL_Addons.png";
                default:
                    return null;
            }
        }

        private static Sprite GetShopSprite(Transform sourceGrid,
            ShopType shopType)
        {
            if (sourceGrid == null)
                return null;

            int value = (int)shopType;
            string avatarName = value == 0
                ? "ShopAvatar" : "ShopAvatar (" + value + ")";
            Transform avatar = sourceGrid.Find(avatarName);
            Transform imageTransform = avatar != null
                ? avatar.Find("Img") : null;
            Image image = imageTransform != null
                ? imageTransform.GetComponent<Image>() : null;
            return image != null ? image.sprite : null;
        }

        private static bool IsAltPressed()
        {
            return Input.GetKeyDown(KeyCode.LeftAlt) ||
                Input.GetKeyDown(KeyCode.RightAlt);
        }

        private static void ResetFilters(ShopListWindow window)
        {
            if (window == null || window != activeWindow)
                return;
            criteria = new PartFilterCriteria();
            Specializations.Reset();
            ShopFilters.Reset();
            CreateFilterUi(window);
            ApplyFilters(window);
        }

        private static void MatrixChanged(ShopListWindow window)
        {
            if (window != activeWindow)
                return;
            criteria.RequiredRepairSpecializationMask = Specializations.RequiredMask;
            criteria.ExcludedRepairSpecializationMask = Specializations.ExcludedMask;
            UpdateMatrixButtonVisuals();
            ApplyFilters(window);
        }

        private static void UpdateMatrixButtonVisuals()
        {
            Image image;
            if (Buttons.TryGetValue(FilterKind.Repairability, out image)) {
                image.sprite = criteria.RepairabilityMode == RepairabilityQuickFilterMode.NonRepairableOnly
                    ? InventoryIconProvider.GetRedRepairWrenchIcon()
                    : InventoryIconProvider.GetWhiteRepairWrenchIcon();
                image.color = criteria.UsesRepairabilityFilter || Specializations.HasAny
                    ? EnabledColor : DisabledColor;
            }
            if (Buttons.TryGetValue(FilterKind.Shop, out image))
                image.color = ShopFilters.HasAny ? EnabledColor : DisabledColor;
        }

        private static void DestroyFilterUi()
        {
            foreach (Image image in Buttons.Values) {
                if (image != null)
                    InventoryFilterManager.UnregisterQuickFilterMenu(image.GetComponent<Button>());
            }
            Buttons.Clear();
            if (filterRoot != null) {
                filterRoot.SetActive(false);
                UnityEngine.Object.Destroy(filterRoot);
            }
            filterRoot = null;
        }

        private static void ApplyFilters(ShopListWindow window)
        {
            if (window == null || window != activeWindow)
                return;

            ShoppingListBackend.RebuildSourceOrder();
            List<ShoppingListBackendEntry> source =
                ShoppingListBackend.GetSourceEntriesSnapshot();
            Dictionary<string, List<Item>> matchingStock =
                criteria.UsesQualityFilter ? CollectMatchingStock() : null;
            List<ShoppingListBackendEntry> filtered =
                new List<ShoppingListBackendEntry>(source.Count);
            foreach (ShoppingListBackendEntry entry in source) {
                if (entry != null && IsEntryVisible(entry.Data, matchingStock))
                    filtered.Add(entry);
            }
            ShoppingListBackend.SetFilteredDisplay(filtered);
        }

        internal static void RefreshStockFilters()
        {
            if (IsEnabled && activeWindow != null &&
                (criteria.UsesOwnedFilter || criteria.UsesQualityFilter))
                ApplyFilters(activeWindow);
        }

        private static bool HasActiveFilters()
        {
            return criteria.HasAnyFilter || ShopFilters.HasAny;
        }

        private static bool IsEntryVisible(ShopListItemData data,
            Dictionary<string, List<Item>> matchingStock)
        {
            if (data == null || string.IsNullOrEmpty(data.ID))
                return false;

            if (criteria.UsesRepairabilityFilter &&
                PartRepairabilityRules.IsRepairable(data.ID) !=
                    (criteria.RepairabilityMode == RepairabilityQuickFilterMode.RepairGroupOnly))
                return false;
            if (criteria.UsesRepairSpecializationFilter) {
                int mask = GameplayRepairSkillBridge.GetRepairSpecializationMask(data.ID);
                if ((mask & Specializations.RequiredMask) != Specializations.RequiredMask ||
                    (mask & Specializations.ExcludedMask) != 0)
                    return false;
            }
            if (criteria.UsesTuningFilter && PartFilterRules.IsTuned(data.ID) !=
                (criteria.TuningMode == TuningQuickFilterMode.TunedOnly))
                return false;
            if (ShopFilters.HasAny) {
                int mask;
                TryGetShopMask(data, out mask);
                if ((mask & ShopFilters.ExcludedMask) != 0 ||
                    (ShopFilters.RequiredMask != 0 && (mask & ShopFilters.RequiredMask) == 0))
                    return false;
            }

            ShopListItemDataEx additional = data.AdditionalData;
            int et = additional != null ? additional.ET : 0;
            int profile = additional != null ? additional.Profile : 0;
            int size = additional != null ? additional.Size : 0;
            int width = additional != null ? additional.Width : 0;
            if (criteria.UsesQualityFilter)
                return criteria.OwnedMode != OwnedQuickFilterMode.Missing &&
                    HasMatchingStock(data.ID, et, profile, size, width, matchingStock);
            if (!criteria.UsesOwnedFilter)
                return true;

            bool owned = OwnedPartCache.GetConditionBreakdown(
                data.ID, et, profile, size, width).Total > 0;
            return owned == (criteria.OwnedMode == OwnedQuickFilterMode.Owned);
        }

        private static bool HasMatchingStock(string id, int et, int profile,
            int size, int width, Dictionary<string, List<Item>> matchingStock)
        {
            List<Item> items;
            if (!matchingStock.TryGetValue(id, out items))
                return false;
            if (!PartIdentityComparer.HasWheelParameters(id))
                return items.Count > 0;
            foreach (Item item in items) {
                if (PartIdentityComparer.MatchesPurchase(item.ID,
                        item.WheelData.ET, item.WheelData.Profile,
                        item.WheelData.Size, item.WheelData.Width,
                        id, et, profile, size, width, false))
                    return true;
            }
            return false;
        }

        private static Dictionary<string, List<Item>> CollectMatchingStock()
        {
            var result = new Dictionary<string, List<Item>>(StringComparer.Ordinal);
            var stockCriteria = new PartFilterCriteria {
                QualityMode = criteria.QualityMode,
            };
            Inventory inventory = Singleton<Inventory>.Instance;
            if (inventory != null && inventory.items != null) {
                foreach (Item item in inventory.items)
                    AddMatchingStock(result, item, stockCriteria);
            }
            Warehouse warehouse = GlobalState.GameManager != null
                ? GlobalState.GameManager.Warehouse : null;
            if (warehouse == null || warehouse.warehouseList == null)
                return result;
            var warehouses = warehouse.warehouseList;
            int count = Math.Min(Warehouse.amountOfUnlockedWarehouses, warehouses.Count);
            for (int index = 0; index < count; index++) {
                var items = warehouses[index];
                if (items == null)
                    continue;
                foreach (Item item in items)
                    AddMatchingStock(result, item, stockCriteria);
            }
            return result;
        }

        private static void AddMatchingStock(Dictionary<string, List<Item>> result,
            Item item, PartFilterCriteria stockCriteria)
        {
            if (item == null || string.IsNullOrEmpty(item.ID) ||
                !PartFilterRules.Matches(item, stockCriteria))
                return;
            List<Item> items;
            if (!result.TryGetValue(item.ID, out items)) {
                items = new List<Item>();
                result.Add(item.ID, items);
            }
            items.Add(item);
        }

        private static int GetFilterIndex(ShopType shopType)
        {
            for (int i = 0; i < FilterOrder.Length; i++) {
                if (FilterOrder[i] == shopType)
                    return i;
            }
            return -1;
        }

        private static bool TryGetShopMask(ShopListItemData data,
            out int shopMask)
        {
            shopMask = 0;
            if (data == null || string.IsNullOrEmpty(data.ID))
                return false;

            ShopListItemDataEx additional = data.AdditionalData;
            if (additional != null) {
                if (additional.Rim)
                    return TryAddShopType(ShopType.Rims, ref shopMask);
                if (additional.Tire)
                    return TryAddShopType(ShopType.Tire, ref shopMask);
                if (additional.LicensePlate)
                    return TryAddShopType(ShopType.LicensePlate, ref shopMask);
            }

            if (ItemShopMaskCache.TryGetValue(data.ID, out shopMask))
                return shopMask != 0;

            GameInventory inventory = Singleton<GameInventory>.Instance;
            if (inventory == null)
                return false;

            AddItemShopType(inventory, data.ID, ref shopMask);
            if (!data.ID.StartsWith("t_", StringComparison.Ordinal))
                AddItemShopType(inventory, "t_" + data.ID, ref shopMask);

            ItemShopMaskCache[data.ID] = shopMask;
            return shopMask != 0;
        }

        internal static bool MatchesItemShop(Item item, int requiredMask, int excludedMask)
        {
            if (requiredMask == 0 && excludedMask == 0)
                return true;
            int mask;
            if (!ExactItemShopMaskCache.TryGetValue(item.ID, out mask)) {
                mask = 0;
                GameInventory inventory = Singleton<GameInventory>.Instance;
                if (inventory != null) {
                    AddItemShopType(inventory, item.ID, ref mask);
                    ExactItemShopMaskCache[item.ID] = mask;
                }
            }
            return (mask & excludedMask) == 0 &&
                (requiredMask == 0 || (mask & requiredMask) != 0);
        }

        private static void AddItemShopType(GameInventory inventory,
            string itemID, ref int shopMask)
        {
            if (inventory == null || string.IsNullOrEmpty(itemID) ||
                !inventory.ExistsInPartProperty(itemID))
                return;

            PartProperty property = inventory.GetItemProperty(itemID);
            if (property != null) {
                if (property.SpecialGroup == SpecialGroup.Tire) {
                    TryAddShopType(ShopType.Tire, ref shopMask);
                    return;
                }
                if (property.SpecialGroup == SpecialGroup.Rim) {
                    TryAddShopType(ShopType.Rims, ref shopMask);
                    return;
                }
            }
            string shopName = GetPartPropertyShopName(property);
            if (string.IsNullOrEmpty(shopName))
                return;

            EnsureShopNameMap();
            ShopType shopType;
            if (ShopNameToType.TryGetValue(shopName, out shopType))
                TryAddShopType(shopType, ref shopMask);
        }

        private static bool TryAddShopType(ShopType shopType,
            ref int shopMask)
        {
            int filterIndex = GetFilterIndex(shopType);
            if (filterIndex < 0)
                return false;

            shopMask |= 1 << filterIndex;
            return true;
        }

        private static void EnsureShopNameMap()
        {
            if (shopNamesInitialized)
                return;

            shopNamesInitialized = true;
            for (int i = 0; i < FilterOrder.Length; i++) {
                string shopName = ShopHelper.ShopToShopName(FilterOrder[i]);
                if (!string.IsNullOrEmpty(shopName))
                    ShopNameToType[shopName] = FilterOrder[i];
            }
        }

        private static string GetPartPropertyShopName(PartProperty property)
        {
            if (property == null)
                return null;

            try {
                object value = PartPropertyShopNameProperty != null
                    ? PartPropertyShopNameProperty.GetValue(property, null)
                    : PartPropertyShopNameField != null
                        ? PartPropertyShopNameField.GetValue(property)
                        : null;
                return value != null ? value.ToString() : null;
            } catch {
                return null;
            }
        }

    }
}
