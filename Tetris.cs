using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp1
{
    public class TetrisForm : Form
    {
        private const int Cols = 10, Rows = 20, CellSize = 28;
        private System.Windows.Forms.Timer gameTimer;
        private int[,] board = new int[Rows, Cols];
        private Point currentPiecePos;
        private int[,] currentPiece;
        private int[,] nextPiece;
        private Random rnd = new Random();
        private int score = 0;
        private int bestRecord = 0;
        private bool isGameOver = false;

        private readonly int[][,] Shapes = new int[][,]
        {
            new int[,] { {1,1,1,1} },
            new int[,] { {1,1}, {1,1} },
            new int[,] { {0,1,0}, {1,1,1} },
            new int[,] { {0,1,1}, {1,1,0} },
            new int[,] { {1,1,0}, {0,1,1} },
            new int[,] { {1,0,0}, {1,1,1} },
            new int[,] { {0,0,1}, {1,1,1} }
        };

        private Label lblScore, lblRecord, lblNext;

        public TetrisForm()
        {
            Text = "Тетрис";
            BackColor = Color.FromArgb(18, 8, 12);
            ClientSize = new Size(Cols * CellSize + 160, Rows * CellSize + 40);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;
            KeyPreview = true;

            lblScore = new Label { ForeColor = Color.FromArgb(255, 205, 60), Font = new Font("Segoe UI", 14, FontStyle.Bold), Location = new Point(Cols * CellSize + 20, 20), AutoSize = true };
            lblRecord = new Label { ForeColor = Color.LightGreen, Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(Cols * CellSize + 20, 60), AutoSize = true };
            lblNext = new Label { ForeColor = Color.LightSkyBlue, Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(Cols * CellSize + 20, 120), AutoSize = true, Text = "Следующая:" };

            Controls.Add(lblScore);
            Controls.Add(lblRecord);
            Controls.Add(lblNext);

            LoadRecordFromDb();
            UpdateScoreUI();

            gameTimer = new System.Windows.Forms.Timer { Interval = 400 };
            gameTimer.Tick += GameTimer_Tick;

            StartGame();
        }

        private void StartGame()
        {
            board = new int[Rows, Cols];
            score = 0;
            isGameOver = false;
            nextPiece = Shapes[rnd.Next(Shapes.Length)];
            UpdateScoreUI();
            SpawnPiece();
            gameTimer.Start();
            Invalidate();
        }

        private void LoadRecordFromDb()
        {
            if (CurrentUser.Id == 0) return;
            try
            {
                var dt = DbHelper.GetData("SELECT Record_tet FROM tetriss WHERE Id_p = @Id_p", new SqlParameter("@Id_p", CurrentUser.Id));
                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                {
                    bestRecord = Convert.ToInt32(dt.Rows[0][0]);
                }
            }
            catch { }
        }

        private void SaveRecordToDb()
        {
            if (CurrentUser.Id == 0 || score <= bestRecord) return;
            try
            {
                if (DbHelper.SaveGameRecord("tetriss", "Record_tet", CurrentUser.Id, score))
                {
                    bestRecord = score;
                    MessageBox.Show($"Новый рекорд: {score}!", "Успех");
                }
            }
            catch { }
        }

        private void SpawnPiece()
        {
            currentPiece = nextPiece;
            nextPiece = Shapes[rnd.Next(Shapes.Length)];
            currentPiecePos = new Point(Cols / 2 - currentPiece.GetLength(1) / 2, 0);

            if (!CanMove(currentPiece, currentPiecePos.X, currentPiecePos.Y))
            {
                GameOver();
            }
        }

        private bool CanMove(int[,] piece, int newX, int newY)
        {
            for (int r = 0; r < piece.GetLength(0); r++)
            {
                for (int c = 0; c < piece.GetLength(1); c++)
                {
                    if (piece[r, c] == 1)
                    {
                        int boardX = newX + c;
                        int boardY = newY + r;
                        if (boardX < 0 || boardX >= Cols || boardY >= Rows || boardY < 0) return false;
                        if (boardY >= 0 && board[boardY, boardX] != 0) return false;
                    }
                }
            }
            return true;
        }

        private void GameTimer_Tick(object sender, EventArgs e)
        {
            if (!isGameOver)
            {
                if (CanMove(currentPiece, currentPiecePos.X, currentPiecePos.Y + 1))
                    currentPiecePos.Y++;
                else
                    LockPiece();
                Invalidate();
            }
        }

        private void LockPiece()
        {
            for (int r = 0; r < currentPiece.GetLength(0); r++)
                for (int c = 0; c < currentPiece.GetLength(1); c++)
                    if (currentPiece[r, c] == 1)
                        board[currentPiecePos.Y + r, currentPiecePos.X + c] = 1;

            ClearLines();
            SpawnPiece();
        }

        private void ClearLines()
        {
            int lines = 0;
            for (int r = Rows - 1; r >= 0; r--)
            {
                bool full = true;
                for (int c = 0; c < Cols; c++)
                    if (board[r, c] == 0) { full = false; break; }

                if (full)
                {
                    lines++;
                    for (int i = r; i > 0; i--)
                        for (int c = 0; c < Cols; c++)
                            board[i, c] = board[i - 1, c];
                }
            }

            if (lines > 0)
            {
                score += lines * 100;
                UpdateScoreUI();
            }
        }

        private void UpdateScoreUI()
        {
            lblScore.Text = $"Очки: {score}";
            lblRecord.Text = $"Рекорд: {Math.Max(score, bestRecord)}";
        }

        private void GameOver()
        {
            isGameOver = true;
            gameTimer.Stop();
            SaveRecordToDb();
            var res = MessageBox.Show($"Игра окончена!\nОчки: {score}\nСыграть еще?", "Тетрис", MessageBoxButtons.YesNo);
            if (res == DialogResult.Yes) StartGame();
            else Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (isGameOver) return;

            if (e.KeyCode == Keys.A && CanMove(currentPiece, currentPiecePos.X - 1, currentPiecePos.Y))
                currentPiecePos.X--;
            else if (e.KeyCode == Keys.D && CanMove(currentPiece, currentPiecePos.X + 1, currentPiecePos.Y))
                currentPiecePos.X++;
            else if (e.KeyCode == Keys.S && CanMove(currentPiece, currentPiecePos.X, currentPiecePos.Y + 1))
                currentPiecePos.Y++;
            else if (e.KeyCode == Keys.W)
            {
                int[,] rotated = Rotate(currentPiece);
                if (CanMove(rotated, currentPiecePos.X, currentPiecePos.Y)) currentPiece = rotated;
            }
            else if (e.KeyCode == Keys.Space)
            {
                while (CanMove(currentPiece, currentPiecePos.X, currentPiecePos.Y + 1)) currentPiecePos.Y++;
                LockPiece();
            }
            Invalidate();
        }

        private int[,] Rotate(int[,] matrix)
        {
            int rows = matrix.GetLength(0);
            int cols = matrix.GetLength(1);
            int[,] res = new int[cols, rows];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    res[j, rows - 1 - i] = matrix[i, j];
            return res;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    Color fill = board[r, c] == 1 ? Color.FromArgb(0, 200, 230) : Color.FromArgb(40, 20, 28);
                    using (var b = new SolidBrush(fill))
                        g.FillRectangle(b, c * CellSize + 2, r * CellSize + 2, CellSize - 4, CellSize - 4);
                }

            if (!isGameOver && currentPiece != null)
            {
                for (int r = 0; r < currentPiece.GetLength(0); r++)
                    for (int c = 0; c < currentPiece.GetLength(1); c++)
                        if (currentPiece[r, c] == 1)
                        {
                            using (var b = new SolidBrush(Color.FromArgb(255, 205, 60)))
                                g.FillRectangle(b, (currentPiecePos.X + c) * CellSize + 2, (currentPiecePos.Y + r) * CellSize + 2, CellSize - 4, CellSize - 4);
                        }
            }

            if (nextPiece != null)
            {
                int previewX = Cols * CellSize + 25;
                int previewY = 150;
                for (int r = 0; r < nextPiece.GetLength(0); r++)
                    for (int c = 0; c < nextPiece.GetLength(1); c++)
                        if (nextPiece[r, c] == 1)
                        {
                            using (var b = new SolidBrush(Color.FromArgb(0, 200, 230)))
                                g.FillRectangle(b, previewX + c * 20, previewY + r * 20, 18, 18);
                        }
            }
        }
    }
}