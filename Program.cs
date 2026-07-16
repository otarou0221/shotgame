using System.Text;

namespace ShootingGame;

internal static class Program
{
    private const int Width = 42;
    private const int Height = 24;
    private const int TargetFrameMs = 55;

    private static readonly Random Rng = new();
    private static readonly List<Shot> PlayerShots = [];
    private static readonly List<Shot> EnemyShots = [];
    private static readonly List<Enemy> Enemies = [];
    private static readonly List<Star> Stars = [];

    private static Player _player = new(Width / 2, Height - 3);
    private static int _score;
    private static int _lives = 3;
    private static int _level = 1;
    private static int _tick;
    private static int _shotCooldown;
    private static int _enemySpawnCooldown;
    private static bool _running = true;
    private static bool _paused;

    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.CursorVisible = false;
        TrySetConsoleSize();
        ShowTitle();
        InitializeStars();

        while (_running)
        {
            int start = Environment.TickCount;

            HandleInput();
            if (!_paused)
            {
                Update();
            }

            Draw();
            SleepRemainingFrame(start);
        }

        Console.ResetColor();
        Console.Clear();
        Console.CursorVisible = true;
        Console.WriteLine($"Game Over! Score: {_score}");
        Console.WriteLine("Thanks for playing.");
    }

    private static void ShowTitle()
    {
        Console.Clear();
        Console.WriteLine("==========================================");
        Console.WriteLine("              C# SHOOTING");
        Console.WriteLine("==========================================");
        Console.WriteLine();
        Console.WriteLine("Move : Arrow keys / WASD");
        Console.WriteLine("Shot : Space");
        Console.WriteLine("Pause: P");
        Console.WriteLine("Quit : Q");
        Console.WriteLine();
        Console.WriteLine("Press any key to start.");
        Console.ReadKey(true);
    }

    private static void InitializeStars()
    {
        for (int i = 0; i < 70; i++)
        {
            Stars.Add(new Star(Rng.Next(1, Width - 1), Rng.Next(1, Height - 1), Rng.Next(1, 4)));
        }
    }

    private static void HandleInput()
    {
        while (Console.KeyAvailable)
        {
            ConsoleKey key = Console.ReadKey(true).Key;
            switch (key)
            {
                case ConsoleKey.LeftArrow:
                case ConsoleKey.A:
                    _player.X = Math.Max(1, _player.X - 1);
                    break;
                case ConsoleKey.RightArrow:
                case ConsoleKey.D:
                    _player.X = Math.Min(Width - 2, _player.X + 1);
                    break;
                case ConsoleKey.UpArrow:
                case ConsoleKey.W:
                    _player.Y = Math.Max(2, _player.Y - 1);
                    break;
                case ConsoleKey.DownArrow:
                case ConsoleKey.S:
                    _player.Y = Math.Min(Height - 2, _player.Y + 1);
                    break;
                case ConsoleKey.Spacebar:
                    FirePlayerShot();
                    break;
                case ConsoleKey.P:
                    _paused = !_paused;
                    break;
                case ConsoleKey.Q:
                case ConsoleKey.Escape:
                    _running = false;
                    break;
            }
        }
    }

    private static void FirePlayerShot()
    {
        if (_shotCooldown > 0 || _paused)
        {
            return;
        }

        PlayerShots.Add(new Shot(_player.X, _player.Y - 1, -1));
        if (_level >= 3)
        {
            PlayerShots.Add(new Shot(_player.X - 1, _player.Y - 1, -1));
            PlayerShots.Add(new Shot(_player.X + 1, _player.Y - 1, -1));
        }

        _shotCooldown = Math.Max(2, 6 - _level);
    }

    private static void Update()
    {
        _tick++;
        _level = 1 + _score / 250;
        _shotCooldown = Math.Max(0, _shotCooldown - 1);
        _enemySpawnCooldown = Math.Max(0, _enemySpawnCooldown - 1);

        UpdateStars();
        SpawnEnemies();
        MoveShots();
        MoveEnemies();
        DetectCollisions();
        RemoveOffscreenObjects();

        if (_lives <= 0)
        {
            _running = false;
        }
    }

    private static void UpdateStars()
    {
        foreach (Star star in Stars)
        {
            if (_tick % star.Speed == 0)
            {
                star.Y++;
                if (star.Y >= Height)
                {
                    star.X = Rng.Next(1, Width - 1);
                    star.Y = 1;
                }
            }
        }
    }

    private static void SpawnEnemies()
    {
        if (_enemySpawnCooldown > 0)
        {
            return;
        }

        int spawnCount = _level >= 5 && Rng.NextDouble() < 0.25 ? 2 : 1;
        for (int i = 0; i < spawnCount; i++)
        {
            Enemies.Add(new Enemy(Rng.Next(2, Width - 2), 1, Rng.Next(1, 4), 1 + _level / 2));
        }

        _enemySpawnCooldown = Math.Max(6, 22 - (_level * 2));
    }

    private static void MoveShots()
    {
        foreach (Shot shot in PlayerShots)
        {
            shot.Y += shot.Direction;
        }

        foreach (Shot shot in EnemyShots)
        {
            shot.Y += shot.Direction;
        }
    }

    private static void MoveEnemies()
    {
        foreach (Enemy enemy in Enemies)
        {
            if (_tick % Math.Max(1, 5 - _level / 2) == 0)
            {
                enemy.Y++;
            }

            if (_tick % 4 == 0)
            {
                enemy.X += enemy.Drift;
                if (enemy.X <= 1 || enemy.X >= Width - 2)
                {
                    enemy.Drift *= -1;
                }
            }

            double fireChance = 0.006 + (_level * 0.002);
            if (Rng.NextDouble() < fireChance)
            {
                EnemyShots.Add(new Shot(enemy.X, enemy.Y + 1, 1));
            }
        }
    }

    private static void DetectCollisions()
    {
        for (int s = PlayerShots.Count - 1; s >= 0; s--)
        {
            Shot shot = PlayerShots[s];
            for (int e = Enemies.Count - 1; e >= 0; e--)
            {
                Enemy enemy = Enemies[e];
                if (shot.X != enemy.X || shot.Y != enemy.Y)
                {
                    continue;
                }

                enemy.Health--;
                PlayerShots.RemoveAt(s);
                if (enemy.Health <= 0)
                {
                    Enemies.RemoveAt(e);
                    _score += 50;
                }
                else
                {
                    _score += 10;
                }

                break;
            }
        }

        for (int s = EnemyShots.Count - 1; s >= 0; s--)
        {
            Shot shot = EnemyShots[s];
            if (shot.X == _player.X && shot.Y == _player.Y)
            {
                EnemyShots.RemoveAt(s);
                DamagePlayer();
            }
        }

        for (int e = Enemies.Count - 1; e >= 0; e--)
        {
            Enemy enemy = Enemies[e];
            if (enemy.X == _player.X && enemy.Y == _player.Y)
            {
                Enemies.RemoveAt(e);
                DamagePlayer();
            }
            else if (enemy.Y >= Height - 1)
            {
                Enemies.RemoveAt(e);
                DamagePlayer();
            }
        }
    }

    private static void DamagePlayer()
    {
        _lives--;
        _player.X = Width / 2;
        _player.Y = Height - 3;
        EnemyShots.Clear();
    }

    private static void RemoveOffscreenObjects()
    {
        PlayerShots.RemoveAll(shot => shot.Y <= 0);
        EnemyShots.RemoveAll(shot => shot.Y >= Height);
        Enemies.RemoveAll(enemy => enemy.Y >= Height);
    }

    private static void Draw()
    {
        char[,] buffer = new char[Height, Width];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                bool border = x == 0 || x == Width - 1 || y == 0 || y == Height - 1;
                buffer[y, x] = border ? '#' : ' ';
            }
        }

        foreach (Star star in Stars)
        {
            buffer[star.Y, star.X] = star.Speed == 1 ? '.' : '`';
        }

        foreach (Shot shot in PlayerShots)
        {
            if (IsInside(shot.X, shot.Y))
            {
                buffer[shot.Y, shot.X] = '|';
            }
        }

        foreach (Shot shot in EnemyShots)
        {
            if (IsInside(shot.X, shot.Y))
            {
                buffer[shot.Y, shot.X] = '!';
            }
        }

        foreach (Enemy enemy in Enemies)
        {
            if (IsInside(enemy.X, enemy.Y))
            {
                buffer[enemy.Y, enemy.X] = enemy.Health > 1 ? 'M' : 'V';
            }
        }

        buffer[_player.Y, _player.X] = 'A';

        Console.SetCursorPosition(0, 0);
        Console.WriteLine($"Score {_score,5}  Lives {_lives}  Level {_level}  P Pause  Q Quit");
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                Console.Write(buffer[y, x]);
            }
            Console.WriteLine();
        }

        if (_paused)
        {
            Console.SetCursorPosition(15, Height / 2);
            Console.Write("PAUSED");
        }
    }

    private static bool IsInside(int x, int y)
    {
        return x > 0 && x < Width - 1 && y > 0 && y < Height - 1;
    }

    private static void SleepRemainingFrame(int start)
    {
        int elapsed = Environment.TickCount - start;
        int remaining = TargetFrameMs - elapsed;
        if (remaining > 0)
        {
            Thread.Sleep(remaining);
        }
    }

    private static void TrySetConsoleSize()
    {
        try
        {
            int width = Math.Max(Console.WindowWidth, Width + 2);
            int height = Math.Max(Console.WindowHeight, Height + 3);
            Console.SetWindowSize(width, height);
            if (OperatingSystem.IsWindows())
            {
                Console.SetBufferSize(width, height);
            }
        }
        catch
        {
            // Some terminals do not allow resizing.
        }
    }

    private sealed class Player(int x, int y)
    {
        public int X { get; set; } = x;
        public int Y { get; set; } = y;
    }

    private sealed class Shot(int x, int y, int direction)
    {
        public int X { get; set; } = x;
        public int Y { get; set; } = y;
        public int Direction { get; } = direction;
    }

    private sealed class Enemy(int x, int y, int drift, int health)
    {
        public int X { get; set; } = x;
        public int Y { get; set; } = y;
        public int Drift { get; set; } = drift;
        public int Health { get; set; } = health;
    }

    private sealed class Star(int x, int y, int speed)
    {
        public int X { get; set; } = x;
        public int Y { get; set; } = y;
        public int Speed { get; } = speed;
    }
}
