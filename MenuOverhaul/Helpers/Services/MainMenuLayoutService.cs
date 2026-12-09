using EFT;
using EFT.UI;
using MenuOverhaul.Infrastructure.Diagnostics;
using MenuOverhaul.Infrastructure.Lifecycle;
using MenuOverhaul.Utils;
using SPTushonka.Reflection.Utils;
using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using MenuOverhaul.Helpers;

namespace MenuOverhaul.Helpers.Services
{
    internal static class MainMenuLayoutService
    {
        public static void ApplyMainMenuLayout(MenuScreen menuScreen)
        {
            MenuLifecycleCoordinator.EnsureScreenSubscription();
            MenuLifecycleCoordinator.EnsureLayoutSettingsSubscription();
            MenuScreenVisibilityPolicy.MarkMainMenuActive();

            HideMenuWarnings(menuScreen);
            AdjustBattlePassPosition();
            UpdateFactionLogo();
            UpdatePrestigeIcon();
        }

        public static void SubscribeToLayoutSettingsChanges()
        {
            Settings.PositionPlayButtonHorizontal.SettingChanged += OnButtonGroupPositionChanged;
            Settings.PositionCharacterButtonHorizontal.SettingChanged += OnButtonGroupPositionChanged;
            Settings.PositionTradeButtonHorizontal.SettingChanged += OnButtonGroupPositionChanged;
            Settings.PositionHideoutButtonHorizontal.SettingChanged += OnButtonGroupPositionChanged;
            Settings.PositionExitButtonHorizontal.SettingChanged += OnButtonGroupPositionChanged;
            Settings.EnableMenuButtonIcons.SettingChanged += OnMenuIconVisibilityChanged;

            Settings.PositionBattlePassHorizontal.SettingChanged += OnBattlePassPositionChanged;
            Settings.PositionBattlePassVertical.SettingChanged += OnBattlePassPositionChanged;

            Settings.ButtonVerticalSpacing.SettingChanged += OnButtonGroupPositionChanged;
            Settings.ButtonIconScale.SettingChanged += OnButtonGroupPositionChanged;
            Settings.ButtonIconPositionX.SettingChanged += OnButtonGroupPositionChanged;
            Settings.ButtonIconPositionY.SettingChanged += OnButtonGroupPositionChanged;
            Settings.ButtonTextScale.SettingChanged += OnButtonGroupPositionChanged;
            Settings.ButtonTextPositionX.SettingChanged += OnButtonGroupPositionChanged;
            Settings.ButtonTextPositionY.SettingChanged += OnButtonGroupPositionChanged;
        }

        public static void UnsubscribeFromLayoutSettingsChanges()
        {
            Settings.PositionPlayButtonHorizontal.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.PositionCharacterButtonHorizontal.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.PositionTradeButtonHorizontal.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.PositionHideoutButtonHorizontal.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.PositionExitButtonHorizontal.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.EnableMenuButtonIcons.SettingChanged -= OnMenuIconVisibilityChanged;

            Settings.PositionBattlePassHorizontal.SettingChanged -= OnBattlePassPositionChanged;
            Settings.PositionBattlePassVertical.SettingChanged -= OnBattlePassPositionChanged;

            Settings.ButtonVerticalSpacing.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.ButtonIconScale.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.ButtonIconPositionX.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.ButtonIconPositionY.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.ButtonTextScale.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.ButtonTextPositionX.SettingChanged -= OnButtonGroupPositionChanged;
            Settings.ButtonTextPositionY.SettingChanged -= OnButtonGroupPositionChanged;
        }

        private static void HideMenuWarnings(MenuScreen menuScreen)
        {
            if (menuScreen == null) return;
            MainMenuLayoutRuntime.HideGameObject(menuScreen, MenuOverhaulConstants.MenuScreen.WarningField);
        }

