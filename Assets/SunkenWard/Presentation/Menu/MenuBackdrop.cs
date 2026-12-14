using System;
using System.Collections.Generic;
using SunkenWard.Core.Game;
using SunkenWard.Core.Review;
using SunkenWard.Core.World;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Render;

namespace SunkenWard.Presentation.Menu
{
    /// <summary>Shows live dungeon rendering from independent, read-only preview games. Exact port of <c>MenuBackdrop.java</c>.</summary>
    internal sealed class MenuBackdrop
    {
        private const double SHOT_SECONDS = 7.0;
        private const string DUNGEON = "";

        private readonly Random _random = new Random();
        private readonly List<string> _shots = new List<string>
        {
            DUNGEON,
            ReviewScenarios.CHESTS_THREE_TYPES,
            ReviewScenarios.TACTICAL_LOADOUT,
            ReviewScenarios.MERCHANT_STALL,
            ReviewScenarios.FUSION_TABLE,
            ReviewScenarios.WARDEN_ARENA,
            ReviewScenarios.ROOTBOUND_GROVE
        };

        private readonly SceneRenderer _renderer = new SceneRenderer();
        private readonly PresentationState _view = new PresentationState();
        private Game _game;
        private int _nextShot;
        private string _previousShot;
        private double _shotStart;
        private int _panDirection = 1;

        public MenuBackdrop()
        {
            _nextShot = _shots.Count;
        }

        public void restart()
        {
            _game = null;
        }

        public void paint(ISwGraphics g, SwRect bounds, double time)
        {
            if (_game == null || time - _shotStart >= SHOT_SECONDS) changeShot(time);
            double elapsed = Math.Max(0.0, time - _shotStart);
            double progress = Math.Min(1.0, elapsed / SHOT_SECONDS);
            double eased = progress * progress * (3.0 - 2.0 * progress);
            var player = _game.getPlayer();
            double facing = player.getDirection() switch
            {
                Direction.EAST => 0.0,
                Direction.SOUTH => Math.PI / 2.0,
                Direction.WEST => Math.PI,
                _ => -Math.PI / 2.0
            };
            double distance = -0.27 + eased * 0.64;
            _view.cameraX = player.getX() + 0.5 + Math.Cos(facing) * distance;
            _view.cameraY = player.getY() + 0.5 + Math.Sin(facing) * distance;
            _view.cameraAngle = facing + _panDirection * (eased - 0.5) * 0.47;
            _view.timeSeconds = elapsed;
            _renderer.paint(g, bounds, _game, _view);

            double transition = Math.Min(elapsed, SHOT_SECONDS - elapsed) / 0.43;
            if (transition < 1.0)
            {
                int alpha = (int)(240.0 * (1.0 - Math.Max(0.0, transition)));
                g.SetColor(new SwColor(8, 10, 15, alpha));
                g.FillRect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
            }
        }

        private void changeShot(double time)
        {
            if (_nextShot >= _shots.Count)
            {
                for (int i = _shots.Count - 1; i > 0; i--)
                {
                    int j = _random.Next(i + 1);
                    string tmp = _shots[i];
                    _shots[i] = _shots[j];
                    _shots[j] = tmp;
                }
                if (_shots.Count > 1 && _shots[0] == _previousShot)
                {
                    string tmp = _shots[0];
                    _shots[0] = _shots[1];
                    _shots[1] = tmp;
                }
                _nextShot = 0;
            }
            string shot = _shots[_nextShot++];
            _game = shot == DUNGEON
                ? Game.createRandomRun(DungeonGenerationConfig.DEFAULT)
                : ReviewScenarios.createScenario(shot);
            _previousShot = shot;
            _shotStart = time;
            _panDirection = _random.Next(2) == 0 ? 1 : -1;
        }
    }
}
