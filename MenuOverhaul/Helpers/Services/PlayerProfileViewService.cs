using EFT;
using EFT.UI;
using MenuOverhaul.Infrastructure.Diagnostics;
using MenuOverhaul.Infrastructure.Lifecycle;
using MenuOverhaul.Utils;
using SPTushonka.Reflection.Utils;
using System;
using System.Reflection;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace MenuOverhaul.Helpers.Services
{
    internal static class PlayerProfileViewService
    {
        private static bool _menuPlayerCreated;
        public static GameObject ClonedPlayerModelView;
        public static Profile _currentProfile;

        private static bool _profileSettingsSubscribed;
        private static bool _experienceEventsSubscribed;
        private static Vector2? _basePreviewViewportSize;
        private static Vector3? _basePreviewViewportScale;

        private static PlayerModelDragRotator _dragRotator;

        public static MethodBase GetMenuScreenShowTargetMethod()
        {
            return MenuGuardHelpers.GetMenuScreenShowTargetMethod();
        }

        public static void ApplyMainMenuProfileView()
        {
            if (PatchConstants.BackEndSession?.Profile != null)
            {
                _currentProfile = PatchConstants.BackEndSession.Profile;
            }

            MainMenuLayoutService.UpdateFactionLogo();
            _ = LoadPlayerModelAsync();
        }

        private static async Task LoadPlayerModelAsync()
        {
            await AddPlayerModel();
            MenuOverhaulUpdater.ExecuteOnMainThread(() =>
            {
                MenuLifecycleCoordinator.EnsureProfileSubscriptions();
                ApplyProfileViewState();
            });
        }


        public static void SubscribeToProfileSettingsChanges()
        {
            if (_profileSettingsSubscribed) return;
            Settings.PositionPlayerModelHorizontal.SettingChanged += OnPlayerModelPositionChanged;
            Settings.PositionBottomFieldHorizontal.SettingChanged += OnBottomFieldPositionChanged;
            Settings.PositionBottomFieldVertical.SettingChanged += OnBottomFieldPositionChanged;
            Settings.RotationPlayerModelHorizontal.SettingChanged += OnPlayerModelRotationChanged;
            Settings.AccentColorHex.SettingChanged += OnAccentColorChanged;
            Settings.EnableLargerPlayerModel.SettingChanged += OnLargerPlayerModelChanged;
            Settings.EnableHighQualityPlayerPreview.SettingChanged += OnPlayerPreviewQualityChanged;
            Settings.EnableDefaultPlayerAnimation.SettingChanged += OnPlayerPreviewAnimationChanged;
            Settings.CameraInventoryPositionX.SettingChanged += OnCameraInventoryTransformChanged;
            Settings.CameraInventoryPositionY.SettingChanged += OnCameraInventoryTransformChanged;
            Settings.CameraInventoryPositionZ.SettingChanged += OnCameraInventoryTransformChanged;
            Settings.CameraInventoryRotationX.SettingChanged += OnCameraInventoryTransformChanged;
            Settings.CameraInventoryRotationY.SettingChanged += OnCameraInventoryTransformChanged;
            Settings.CameraInventoryRotationZ.SettingChanged += OnCameraInventoryTransformChanged;
            _profileSettingsSubscribed = true;
        }

        public static void UnsubscribeFromProfileSettingsChanges()
        {
            if (!_profileSettingsSubscribed) return;

            Settings.PositionPlayerModelHorizontal.SettingChanged -= OnPlayerModelPositionChanged;
            Settings.PositionBottomFieldHorizontal.SettingChanged -= OnBottomFieldPositionChanged;
            Settings.PositionBottomFieldVertical.SettingChanged -= OnBottomFieldPositionChanged;
            Settings.RotationPlayerModelHorizontal.SettingChanged -= OnPlayerModelRotationChanged;
            Settings.AccentColorHex.SettingChanged -= OnAccentColorChanged;
            Settings.EnableLargerPlayerModel.SettingChanged -= OnLargerPlayerModelChanged;
            Settings.EnableHighQualityPlayerPreview.SettingChanged -= OnPlayerPreviewQualityChanged;
            Settings.EnableDefaultPlayerAnimation.SettingChanged -= OnPlayerPreviewAnimationChanged;
            Settings.CameraInventoryPositionX.SettingChanged -= OnCameraInventoryTransformChanged;
            Settings.CameraInventoryPositionY.SettingChanged -= OnCameraInventoryTransformChanged;
            Settings.CameraInventoryPositionZ.SettingChanged -= OnCameraInventoryTransformChanged;
            Settings.CameraInventoryRotationX.SettingChanged -= OnCameraInventoryTransformChanged;
            Settings.CameraInventoryRotationY.SettingChanged -= OnCameraInventoryTransformChanged;
            Settings.CameraInventoryRotationZ.SettingChanged -= OnCameraInventoryTransformChanged;
            _profileSettingsSubscribed = false;
        }

        private static Il2CppSystem.Action<int, int> _onExperienceChangedDelegate;
        public static void SubscribeToCharacterLevelUpEvent()
        {
            if (_experienceEventsSubscribed) return;
            if (_currentProfile != null && _currentProfile.Info != null)
            {
                var handler = new System.Action<int, int>(OnExperienceChanged);
                _onExperienceChangedDelegate = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<int, int>>(handler);

                var klass = Il2CppClassPointerStore<ProfileInfo>.NativeClassPtr;
                var addMethod = IL2CPP.il2cpp_class_get_method_from_name(klass, "add_OnExperienceChanged", 1);

                if (addMethod != IntPtr.Zero)
                {
                    unsafe
                    {
                        void** args = stackalloc void*[1];
                        args[0] = (void*)_onExperienceChangedDelegate.Pointer;
                        IntPtr exc = IntPtr.Zero;
                        IL2CPP.il2cpp_runtime_invoke(addMethod, _currentProfile.Info.Pointer, args, ref exc);
                    }
                }
                else
                {
                    MenuDiagnosticsLogger.Error(LogSubsystem.Profile, "Не удалось найти метод add_OnExperienceChanged в ProfileInfo.");
                }

                _experienceEventsSubscribed = true;
            }
        }

        public static void UnsubscribeFromCharacterLevelUpEvent()
        {
            if (!_experienceEventsSubscribed) return;
            if (_currentProfile != null && _currentProfile.Info != null && _onExperienceChangedDelegate != null)
            {
                var klass = Il2CppClassPointerStore<ProfileInfo>.NativeClassPtr;
                var removeMethod = IL2CPP.il2cpp_class_get_method_from_name(klass, "remove_OnExperienceChanged", 1);

                if (removeMethod != IntPtr.Zero)
                {
                    unsafe
                    {
                        void** args = stackalloc void*[1];
                        args[0] = (void*)_onExperienceChangedDelegate.Pointer;
                        IntPtr exc = IntPtr.Zero;
                        IL2CPP.il2cpp_runtime_invoke(removeMethod, _currentProfile.Info.Pointer, args, ref exc);
                    }
                }
                _experienceEventsSubscribed = false;
            }
        }

        private static void OnPlayerModelPositionChanged(object sender, EventArgs e) => UpdatePlayerModelPosition();
        private static void OnPlayerModelRotationChanged(object sender, EventArgs e) => UpdatePlayerModelRotation();
        private static void OnBottomFieldPositionChanged(object sender, EventArgs e) => BottomFieldPositionChanged();

        private static void OnAccentColorChanged(object sender, EventArgs e)
        {
            UpdateTextColors();
            MainMenuLightingService.UpdateAccentLightColor();
        }

        private static void OnLargerPlayerModelChanged(object sender, EventArgs e)
        {
            UpdatePlayerModelPosition();
            UpdateCameraPosition();
            UpdateCameraRotation();
            ConfigurePreviewRenderQuality(ClonedPlayerModelView);
        }

        private static void OnPlayerPreviewQualityChanged(object sender, EventArgs e)
        {
            ConfigurePreviewRenderQuality(ClonedPlayerModelView);
            UpdateBottomFieldScale();
        }

        private static async void OnPlayerPreviewAnimationChanged(object sender, EventArgs e)
        {
            await RefreshPlayerModel();
            UpdatePlayerModelRotation();
        }

        private static void OnCameraInventoryTransformChanged(object sender, EventArgs e)
        {
            UpdateCameraPosition();
            UpdateCameraRotation();
        }

        private static void OnExperienceChanged(int oldExperience, int newExperience)
        {
            Transform bottomFieldTransform = PlayerProfileTransformController.GetBottomFieldTransform(ClonedPlayerModelView);
            if (bottomFieldTransform != null)
            {
                UpdatePlayerStats();
            }
            else
            {
                MenuDiagnosticsLogger.WarningOnce(LogSubsystem.Profile, "Profile.Experience.BottomFieldMissing", "OnExperienceChanged - Преобразование BottomField не найдено, не удается обновить статистику игрока.");
            }
        }

        private static void UpdateTextColors() => PlayerProfileStatsController.UpdateTextColors(ClonedPlayerModelView);
        private static void UpdatePlayerModelPosition() => PlayerProfileTransformController.UpdatePlayerModelPosition(ClonedPlayerModelView);
        private static void UpdatePlayerModelRotation() => _dragRotator = PlayerProfileTransformController.UpdatePlayerModelRotation(ClonedPlayerModelView, _dragRotator);
        private static void UpdateCameraPosition() => PlayerProfileTransformController.UpdateCameraPosition(ClonedPlayerModelView);
        private static void UpdateCameraRotation() => PlayerProfileTransformController.UpdateCameraRotation(ClonedPlayerModelView);
        private static void BottomFieldPositionChanged() => PlayerProfileTransformController.UpdateBottomFieldPosition(ClonedPlayerModelView);
        private static float GetPreviewSupersampleFactor() => PlayerProfileTransformController.GetPreviewSupersampleFactor();
        private static void UpdateBottomFieldScale() => PlayerProfileTransformController.UpdateBottomFieldScale(ClonedPlayerModelView);

        private static GameObject _cachedPlayerModelViewPrefab;

        private static async Task AddPlayerModel()
        {
            if (_menuPlayerCreated && ClonedPlayerModelView != null)
            {
                await RefreshPlayerModel();
                return;
            }
            if (_menuPlayerCreated) _menuPlayerCreated = false;

            if (_cachedPlayerModelViewPrefab == null)
            {
                _cachedPlayerModelViewPrefab = GameObject.Find(MenuOverhaulConstants.PlayerModel.PlayerModelViewPrefabPath);
                if (_cachedPlayerModelViewPrefab == null)
                {
                    var allViews = Resources.FindObjectsOfTypeAll<PlayerModelView>();
                    if (allViews != null && allViews.Length > 0)
                    {
                        _cachedPlayerModelViewPrefab = allViews[0].gameObject;
                    }
                }
            }

            GameObject playerModelViewPrefab = _cachedPlayerModelViewPrefab;
            GameObject menuScreenParent = GameObject.Find(MenuOverhaulConstants.MenuScreen.ScenePath);

            if (playerModelViewPrefab == null || menuScreenParent == null) return;

            ClonedPlayerModelView = CreateClonedPlayerModelView(menuScreenParent, playerModelViewPrefab);
            if (ClonedPlayerModelView == null) return;

            _menuPlayerCreated = true;

            PlayerModelView playerModelViewScript = ClonedPlayerModelView.GetComponentInChildren<PlayerModelView>();
            if (playerModelViewScript == null)
            {
                Object.Destroy(ClonedPlayerModelView);
                _menuPlayerCreated = false;
                ClonedPlayerModelView = null;
                return;
            }

            ConfigurePlayerModelVisuals(ClonedPlayerModelView);

            GameObject playerLevelViewPrefab = GameObject.Find(MenuOverhaulConstants.PlayerModel.PlayerLevelPrefabPath);
            GameObject playerLevelIconViewPrefab = GameObject.Find(MenuOverhaulConstants.PlayerModel.PlayerLevelIconPrefabPath);
            SetupBottomField(ClonedPlayerModelView, playerLevelViewPrefab, playerLevelIconViewPrefab);

            HidePlayerModelExtraElements(ClonedPlayerModelView);

            if (_currentProfile != null)
            {
                var inv = (EFT.InventoryLogic.InventoryController)null;
                var pos = new Il2CppSystem.Nullable<UnityEngine.Vector3>();
                await playerModelViewScript.Show(_currentProfile, inv, null, 0f, pos, Settings.EnableDefaultPlayerAnimation.Value);

                MenuOverhaulUpdater.ExecuteOnMainThread(() =>
                {
                    ConfigurePreviewRenderQuality(ClonedPlayerModelView);
                });

                _ = AdjustInnerPlayerModelPositionAsync(ClonedPlayerModelView);
            }
        }

        private static GameObject CreateClonedPlayerModelView(GameObject parent, GameObject prefab)
        {
            if (parent == null || prefab == null)
            {
                MenuDiagnosticsLogger.Error(LogSubsystem.Profile, "CreateClonedPlayerModelView - Родительский объект или префаб имеет значение null.");
                return null;
            }
            GameObject instance = Object.Instantiate(prefab, parent.transform);
            instance.name = MenuOverhaulConstants.PlayerModel.MainMenuPlayerModelViewName;
            instance.SetActive(true);
            return instance;
        }

        private static void ConfigurePlayerModelVisuals(GameObject modelInstance)
        {
            if (modelInstance == null)
            {
                MenuDiagnosticsLogger.Warning(LogSubsystem.Profile, "ConfigurePlayerModelVisuals - modelInstance равен null.");
                return;
            }

            modelInstance.transform.localPosition = new Vector3(Settings.PositionPlayerModelHorizontal.Value, -150f, 0f);
            modelInstance.transform.localScale = new Vector3(1.3f, 1.3f, 1.3f);

            Transform cameraTransform = modelInstance.transform.Find(MenuOverhaulConstants.PlayerModel.CameraInventoryPath);
            if (cameraTransform != null)
            {
                UpdateCameraPosition();
                UpdateCameraRotation();
            }
            else
            {
                MenuDiagnosticsLogger.Warning(LogSubsystem.Profile, "ConfigurePlayerModelVisuals - Camera_inventory не найден в экземпляре модели игрока.");
            }

            ConfigurePreviewRenderQuality(modelInstance);
            MainMenuLightingService.SetupLights(modelInstance);
            UpdatePlayerModelRotation();
        }

        private static void ConfigurePreviewRenderQuality(GameObject modelInstance)
        {
            if (modelInstance == null) return;

            CameraImage cameraImage = modelInstance.GetComponentInChildren<CameraImage>(true);
            Transform cameraTransform = modelInstance.transform.Find(MenuOverhaulConstants.PlayerModel.CameraInventoryPath);
            Camera previewCamera = null;
            if (cameraTransform != null)
            {
                previewCamera = cameraTransform.GetComponent<Camera>();
            }

            if (cameraImage == null || previewCamera == null)
            {
                MenuDiagnosticsLogger.Warning(LogSubsystem.Profile, "ConfigurePreviewRenderQuality - Отсутствует CameraImage или Camera_inventory при предварительном просмотре модели игрока.");
                return;
            }

            RectTransform previewRect = cameraImage.GetComponent<RectTransform>();
            if (previewRect != null)
            {
                if (!_basePreviewViewportSize.HasValue)
                {
                    Vector2 detectedSize = previewRect.rect.size;
                    if (detectedSize.x <= 0f || detectedSize.y <= 0f)
                    {
                        detectedSize = previewRect.sizeDelta;
                    }

                    if (detectedSize.x > 0f && detectedSize.y > 0f)
                    {
                        _basePreviewViewportSize = detectedSize;
                    }
                }

                if (!_basePreviewViewportScale.HasValue)
                {
                    _basePreviewViewportScale = previewRect.localScale;
                }

                if (_basePreviewViewportSize.HasValue && _basePreviewViewportScale.HasValue)
                {
                    float previewSupersampleFactor = GetPreviewSupersampleFactor();

                    Vector2 baseSize = _basePreviewViewportSize.Value;
                    previewRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, baseSize.x * previewSupersampleFactor);
                    previewRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, baseSize.y * previewSupersampleFactor);

                    Vector3 baseScale = _basePreviewViewportScale.Value;
                    previewRect.localScale = new Vector3(baseScale.x / previewSupersampleFactor, baseScale.y / previewSupersampleFactor, baseScale.z);
                }
            }

            int qualityAA = QualitySettings.antiAliasing;
            int resolvedAA = qualityAA <= 1
                ? (Settings.EnableHighQualityPlayerPreview.Value ? 8 : 1)
                : qualityAA;
            if (resolvedAA != 1 && resolvedAA != 2 && resolvedAA != 4 && resolvedAA != 8)
            {
                resolvedAA = Settings.EnableHighQualityPlayerPreview.Value ? 8 : 1;
            }

            cameraImage.TextureDepth = 24;
            cameraImage.TextureFormat = RenderTextureFormat.ARGB32;
            cameraImage.RenderTextureReadWrite = RenderTextureReadWrite.Default;
            cameraImage.Antialiasing = resolvedAA;

            previewCamera.allowMSAA = true;

            cameraImage.InitCamera(previewCamera);
        }

        private static void SetupBottomField(GameObject modelInstance, GameObject playerLevelViewPrefab, GameObject playerLevelIconViewPrefab)
        {
            if (modelInstance == null) return;

            Transform bottomFieldTransform = modelInstance.transform.Find(MenuOverhaulConstants.PlayerModel.BottomFieldName);
            if (bottomFieldTransform == null)
            {
                MenuDiagnosticsLogger.Error(LogSubsystem.Profile, "SetupBottomField - Преобразование BottomField не найдено в modelInstance.");
                return;
            }

            RectTransform bftRect = bottomFieldTransform.GetComponent<RectTransform>();
            if (bftRect == null)
            {
                MenuDiagnosticsLogger.Error(LogSubsystem.Profile, "SetupBottomField - RectTransform не найден на BottomField. Не удается настроить макет.");
                return;
            }
            ConfigureBottomFieldLayout(bottomFieldTransform, bftRect);
            RemoveDynamicBottomFieldChildren(bottomFieldTransform);

            GameObject levelInfoRow = CreateLevelInfoRow(bottomFieldTransform, playerLevelViewPrefab, playerLevelIconViewPrefab);
            GameObject nicknameTextGo = CreateNicknameRow(bottomFieldTransform);
            GameObject experienceRow = CreateExperienceRow(bottomFieldTransform);

            DisableOriginalNicknameAndKarma(bottomFieldTransform);
            SetBottomFieldRowOrder(levelInfoRow, nicknameTextGo, experienceRow);

            UpdatePlayerStats();
        }

        private static void ConfigureBottomFieldLayout(Transform bottomFieldTransform, RectTransform bftRect)
        {
            bftRect.anchorMin = new Vector2(0, 1);
            bftRect.anchorMax = new Vector2(0, 1);
            bftRect.pivot = new Vector2(0, 1);
            bftRect.sizeDelta = new Vector2(0, 0);

            ContentSizeFitter bftCsf = bottomFieldTransform.GetComponent<ContentSizeFitter>();
            if (bftCsf == null) bftCsf = bottomFieldTransform.gameObject.AddComponent<ContentSizeFitter>();
            bftCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            bftCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            VerticalLayoutGroup bftVlg = bottomFieldTransform.GetComponent<VerticalLayoutGroup>();
            if (bftVlg != null)
            {
                bftVlg.childAlignment = TextAnchor.UpperRight;
                bftVlg.spacing = 15f;
                bftVlg.padding = new RectOffset(0, 0, 0, 0);
                bftVlg.childForceExpandHeight = false;
                bftVlg.childControlHeight = true;
                bftVlg.childForceExpandWidth = false;
                bftVlg.childControlWidth = true;
            }
            else
            {
                MenuDiagnosticsLogger.Warning(LogSubsystem.Profile, "SetupBottomField - Компонент VerticalLayoutGroup не найден в BottomField. Возможно, макет строк задан неверно.");
            }

            float compensatedBottomFieldScale = 0.6f * GetPreviewSupersampleFactor();
            bottomFieldTransform.localScale = new Vector3(compensatedBottomFieldScale, compensatedBottomFieldScale, compensatedBottomFieldScale);
            bottomFieldTransform.localPosition = new Vector3(Settings.PositionBottomFieldHorizontal.Value, Settings.PositionBottomFieldVertical.Value, 0f);
        }

        private static void RemoveDynamicBottomFieldChildren(Transform bottomFieldTransform)
        {
            DestroyBottomFieldChildIfExists(bottomFieldTransform, MenuOverhaulConstants.BottomFieldUi.LevelGroup);
            DestroyBottomFieldChildIfExists(bottomFieldTransform, MenuOverhaulConstants.BottomFieldUi.LevelInfoRow);
            DestroyBottomFieldChildIfExists(bottomFieldTransform, MenuOverhaulConstants.BottomFieldUi.NicknameText);
            DestroyBottomFieldChildIfExists(bottomFieldTransform, MenuOverhaulConstants.BottomFieldUi.ExperienceRow);
            DestroyBottomFieldChildIfExists(bottomFieldTransform, MenuOverhaulConstants.BottomFieldUi.SpacerLevelInfoNickname);
            DestroyBottomFieldChildIfExists(bottomFieldTransform, MenuOverhaulConstants.BottomFieldUi.SpacerNicknameExperience);
            DestroyBottomFieldChildIfExists(bottomFieldTransform, MenuOverhaulConstants.BottomFieldUi.Experience);
        }

        private static void DestroyBottomFieldChildIfExists(Transform bottomFieldTransform, string childName)
        {
            Transform child = bottomFieldTransform.Find(childName);
            if (child != null)
            {
                Object.Destroy(child.gameObject);
            }
        }

        private static GameObject CreateLevelInfoRow(Transform bottomFieldTransform, GameObject playerLevelViewPrefab, GameObject playerLevelIconViewPrefab)
        {
            GameObject levelInfoRow = new GameObject(MenuOverhaulConstants.BottomFieldUi.LevelInfoRow);
            levelInfoRow.transform.SetParent(bottomFieldTransform, false);

            RectTransform levelInfoRect = levelInfoRow.AddComponent<RectTransform>();
            levelInfoRect.anchorMin = new Vector2(1, 1);
            levelInfoRect.anchorMax = new Vector2(1, 1);
            levelInfoRect.pivot = new Vector2(1, 1);

            LayoutElement levelInfoRowLe = levelInfoRow.AddComponent<LayoutElement>();
            levelInfoRowLe.minHeight = 56f;
            levelInfoRowLe.preferredHeight = 56f;
            levelInfoRowLe.flexibleHeight = 0f;

            HorizontalLayoutGroup levelInfoHlg = levelInfoRow.AddComponent<HorizontalLayoutGroup>();
            levelInfoHlg.padding = new RectOffset(0, 0, 0, 0);
            levelInfoHlg.childAlignment = TextAnchor.MiddleRight;
            levelInfoHlg.spacing = 0f;
            levelInfoHlg.childForceExpandWidth = false;
            levelInfoHlg.childForceExpandHeight = false;
            levelInfoHlg.childControlWidth = true;
            levelInfoHlg.childControlHeight = true;
            levelInfoHlg.reverseArrangement = true;

            ContentSizeFitter levelInfoCsf = levelInfoRow.AddComponent<ContentSizeFitter>();
            levelInfoCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            levelInfoCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            AddLevelText(levelInfoRow, playerLevelViewPrefab);
            AddLevelIcon(levelInfoRow, playerLevelIconViewPrefab);

            return levelInfoRow;
        }

        private static void AddLevelText(GameObject levelInfoRow, GameObject playerLevelViewPrefab)
        {
            if (playerLevelViewPrefab == null)
            {
                MenuDiagnosticsLogger.Warning(LogSubsystem.Profile, "SetupBottomField - playerLevelViewPrefab имеет значение null. Текст уровня будет отсутствовать.");
                return;
            }

            GameObject clonedLevel = Object.Instantiate(playerLevelViewPrefab, levelInfoRow.transform);
            clonedLevel.name = MenuOverhaulConstants.BottomFieldUi.Level;
            clonedLevel.SetActive(true);

            RectTransform levelRect = clonedLevel.GetComponent<RectTransform>();
            if (levelRect != null)
            {
                levelRect.anchorMin = new Vector2(1, 0.5f);
                levelRect.anchorMax = new Vector2(1, 0.5f);
                levelRect.pivot = new Vector2(1, 0.5f);
            }

            TextMeshProUGUI levelTMP = clonedLevel.GetComponent<TextMeshProUGUI>();
            if (levelTMP != null)
            {
                levelTMP.alignment = TextAlignmentOptions.Right;
                levelTMP.fontSize = 54f;
                levelTMP.enableWordWrapping = false;
                levelTMP.margin = Vector4.zero;
            }

            LayoutElement levelTextLe = clonedLevel.GetComponent<LayoutElement>();
            if (levelTextLe == null) levelTextLe = clonedLevel.AddComponent<LayoutElement>();
            levelTextLe.minHeight = 56f;
            levelTextLe.preferredHeight = 56f;
        }

        private static void AddLevelIcon(GameObject levelInfoRow, GameObject playerLevelIconViewPrefab)
        {
            if (playerLevelIconViewPrefab == null)
            {
                MenuDiagnosticsLogger.Warning(LogSubsystem.Profile, "SetupBottomField - playerLevelIconViewPrefab имеет значение null. Значок уровня будет отсутствовать.");
                return;
            }

            GameObject clonedIcon = Object.Instantiate(playerLevelIconViewPrefab, levelInfoRow.transform);
            clonedIcon.name = MenuOverhaulConstants.BottomFieldUi.LevelIcon;
            clonedIcon.SetActive(true);

            RectTransform iconRect = clonedIcon.GetComponent<RectTransform>();
            if (iconRect != null)
            {
                iconRect.anchorMin = new Vector2(1, 0.5f);
                iconRect.anchorMax = new Vector2(1, 0.5f);
                iconRect.pivot = new Vector2(1, 0.5f);
                iconRect.sizeDelta = new Vector2(56f, 56f);
                iconRect.offsetMax = new Vector2(-5f, iconRect.offsetMax.y);
            }

            LayoutElement iconLe = clonedIcon.GetComponent<LayoutElement>();
            if (iconLe == null) iconLe = clonedIcon.AddComponent<LayoutElement>();
            iconLe.minHeight = 56f;
            iconLe.minWidth = 56f;
            iconLe.preferredHeight = 56f;
            iconLe.preferredWidth = 56f;

            Image iconImage = clonedIcon.GetComponent<Image>();
            if (iconImage != null)
            {
                iconImage.preserveAspect = true;
            }
        }

        private static GameObject CreateNicknameRow(Transform bottomFieldTransform)
        {
            GameObject nicknameTextGo = new GameObject(MenuOverhaulConstants.BottomFieldUi.NicknameText);
            nicknameTextGo.transform.SetParent(bottomFieldTransform, false);

            RectTransform nicknameRect = nicknameTextGo.AddComponent<RectTransform>();
            nicknameRect.anchorMin = new Vector2(1, 1);
            nicknameRect.anchorMax = new Vector2(1, 1);
            nicknameRect.pivot = new Vector2(1, 1);

            LayoutElement nicknameTextGoLe = nicknameTextGo.AddComponent<LayoutElement>();
            nicknameTextGoLe.minHeight = 40f;
            nicknameTextGoLe.preferredHeight = 40f;
            nicknameTextGoLe.flexibleHeight = 0f;

            TextMeshProUGUI nicknameTMP = nicknameTextGo.AddComponent<TextMeshProUGUI>();
            nicknameTMP.fontSize = 36f * 1.6f;
            nicknameTMP.color = Settings.AccentColor;
            nicknameTMP.margin = Vector4.zero;
            nicknameTMP.lineSpacing = 0;
            nicknameTMP.alignment = TextAlignmentOptions.Right;
            nicknameTMP.enableWordWrapping = false;

            GameObject nicknameAndKarmaSourceObject = GameObject.Find(MenuOverhaulConstants.PlayerModel.BottomFieldNicknameAndKarmaSourcePath);
            Transform nicknameAndKarmaSourceOriginal = nicknameAndKarmaSourceObject != null ? nicknameAndKarmaSourceObject.transform : null;
            if (nicknameAndKarmaSourceOriginal != null)
            {
                TextMeshProUGUI originalNicknameTMP = nicknameAndKarmaSourceOriginal.GetComponentInChildren<TextMeshProUGUI>();
                if (originalNicknameTMP != null)
                {
                    if (originalNicknameTMP.font != null)
                    {
                        nicknameTMP.font = originalNicknameTMP.font;
                    }

                    nicknameTMP.fontSize = originalNicknameTMP.fontSize * 1.6f;
                }
            }

            ContentSizeFitter nicknameCsf = nicknameTextGo.AddComponent<ContentSizeFitter>();
            nicknameCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            nicknameCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            return nicknameTextGo;
        }

        private static GameObject CreateExperienceRow(Transform bottomFieldTransform)
        {
            GameObject experienceRow = new GameObject(MenuOverhaulConstants.BottomFieldUi.ExperienceRow);
            experienceRow.transform.SetParent(bottomFieldTransform, false);

            RectTransform expRect = experienceRow.AddComponent<RectTransform>();
            expRect.anchorMin = new Vector2(1, 1);
            expRect.anchorMax = new Vector2(1, 1);
            expRect.pivot = new Vector2(1, 1);

            LayoutElement expRowLe = experienceRow.AddComponent<LayoutElement>();
            expRowLe.minHeight = 35f;
            expRowLe.preferredHeight = 35f;
            expRowLe.flexibleHeight = 0f;

            HorizontalLayoutGroup expHlg = experienceRow.AddComponent<HorizontalLayoutGroup>();
            expHlg.padding = new RectOffset(0, 0, 0, 0);
            expHlg.childAlignment = TextAnchor.MiddleRight;
            expHlg.spacing = 5f;
            expHlg.childForceExpandWidth = false;
            expHlg.childForceExpandHeight = false;
            expHlg.childControlWidth = true;
            expHlg.childControlHeight = true;

            ContentSizeFitter expCsf = experienceRow.AddComponent<ContentSizeFitter>();
            expCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            expCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject expLabelGo = new GameObject(MenuOverhaulConstants.BottomFieldUi.ExpLabel);
            expLabelGo.transform.SetParent(experienceRow.transform, false);

            TextMeshProUGUI expLabelTMP = expLabelGo.AddComponent<TextMeshProUGUI>();
            expLabelTMP.text = "EXP:";
            expLabelTMP.fontSize = 24f;
            expLabelTMP.color = Color.white;
            expLabelTMP.alignment = TextAlignmentOptions.Right;
            expLabelTMP.margin = Vector4.zero;
            expLabelTMP.enableWordWrapping = false;

            GameObject expValueGo = new GameObject(MenuOverhaulConstants.BottomFieldUi.ExpValue);
            expValueGo.transform.SetParent(experienceRow.transform, false);

            TextMeshProUGUI expValueTMP = expValueGo.AddComponent<TextMeshProUGUI>();
            expValueTMP.fontSize = 24f;
            expValueTMP.color = Settings.AccentColor;
            expValueTMP.alignment = TextAlignmentOptions.Right;
            expValueTMP.margin = Vector4.zero;
            expValueTMP.enableWordWrapping = false;

            GameObject experienceOriginalObject = GameObject.Find(MenuOverhaulConstants.PlayerModel.BottomFieldExperienceSourcePath);
            Transform experienceOriginal = experienceOriginalObject != null ? experienceOriginalObject.transform : null;
            if (experienceOriginal != null)
            {
                TextMeshProUGUI originalExpTMP = experienceOriginal.GetComponentInChildren<TextMeshProUGUI>();
                if (originalExpTMP != null && originalExpTMP.font != null)
                {
                    expLabelTMP.font = originalExpTMP.font;
                    expValueTMP.font = originalExpTMP.font;
                }
            }

            return experienceRow;
        }

        private static void DisableOriginalNicknameAndKarma(Transform bottomFieldTransform)
        {
            Transform originalNicknameAndKarma = bottomFieldTransform.Find(MenuOverhaulConstants.BottomFieldUi.NicknameAndKarma);
            if (originalNicknameAndKarma != null)
            {
                originalNicknameAndKarma.gameObject.SetActive(false);
            }
        }

        private static void SetBottomFieldRowOrder(GameObject levelInfoRow, GameObject nicknameTextGo, GameObject experienceRow)
        {
            if (levelInfoRow != null)
            {
                levelInfoRow.transform.SetAsFirstSibling();
            }

            if (nicknameTextGo != null)
            {
                nicknameTextGo.transform.SetSiblingIndex(1);
            }

            if (experienceRow != null)
            {
                experienceRow.transform.SetSiblingIndex(2);
            }
        }

        private static void HidePlayerModelExtraElements(GameObject modelInstance)
        {
            PlayerProfileTransformController.HidePlayerModelExtraElements(modelInstance);
        }

        private static void AdjustInnerPlayerModelPosition(GameObject modelInstance)
        {
            PlayerProfileTransformController.AdjustInnerPlayerModelPosition(modelInstance);
        }

        private static async Task AdjustInnerPlayerModelPositionAsync(GameObject modelInstance)
        {
            if (modelInstance == null) return;

            Transform playerMvObject = modelInstance.transform.Find(MenuOverhaulConstants.PlayerModel.RootPath);
            if (playerMvObject == null) return;

            Transform innerModelTransform = playerMvObject.Find(MenuOverhaulConstants.PlayerModel.MenuPlayerName);

            int attempts = 0;
            while (innerModelTransform == null && attempts < 20)
            {
                await Task.Delay(50);
                if (modelInstance == null) return;

                playerMvObject = modelInstance.transform.Find(MenuOverhaulConstants.PlayerModel.RootPath);
                if (playerMvObject != null)
                {
                    innerModelTransform = playerMvObject.Find(MenuOverhaulConstants.PlayerModel.MenuPlayerName);
                }
                attempts++;
            }

            if (innerModelTransform != null)
            {
                innerModelTransform.localPosition = new Vector3(0f, -1.1f, 5f);
            }
        }

        private static async Task RefreshPlayerModel()
        {
            if (ClonedPlayerModelView == null) return;

            PlayerModelView playerModelViewScript = ClonedPlayerModelView.GetComponentInChildren<PlayerModelView>();
            if (playerModelViewScript != null)
            {
                playerModelViewScript.Close();
                if (_currentProfile != null)
                {
                    EFT.InventoryLogic.InventoryController inv = null;
                    var pos = new Il2CppSystem.Nullable<UnityEngine.Vector3>();
                    await playerModelViewScript.Show(_currentProfile, inv, null, 0f, pos, Settings.EnableDefaultPlayerAnimation.Value);

                    _ = AdjustInnerPlayerModelPositionAsync(ClonedPlayerModelView);
                    UpdateCameraPosition();
                    UpdateCameraRotation();
                    ConfigurePreviewRenderQuality(ClonedPlayerModelView);
                }
            }
        }

        private static void UpdatePlayerStats()
        {
            if (ClonedPlayerModelView != null && _currentProfile != null)
            {
                PlayerProfileStatsController.UpdatePlayerStats(ClonedPlayerModelView, _currentProfile, PlayerLevelPanel.SetLevelIcon);
            }
        }

        private static void ApplyProfileViewState()
        {
            if (ClonedPlayerModelView == null)
            {
                return;
            }

            UpdatePlayerModelPosition();
            UpdatePlayerModelRotation();
            UpdateCameraPosition();
            UpdateCameraRotation();
            BottomFieldPositionChanged();
            UpdateTextColors();
        }
        private static FieldInfo GetDelegateField(Type type, string primaryName, string fallbackName = null)
        {
            var field = type.GetField(primaryName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null && fallbackName != null)
            {
                field = type.GetField(fallbackName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
            return field;
        }
    }
}