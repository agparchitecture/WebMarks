using Avalonia;
using ReactiveUI.Avalonia;
using System;
using System.IO;

namespace WebMarks;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            UnhandledException(ex);
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace()
            .UseReactiveUI(_ => { });

    private static void UnhandledException(Exception ex)
    {
        string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UnhandledException.log");

        string OldContent = File.Exists(filePath) ? File.ReadAllText(filePath) : "";

        string message = $"Date: {DateTime.Now}\n" +
                        $"Type: {ex.GetType()}\n" +
                        $"Message: {ex.Message}\n" +
                        $"StackTrace: {ex.StackTrace}\n" +
                        $"full: {ex}\n" +
                        "-------------------------------------------\n";

        File.WriteAllText(filePath,
            message + Environment.NewLine + Environment.NewLine + OldContent);

#if DEBUG
        System.Diagnostics.Debug.WriteLine(ex.Message);
#endif

        Environment.Exit(1);
    }
}
