using VikashERP.Web.Wasm.Services.Interfaces;

namespace VikashERP.Web.Wasm.Services;

public sealed class NotificationService : INotificationService
{
    public event Action<string, NotificationKind>? Published;

    public void Success(string message) => Published?.Invoke(message, NotificationKind.Success);
    public void Warning(string message) => Published?.Invoke(message, NotificationKind.Warning);
    public void Error(string message) => Published?.Invoke(message, NotificationKind.Error);
    public void Info(string message) => Published?.Invoke(message, NotificationKind.Info);
}
