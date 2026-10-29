namespace WorkSync.App.Services;

public static class AppSettings
{
    public static string DeviceId =>
        $"{DeviceInfo.Current.Platform}-{DeviceInfo.Current.Name}";

    public const string ApiBaseUrl = "https://9nkjmhtt-5050.usw3.devtunnels.ms";
}