using System.Globalization;
using System.Text.RegularExpressions;

namespace RestaurantManagementSystem.Helpers;

public static partial class ValidationHelper
{
    public static bool TryParsePrice(string? value, out decimal price) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out price) &&
        price > 0;

    public static bool IsValidPhone(string? phone) =>
        string.IsNullOrWhiteSpace(phone) || PhonePattern().IsMatch(phone);

    [GeneratedRegex(@"^\+?[0-9\s()-]{7,20}$")]
    private static partial Regex PhonePattern();
}
