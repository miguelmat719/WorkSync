namespace WorkSync.App.Services;

public static class AppSettings
{
    public static string DeviceId =>
        $"{DeviceInfo.Current.Platform}-{DeviceInfo.Current.Name}";

    public const string ApiBaseUrl = "https://REPLACE-IN-STEP-5";
}