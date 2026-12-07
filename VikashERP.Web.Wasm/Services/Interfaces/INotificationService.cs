namespace VikashERP.Web.Wasm.Services.Interfaces;

public enum NotificationKind { Success, Warning, Error, Info }

public interface INotificationService
{
    event Action<string, NotificationKind>? Published;
    void Success(string message);
    void Error(string message);
    void Warning(string message);
    void Info(string message);
}
