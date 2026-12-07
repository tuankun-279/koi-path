namespace KoiPath.Core
{
    /// <summary>
    /// Board geometry from the reference (GEN top): 8 columns x 11 rows, cell index <c>y * 8 + x</c>,
    /// directions 0 up, 1 right, 2 down, 3 left.
    /// </summary>
    public static class Board
    {
        public const int Cols = 8;
        public const int Rows = 11;
        public const int N = Cols * Rows;

        public static readonly int[] DX = { 0, 1, 0, -1 };
        public static readonly int[] DY = { -1, 0, 1, 0 };

        public static int X(int cell) => cell % Cols;
        public static int Y(int cell) => cell / Cols;
        public static int Cell(int x, int y) => y * Cols + x;
        public static bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Cols && y < Rows;

        /// <summary>Turntable (mirror) reflection: kind 0 is '/', kind 1 is '\'.</summary>
        public static int Reflect(int kind, int dir) => kind == 0 ? dir ^ 1 : 3 - dir;
    }
}
