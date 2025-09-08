using System;
using System.Threading;

namespace Tetris
{
    public enum TetrominoType
    {
        I, O, T, S, Z, J, L
    }

    public class Tetromino
    {
        public int[,] Shape { get; private set; }
        public int X { get; set; }
        public int Y { get; set; }
        public TetrominoType Type { get; private set; }

        private static readonly int[][,] TetrominoShapes = new int[][,]
        {
            // I
            new int[,] { {0,0,0,0}, {1,1,1,1}, {0,0,0,0}, {0,0,0,0} },
            // O
            new int[,] { {1,1}, {1,1} },
            // T
            new int[,] { {0,1,0}, {1,1,1}, {0,0,0} },
            // S
            new int[,] { {0,1,1}, {1,1,0}, {0,0,0} },
            // Z
            new int[,] { {1,1,0}, {0,1,1}, {0,0,0} },
            // J
            new int[,] { {1,0,0}, {1,1,1}, {0,0,0} },
            // L
            new int[,] { {0,0,1}, {1,1,1}, {0,0,0} }
        };

        public Tetromino(TetrominoType type, int x = 0, int y = 0)
        {
            Type = type;
            Shape = (int[,])TetrominoShapes[(int)type].Clone();
            X = x;
            Y = y;
        }

        public void Rotate()
        {
            int rows = Shape.GetLength(0);
            int cols = Shape.GetLength(1);
            int[,] rotated = new int[cols, rows];

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    rotated[j, rows - 1 - i] = Shape[i, j];
                }
            }
            Shape = rotated;
        }

        public Tetromino GetRotatedCopy()
        {
            var copy = new Tetromino(Type, X, Y);
            copy.Shape = (int[,])Shape.Clone();
            copy.Rotate();
            return copy;
        }
    }

    public class GameField
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public int[,] Field { get; private set; }

        public GameField(int width = 10, int height = 20)
        {
            Width = width;
            Height = height;
            Field = new int[height, width];
        }

        public bool CanPlace(Tetromino tetromino, int newX, int newY)
        {
            int rows = tetromino.Shape.GetLength(0);
            int cols = tetromino.Shape.GetLength(1);

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    if (tetromino.Shape[i, j] == 1)
                    {
                        int fieldX = newX + j;
                        int fieldY = newY + i;

                        if (fieldX < 0 || fieldX >= Width || 
                            fieldY < 0 || fieldY >= Height ||
                            Field[fieldY, fieldX] == 1)
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        public void PlaceTetromino(Tetromino tetromino)
        {
            int rows = tetromino.Shape.GetLength(0);
            int cols = tetromino.Shape.GetLength(1);

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    if (tetromino.Shape[i, j] == 1)
                    {
                        int fieldX = tetromino.X + j;
                        int fieldY = tetromino.Y + i;
                        if (fieldY >= 0 && fieldY < Height && fieldX >= 0 && fieldX < Width)
                        {
                            Field[fieldY, fieldX] = 1;
                        }
                    }
                }
            }
        }

        public int ClearLines()
        {
            int linesCleared = 0;
            
            for (int y = Height - 1; y >= 0; y--)
            {
                bool fullLine = true;
                for (int x = 0; x < Width; x++)
                {
                    if (Field[y, x] == 0)
                    {
                        fullLine = false;
                        break;
                    }
                }

                if (fullLine)
                {
                    for (int moveY = y; moveY > 0; moveY--)
                    {
                        for (int x = 0; x < Width; x++)
                        {
                            Field[moveY, x] = Field[moveY - 1, x];
                        }
                    }
                    
                    for (int x = 0; x < Width; x++)
                    {
                        Field[0, x] = 0;
                    }
                    
                    linesCleared++;
                    y++;
                }
            }
            
            return linesCleared;
        }

        public bool IsGameOver()
        {
            for (int x = 0; x < Width; x++)
            {
                if (Field[0, x] == 1)
                    return true;
            }
            return false;
        }
    }

    public class TetrisGame
    {
        private GameField gameField;
        private Tetromino currentTetromino = null!;
        private Random random;
        private int score;
        private bool gameOver;
        private DateTime lastKeyPress = DateTime.MinValue;
        private TimeSpan keyDebounceTime = TimeSpan.FromMilliseconds(80);
        private int[,] lastDisplayField;
        private bool forceRedraw = true;

        public TetrisGame()
        {
            gameField = new GameField();
            random = new Random();
            score = 0;
            gameOver = false;
            lastDisplayField = new int[gameField.Height, gameField.Width];
            SpawnNewTetromino();
        }

        private void SpawnNewTetromino()
        {
            TetrominoType type = (TetrominoType)random.Next(7);
            currentTetromino = new Tetromino(type, gameField.Width / 2 - 1, 0);
            
            if (!gameField.CanPlace(currentTetromino, currentTetromino.X, currentTetromino.Y))
            {
                gameOver = true;
            }
        }

        public void MoveTetromino(int deltaX, int deltaY)
        {
            if (gameField.CanPlace(currentTetromino, currentTetromino.X + deltaX, currentTetromino.Y + deltaY))
            {
                currentTetromino.X += deltaX;
                currentTetromino.Y += deltaY;
            }
            else if (deltaY > 0)
            {
                gameField.PlaceTetromino(currentTetromino);
                int linesCleared = gameField.ClearLines();
                score += linesCleared * 100;
                
                if (gameField.IsGameOver())
                {
                    gameOver = true;
                    return;
                }
                
                SpawnNewTetromino();
            }
        }

        public void RotateTetromino()
        {
            var rotated = currentTetromino.GetRotatedCopy();
            if (gameField.CanPlace(rotated, rotated.X, rotated.Y))
            {
                currentTetromino = rotated;
            }
        }

        private bool HasFieldChanged(int[,] currentField)
        {
            if (forceRedraw || gameOver) return true;
            
            for (int y = 0; y < gameField.Height; y++)
            {
                for (int x = 0; x < gameField.Width; x++)
                {
                    if (currentField[y, x] != lastDisplayField[y, x])
                        return true;
                }
            }
            return false;
        }

        public void Draw()
        {
            var displayField = new int[gameField.Height, gameField.Width];
            Array.Copy(gameField.Field, displayField, gameField.Field.Length);
            
            if (!gameOver && currentTetromino != null)
            {
                int rows = currentTetromino.Shape.GetLength(0);
                int cols = currentTetromino.Shape.GetLength(1);
                
                for (int i = 0; i < rows; i++)
                {
                    for (int j = 0; j < cols; j++)
                    {
                        if (currentTetromino.Shape[i, j] == 1)
                        {
                            int fieldX = currentTetromino.X + j;
                            int fieldY = currentTetromino.Y + i;
                            if (fieldY >= 0 && fieldY < gameField.Height && 
                                fieldX >= 0 && fieldX < gameField.Width)
                            {
                                displayField[fieldY, fieldX] = 1;
                            }
                        }
                    }
                }
            }

            // Always redraw if game over state or if field changed
            if (!gameOver && !HasFieldChanged(displayField)) return;

            try
            {
                Console.SetCursorPosition(0, 0);
                
                // Header
                Console.WriteLine($"TETRIS - Score: {score}");
                Console.WriteLine("Controls: A/D - move, S - drop, W - rotate, Q - quit");
                Console.WriteLine();

                // Top border
                Console.Write("┌");
                for (int x = 0; x < gameField.Width; x++) Console.Write("──");
                Console.WriteLine("┐");

                // Game field
                for (int y = 0; y < gameField.Height; y++)
                {
                    Console.Write("│");
                    for (int x = 0; x < gameField.Width; x++)
                    {
                        Console.Write(displayField[y, x] == 1 ? "██" : "  ");
                    }
                    Console.WriteLine("│");
                }

                // Bottom border
                Console.Write("└");
                for (int x = 0; x < gameField.Width; x++) Console.Write("──");
                Console.WriteLine("┘");

                if (gameOver)
                {
                    Console.WriteLine();
                    Console.WriteLine("GAME OVER!");
                    Console.WriteLine("Press R to restart or Q to quit");
                }
                else
                {
                    // Clear potential game over text
                    Console.WriteLine();
                    Console.WriteLine("                    ");
                    Console.WriteLine("                              ");
                }
            }
            catch
            {
                // Fallback - simple output without positioning
                Console.Clear();
                Console.WriteLine($"TETRIS - Score: {score}");
                Console.WriteLine("Controls: A/D - move, S - drop, W - rotate, Q - quit");
                Console.WriteLine();

                Console.Write("┌");
                for (int x = 0; x < gameField.Width; x++) Console.Write("──");
                Console.WriteLine("┐");

                for (int y = 0; y < gameField.Height; y++)
                {
                    Console.Write("│");
                    for (int x = 0; x < gameField.Width; x++)
                    {
                        Console.Write(displayField[y, x] == 1 ? "██" : "  ");
                    }
                    Console.WriteLine("│");
                }

                Console.Write("└");
                for (int x = 0; x < gameField.Width; x++) Console.Write("──");
                Console.WriteLine("┘");

                if (gameOver)
                {
                    Console.WriteLine();
                    Console.WriteLine("GAME OVER!");
                    Console.WriteLine("Press R to restart or Q to quit");
                }
            }

            // Save current field state
            Array.Copy(displayField, lastDisplayField, displayField.Length);
            forceRedraw = false;
        }

        private bool ProcessKeyInput()
        {
            if (!Console.KeyAvailable) return false;
            
            ConsoleKeyInfo key = Console.ReadKey(true);
            DateTime now = DateTime.Now;
            
            // Simple debounce
            if (now - lastKeyPress < keyDebounceTime) return false;
            
            if (gameOver)
            {
                if (key.Key == ConsoleKey.R)
                {
                    gameField = new GameField();
                    score = 0;
                    gameOver = false;
                    lastDisplayField = new int[gameField.Height, gameField.Width];
                    SpawnNewTetromino();
                    forceRedraw = true;
                    lastKeyPress = now;
                    return true;
                }
                else if (key.Key == ConsoleKey.Q || key.Key == ConsoleKey.Escape)
                {
                    Environment.Exit(0);
                }
                return false;
            }

            bool moved = false;
            switch (key.Key)
            {
                case ConsoleKey.A:
                case ConsoleKey.LeftArrow:
                    MoveTetromino(-1, 0);
                    moved = true;
                    break;
                case ConsoleKey.D:
                case ConsoleKey.RightArrow:
                    MoveTetromino(1, 0);
                    moved = true;
                    break;
                case ConsoleKey.S:
                case ConsoleKey.DownArrow:
                    MoveTetromino(0, 1);
                    moved = true;
                    break;
                case ConsoleKey.W:
                case ConsoleKey.UpArrow:
                    RotateTetromino();
                    moved = true;
                    break;
                case ConsoleKey.Q:
                case ConsoleKey.Escape:
                    Environment.Exit(0);
                    break;
            }
            
            if (moved) lastKeyPress = now;
            return moved;
        }

        public void Run()
        {
            DateTime lastDrop = DateTime.Now;
            TimeSpan dropInterval = TimeSpan.FromMilliseconds(500);
            
            // Initial draw
            Draw();
            
            while (true)
            {
                DateTime now = DateTime.Now;
                bool moved = false;
                
                // Auto-drop tetromino
                if (now - lastDrop > dropInterval && !gameOver)
                {
                    MoveTetromino(0, 1);
                    lastDrop = now;
                    moved = true;
                }

                // Process keyboard input (only one key per cycle)
                moved |= ProcessKeyInput();

                // Redraw if something moved or game over
                if (moved || gameOver)
                {
                    Draw();
                }

                // Sleep to prevent high CPU usage
                Thread.Sleep(16); // ~60 FPS limit
            }
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "Tetris";
            
            try
            {
                Console.CursorVisible = false;
            }
            catch
            {
                // Ignore if cursor visibility cannot be set
            }
            
            var game = new TetrisGame();
            game.Run();
        }
    }
}
