using System;
using System.Globalization;

namespace Desktop.Services
{
    /// <summary>
    /// Accepts both comma and dot as a decimal separator, ignoring spaces used as group separators.
    /// </summary>
    public static class InputParser
    {
        public static bool TryDecimal(string text, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string normalized = text.Trim()
                .Replace("\u00A0", string.Empty)
                .Replace(" ", string.Empty)
                .Replace(',', '.');

            return decimal.TryParse(
                normalized,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out value);
        }

        public static bool TryPositiveInt(string text, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            return int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }
    }
}
