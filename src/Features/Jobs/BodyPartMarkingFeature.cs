using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Serialization;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

#if NET6_0_OR_GREATER
using Il2Cpp;
using Il2CppCMS.UI.Logic.CarInfo;
using Il2CppCMS.UI.Logic.Tabs.CarInfo;
#else
using CMS;
using CMS.UI.Logic.CarInfo;
using CMS.UI.Logic.Tabs.CarInfo;
#endif

namespace Cms21UiPlus
{
    /// <summary>Adds marking and cyan highlighting for body parts in repair jobs.</summary>
    [HarmonyPatch]
    public static class BodyPartMarkingFeature
    {
        private const int BodyMaskMarkerIndex = 0;
        private const int BodyMaskLength = 9;

        [DataContract]
        private sealed class MarkingUserData
        {
            public MarkingUserData() { }

            [DataMember]
            public Dictionary<string, List<string>> BodyMarking =
                new Dictionary<string, List<string>>();
        }

        private static readonly ProfileUserData<MarkingUserData> MarkingData =
            new ProfileUserData<MarkingUserData>();
        private static readonly Dictionary<int, string> RestoredVehicles =
            new Dictionary<int, string>();

        internal static void SaveMarkingUserData()
        {
            MarkingData.Save();
        }

        private static string GetVehicleStorageKey(CarLoader loader)
        {
            if (loader == null || !loader.IsCarLoaded() || loader.LicensePlatesData == null)
                return null;
            string plate = loader.LicensePlatesData.FactoryLicensePlateNumber;
            if (string.IsNullOrEmpty(plate))
                return null;
            return loader.carToLoad + "|" + loader.ConfigVersion + "|" + plate;
        }

        private static string GetBodySlotStorageKey(CarPart part)
        {
            return part.handle != null ? part.handle.name : part.name;
        }

        private static Dictionary<string, List<string>> GetBodyMarkingData()
        {
            MarkingUserData data = MarkingData.Current;
            if (data.BodyMarking == null)
                data.BodyMarking = new Dictionary<string, List<string>>();
            return data.BodyMarking;
        }

        private static void StoreBodyMark(CarLoader loader, CarPart part, bool marked)
        {
            string vehicleKey = GetVehicleStorageKey(loader);
            string slotKey = GetBodySlotStorageKey(part);
            if (string.IsNullOrEmpty(vehicleKey) || string.IsNullOrEmpty(slotKey))
                return;
            var data = GetBodyMarkingData();
            List<string> parts;
            if (!data.TryGetValue(vehicleKey, out parts)) {
                if (!marked)
                    return;
                parts = new List<string>();
                data.Add(vehicleKey, parts);
            }
            if (marked) {
                if (parts.Contains(slotKey))
                    return;
                parts.Add(slotKey);
            } else {
                if (!parts.Remove(slotKey))
                    return;
                if (parts.Count == 0)
                    data.Remove(vehicleKey);
            }
            MarkingData.MarkDirty();
        }

        private static bool RestoreBodyMarks(CarLoader loader)
        {
            string key = GetVehicleStorageKey(loader);
            List<string> parts;
            if (string.IsNullOrEmpty(key) ||
                !GetBodyMarkingData().TryGetValue(key, out parts) || parts == null)
                return false;
            string binding = key + "|" + ReadBodyVehicleGuid(loader);
            int id = loader.GetInstanceID();
            string previous;
            if (RestoredVehicles.TryGetValue(id, out previous) && previous == binding)
                return parts.Count != 0;
            RestoredVehicles[id] = binding;
            foreach (CarPart part in loader.GetCarParts()) {
                if (part == null || !parts.Contains(GetBodySlotStorageKey(part)))
                    continue;
                WriteBodyMark(part, true);
                hasActiveHighlights = true;
            }
            return parts.Count != 0;
        }

        private static bool IsBodyPartMarked(CarPart carPart)
        {
            string mask = carPart.AdditionalString;
            return !string.IsNullOrEmpty(mask) && mask[BodyMaskMarkerIndex] == '1';
        }

        private static string ReadBodyVehicleGuid(CarLoader loader)
        {
            try {
                return loader.GetGUID().ToString("D");
            } catch (Exception exception) {
                return "<" + exception.GetType().Name + ": " + exception.Message + ">";
            }
        }

