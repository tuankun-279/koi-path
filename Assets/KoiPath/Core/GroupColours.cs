using System.Collections.Generic;

namespace KoiPath.Core
{
    /// <summary>
    /// Group colouring (reference <c>colourFamilies</c>): neighbouring groups never get the same or a look-alike
    /// colour, greedy by neighbour count with a use-count penalty. Colours are indices into the 7 Glass Koi
    /// <c>--group-1..7</c> tokens (conflict X5: koi colours, reference algorithm, no symbols).
    /// </summary>
    public static class GroupColours
    {
        public const int PaletteSize = 7;

        /// <summary>
        /// Look-alike pairs for the koi palette (0 amber, 1 pink, 2 mint, 3 blue, 4 violet, 5 slate, 6 red-orange).
        /// Proposal pending owner review (X5): warm hues amber/red-orange and pink/red-orange, pink/violet,
        /// and the cool chain mint/blue, blue/violet, blue/slate.
        /// </summary>
        public static readonly int[,] LookAlike = { { 0, 6 }, { 1, 6 }, { 1, 4 }, { 2, 3 }, { 3, 4 }, { 3, 5 } };

        public static bool Alike(int a, int b)
        {
            if (a == b) return true;
            for (int i = 0; i < LookAlike.GetLength(0); i++)
            {
                int x = LookAlike[i, 0], y = LookAlike[i, 1];
                if ((x == a && y == b) || (x == b && y == a)) return true;
            }
            return false;
        }

        /// <summary>Returns the palette index for each group.</summary>
        public static int[] Assign(IList<Fam> groups)
        {
            int n = groups.Count;
            var owner = new int[Board.N];
            for (int c = 0; c < Board.N; c++) owner[c] = -1;
            for (int i = 0; i < n; i++) foreach (int c in groups[i].Cells) owner[c] = i;

            var nb = new OrderedSet<int>[n];
            for (int i = 0; i < n; i++) nb[i] = new OrderedSet<int>();
            for (int i = 0; i < n; i++)
                foreach (int c in groups[i].Cells)
                {
                    int x = Board.X(c), y = Board.Y(c);
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + Board.DX[d], ny = y + Board.DY[d];
                        if (!Board.Inside(nx, ny)) continue;
                        int o = owner[Board.Cell(nx, ny)];
                        if (o >= 0 && o != i) nb[i].Add(o);
                    }
                }
            var near = new OrderedSet<int>[n];
            for (int i = 0; i < n; i++)
            {
                var s = new OrderedSet<int>();
                foreach (int o in nb[i]) s.Add(o);
                foreach (int o in nb[i]) foreach (int p in nb[o]) if (p != i) s.Add(p);
                near[i] = s;
            }

            var order = new List<int>();
            for (int i = 0; i < n; i++) order.Add(i);
            StableSort.Sort(order, (a, b) => nb[b].Count - nb[a].Count);

            var col = new int[n];
            for (int i = 0; i < n; i++) col[i] = -1;
            var use = new int[PaletteSize];
            foreach (int g in order)
            {
                int best = -1, bestScore = -1000000000;
                for (int k = 0; k < PaletteSize; k++)
                {
                    int sc = 0;
                    foreach (int o in nb[g]) if (col[o] >= 0 && Alike(col[o], k)) sc -= col[o] == k ? 100 : 30;
                    foreach (int o in near[g])
                    {
                        if (col[o] == k) sc -= 40;
                        else if (col[o] >= 0 && Alike(col[o], k)) sc -= 6;
                    }
                    sc -= use[k] * 12;
                    if (sc > bestScore) { bestScore = sc; best = k; }
                }
                col[g] = best;
                use[best]++;
            }
            return col;
        }
    }
}
