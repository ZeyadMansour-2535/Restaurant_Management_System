using System.Globalization;
using RestaurantManagementSystem.Helpers;

namespace RestaurantManagementSystem.Tests;

[TestClass]
public sealed class ValidationHelperTests
{
    [TestMethod]
    public void TryParsePrice_RequiresPositiveNumericValue()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            Assert.IsTrue(ValidationHelper.TryParsePrice("12.50", out var price));
            Assert.AreEqual(12.50m, price);
            Assert.IsFalse(ValidationHelper.TryParsePrice("0", out _));
            Assert.IsFalse(ValidationHelper.TryParsePrice("not-a-price", out _));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [TestMethod]
    public void IsValidPhone_AllowsOptionalEmptyPhoneAndRejectsInvalidCharacters()
    {
        Assert.IsTrue(ValidationHelper.IsValidPhone(null));
        Assert.IsTrue(ValidationHelper.IsValidPhone(""));
        Assert.IsTrue(ValidationHelper.IsValidPhone("+1 (555) 123-4567"));
        Assert.IsFalse(ValidationHelper.IsValidPhone("call-me"));
    }
}
