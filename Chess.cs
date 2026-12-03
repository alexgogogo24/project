using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace WinFormsApp1
{
    public class ChessForm : Form
    {
        private const int N = 8, CellSize = 65;
        private string[,] board = new string[N, N];
        private int selectedR = -1, selectedC = -1;
        private bool isWhiteTurn = true;
        private int moveCount = 0;
        private int bestRecordMoves = 0;

        private Label lblInfo;
        private readonly string whitePieces = "♔♕♖♗♘♙";
        private readonly string blackPieces = "♚♛♜♝♞♟";

        private readonly Dictionary<string, int> pieceValues = new Dictionary<string, int> {
            { "♙", 100 }, { "♘", 320 }, { "♗", 330 }, { "♖", 500 }, { "♕", 900 }, { "♔", 20000 },
            { "♟", -100 }, { "♞", -320 }, { "♝", -330 }, { "♜", -500 }, { "♛", -900 }, { "♚", -20000 }
        };

        public ChessForm()
        {
            Text = "Шахматы (Против ИИ)";
            BackColor = Color.FromArgb(18, 8, 12);
            ClientSize = new Size(N * CellSize + 40, N * CellSize + 80);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;

            lblInfo = new Label { ForeColor = Color.FromArgb(255, 205, 60), Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(20, N * CellSize + 10), AutoSize = true };
            Controls.Add(lblInfo);

            LoadRecordFromDb();
            StartGame();
        }

        private void StartGame()
        {
            board = new string[N, N];
            string[] blackBackRow = { "♜", "♞", "♝", "♛", "♚", "♝", "♞", "♜" };
            for (int c = 0; c < N; c++)
            {
                board[0, c] = blackBackRow[c];
                board[1, c] = "♟";
            }
            string[] whiteBackRow = { "♖", "♘", "♗", "♕", "♔", "♗", "♘", "♖" };
            for (int c = 0; c < N; c++)
            {
                board[6, c] = "♙";
                board[7, c] = whiteBackRow[c];
            }

            isWhiteTurn = true;
            selectedR = selectedC = -1;
            moveCount = 0;
            UpdateInfo();
            Invalidate();
        }

        private void LoadRecordFromDb()
        {
            if (CurrentUser.Id == 0) return;
            try
            {
                var dt = DbHelper.GetData("SELECT Record_shamati FROM Shamati WHERE Id_p = @Id_p", new SqlParameter("@Id_p", CurrentUser.Id));
                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                    bestRecordMoves = Convert.ToInt32(dt.Rows[0][0]);
            }
            catch { }
        }

        private void SaveWinToDb()
        {
            if (CurrentUser.Id == 0) return;

            if (bestRecordMoves == 0 || moveCount < bestRecordMoves)
            {
                try
                {
                    string query = @"
                        IF EXISTS (SELECT 1 FROM Shamati WHERE Id_p = @playerId)
                        BEGIN
                            UPDATE Shamati 
                            SET Record_shamati = @newRecord 
                            WHERE Id_p = @playerId AND (Record_shamati > @newRecord OR Record_shamati = 0 OR Record_shamati IS NULL)
                        END
                        ELSE
                        BEGIN
                            INSERT INTO Shamati (Id_p, Record_shamati) VALUES (@playerId, @newRecord)
                        END";

                    SqlParameter[] parameters = {
                        new SqlParameter("@playerId", CurrentUser.Id),
                        new SqlParameter("@newRecord", moveCount)
                    };

                    DbHelper.Execute(query, parameters);
                    bestRecordMoves = moveCount;
                    MessageBox.Show($"Новый рекорд! Мат за {moveCount} ходов.", "Успех");
                }
                catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message); }
            }
            UpdateInfo();
        }

        private void UpdateInfo()
        {
            string recordStr = bestRecordMoves > 0 ? $"{bestRecordMoves} ходов" : "нет";
            lblInfo.Text = $"Ходов: {moveCount} | Рекорд: {recordStr} | {(isWhiteTurn ? "Ваш ход (Белые)" : "Ход ИИ...")}";
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (!isWhiteTurn) return;

            int c = e.X / CellSize;
            int r = e.Y / CellSize;
            if (r < 0 || r >= N || c < 0 || c >= N) return;

            if (selectedR == -1)
            {
                if (!string.IsNullOrEmpty(board[r, c]) && whitePieces.Contains(board[r, c]))
                {
                    selectedR = r; selectedC = c;
                    Invalidate();
                }
            }
            else
            {
                if (IsValidMove(board, selectedR, selectedC, r, c, true))
                {
                    MakeMove(board, selectedR, selectedC, r, c);
                    selectedR = selectedC = -1;
                    isWhiteTurn = false;
                    moveCount++;
                    UpdateInfo();
                    Invalidate();

                    if (IsCheckmate("♚", board)) { MessageBox.Show("Мат! Вы победили!"); SaveWinToDb(); StartGame(); return; }

                    System.Windows.Forms.Timer aiTimer = new System.Windows.Forms.Timer { Interval = 100 };
                    aiTimer.Tick += (s, ev) => { aiTimer.Stop(); MakeAIMove(); };
                    aiTimer.Start();
                }
                else
                {
                    if (!string.IsNullOrEmpty(board[r, c]) && whitePieces.Contains(board[r, c]))
                    {
                        selectedR = r; selectedC = c; Invalidate();
                    }
                }
            }
        }

        private void MakeMove(string[,] b, int r1, int c1, int r2, int c2)
        {
            b[r2, c2] = b[r1, c1];
            b[r1, c1] = null;
            if (b[r2, c2] == "♙" && r2 == 0) b[r2, c2] = "♕";
            if (b[r2, c2] == "♟" && r2 == 7) b[r2, c2] = "♛";
        }

        private void UndoMove(string[,] b, int r1, int c1, int r2, int c2, string captured)
        {
            b[r1, c1] = b[r2, c2];
            b[r2, c2] = captured;
        }

        private bool IsPathClear(string[,] b, int r1, int c1, int r2, int c2)
        {
            int stepR = Math.Sign(r2 - r1);
            int stepC = Math.Sign(c2 - c1);
            int curR = r1 + stepR, curC = c1 + stepC;

            while (curR != r2 || curC != c2)
            {
                if (!string.IsNullOrEmpty(b[curR, curC])) return false;
                curR += stepR; curC += stepC;
            }
            return true;
        }

        private bool IsValidMove(string[,] b, int r1, int c1, int r2, int c2, bool isPlayer)
        {
            if (r2 < 0 || r2 >= N || c2 < 0 || c2 >= N) return false;
            string piece = b[r1, c1];
            string target = b[r2, c2];
            if (string.IsNullOrEmpty(piece)) return false;

            if (isPlayer && !string.IsNullOrEmpty(target) && whitePieces.Contains(target)) return false;
            if (!isPlayer && !string.IsNullOrEmpty(target) && blackPieces.Contains(target)) return false;

            int dr = r2 - r1, dc = c2 - c1;
            int absR = Math.Abs(dr), absC = Math.Abs(dc);

            bool isValid = false;
            switch (piece)
            {
                case "♙":
                    if (dc == 0 && dr == -1 && target == null) isValid = true;
                    else if (dr == -2 && r1 == 6 && dc == 0 && target == null && b[r1 - 1, c1] == null) isValid = true;
                    else if (absC == 1 && dr == -1 && target != null && blackPieces.Contains(target)) isValid = true;
                    break;
                case "♟":
                    if (dc == 0 && dr == 1 && target == null) isValid = true;
                    else if (dr == 2 && r1 == 1 && dc == 0 && target == null && b[r1 + 1, c1] == null) isValid = true;
                    else if (absC == 1 && dr == 1 && target != null && whitePieces.Contains(target)) isValid = true;
                    break;
                case "♖":
                case "♜":
                    if (dc == 0 || dr == 0) isValid = IsPathClear(b, r1, c1, r2, c2);
                    break;
                case "♘":
                case "♞":
                    isValid = (absR == 2 && absC == 1) || (absR == 1 && absC == 2);
                    break;
                case "♗":
                case "♝":
                    if (absR == absC) isValid = IsPathClear(b, r1, c1, r2, c2);
                    break;
                case "♕":
                case "♛":
                    if (dc == 0 || dr == 0 || absR == absC) isValid = IsPathClear(b, r1, c1, r2, c2);
                    break;
                case "♔":
                case "♚":
                    isValid = absR <= 1 && absC <= 1;
                    break;
            }

            if (isValid)
            {
                string captured = b[r2, c2];
                MakeMove(b, r1, c1, r2, c2);
                if (IsKingInCheck(isPlayer ? whitePieces : blackPieces, b))
                    isValid = false;
                UndoMove(b, r1, c1, r2, c2, captured);
            }

            return isValid;
        }

        private bool IsKingInCheck(string kingColorPieces, string[,] b)
        {
            string king = kingColorPieces.Contains("♔") ? "♔" : "♚";
            int kr = -1, kc = -1;
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                    if (b[r, c] == king) { kr = r; kc = c; }

            if (kr == -1) return true;

            bool isWhite = kingColorPieces.Contains("♔");
            string enemyPieces = isWhite ? blackPieces : whitePieces;

            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                    if (!string.IsNullOrEmpty(b[r, c]) && enemyPieces.Contains(b[r, c]))
                    {
                        if (IsPseudoValidMove(b, r, c, kr, kc)) return true;
                    }
            return false;
        }

        private bool IsPseudoValidMove(string[,] b, int r1, int c1, int r2, int c2)
        {
            string piece = b[r1, c1];
            string target = b[r2, c2];
            if (string.IsNullOrEmpty(piece)) return false;
            if (!string.IsNullOrEmpty(target) && Math.Sign(pieceValues[piece]) == Math.Sign(pieceValues[target])) return false;

            int dr = r2 - r1, dc = c2 - c1;
            int absR = Math.Abs(dr), absC = Math.Abs(dc);

            switch (piece)
            {
                case "♙": return (dc == 0 && dr == -1 && target == null) || (absC == 1 && dr == -1 && target != null);
                case "♟": return (dc == 0 && dr == 1 && target == null) || (absC == 1 && dr == 1 && target != null);
                case "♖": case "♜": return (dc == 0 || dr == 0) && IsPathClear(b, r1, c1, r2, c2);
                case "♘": case "♞": return (absR == 2 && absC == 1) || (absR == 1 && absC == 2);
                case "♗": case "♝": return absR == absC && IsPathClear(b, r1, c1, r2, c2);
                case "♕": case "♛": return (dc == 0 || dr == 0 || absR == absC) && IsPathClear(b, r1, c1, r2, c2);
                case "♔": case "♚": return absR <= 1 && absC <= 1;
            }
            return false;
        }

        private void MakeAIMove()
        {
            var moves = GetAllLegalMoves(board, false);
            if (moves.Count == 0)
            {
                MessageBox.Show("Мат! Вы победили!"); SaveWinToDb(); StartGame(); return;
            }

            int bestScore = -999999;
            (int r1, int c1, int r2, int c2) bestMove = moves[0];

            foreach (var move in moves)
            {
                string captured = board[move.r2, move.c2];
                MakeMove(board, move.r1, move.c1, move.r2, move.c2);

                int score = Minimax(board, 2, -999999, 999999, true);

                UndoMove(board, move.r1, move.c1, move.r2, move.c2, captured);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                }
            }

            MakeMove(board, bestMove.r1, bestMove.c1, bestMove.r2, bestMove.c2);
            isWhiteTurn = true;
            UpdateInfo();
            Invalidate();

            if (IsCheckmate("♔", board)) { MessageBox.Show("Мат! ИИ победил."); StartGame(); }
        }

        private int Minimax(string[,] b, int depth, int alpha, int beta, bool isMaximizing)
        {
            if (depth == 0)
                return EvaluateBoard(b);

            if (isMaximizing)
            {
                int maxEval = -999999;
                foreach (var move in GetAllLegalMoves(b, false))
                {
                    string captured = b[move.r2, move.c2];
                    MakeMove(b, move.r1, move.c1, move.r2, move.c2);
                    int eval = Minimax(b, depth - 1, alpha, beta, false);
                    UndoMove(b, move.r1, move.c1, move.r2, move.c2, captured);

                    maxEval = Math.Max(maxEval, eval);
                    alpha = Math.Max(alpha, eval);
                    if (beta <= alpha) break;
                }
                return maxEval;
            }
            else
            {
                int minEval = 999999;
                foreach (var move in GetAllLegalMoves(b, true))
                {
                    string captured = b[move.r2, move.c2];
                    MakeMove(b, move.r1, move.c1, move.r2, move.c2);
                    int eval = Minimax(b, depth - 1, alpha, beta, true);
                    UndoMove(b, move.r1, move.c1, move.r2, move.c2, captured);

                    minEval = Math.Min(minEval, eval);
                    beta = Math.Min(beta, eval);
                    if (beta <= alpha) break;
                }
                return minEval;
            }
        }

        private List<(int r1, int c1, int r2, int c2)> GetAllLegalMoves(string[,] b, bool isWhite)
        {
            var moves = new List<(int r1, int c1, int r2, int c2)>();
            string pieces = isWhite ? whitePieces : blackPieces;

            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                    if (!string.IsNullOrEmpty(b[r, c]) && pieces.Contains(b[r, c]))
                    {
                        for (int tr = 0; tr < N; tr++)
                            for (int tc = 0; tc < N; tc++)
                                if (IsValidMove(b, r, c, tr, tc, isWhite))
                                    moves.Add((r, c, tr, tc));
                    }
            return moves;
        }

        private int EvaluateBoard(string[,] b)
        {
            int score = 0;
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                    if (!string.IsNullOrEmpty(b[r, c]))
                    {
                        score += pieceValues[b[r, c]];

                        if (r >= 3 && r <= 4 && c >= 3 && c <= 4) score += Math.Sign(pieceValues[b[r, c]]) * 10;
                    }
            return score;
        }

        private bool IsCheckmate(string kingSymbol, string[,] b)
        {
            bool kingExists = false;
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                    if (b[r, c] == kingSymbol) kingExists = true;

            return !kingExists;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

            for (int r = 0; r < N; r++)
            {
                for (int c = 0; c < N; c++)
                {
                    Color bg = (r + c) % 2 == 0 ? Color.FromArgb(240, 220, 180) : Color.FromArgb(100, 60, 40);
                    using (var b = new SolidBrush(bg))
                        g.FillRectangle(b, c * CellSize, r * CellSize, CellSize, CellSize);

                    if (selectedR == r && selectedC == c)
                        using (var p = new Pen(Color.Yellow, 4))
                            g.DrawRectangle(p, c * CellSize + 2, r * CellSize + 2, CellSize - 4, CellSize - 4);

                    if (!string.IsNullOrEmpty(board[r, c]))
                    {
                        bool isWhite = whitePieces.Contains(board[r, c]);
                        using (var font = new Font("Arial", 36, FontStyle.Regular))
                        using (var brush = new SolidBrush(isWhite ? Color.White : Color.Black))
                        {
                            var size = g.MeasureString(board[r, c], font);
                            float x = c * CellSize + (CellSize - size.Width) / 2;
                            float y = r * CellSize + (CellSize - size.Height) / 2;
                            g.DrawString(board[r, c], font, brush, x, y);

                            if (isWhite)
                                g.DrawString(board[r, c], font, Brushes.Black, x, y);
                        }
                    }
                }
            }
        }
    }
}