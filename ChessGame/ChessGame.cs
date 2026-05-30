using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame
{
    public enum PieceType { None, Pawn, Knight, Bishop, Rook, Queen, King }
    public enum PieceColor { None, White, Black }

    public class ChessPiece
    {
        public PieceType Type { get; set; }
        public PieceColor Color { get; set; }
        public bool HasMoved { get; set; } = false;

        public ChessPiece(PieceType type, PieceColor color)
        {
            Type = type;
            Color = color;
        }

        public ChessPiece Clone()
        {
            return new ChessPiece(Type, Color) { HasMoved = this.HasMoved };
        }
    }

    public class ChessEngine
    {
        public ChessPiece?[,] Board { get; private set; } = new ChessPiece?[8, 8];
        public PieceColor CurrentTurn { get; private set; } = PieceColor.White;
        public bool IsGameOver { get; private set; } = false;
        public string GameStatus { get; private set; } = "White's Turn";

        public ChessEngine()
        {
            InitializeBoard();
        }

        private void InitializeBoard()
        {
            Board[0, 0] = new ChessPiece(PieceType.Rook, PieceColor.Black);
            Board[0, 1] = new ChessPiece(PieceType.Knight, PieceColor.Black);
            Board[0, 2] = new ChessPiece(PieceType.Bishop, PieceColor.Black);
            Board[0, 3] = new ChessPiece(PieceType.Queen, PieceColor.Black);
            Board[0, 4] = new ChessPiece(PieceType.King, PieceColor.Black);
            Board[0, 5] = new ChessPiece(PieceType.Bishop, PieceColor.Black);
            Board[0, 6] = new ChessPiece(PieceType.Knight, PieceColor.Black);
            Board[0, 7] = new ChessPiece(PieceType.Rook, PieceColor.Black);
            for (int c = 0; c < 8; c++) Board[1, c] = new ChessPiece(PieceType.Pawn, PieceColor.Black);

            Board[7, 0] = new ChessPiece(PieceType.Rook, PieceColor.White);
            Board[7, 1] = new ChessPiece(PieceType.Knight, PieceColor.White);
            Board[7, 2] = new ChessPiece(PieceType.Bishop, PieceColor.White);
            Board[7, 3] = new ChessPiece(PieceType.Queen, PieceColor.White);
            Board[7, 4] = new ChessPiece(PieceType.King, PieceColor.White);
            Board[7, 5] = new ChessPiece(PieceType.Bishop, PieceColor.White);
            Board[7, 6] = new ChessPiece(PieceType.Knight, PieceColor.White);
            Board[7, 7] = new ChessPiece(PieceType.Rook, PieceColor.White);
            for (int c = 0; c < 8; c++) Board[6, c] = new ChessPiece(PieceType.Pawn, PieceColor.White);
        }

        public bool TryMovePiece(int fromRow, int fromCol, int toRow, int toCol)
        {
            if (IsGameOver) return false;

            ChessPiece? piece = Board[fromRow, fromCol];
            if (piece == null || piece.Color != CurrentTurn) return false;

            if (!IsLegalMove(fromRow, fromCol, toRow, toCol)) return false;

            Board[toRow, toCol] = piece;
            Board[fromRow, fromCol] = null;
            piece.HasMoved = true;

            if (piece.Type == PieceType.Pawn)
            {
                if ((piece.Color == PieceColor.White && toRow == 0) || (piece.Color == PieceColor.Black && toRow == 7))
                {
                    piece.Type = PieceType.Queen;
                }
            }

            CurrentTurn = (CurrentTurn == PieceColor.White) ? PieceColor.Black : PieceColor.White;
            UpdateGameStatus();
            return true;
        }

        private void UpdateGameStatus()
        {
            bool isInCheck = IsKingInCheck(CurrentTurn);
            bool hasLegalMoves = HasAnyLegalMoves(CurrentTurn);

            if (!hasLegalMoves)
            {
                IsGameOver = true;
                if (isInCheck)
                {
                    PieceColor winner = (CurrentTurn == PieceColor.White) ? PieceColor.Black : PieceColor.White;
                    GameStatus = $"Checkmate! {winner} Wins!";
                }
                else
                {
                    GameStatus = "Stalemate! It's a Draw.";
                }
            }
            else
            {
                GameStatus = isInCheck ? $"{CurrentTurn} is in CHECK!" : $"{CurrentTurn}'s Turn";
            }
        }

        private bool IsLegalMove(int fromRow, int fromCol, int toRow, int toCol)
        {
            ChessPiece? piece = Board[fromRow, fromCol];
            ChessPiece? target = Board[toRow, toCol];

            if (piece == null) return false;
            if (target != null && target.Color == piece.Color) return false;
            if (!IsValidPieceMove(fromRow, fromCol, toRow, toCol, piece)) return false;

            ChessPiece?[,] tempBoard = CloneBoard();
            tempBoard[toRow, toCol] = tempBoard[fromRow, fromCol];
            tempBoard[fromRow, fromCol] = null;

            if (IsKingInCheck(piece.Color, tempBoard)) return false;

            return true;
        }

        private bool IsValidPieceMove(int fr, int fc, int tr, int tc, ChessPiece piece)
        {
            int dr = tr - fr;
            int dc = tc - fc;

            switch (piece.Type)
            {
                case PieceType.Pawn:
                    int direction = (piece.Color == PieceColor.White) ? -1 : 1;
                    bool isAtStart = (piece.Color == PieceColor.White && fr == 6) || (piece.Color == PieceColor.Black && fr == 1);
                    if (dc == 0)
                    {
                        if (dr == direction && Board[tr, tc] == null) return true;
                        if (dr == 2 * direction && isAtStart && Board[fr + direction, fc] == null && Board[tr, tc] == null) return true;
                    }
                    else if (Math.Abs(dc) == 1 && dr == direction && Board[tr, tc] != null)
                    {
                        return true;
                    }
                    return false;

                case PieceType.Knight:
                    return (Math.Abs(dr) == 2 && Math.Abs(dc) == 1) || (Math.Abs(dr) == 1 && Math.Abs(dc) == 2);

                case PieceType.Bishop:
                    return Math.Abs(dr) == Math.Abs(dc) && dr != 0 && IsPathClear(fr, fc, tr, tc);

                case PieceType.Rook:
                    return (dr == 0 || dc == 0) && (dr != 0 || dc != 0) && IsPathClear(fr, fc, tr, tc);

                case PieceType.Queen:
                    return ((dr == 0 || dc == 0) || (Math.Abs(dr) == Math.Abs(dc))) && (dr != 0 || dc != 0) && IsPathClear(fr, fc, tr, tc);

                case PieceType.King:
                    return Math.Abs(dr) <= 1 && Math.Abs(dc) <= 1 && (dr != 0 || dc != 0);
            }
            return false;
        }

        private bool IsPathClear(int fr, int fc, int tr, int tc)
        {
            int dr = Math.Sign(tr - fr);
            int dc = Math.Sign(tc - fc);
            int r = fr + dr;
            int c = fc + dc;

            while (r != tr || c != tc)
            {
                if (Board[r, c] != null) return false;
                r += dr;
                c += dc;
            }
            return true;
        }

        private bool IsKingInCheck(PieceColor color, ChessPiece?[,]? boardState = null)
        {
            boardState ??= Board;
            int kingRow = -1, kingCol = -1;

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    if (boardState[r, c] != null && boardState[r, c]!.Type == PieceType.King && boardState[r, c]!.Color == color)
                    {
                        kingRow = r; kingCol = c;
                    }
                }
            }

            if (kingRow == -1) return true;

            PieceColor opponent = (color == PieceColor.White) ? PieceColor.Black : PieceColor.White;
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    if (boardState[r, c] != null && boardState[r, c]!.Color == opponent)
                    {
                        if (IsValidPieceMove(r, c, kingRow, kingCol, boardState[r, c]!)) return true;
                    }
                }
            }
            return false;
        }

        private bool HasAnyLegalMoves(PieceColor color)
        {
            for (int fr = 0; fr < 8; fr++)
            {
                for (int fc = 0; fc < 8; fc++)
                {
                    if (Board[fr, fc] != null && Board[fr, fc]!.Color == color)
                    {
                        for (int tr = 0; tr < 8; tr++)
                        {
                            for (int tc = 0; tc < 8; tc++)
                            {
                                if (IsLegalMove(fr, fc, tr, tc)) return true;
                            }
                        }
                    }
                }
            }
            return false;
        }

        private ChessPiece?[,] CloneBoard()
        {
            ChessPiece?[,] clone = new ChessPiece?[8, 8];
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    if (Board[r, c] != null) clone[r, c] = Board[r, c]!.Clone();
                }
            }
            return clone;
        }

        public void ResetGame()
        {
            Board = new ChessPiece?[8, 8];
            CurrentTurn = PieceColor.White;
            IsGameOver = false;
            InitializeBoard();
            GameStatus = "White's Turn";
        }
    }

    public class ChessForm : Form
    {
        private ChessEngine engine = new ChessEngine();
        private Panel boardPanel = null!;
        private Label lblStatus = null!;
        private Button btnReset = null!;

        private int selectedRow = -1;
        private int selectedCol = -1;
        private readonly int CellSize = 70;

        private readonly Dictionary<PieceType, string> WhitePieces = new()
        {
            { PieceType.King, "♔" }, { PieceType.Queen, "♕" }, { PieceType.Rook, "♖" },
            { PieceType.Bishop, "♗" }, { PieceType.Knight, "♘" }, { PieceType.Pawn, "♙" }
        };
        private readonly Dictionary<PieceType, string> BlackPieces = new()
        {
            { PieceType.King, "♚" }, { PieceType.Queen, "♛" }, { PieceType.Rook, "♜" },
            { PieceType.Bishop, "♝" }, { PieceType.Knight, "♞" }, { PieceType.Pawn, "♟" }
        };

        public ChessForm()
        {
            SetupUI();
        }

        private void SetupUI()
        {
            this.Text = "C# Chess Game";
            this.Size = new Size(620, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(30, 30, 30);

            lblStatus = new Label
            {
                Text = "White's Turn",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                Size = new Size(560, 40),
                Location = new Point(20, 15),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(50, 50, 50)
            };
            this.Controls.Add(lblStatus);

            boardPanel = new Panel
            {
                Size = new Size(CellSize * 8, CellSize * 8),
                Location = new Point(20, 65),
                BackColor = Color.Black
            };
            boardPanel.Paint += BoardPanel_Paint;
            boardPanel.MouseClick += BoardPanel_MouseClick;
            this.Controls.Add(boardPanel);

            btnReset = new Button
            {
                Text = "New Game",
                Size = new Size(560, 40),
                Location = new Point(20, 650),
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnReset.FlatAppearance.BorderSize = 0;
            btnReset.Click += (s, e) => { engine.ResetGame(); selectedRow = -1; selectedCol = -1; lblStatus.Text = engine.GameStatus; boardPanel.Invalidate(); };
            this.Controls.Add(btnReset);
        }

        private void BoardPanel_MouseClick(object? sender, MouseEventArgs e)
        {
            if (engine.IsGameOver) return;

            int col = e.X / CellSize;
            int row = e.Y / CellSize;

            if (row < 0 || row > 7 || col < 0 || col > 7) return;

            if (selectedRow == -1)
            {
                ChessPiece? piece = engine.Board[row, col];
                if (piece != null && piece.Color == engine.CurrentTurn)
                {
                    selectedRow = row;
                    selectedCol = col;
                    boardPanel.Invalidate();
                }
            }
            else
            {
                if (row != selectedRow || col != selectedCol)
                {
                    bool moved = engine.TryMovePiece(selectedRow, selectedCol, row, col);
                    if (moved)
                    {
                        lblStatus.Text = engine.GameStatus;
                        if (engine.IsGameOver)
                        {
                            MessageBox.Show(engine.GameStatus, "Game Over", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
                selectedRow = -1;
                selectedCol = -1;
                boardPanel.Invalidate();
            }
        }

        private void BoardPanel_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color lightColor = Color.FromArgb(238, 238, 210);
            Color darkColor = Color.FromArgb(118, 150, 86);
            Color selectColor = Color.FromArgb(246, 246, 105);

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    bool isLight = (r + c) % 2 == 0;
                    Brush brush = isLight ? new SolidBrush(lightColor) : new SolidBrush(darkColor);

                    if (r == selectedRow && c == selectedCol)
                    {
                        brush = new SolidBrush(selectColor);
                    }

                    g.FillRectangle(brush, c * CellSize, r * CellSize, CellSize, CellSize);

                    ChessPiece? piece = engine.Board[r, c];
                    if (piece != null)
                    {
                        string pieceChar = piece.Color == PieceColor.White ? WhitePieces[piece.Type] : BlackPieces[piece.Type];

                        using Font font = new Font("Segoe UI Symbol", 36F, FontStyle.Regular);
                        using StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                        g.DrawString(pieceChar, font, Brushes.Black, new Rectangle(c * CellSize + 2, r * CellSize + 4, CellSize, CellSize), sf);

                        Brush textBrush = piece.Color == PieceColor.White ? Brushes.White : Brushes.Black;
                        g.DrawString(pieceChar, font, textBrush, new Rectangle(c * CellSize, r * CellSize + 2, CellSize, CellSize), sf);
                    }
                }
            }
        }
    }
}