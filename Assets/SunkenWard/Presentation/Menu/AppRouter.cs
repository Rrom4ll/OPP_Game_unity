using System;
using SunkenWard.Core.Game;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Menu
{
    /// <summary>
    /// Top-level presentation screen router mirroring <c>SwingMain</c> + <c>GameWindow</c>:
    /// Main Menu <-> Class Selection -> Active Gameplay (returning to Main Menu on Pause -> Quit).
    /// </summary>
    public sealed class AppRouter
    {
        public enum Screen
        {
            MAIN_MENU,
            CLASS_SELECT,
            GAMEPLAY
        }

        private readonly Action _onApplicationQuit;
        private readonly MainMenuScreen _mainMenu;
        private readonly ClassSelectionScreen _classSelect;
        private readonly SettingsModal _settingsModal;

        private Screen _screen = Screen.MAIN_MENU;
        private bool _settingsOpen;
        private GameSurface _gameSurface;

        public AppRouter(Action onApplicationQuit = null)
        {
            _onApplicationQuit = onApplicationQuit;
            _settingsModal = new SettingsModal(() => _settingsOpen = false);
            _mainMenu = new MainMenuScreen(
                startRun: showClassSelection,
                openSettings: openSettings,
                closeMenu: () => _onApplicationQuit?.Invoke());
            _classSelect = new ClassSelectionScreen(
                startRun: startClassRun,
                goBack: showMainMenu);
            _mainMenu.onShow();
        }

        public Screen CurrentScreen => _screen;
        public bool IsSettingsOpen => _settingsOpen;
        public GameSurface ActiveGameSurface => _gameSurface;

        public void showMainMenu()
        {
            if (_gameSurface != null)
            {
                _gameSurface.getController().clearHeldKeys();
                _gameSurface.getController().closeAudio();
                _gameSurface = null;
            }
            _settingsOpen = false;
            _screen = Screen.MAIN_MENU;
            _mainMenu.onShow();
        }

        public void showClassSelection()
        {
            _settingsOpen = false;
            _screen = Screen.CLASS_SELECT;
            _classSelect.onShow();
        }

        public void openSettings()
        {
            _settingsModal.open();
            _settingsOpen = true;
        }

        public void startClassRun(AdventurerClass adventurer)
        {
            startGame(Game.createClassRun(adventurer));
        }

        public void startGame(Game game)
        {
            if (_gameSurface != null)
            {
                _gameSurface.getController().closeAudio();
            }
            var controller = new GameController(game ?? new Game());
            controller.loadAudioSettings();
            controller.setQuitHandler(showMainMenu);
            controller.startAudio();
            _gameSurface = new GameSurface(controller);
            _settingsOpen = false;
            _screen = Screen.GAMEPLAY;
        }

        public void tick(double dtSeconds)
        {
            if (_screen == Screen.MAIN_MENU)
            {
                _mainMenu.tick(dtSeconds);
            }
            else if (_screen == Screen.GAMEPLAY && _gameSurface != null)
            {
                _gameSurface.advanceSimulation(dtSeconds);
            }
        }

        public void paint(ISwGraphics g, int width, int height)
        {
            switch (_screen)
            {
                case Screen.MAIN_MENU:
                    _mainMenu.paint(g, width, height);
                    if (_settingsOpen) _settingsModal.paint(g, width, height);
                    break;
                case Screen.CLASS_SELECT:
                    _classSelect.paint(g, width, height);
                    break;
                case Screen.GAMEPLAY:
                    _gameSurface?.paint(g, width, height);
                    break;
            }
        }

        public bool onKeyPressed(string keyId)
        {
            if (_settingsOpen) return _settingsModal.onKeyPressed(keyId);
            return _screen switch
            {
                Screen.MAIN_MENU => _mainMenu.onKeyPressed(keyId),
                Screen.CLASS_SELECT => _classSelect.onKeyPressed(keyId),
                Screen.GAMEPLAY => _gameSurface != null && _gameSurface.onKeyPressed(keyId),
                _ => false
            };
        }

        public void onKeyReleased(string keyId)
        {
            if (_screen == Screen.GAMEPLAY && _gameSurface != null)
            {
                _gameSurface.onKeyReleased(keyId);
            }
        }

        public void clearHeldKeys()
        {
            _gameSurface?.clearHeldKeys();
        }

        public void onPointerMoved(SwPoint? pt)
        {
            if (_settingsOpen)
            {
                _settingsModal.onPointerMoved(pt);
                return;
            }
            switch (_screen)
            {
                case Screen.MAIN_MENU: _mainMenu.onPointerMoved(pt); break;
                case Screen.CLASS_SELECT: _classSelect.onPointerMoved(pt); break;
                case Screen.GAMEPLAY: _gameSurface?.onPointerMoved(pt); break;
            }
        }

        public void onMouseDown(SwPoint pt, int clickCount)
        {
            if (_settingsOpen)
            {
                _settingsModal.onMouseDown(pt);
                return;
            }
            switch (_screen)
            {
                case Screen.MAIN_MENU: _mainMenu.onMouseClick(pt); break;
                case Screen.CLASS_SELECT: _classSelect.onMouseClick(pt, clickCount); break;
                case Screen.GAMEPLAY: _gameSurface?.onMouseClick(pt, clickCount); break;
            }
        }

        public void onMouseUp()
        {
            if (_settingsOpen) _settingsModal.onPointerReleased();
        }

        public void onMouseWheel(int wheelRotation)
        {
            if (!_settingsOpen && _screen == Screen.GAMEPLAY)
            {
                _gameSurface?.onMouseWheel(wheelRotation);
            }
        }

        public void shutdown()
        {
            if (_gameSurface != null)
            {
                _gameSurface.clearHeldKeys();
                _gameSurface.getController().closeAudio();
                _gameSurface = null;
            }
        }
    }
}
