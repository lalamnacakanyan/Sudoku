using System.Reflection;

namespace ClassicSudoku.Services.Ads;

/// <summary>Public policy URLs, injected from AdMob.config.props at build time.</summary>
public static class AppLinks
{
    public static string PrivacyPolicy => Get("Legal.PrivacyPolicyUrl");
    public static string TermsOfUse => Get("Legal.TermsOfUseUrl");

    private static string Get(string key) =>
        typeof(AppLinks).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == key)?.Value ?? string.Empty;

    public static async Task OpenAsync(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || url.Contains("REPLACE_ME", StringComparison.OrdinalIgnoreCase)) return;
        try { await Launcher.Default.OpenAsync(new Uri(url)); } catch { /* no browser available */ }
    }
}
