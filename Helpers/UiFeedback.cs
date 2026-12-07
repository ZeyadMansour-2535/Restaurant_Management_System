using System.Diagnostics;

namespace RestaurantManagementSystem.Helpers;

public static class UiFeedback
{
    public static void ShowError(IWin32Window owner, Exception exception, string operation)
    {
        Trace.TraceError("{0} failed: {1}", operation, exception);
        var message = exception is ArgumentException or InvalidOperationException
            ? exception.Message
            : $"{operation} failed. Check the database connection and try again.";
        MessageBox.Show(owner, message, "Restaurant Management System", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    public static void ShowUnexpectedError(IWin32Window owner, Exception exception, string operation)
    {
        Trace.TraceError("{0} failed: {1}", operation, exception);
        MessageBox.Show(
            owner,
            $"{operation} failed. Check the database connection and try again.",
            "Restaurant Management System",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