        private static void AdjustBattlePassPosition()
        {
            GameObject menuScreen = GameObject.Find(MenuOverhaulConstants.MenuScreen.ScenePath);
            if (menuScreen == null) return;

            RectTransform menuRect = menuScreen.GetComponent<RectTransform>();
            float screenWidth = menuRect != null ? menuRect.rect.width : Screen.width;
            float screenHeight = menuRect != null ? menuRect.rect.height : Screen.height;

            var transforms = menuScreen.GetComponentsInChildren<RectTransform>(true);
            foreach (var t in transforms)
            {
                if (t.name.ToLower().Contains("kord") || t.name.ToLower().Contains("breach") || t.name.ToLower().Contains("season"))
                {
                    Transform parent = t.parent;
                    while (parent != null)
                    {
                        var layoutGroup = parent.GetComponent<LayoutGroup>();
                        if (layoutGroup != null) layoutGroup.enabled = false;
                        var csf = parent.GetComponent<ContentSizeFitter>();
                        if (csf != null) csf.enabled = false;
                        parent = parent.parent;
                    }

                    t.anchorMin = new Vector2(0f, 1f);
                    t.anchorMax = new Vector2(0f, 1f);
                    t.pivot = new Vector2(0.5f, 0.5f);

                    float xPos = screenWidth * Settings.PositionBattlePassHorizontal.Value;
                    float yPos = -screenHeight * Settings.PositionBattlePassVertical.Value;

                    t.anchoredPosition = new Vector2(xPos, yPos);
                }
            }
        }

        public static bool UpdateFactionLogo()
        {
            var profile = PatchConstants.BackEndSession?.Profile;
            if (profile == null) return false;

            GameObject menuScreenObj = GameObject.Find(MenuOverhaulConstants.MenuScreen.ScenePath);
            if (menuScreenObj == null) return false;

            Transform menuSideImage = null;
            foreach (var t in menuScreenObj.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "SideImage" && t.parent != null && t.parent.name == "SideImageHolder")
                {
                    menuSideImage = t;
                    break;
                }
            }
            if (menuSideImage == null) return false;

            Image menuImg = menuSideImage.GetComponent<Image>();
            if (menuImg == null) return false;

            bool targetIsBear = profile.Side.ToString().ToLower().Contains("bear");

            if (menuImg.sprite != null)
            {
                string currentName = menuImg.sprite.name.ToLower();
                if (targetIsBear && currentName.Contains("bear")) return true;
                if (!targetIsBear && currentName.Contains("usec")) return true;
            }

            Sprite correctSprite = null;
            GameObject invScreenObj = GameObject.Find("Common UI/Common UI/InventoryScreen");
            if (invScreenObj != null)
            {
                foreach (var t in invScreenObj.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "SideImage" && t.parent != null && t.parent.name == "SideImageHolder")
                    {
                        var invImg = t.GetComponent<Image>();
                        if (invImg != null && invImg.sprite != null)
                        {
                            string invName = invImg.sprite.name.ToLower();
                            if (targetIsBear && invName.Contains("bear")) { correctSprite = invImg.sprite; break; }
                            if (!targetIsBear && invName.Contains("usec")) { correctSprite = invImg.sprite; break; }
                        }
                    }
                }
            }