        private static void WriteBodyMark(CarPart carPart, bool marked)
        {
            string previous = carPart.AdditionalString;
            string remainder = string.IsNullOrEmpty(previous) ?
                new string('0', BodyMaskLength - 1) : previous.Substring(1);
            carPart.AdditionalString = (marked ? "1" : "0") + remainder;
        }

        private static void SetBodyPartMarked(CarLoader carLoader, CarPart carPart, bool marked)
        {
            WriteBodyMark(carPart, marked);
            StoreBodyMark(carLoader, carPart, marked);
            if (!marked && carPart.handle != null) {
                InteractiveObject interactive = carPart.handle.GetComponent<InteractiveObject>();
                if (interactive != null)
                    interactive.HighlightNone();
            }
        }

        private sealed class CallbackBinding
        {
            public InteractiveObject Interactive;
            public Il2CppSystem.Action Previous;
        }

        private static readonly Dictionary<int, CallbackBinding> CallbackBindings =
            new Dictionary<int, CallbackBinding>();

        private static bool hasActiveHighlights;
        private static GameObject lastMouseOverObject;
        private static int highlightWorkerGeneration = -1;
        private static int highlightRequestVersion;
        private static int garageGeneration;

        private static bool IsEnabled {
            get {
                return GlobalState.IsGarageSceneActive && Main.SettingsEntry != null &&
                    Main.SettingsEntry.Value.markBodyParts;
            }
        }

        public static void OnGarageSceneUnloaded()
        {
            garageGeneration++;
            highlightRequestVersion++;
            hasActiveHighlights = false;
            lastMouseOverObject = null;
            RestoredVehicles.Clear();

            foreach (CallbackBinding binding in CallbackBindings.Values) {
                if (binding.Interactive != null)
                    binding.Interactive.OnTakeOnFinished = binding.Previous;
            }
            CallbackBindings.Clear();
        }

        [HarmonyPatch(typeof(GameMode), "SetCurrentMode", new Type[] { typeof(gameMode) })]
        [HarmonyPostfix]
        private static void SaveAfterUiMode(GameMode __instance)
        {
            if (__instance.GetCurrentMode() != gameMode.UI)
                SaveMarkingUserData();
        }

        [HarmonyPatch(typeof(GameScript), nameof(GameScript.SetIOMouseOver))]
        [HarmonyPostfix]
        public static void GameScriptSetIOMouseOverPostfix(GameObject go)
        {
            RefreshWhenMouseTargetChanges(go);
        }

        [HarmonyPatch(typeof(GameScript), nameof(GameScript.SetIOMouseOverNull))]
        [HarmonyPostfix]
        public static void GameScriptSetIOMouseOverNullPostfix()
        {
            RefreshWhenMouseTargetChanges(null);
        }

        [HarmonyPatch(typeof(PartListItem), nameof(PartListItem.SetupPartData))]
        [HarmonyPrefix]
        public static void PartListItemSetupPartDataPrefix(CarInfoPart part)
        {
            if (!IsEnabled || part == null || GlobalState.GameManager == null)
                return;

            try {
                GameScript gameScript = GameScript.Get();
                if (gameScript == null)
                    return;

                CarLoader carLoader = gameScript.GetIOMouseOverCarLoader2();
                if (carLoader == null)
                    return;
                RestoreBodyMarks(carLoader);

                Job job = GlobalState.GameManager.OrderGenerator.GetJobForCarLoader(
                    CarLoaderPlaces.Get().GetCarLoaderId(carLoader));
                if (job == null)
                    return;

                foreach (JobTask task in job.jobTasks) {
                    if (task.type != "Body")
                        continue;

                    foreach (JobPart jobPart in task.Parts) {
                        if (jobPart.Name != part.Name)
                            continue;

                        CarPart carPart = carLoader.GetCarPart(jobPart.ID);
                        if (carPart == null)
                            continue;

                        part.CanBeMarked = true;
                        if (part.MarkAction == null) {
                            part.MarkAction = new Action<bool>(marked => {
                                SetBodyPartMarked(carLoader, carPart, marked);
                                if (marked)
                                    hasActiveHighlights = true;
                                RequestHighlightRefresh();
                            });
                        }

                        part.IsMarked = IsBodyPartMarked(carPart);
                        if (part.IsMarked) {
                            hasActiveHighlights = true;
                        }
                    }
                }
            } catch (Exception exception) {
                ModLogger.Log("[Jobs] Failed to configure body-part marking." +
                    Environment.NewLine + exception, Types.LoggingLevels.Error);
            }
        }

