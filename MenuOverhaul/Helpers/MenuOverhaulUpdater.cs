using UnityEngine;
using MenuOverhaul.Helpers.Services;
using MenuOverhaul.Utils;
using EFT.UI;
using System.Collections.Concurrent;

namespace MenuOverhaul.Helpers
{
    internal class MenuOverhaulUpdater : MonoBehaviour
    {
        private static MenuOverhaulUpdater _instance;
        private readonly ConcurrentQueue<System.Action> _mainThreadActions = new ConcurrentQueue<System.Action>();

        private float _timer = 0f;
        private bool _hasUpdatedButtons = false;
        private bool _factionLogoApplied = false;
        private bool _prestigeIconApplied = false;
        private bool _layoutApplied = false;
        private float _lastRespawnAttempt = 0f;

        private void Awake()
        {
            _instance = this;
        }

        public static void ExecuteOnMainThread(System.Action action)
        {
            if (_instance != null)
                _instance._mainThreadActions.Enqueue(action);
            else
                action?.Invoke();
        }

        private void Update()
        {
            while (_mainThreadActions.TryDequeue(out var action))
            {
                try { action?.Invoke(); }
                catch (System.Exception ex) { Debug.LogError(ex.ToString()); }
            }

            if (!MenuScreenVisibilityPolicy.IsMainMenuActive)
            {
                _factionLogoApplied = false;
                _prestigeIconApplied = false;
                _hasUpdatedButtons = false;
                _layoutApplied = false;
                _timer = 0f;
                return;
            }

            if (!_layoutApplied)
            {
                GameObject menuScreenObj = GameObject.Find(MenuOverhaulConstants.MenuScreen.ScenePath);
                if (menuScreenObj != null)
                {
                    MenuScreen menuScreen = menuScreenObj.GetComponent<MenuScreen>();
                    if (menuScreen != null)
                    {
                        try
                        {
                            MainMenuLayoutService.ApplyMainMenuLayout(menuScreen);
                            MainMenuButtonsService.ApplyMainMenuButtons(menuScreen);
                            PlayerProfileViewService.ApplyMainMenuProfileView();
                            _layoutApplied = true;
                            _hasUpdatedButtons = false;
                            _timer = 0f;
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError("[MenuOverhaul] Ошибка при инициализации лейаута: " + ex);
                        }
                    }
                }
            }

            if (PlayerProfileViewService.ClonedPlayerModelView == null)
            {
                if (Time.time - _lastRespawnAttempt > 1.0f)
                {
                    _lastRespawnAttempt = Time.time;
                    PlayerProfileViewService.ApplyMainMenuProfileView();
                }
                _factionLogoApplied = false;
                _prestigeIconApplied = false;
            }
            else
            {
                if (!_layoutApplied)
                {
                    if (!_factionLogoApplied) _factionLogoApplied = MainMenuLayoutService.UpdateFactionLogo();
                    if (!_prestigeIconApplied) _prestigeIconApplied = MainMenuLayoutService.UpdatePrestigeIcon();
                    _layoutApplied = true;
                }

                if (!_hasUpdatedButtons)
                {
                    _timer += Time.deltaTime;
                    GameObject menuScreenObject = GameObject.Find(MenuOverhaulConstants.MenuScreen.ScenePath);
                    if (menuScreenObject != null)
                    {
                        Canvas.ForceUpdateCanvases();
                        var animations = menuScreenObject.GetComponentsInChildren<DefaultUIButtonAnimation>(true);
                        foreach (var anim in animations)
                        {
                            if (anim != null) MainMenuButtonAnimationService.ApplyIdle(anim, false);
                        }
                    }
                    if (_timer > 1.5f) _hasUpdatedButtons = true;
                }
            }
        }
    }
}