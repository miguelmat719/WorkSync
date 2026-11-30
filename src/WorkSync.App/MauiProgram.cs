using WorkSync.App.Services;
using WorkSync.App.ViewModels;
using Microsoft.Extensions.Logging;

namespace WorkSync.App;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if ANDROID
		// Visual only: drop Android's default underline and vertical padding so text sits
		// inside the outlined input boxes.
		static void PillLook(Android.Widget.TextView v)
		{
			v.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
			v.SetPadding(v.PaddingLeft, 0, v.PaddingRight, 0);
		}
		Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("PillLook", (handler, view) => PillLook(handler.PlatformView));
		Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("PillLook", (handler, view) => PillLook(handler.PlatformView));
		Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("PillLook", (handler, view) => PillLook(handler.PlatformView));
#endif

#if DEBUG
		builder.Logging.AddDebug();
#endif

		builder.Services.AddSingleton<WorkOrderDatabase>();
		// Singleton so the list page and the form page share the same state.
		builder.Services.AddSingleton<MainViewModel>();
		builder.Services.AddTransient<MainPage>();
		builder.Services.AddTransient<WorkOrderFormPage>();
		builder.Services.AddSingleton<SyncService>();
		return builder.Build();
	}
}
