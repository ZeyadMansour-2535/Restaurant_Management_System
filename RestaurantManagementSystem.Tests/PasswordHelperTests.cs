using RestaurantManagementSystem.Helpers;

namespace RestaurantManagementSystem.Tests;

[TestClass]
public sealed class PasswordHelperTests
{
    [TestMethod]
    public void HashPassword_VerifiesCorrectPasswordAndRejectsIncorrectPassword()
    {
        var hash = PasswordHelper.HashPassword("correct horse battery staple");

        Assert.IsTrue(hash.StartsWith("pbkdf2$", StringComparison.Ordinal));
        Assert.IsTrue(PasswordHelper.VerifyPassword("correct horse battery staple", hash));
        Assert.IsFalse(PasswordHelper.VerifyPassword("not the password", hash));
    }

    [TestMethod]
    public void VerifyPassword_RejectsMalformedOrUnreasonablyExpensiveHashes()
    {
        Assert.IsFalse(PasswordHelper.VerifyPassword("password", "plain-text"));
        Assert.IsFalse(PasswordHelper.VerifyPassword("password", "pbkdf2$99999$c2FsdA==$aGFzaA=="));
        Assert.IsFalse(PasswordHelper.VerifyPassword("password", "pbkdf2$2147483647$c2FsdA==$aGFzaA=="));
    }
}
