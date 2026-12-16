using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;

namespace ClassicSudoku.Infrastructure;

public static class ServiceResolver
{
    public static T GetRequiredService<T>() where T : notnull
    {
        var services = IPlatformApplication.Current?.Services
                       ?? throw new InvalidOperationException(
                           "Application services are not available yet.");

        return services.GetRequiredService<T>();
    }
}
