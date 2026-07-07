namespace WS.Schatbot.Client.Web.Services;

public enum ToastType { Success, Error, Info }

public record ToastMessage(string Text, ToastType Type);

public class ToastService
{
    public event Action<ToastMessage>? OnShow;

    public void Show(string text, ToastType type = ToastType.Info)
        => OnShow?.Invoke(new ToastMessage(text, type));
}
