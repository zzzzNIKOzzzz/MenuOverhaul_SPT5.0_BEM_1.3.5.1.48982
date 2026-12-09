using EFT.UI.Screens;
using MenuOverhaul.Helpers;
using MenuOverhaul.Helpers.Services;
using MenuOverhaul.Infrastructure.Diagnostics;
using MenuOverhaul.Utils;
using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using System.Reflection;

namespace MenuOverhaul.Infrastructure.Lifecycle
{
    internal static class MenuLifecycleCoordinator
    {
        private enum ScreenPolicy { MainMenu, HideAll }

        private static bool _screenSubscribed;
        private static bool _layoutSettingsSubscribed;
        private static bool _profileSettingsSubscribed;
        private static bool _experienceSubscribed;
        private static bool _handlingScreenChange;
        private static bool _hasQueuedScreenChange;
        private static EEftScreenType _queuedScreenType;
        private static readonly object ScreenChangeLock = new object();
        private static bool _isShuttingDown;
        private static Il2CppSystem.Action<EEftScreenType> _onScreenChangedDelegate;

        public static void EnsureScreenSubscription()
        {
            if (_screenSubscribed) return;
            EftScreenManager singleton = EftScreenManager.Instance;
            if (singleton == null) return;

            var handler = new System.Action<EEftScreenType>(OnScreenChanged);
            _onScreenChangedDelegate = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<EEftScreenType>>(handler);

            var klass = Il2CppClassPointerStore<ScreenManager<EEftScreenType>>.NativeClassPtr;
            var addMethod = IL2CPP.il2cpp_class_get_method_from_name(klass, "add_OnScreenChanged", 1);

            if (addMethod != IntPtr.Zero)
            {
                unsafe
                {
                    void** args = stackalloc void*[1];
                    args[0] = (void*)_onScreenChangedDelegate.Pointer;
                    IntPtr exc = IntPtr.Zero;
                    IL2CPP.il2cpp_runtime_invoke(addMethod, singleton.Pointer, args, ref exc);
                }
            }
            _screenSubscribed = true;
        }

        public static void EnsureLayoutSettingsSubscription()
        {
            if (_layoutSettingsSubscribed) return;
            MainMenuLayoutService.SubscribeToLayoutSettingsChanges();
            _layoutSettingsSubscribed = true;
        }

        public static void EnsureProfileSubscriptions()
        {
            if (!_profileSettingsSubscribed)
            {
                PlayerProfileViewService.SubscribeToProfileSettingsChanges();
                _profileSettingsSubscribed = true;
            }

            if (!_experienceSubscribed)
            {
                PlayerProfileViewService.SubscribeToCharacterLevelUpEvent();
                _experienceSubscribed = true;
            }
        }

        public static void CleanupOnUnload()
        {
            _isShuttingDown = true;

            lock (ScreenChangeLock)
            {
                _hasQueuedScreenChange = false;
                _handlingScreenChange = false;
            }

            if (_screenSubscribed)
            {
                EftScreenManager singleton = EftScreenManager.Instance;
                if (singleton != null && _onScreenChangedDelegate != null)
                {
                    var klass = Il2CppClassPointerStore<ScreenManager<EEftScreenType>>.NativeClassPtr;
                    var removeMethod = IL2CPP.il2cpp_class_get_method_from_name(klass, "remove_OnScreenChanged", 1);

                    if (removeMethod != IntPtr.Zero)
                    {
                        unsafe
                        {
                            void** args = stackalloc void*[1];
                            args[0] = (void*)_onScreenChangedDelegate.Pointer;
                            IntPtr exc = IntPtr.Zero;
                            IL2CPP.il2cpp_runtime_invoke(removeMethod, singleton.Pointer, args, ref exc);
                        }
                    }
                }
                _screenSubscribed = false;
            }

            if (_layoutSettingsSubscribed)
            {
                MainMenuLayoutService.UnsubscribeFromLayoutSettingsChanges();
                _layoutSettingsSubscribed = false;
            }

            if (_profileSettingsSubscribed)
            {
                PlayerProfileViewService.UnsubscribeFromProfileSettingsChanges();
                _profileSettingsSubscribed = false;
            }

            if (_experienceSubscribed)
            {
                PlayerProfileViewService.UnsubscribeFromCharacterLevelUpEvent();
                _experienceSubscribed = false;
            }

            MenuScreenVisibilityPolicy.HideCustomElements();
        }

        private static void OnScreenChanged(EEftScreenType screenType)
        {
            if (_isShuttingDown) return;

            lock (ScreenChangeLock)
            {
                if (_handlingScreenChange)
                {
                    _queuedScreenType = screenType;
                    _hasQueuedScreenChange = true;
                    return;
                }
                _handlingScreenChange = true;
            }

            EEftScreenType currentScreenType = screenType;

            try
            {
                while (true)
                {
                    ApplyScreenPolicy(currentScreenType);

                    lock (ScreenChangeLock)
                    {
                        if (_hasQueuedScreenChange)
                        {
                            currentScreenType = _queuedScreenType;
                            _hasQueuedScreenChange = false;
                            continue;
                        }
                        _handlingScreenChange = false;
                        break;
                    }
                }
            }
            catch (System.Exception ex)
            {
                lock (ScreenChangeLock) { _handlingScreenChange = false; }
                MenuDiagnosticsLogger.Error(LogSubsystem.Lifecycle, $"Ошибка обработчика смены экрана: {ex}");
            }
        }

        private static void ApplyScreenPolicy(EEftScreenType screenType)
        {
            ScreenPolicy policy = ResolvePolicy(screenType);
            switch (policy)
            {
                case ScreenPolicy.MainMenu: MenuScreenVisibilityPolicy.ShowCustomElements(); break;
                default: MenuScreenVisibilityPolicy.HideCustomElements(); break;
            }
        }

        private static ScreenPolicy ResolvePolicy(EEftScreenType screenType)
        {
            return screenType == EEftScreenType.MainMenu ? ScreenPolicy.MainMenu : ScreenPolicy.HideAll;
        }
    }
}