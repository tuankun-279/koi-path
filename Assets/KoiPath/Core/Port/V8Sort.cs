using System;
using System.Collections.Generic;

namespace KoiPath.Core
{
    /// <summary>
    /// V8's <c>Array.prototype.sort</c> (Torque TimSort) for arrays shorter than 64, where it never merges:
    /// one CountAndMakeRun (a strictly descending first run is reversed) and then BinaryInsertionSort up to the
    /// forced run length. The reference sorts with a random comparator (<c>() =&gt; R() - .5</c>), so the result and
    /// the number of comparator calls depend on this exact path; <c>Golden/sort3.json</c> pins it.
    /// The comparator is called as <c>compare(a, b)</c> with the same argument order as V8.
    /// </summary>
    public static class V8Sort
    {
        public static void Sort<T>(List<T> work, Func<T, T, double> compare)
        {
            int length = work.Count;
            if (length < 2) return;
            if (length >= 64) throw new NotSupportedException("V8Sort only ports the n < 64 path");
            // minrun for n < 64 is n itself, so the whole array becomes one run.
            int run = CountAndMakeRun(work, 0, length, compare);
            if (run < length) BinaryInsertionSort(work, 0, run, length, compare);
        }

        static int CountAndMakeRun<T>(List<T> work, int lowArg, int high, Func<T, T, double> compare)
        {
            int low = lowArg + 1;
            if (low == high) return 1;
            int runLength = 2;
            T elementLow = work[low];
            T elementLowPre = work[low - 1];
            double order = compare(elementLow, elementLowPre);
            bool isDescending = order < 0;
            T previous = elementLow;
            for (int idx = low + 1; idx < high; ++idx)
            {
                T current = work[idx];
                order = compare(current, previous);
                if (isDescending) { if (order >= 0) break; }
                else { if (order < 0) break; }
                previous = current;
                ++runLength;
            }
            if (isDescending) work.Reverse(lowArg, runLength);
            return runLength;
        }

        static void BinaryInsertionSort<T>(List<T> work, int low, int startArg, int high, Func<T, T, double> compare)
        {
            int start = low == startArg ? startArg + 1 : startArg;
            for (; start < high; ++start)
            {
                int left = low, right = start;
                T pivot = work[start];
                while (left < right)
                {
                    int mid = left + ((right - left) >> 1);
                    double order = compare(pivot, work[mid]);
                    if (order < 0) right = mid;
                    else left = mid + 1;
                }
                for (int p = start; p > left; --p) work[p] = work[p - 1];
                work[left] = pivot;
            }
        }
    }
}
