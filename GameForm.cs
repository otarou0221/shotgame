using System.Drawing;
using System.Windows.Forms;

namespace ShootingGame.Windows;

internal sealed class GameForm : Form
{
    private const int WorldWidth = 640;
    private const int WorldHeight = 760;
    private const int PlayerSpeed = 8;
    private const int TargetFrameMs = 16;

    private readonly Random _rng = new();
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly HashSet<Keys> _keys = [];
    private readonly List<Shot> _playerShots = [];
    private readonly List<Shot> _enemyShots = [];
    private readonly List<Enemy> _enemies = [];
    private readonly List<Star> _stars = [];

    private Player _player = new(WorldWidth / 2, WorldHeight - 72);
    private int _score;
    private int _lives = 3;
    private int _level = 1;
    private int _tick;
    private int _shotCooldown;
    private int _enemySpawnCooldown;
    private bool _started;
    private bool _paused;
    private bool _gameOver;

    public GameForm()
    {
        Text = "C# Shooting";
        ClientSize = new Size(WorldWidth, WorldHeight);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(8, 12, 24);
        DoubleBuffered = true;
        KeyPreview = true;

        InitializeStars();

        _timer.Interval = TargetFrameMs;
        _timer.Tick += (_, _) => GameTick();
        _timer.Start();

        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(Color.FromArgb(7, 10, 20));
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        DrawStars(g);
        DrawShots(g);
        DrawEnemies(g);
        DrawPlayer(g);
        DrawHud(g);

        if (!_started)
        {
            DrawCenteredOverlay(g, "C# SHOOTING", "Press Space to start");
        }
        else if (_paused)
        {
            DrawCenteredOverlay(g, "PAUSED", "Press P to resume");
        }
        else if (_gameOver)
        {
            DrawCenteredOverlay(g, "GAME OVER", "Press R to restart");
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        _keys.Add(e.KeyCode);

        if (e.KeyCode == Keys.Space && !_started)
        {
            _started = true;
            return;
        }

        if (e.KeyCode == Keys.P && _started && !_gameOver)
        {
            _paused = !_paused;
            return;
        }

        if (e.KeyCode == Keys.R && _gameOver)
        {
            Restart();
            return;
        }

        if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Q)
        {
            Close();
        }
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        _keys.Remove(e.KeyCode);
    }

    private void GameTick()
    {
        if (_started && !_paused && !_gameOver)
        {
            UpdateGame();
        }

        Invalidate();
    }

    private void UpdateGame()
    {
        _tick++;
        _level = 1 + _score / 250;
        _shotCooldown = Math.Max(0, _shotCooldown - 1);
        _enemySpawnCooldown = Math.Max(0, _enemySpawnCooldown - 1);

        MovePlayer();
        if (_keys.Contains(Keys.Space))
        {
            FirePlayerShot();
        }

        UpdateStars();
        SpawnEnemies();
        MoveShots();
        MoveEnemies();
        DetectCollisions();
        RemoveOffscreenObjects();

        if (_lives <= 0)
        {
            _gameOver = true;
        }
    }

    private void MovePlayer()
    {
        if (_keys.Contains(Keys.Left) || _keys.Contains(Keys.A))
        {
            _player.X -= PlayerSpeed;
        }

        if (_keys.Contains(Keys.Right) || _keys.Contains(Keys.D))
        {
            _player.X += PlayerSpeed;
        }

        if (_keys.Contains(Keys.Up) || _keys.Contains(Keys.W))
        {
            _player.Y -= PlayerSpeed;
        }

        if (_keys.Contains(Keys.Down) || _keys.Contains(Keys.S))
        {
            _player.Y += PlayerSpeed;
        }

        _player.X = Math.Clamp(_player.X, 24, WorldWidth - 24);
        _player.Y = Math.Clamp(_player.Y, 70, WorldHeight - 32);
    }

    private void FirePlayerShot()
    {
        if (_shotCooldown > 0)
        {
            return;
        }

        _playerShots.Add(new Shot(_player.X, _player.Y - 20, 0, -14, 5));
        if (_level >= 3)
        {
            _playerShots.Add(new Shot(_player.X - 13, _player.Y - 16, -3, -13, 5));
            _playerShots.Add(new Shot(_player.X + 13, _player.Y - 16, 3, -13, 5));
        }

        _shotCooldown = Math.Max(5, 13 - _level);
    }

    private void InitializeStars()
    {
        for (int i = 0; i < 140; i++)
        {
            _stars.Add(new Star(_rng.Next(0, WorldWidth), _rng.Next(0, WorldHeight), _rng.Next(1, 4)));
        }
    }

