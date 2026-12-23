namespace NshmCalculator.MudClient.Utilities;

public class UiThemeState
{
    public bool IsDarkMode { get; private set; }

    public event Action? OnChange;

    public void SetDarkMode(bool isDark)
    {
        if (IsDarkMode == isDark)
        {
            return;
        }

        IsDarkMode = isDark;
        OnChange?.Invoke();
    }
}