        private static void RefreshWhenMouseTargetChanges(GameObject current)
        {
            if (!IsEnabled || lastMouseOverObject == current)
                return;

            lastMouseOverObject = current;
            if (hasActiveHighlights || GetBodyMarkingData().Count != 0)
                RequestHighlightRefresh();
        }

        private static void RequestHighlightRefresh()
        {
            highlightRequestVersion++;
            int generation = garageGeneration;
            if (highlightWorkerGeneration == generation)
                return;

            highlightWorkerGeneration = generation;
            MelonCoroutines.Start(UpdateBodyPartHighlights(generation));
        }

        private static IEnumerator UpdateBodyPartHighlights(int generation)
        {
            int processedVersion = -1;
            try {
                while (IsEnabled && generation == garageGeneration &&
                    processedVersion != highlightRequestVersion) {
                    processedVersion = highlightRequestVersion;
                    yield return new WaitForEndOfFrame();
                    if (!IsEnabled || generation != garageGeneration)
                        yield break;

                    RefreshHighlightsOnce();
                }
            } finally {
                if (highlightWorkerGeneration == generation)
                    highlightWorkerGeneration = -1;
                if (IsEnabled && generation == garageGeneration &&
                    processedVersion != highlightRequestVersion)
                    RequestHighlightRefresh();
            }
        }

        private static void RefreshHighlightsOnce()
        {
            GameScript gameScript = GameScript.Get();
            CarLoader carLoader = gameScript != null
                ? gameScript.GetIOMouseOverCarLoader2()
                : null;
            if (carLoader == null)
                return;
            if (!RestoreBodyMarks(carLoader) && !hasActiveHighlights)
                return;

            bool anyMarked = false;
            foreach (CarPart carPart in carLoader.GetCarParts()) {
                try {
                    if (carPart == null || carPart.handle == null ||
                        !IsBodyPartMarked(carPart))
                        continue;

                    InteractiveObject interactive =
                        carPart.handle.GetComponent<InteractiveObject>();
                    if (interactive == null)
                        continue;

                    anyMarked = true;
                    interactive.HighlightAll(Color.cyan);
                    ConfigureFinishedBodyPartUnmark(
                        carLoader, carPart, interactive);
                } catch (Exception exception) {
                    ModLogger.Log("[Jobs] Failed to refresh body-part highlight." +
                        Environment.NewLine + exception,
                        Types.LoggingLevels.Error);
                }
            }
            hasActiveHighlights = anyMarked;
        }

        private static void ConfigureFinishedBodyPartUnmark(CarLoader carLoader,
            CarPart carPart, InteractiveObject interactive)
        {
            if (Main.SettingsEntry == null ||
                !Main.SettingsEntry.Value.unmarkFinishedParts)
                return;

            int id = interactive.GetInstanceID();
            if (CallbackBindings.ContainsKey(id))
                return;

            Il2CppSystem.Action previous = interactive.OnTakeOnFinished;
            CallbackBindings[id] = new CallbackBinding {
                Interactive = interactive,
                Previous = previous
            };

            interactive.OnTakeOnFinished = new Action(delegate {
                if (previous != null)
                    previous.Invoke();

                UnmarkFinishedPart(carLoader, carPart);
            });
        }

        private static void UnmarkFinishedPart(CarLoader carLoader, CarPart carPart)
        {
            if (!IsEnabled || carLoader == null || carPart == null ||
                GlobalState.GameManager == null)
                return;

            Job job = GlobalState.GameManager.OrderGenerator.GetJobForCarLoader(
                CarLoaderPlaces.Get().GetCarLoaderId(carLoader));
            if (job == null)
                return;

            foreach (JobTask task in job.jobTasks) {
                if (task.type != "Body")
                    continue;

                foreach (JobPart jobPart in task.Parts) {
                    if (carPart.name == jobPart.ID && carPart.Condition > 0.99f) {
                        SetBodyPartMarked(carLoader, carPart, false);
                        RequestHighlightRefresh();
                        return;
                    }
                }
            }
        }
    }
}
