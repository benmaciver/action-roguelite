using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Hunter.Game;
using Microsoft.Xna.Framework;

namespace Hunter.Android;

[Activity(
    Label = "Hunter",
    MainLauncher = true,
    AlwaysRetainTaskState = true,
    LaunchMode = LaunchMode.SingleInstance,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation |
                           ConfigChanges.Keyboard |
                           ConfigChanges.KeyboardHidden |
                           ConfigChanges.ScreenSize |
                           ConfigChanges.ScreenLayout |
                           ConfigChanges.UiMode)]
public sealed class MainActivity : AndroidGameActivity
{
    HunterGame? _game;
    View? _view;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        EnableImmersiveFullscreen();

        var dataDirectory = FilesDir?.AbsolutePath;
        _game = new HunterGame(dataDirectory);
        _view = _game.Services.GetService(typeof(View)) as View;
        if (_view != null)
        {
            SetContentView(_view);
        }

        _game.Run();
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus)
        {
            EnableImmersiveFullscreen();
        }
    }

    void EnableImmersiveFullscreen()
    {
        if (Window == null)
        {
            return;
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            var attributes = Window.Attributes;
            if (attributes != null)
            {
                attributes.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
                Window.Attributes = attributes;
            }
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            Window.SetDecorFitsSystemWindows(false);
            var controller = Window.InsetsController;
            if (controller != null)
            {
                controller.Hide(WindowInsets.Type.StatusBars() | WindowInsets.Type.NavigationBars());
                controller.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
            }
        }
        else
        {
#pragma warning disable CA1422 // Legacy SystemUiFlags are required for Android API < 30.
            var decorView = Window.DecorView;
            if (decorView != null)
            {
                decorView.SystemUiFlags =
                    SystemUiFlags.LayoutStable |
                    SystemUiFlags.LayoutHideNavigation |
                    SystemUiFlags.LayoutFullscreen |
                    SystemUiFlags.HideNavigation |
                    SystemUiFlags.Fullscreen |
                    SystemUiFlags.ImmersiveSticky;
            }
#pragma warning restore CA1422
        }
    }
}
