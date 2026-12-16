using System.Reflection;

namespace ClassicSudoku.Services.Ads;

/// <summary>
/// Ad unit ids, injected at build time from AdMob.config.props (Release) or Google's official
/// test ids (Debug) as assembly metadata. There are no ids hard-coded in C#.
/// </summary>
public static class AdIds
{
    public static string Banner => Get("AdMob.BannerUnitId");
    public static string Interstitial => Get("AdMob.InterstitialUnitId");
    public static string Rewarded => Get("AdMob.RewardedUnitId");

    private static string Get(string key) =>
        typeof(AdIds).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == key)?.Value ?? string.Empty;
}
