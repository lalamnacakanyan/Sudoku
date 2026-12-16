using Android.Content;
using Google.Android.Material.BottomNavigation;
using Microsoft.Maui.Controls.Handlers.Compatibility;
using Microsoft.Maui.Controls.Platform.Compatibility;

namespace ClassicSudoku.Platforms.Android;

public class CustomShellRenderer : ShellRenderer
{
    public CustomShellRenderer(Context context) : base(context) { }

    protected override IShellBottomNavViewAppearanceTracker CreateBottomNavViewAppearanceTracker(ShellItem shellItem)
    {
        return new CustomBottomNavAppearanceTracker(this, shellItem);
    }
}

public class CustomBottomNavAppearanceTracker : ShellBottomNavViewAppearanceTracker
{
    public CustomBottomNavAppearanceTracker(IShellContext shellContext, ShellItem shellItem) : base(shellContext, shellItem) { }

    public override void SetAppearance(BottomNavigationView bottomView, IShellAppearanceElement appearance)
    {
        base.SetAppearance(bottomView, appearance);

        int paddingInDp = 15; 
        float density = bottomView.Context.Resources.DisplayMetrics.Density;
        int paddingPixel = (int)(paddingInDp * density);

        bottomView.SetPadding(0, 0, 0, paddingPixel);
    }
}