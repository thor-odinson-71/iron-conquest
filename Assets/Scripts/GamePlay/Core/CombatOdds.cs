using System;

namespace IronConquest.Core
{
    // Standard scene dice limits (3 attack, 2 defense); ties favor defense.
    // Models committed armies, not the mandatory garrison. Large battles are scaled
    // to the table bounds, so their probability is an approximation.
    public static class CombatOdds
    {
        private const int Limit = 128;
        private static readonly double[,] table = BuildTable();

        public static double ConquestChance(int committed, int defenders)
        {
            if (defenders <= 0) return 1;
            if (committed <= 0) return 0;
            int largest = Math.Max(committed, defenders);
            if (largest > Limit)
            {
                double scale = (double)Limit / largest;
                committed = Math.Max(1, (int)Math.Round(committed * scale));
                defenders = Math.Max(1, (int)Math.Round(defenders * scale));
            }
            return Math.Max(0.0, Math.Min(1.0, table[committed, defenders]));
        }

        private static double[,] BuildTable()
        {
            var p = new double[Limit + 1, Limit + 1];
            for (int a = 0; a <= Limit; a++) p[a, 0] = 1;
            for (int a = 1; a <= Limit; a++)
            for (int d = 1; d <= Limit; d++)
            {
                int ad = Math.Min(3, a), dd = Math.Min(2, d);
                if (dd == 1)
                {
                    double win = ad == 1 ? 15.0 / 36 : ad == 2 ? 125.0 / 216 : 855.0 / 1296;
                    p[a, d] = win * p[a, d - 1] + (1 - win) * p[a - 1, d];
                }
                else if (ad == 1)
                    p[a, d] = (55.0 / 216) * p[a, d - 1] + (161.0 / 216) * p[a - 1, d];
                else if (ad == 2)
                    p[a, d] = (295.0 / 1296) * p[a, d - 2] + (420.0 / 1296) * p[a - 1, d - 1]
                            + (581.0 / 1296) * p[a - 2, d];
                else
                    p[a, d] = (2890.0 / 7776) * p[a, d - 2] + (2611.0 / 7776) * p[a - 1, d - 1]
                            + (2275.0 / 7776) * p[a - 2, d];
            }
            return p;
        }
    }
}