            if (correctSprite == null)
            {
                string iconName = targetIsBear ? "bear_logo" : "usec_logo";
                string iconsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "BepInEx", "plugins", "MenuOverhaul", "Resources", "icons");
                correctSprite = UIAssetLoader.LoadSpriteFromDirectory(iconsDir, iconName);
            }

            if (correctSprite == null) return false;

            menuImg.sprite = correctSprite;
            menuImg.overrideSprite = correctSprite;
            menuImg.preserveAspect = true;
            menuImg.color = Color.white;
            menuImg.raycastTarget = false;

            return true;
        }

        private static void OnBattlePassPositionChanged(object sender, EventArgs e) => AdjustBattlePassPosition();
        private static void OnMenuIconVisibilityChanged(object sender, EventArgs e) => MainMenuButtonsService.UpdateMenuIconVisibility();

        private static void OnButtonGroupPositionChanged(object sender, EventArgs e)
        {
            ButtonHoverEffects.ClearCache();

            GameObject menuScreenObj = GameObject.Find(MenuOverhaulConstants.MenuScreen.ScenePath);
            if (menuScreenObj != null)
            {
                MenuScreen menuScreen = menuScreenObj.GetComponent<MenuScreen>();
                if (menuScreen != null)
                {
                    MainMenuButtonsService.ApplyMainMenuButtons(menuScreen);

                    Canvas.ForceUpdateCanvases();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(menuScreenObj.GetComponent<RectTransform>());
                }
            }
        }

        public static bool UpdatePrestigeIcon()
        {
            var profile = PatchConstants.BackEndSession?.Profile;
            if (profile == null) return false;

            GameObject menuScreenObj = GameObject.Find(MenuOverhaulConstants.MenuScreen.ScenePath);
            if (menuScreenObj == null) return false;

            Transform menuHolder = null;
            foreach (var t in menuScreenObj.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "PrestigeImageHolder")
                {
                    menuHolder = t;
                    break;
                }
            }
            if (menuHolder == null) return false;

            int prestigeLevel = GetPrestigeLevel(profile);

            if (prestigeLevel <= 0)
            {
                menuHolder.gameObject.SetActive(false);
                return true;
            }

            Sprite sprite = GetPrestigeSpriteFromGame(prestigeLevel);

            if (sprite == null)
            {
                GameObject invScreenObj = GameObject.Find("Common UI/Common UI/InventoryScreen");
                if (invScreenObj != null)
                {
                    foreach (var t in invScreenObj.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "PrestigeImage" && t.parent != null && t.parent.name == "PrestigeImageHolder")
                        {
                            var invImg = t.GetComponent<Image>();
                            if (invImg != null && invImg.sprite != null)
                            {
                                sprite = invImg.sprite;
                                break;
                            }
                        }
                    }
                }
            }

            if (sprite == null) return false;

            menuHolder.gameObject.SetActive(true);

            Transform menuImage = menuHolder.Find("PrestigeImage");
            if (menuImage != null)
            {
                Image img = menuImage.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = sprite;
                    img.overrideSprite = sprite;
                    img.preserveAspect = true;
                    img.color = Color.white;
                    img.raycastTarget = false;
                }
            }
            else
            {
                Image img = menuHolder.GetComponentInChildren<Image>(true);
                if (img != null)
                {
                    img.sprite = sprite;
                    img.overrideSprite = sprite;
                    img.preserveAspect = true;
                    img.color = Color.white;
                    img.raycastTarget = false;
                }
            }

            Transform sideHolder = menuHolder.parent?.Find("SideImageHolder");
            if (sideHolder != null)
            {
                var sideRect = sideHolder.GetComponent<RectTransform>();
                var holderRect = menuHolder.GetComponent<RectTransform>();
                if (sideRect != null && holderRect != null)
                {
                    float sideW = sideRect.rect.width;
                    float sideH = sideRect.rect.height;
                    if (sideW <= 1f) sideW = 64f;
                    if (sideH <= 1f) sideH = 64f;

                    holderRect.sizeDelta = new Vector2(sideW, sideH);
                    holderRect.anchorMin = sideRect.anchorMin;
                    holderRect.anchorMax = sideRect.anchorMax;
                    holderRect.pivot = sideRect.pivot;
                    holderRect.anchoredPosition = sideRect.anchoredPosition + new Vector2(0f, -sideH * 0.9f);

                    var holderLe = menuHolder.GetComponent<LayoutElement>();
                    if (holderLe == null) holderLe = menuHolder.gameObject.AddComponent<LayoutElement>();
                    holderLe.preferredWidth = sideW;
                    holderLe.preferredHeight = sideH;
                    holderLe.minWidth = sideW;
                    holderLe.minHeight = sideH;
                    holderLe.flexibleWidth = 0f;
                    holderLe.flexibleHeight = 0f;

                    if (menuImage != null)
                    {
                        var imgRect = menuImage.GetComponent<RectTransform>();
                        if (imgRect != null)
                        {
                            imgRect.anchorMin = Vector2.zero;
                            imgRect.anchorMax = Vector2.one;
                            imgRect.offsetMin = Vector2.zero;
                            imgRect.offsetMax = Vector2.zero;
                        }
                        var imgLe = menuImage.GetComponent<LayoutElement>();
                        if (imgLe != null)
                        {
                            imgLe.preferredWidth = sideW;
                            imgLe.preferredHeight = sideH;
                            imgLe.minWidth = sideW;
                            imgLe.minHeight = sideH;
                        }
                    }

                    var parentRect = menuHolder.parent as RectTransform;
                    if (parentRect != null)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
                    }
                }
            }

            foreach (var t in menuHolder.GetComponentsInChildren<Transform>(true))
            {
                if (t == menuHolder) continue;
                if (t.name == "PrestigeImage") continue;

                string n = t.name.ToLower();
                if (n.Contains("frame") || n.Contains("background") || n.Contains("bg") ||
                    n.Contains("border") || n.Contains("header") || n.Contains("slot"))
                {
                    t.gameObject.SetActive(false);
                }
            }

            foreach (var comp in menuHolder.GetComponents<Component>())
            {
                if (comp != null && comp.GetType().Name == "NonDrawingGraphic")
                {
                    var behaviour = comp as Behaviour;
                    if (behaviour != null) behaviour.enabled = false;
                }
            }

            return true;
        }

        private static int GetPrestigeLevel(Profile profile)
        {
            if (profile == null) return 0;
            try
            {
                var prop = typeof(Profile).GetProperty("PrestigeLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null && prop.GetValue(profile) is int level && level > 0)
                    return level;

                if (profile.Info != null)
                {
                    var infoProp = profile.Info.GetType().GetProperty("SelectedPrestigeLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (infoProp != null && infoProp.GetValue(profile.Info) is int selectedLevel && selectedLevel > 0)
                        return selectedLevel;
                }
            }
            catch { }
            return 0;
        }

        private static Sprite GetPrestigeSpriteFromGame(int level)
        {
            if (level <= 0) return null;
            var profile = PatchConstants.BackEndSession?.Profile;
            if (profile?.Info == null) return null;

            try
            {
                var gameModeProp = typeof(ProfileInfo).GetProperty("SelectedPrestigeGameMode", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (gameModeProp == null) return null;
                var gameMode = gameModeProp.GetValue(profile.Info);
                if (gameMode == null) return null;

                var settingsArray = Resources.FindObjectsOfTypeAll<EFT.UI.ChatSpecialIconSettings>();
                if (settingsArray == null || settingsArray.Length == 0) return null;
                var settings = settingsArray[0];
                if (settings == null) return null;

                var method = typeof(EFT.UI.ChatSpecialIconSettings).GetMethod("GetPrestigeIcons", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (method == null) return null;

                var dictionary = method.Invoke(settings, new object[] { gameMode });
                if (dictionary == null) return null;

                var dictType = dictionary.GetType();
                var itemProp = dictType.GetProperty("Item", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, typeof(EFT.UI.PrestigeIconsData), new[] { typeof(int) }, null);

                if (itemProp != null)
                {
                    var iconsData = itemProp.GetValue(dictionary, new object[] { level }) as EFT.UI.PrestigeIconsData;
                    if (iconsData != null)
                    {
                        if (iconsData.BigIcon != null) return iconsData.BigIcon;
                        if (iconsData.SmallIcon != null) return iconsData.SmallIcon;
                    }
                }
            }
            catch { }
            return null;
        }
    }
}