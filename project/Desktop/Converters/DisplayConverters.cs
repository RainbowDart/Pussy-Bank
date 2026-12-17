using System;
using System.Globalization;
using System.Windows.Data;

namespace Desktop.Converters
{
    /// <summary>
    /// Presentation-only conversions. Model properties stay identical to the API contract.
    /// </summary>
    public static class DisplayFormat
    {
        public const string DateFormat = "dd.MM.yyyy";
        public const string DateTimeFormat = "dd.MM.yyyy HH:mm";

        public static DateTime ToLocal(DateTime value)
        {
            // The API stores timestamps with DateTime.UtcNow. SQLite returns them without
            // a timezone designator, so Unspecified values are also interpreted as UTC.
            if (value.Kind == DateTimeKind.Utc)
                return value.ToLocalTime();

            if (value.Kind == DateTimeKind.Unspecified)
                return DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime();

            return value;
        }

        public static string Date(DateTime value, string format = DateTimeFormat)
        {
            return ToLocal(value).ToString(format, CultureInfo.CurrentCulture);
        }

        public static string Money(decimal value)
        {
            return value.ToString("N2", CultureInfo.CurrentCulture) + " ₽";
        }
    }

    public sealed class LocalDateConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is DateTime))
                return string.Empty;

            string format = parameter as string;
            if (string.IsNullOrWhiteSpace(format))
                format = DisplayFormat.DateTimeFormat;

            return DisplayFormat.ToLocal((DateTime)value).ToString(format, culture ?? CultureInfo.CurrentCulture);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public sealed class AccountTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string type = value as string ?? string.Empty;
            switch (type)
            {
                case "Debit": return "Дебетовый";
                case "Credit": return "Кредитный";
                case "Broker": return "Брокерский";
                default: return type;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public sealed class CardStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string status = value as string ?? string.Empty;
            switch (status)
            {
                case "Active": return "АКТИВНА";
                case "Blocked": return "ЗАБЛОКИРОВАНА";
                default: return status.ToUpperInvariant();
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public sealed class CreditStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string status = value as string ?? string.Empty;
            switch (status)
            {
                case "Active": return "Действующий";
                case "Closed": return "Закрыт";
                default: return status;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public sealed class TicketStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string status = value as string ?? string.Empty;
            switch (status)
            {
                case "Open": return "Открыта";
                case "Closed": return "Закрыта";
                default: return status;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public sealed class TransactionTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string type = value as string ?? string.Empty;
            if (type == "Transfer")
                return "Перевод";

            return type;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }

    public sealed class CardNumberConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string number = value as string ?? string.Empty;
            if (number.Length == 16)
                return number.Substring(0, 4) + " " + number.Substring(4, 4) + " " +
                       number.Substring(8, 4) + " " + number.Substring(12, 4);

            return number;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