    private void UpdateStars()
    {
        foreach (Star star in _stars)
        {
            star.Y += star.Speed;
            if (star.Y > WorldHeight)
            {
                star.X = _rng.Next(0, WorldWidth);
                star.Y = 0;
            }
        }
    }

    private void SpawnEnemies()
    {
        if (_enemySpawnCooldown > 0)
        {
            return;
        }

        int spawnCount = _level >= 5 && _rng.NextDouble() < 0.25 ? 2 : 1;
        for (int i = 0; i < spawnCount; i++)
        {
            _enemies.Add(new Enemy(_rng.Next(36, WorldWidth - 36), -28, _rng.Next(-3, 4), 1 + _level / 2));
        }

        _enemySpawnCooldown = Math.Max(14, 48 - (_level * 4));
    }

    private void MoveShots()
    {
        foreach (Shot shot in _playerShots)
        {
            shot.X += shot.SpeedX;
            shot.Y += shot.SpeedY;
        }

        foreach (Shot shot in _enemyShots)
        {
            shot.X += shot.SpeedX;
            shot.Y += shot.SpeedY;
        }
    }

    private void MoveEnemies()
    {
        foreach (Enemy enemy in _enemies)
        {
            enemy.Y += Math.Min(5, 2 + _level / 2);
            enemy.X += enemy.Drift;
            if (enemy.X < 24 || enemy.X > WorldWidth - 24)
            {
                enemy.Drift *= -1;
            }

            double fireChance = 0.008 + (_level * 0.002);
            if (_rng.NextDouble() < fireChance)
            {
                _enemyShots.Add(new Shot(enemy.X, enemy.Y + 20, 0, 8, 6));
            }
        }
    }

    private void DetectCollisions()
    {
        for (int s = _playerShots.Count - 1; s >= 0; s--)
        {
            Shot shot = _playerShots[s];
            for (int e = _enemies.Count - 1; e >= 0; e--)
            {
                Enemy enemy = _enemies[e];
                if (DistanceSquared(shot.X, shot.Y, enemy.X, enemy.Y) > 24 * 24)
                {
                    continue;
                }

                _playerShots.RemoveAt(s);
                enemy.Health--;
                if (enemy.Health <= 0)
                {
                    _enemies.RemoveAt(e);
                    _score += 50;
                }
                else
                {
                    _score += 10;
                }

                break;
            }
        }

        for (int s = _enemyShots.Count - 1; s >= 0; s--)
        {
            Shot shot = _enemyShots[s];
            if (DistanceSquared(shot.X, shot.Y, _player.X, _player.Y) <= 18 * 18)
            {
                _enemyShots.RemoveAt(s);
                DamagePlayer();
            }
        }

        for (int e = _enemies.Count - 1; e >= 0; e--)
        {
            Enemy enemy = _enemies[e];
            if (DistanceSquared(enemy.X, enemy.Y, _player.X, _player.Y) <= 30 * 30)
            {
                _enemies.RemoveAt(e);
                DamagePlayer();
            }
            else if (enemy.Y > WorldHeight + 40)
            {
                _enemies.RemoveAt(e);
                DamagePlayer();
            }
        }
    }

    private void DamagePlayer()
    {
        _lives--;
        _player = new Player(WorldWidth / 2, WorldHeight - 72);
        _enemyShots.Clear();
    }

    private void RemoveOffscreenObjects()
    {
        _playerShots.RemoveAll(shot => shot.Y < -30 || shot.X < -30 || shot.X > WorldWidth + 30);
        _enemyShots.RemoveAll(shot => shot.Y > WorldHeight + 30);
        _enemies.RemoveAll(enemy => enemy.Y > WorldHeight + 60);
    }

    private void Restart()
    {
        _playerShots.Clear();
        _enemyShots.Clear();
        _enemies.Clear();
        _player = new Player(WorldWidth / 2, WorldHeight - 72);
        _score = 0;
        _lives = 3;
        _level = 1;
        _tick = 0;
        _shotCooldown = 0;
        _enemySpawnCooldown = 0;
        _started = true;
        _paused = false;
        _gameOver = false;
    }

    private static int DistanceSquared(int x1, int y1, int x2, int y2)
    {
        int dx = x1 - x2;
        int dy = y1 - y2;
        return (dx * dx) + (dy * dy);
    }

