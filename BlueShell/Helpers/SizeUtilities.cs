using System;
using System.Collections.Generic;
using System.Globalization;

namespace BlueShell.Helpers
{
    public static class SizeUtilities
    {
        private static readonly Dictionary<string, long> SizeUnits = new()
        {
            { "B", 1 },
            { "KB", 1024 },
            { "MB", 1_048_576 },
            { "GB", 1_073_741_824 },
            { "TB", 1_099_511_627_776 },
            { "PB", 1_125_899_906_842_624 },
        };

        public static double ReturnSize(long sizeInBytes, string unit)
        {
            SizeUnits.TryGetValue(unit, out long size);

            return Math.Round((double)sizeInBytes / size, 3);
        }

        public static string ReturnSizeUnit(long sizeInBytes, bool returnOnlySizeType = false)
        {
            if (sizeInBytes == 0)
            {
                return "B";
            }

            string[] units = ["B", "KB", "MB", "GB", "TB", "PB"];

            if (returnOnlySizeType)
            {
                int order = (int)Math.Log(sizeInBytes, 1024);
                return units[Math.Min(order, units.Length - 1)];
            }

            long value = sizeInBytes;
            int i = 0;

            while (value >= 1024 && i < units.Length - 1)
            {
                value /= 1024;
                i++;
            }

            return value.ToString(i == 0 ? "0" : "0.##", CultureInfo.InvariantCulture) + " " + units[i];
        }
    }
}