    private void DrawStars(Graphics g)
    {
        using SolidBrush dim = new(Color.FromArgb(90, 110, 130));
        using SolidBrush bright = new(Color.FromArgb(180, 210, 240));
        foreach (Star star in _stars)
        {
            g.FillRectangle(star.Speed == 1 ? dim : bright, star.X, star.Y, star.Speed, star.Speed);
        }
    }

    private void DrawPlayer(Graphics g)
    {
        Point[] body =
        [
            new(_player.X, _player.Y - 24),
            new(_player.X - 20, _player.Y + 22),
            new(_player.X, _player.Y + 12),
            new(_player.X + 20, _player.Y + 22)
        ];

        using SolidBrush ship = new(Color.FromArgb(80, 220, 255));
        using SolidBrush core = new(Color.White);
        using Pen outline = new(Color.FromArgb(24, 92, 130), 2);
        g.FillPolygon(ship, body);
        g.DrawPolygon(outline, body);
        g.FillEllipse(core, _player.X - 5, _player.Y - 4, 10, 10);
    }

    private void DrawEnemies(Graphics g)
    {
        using SolidBrush enemyBrush = new(Color.FromArgb(255, 86, 108));
        using SolidBrush toughBrush = new(Color.FromArgb(255, 170, 72));
        using Pen outline = new(Color.FromArgb(90, 20, 38), 2);
        foreach (Enemy enemy in _enemies)
        {
            Rectangle body = new(enemy.X - 20, enemy.Y - 16, 40, 32);
            g.FillEllipse(enemy.Health > 1 ? toughBrush : enemyBrush, body);
            g.DrawEllipse(outline, body);
            g.FillRectangle(Brushes.Black, enemy.X - 12, enemy.Y - 3, 24, 6);
        }
    }

    private void DrawShots(Graphics g)
    {
        using SolidBrush playerShot = new(Color.FromArgb(120, 245, 255));
        using SolidBrush enemyShot = new(Color.FromArgb(255, 225, 90));
        foreach (Shot shot in _playerShots)
        {
            g.FillEllipse(playerShot, shot.X - shot.Radius, shot.Y - 12, shot.Radius * 2, 24);
        }

        foreach (Shot shot in _enemyShots)
        {
            g.FillEllipse(enemyShot, shot.X - shot.Radius, shot.Y - shot.Radius, shot.Radius * 2, shot.Radius * 2);
        }
    }

    private void DrawHud(Graphics g)
    {
        using Font font = new("Consolas", 14, FontStyle.Bold);
        using SolidBrush text = new(Color.FromArgb(230, 240, 255));
        g.DrawString($"Score {_score:00000}   Lives {_lives}   Level {_level}", font, text, 16, 14);
        g.DrawString("Move: WASD / Arrow   Shot: Space   Pause: P   Quit: Esc", font, text, 16, WorldHeight - 32);
    }

    private void DrawCenteredOverlay(Graphics g, string title, string subtitle)
    {
        using SolidBrush shade = new(Color.FromArgb(170, 0, 0, 0));
        using Font titleFont = new("Segoe UI", 34, FontStyle.Bold);
        using Font subFont = new("Segoe UI", 16, FontStyle.Regular);
        using SolidBrush titleBrush = new(Color.White);
        using SolidBrush subBrush = new(Color.FromArgb(210, 230, 255));

        g.FillRectangle(shade, 0, 0, WorldWidth, WorldHeight);

        SizeF titleSize = g.MeasureString(title, titleFont);
        SizeF subSize = g.MeasureString(subtitle, subFont);
        g.DrawString(title, titleFont, titleBrush, (WorldWidth - titleSize.Width) / 2, (WorldHeight / 2) - 62);
        g.DrawString(subtitle, subFont, subBrush, (WorldWidth - subSize.Width) / 2, (WorldHeight / 2) + 2);
    }

    private sealed class Player(int x, int y)
    {
        public int X { get; set; } = x;
        public int Y { get; set; } = y;
    }

    private sealed class Shot(int x, int y, int speedX, int speedY, int radius)
    {
        public int X { get; set; } = x;
        public int Y { get; set; } = y;
        public int SpeedX { get; } = speedX;
        public int SpeedY { get; } = speedY;
        public int Radius { get; } = radius;
    }

    private sealed class Enemy(int x, int y, int drift, int health)
    {
        public int X { get; set; } = x;
        public int Y { get; set; } = y;
        public int Drift { get; set; } = drift == 0 ? 1 : drift;
        public int Health { get; set; } = health;
    }

    private sealed class Star(int x, int y, int speed)
    {
        public int X { get; set; } = x;
        public int Y { get; set; } = y;
        public int Speed { get; } = speed;
    }
}
