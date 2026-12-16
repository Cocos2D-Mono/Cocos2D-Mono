using System;
using System.Diagnostics;

#if ANDROID
using Android.Content.PM;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Provider;
using Android.Views;
using Android.Widget;
using Uri = Android.Net.Uri;
using Microsoft.Xna.Framework;
#endif
#if MACOS
using MonoMac.AppKit;
using MonoMac;
#endif
#if IPHONE || IOS
using Foundation;
using UIKit;
#endif
using Cocos2D;
using Microsoft.Xna.Framework.Content;

namespace tests;

#if IPHONE || IOS
	// Apps built with the Xcode 27 SDK have to use UIKit's scene life cycle, or UIKit stops them as
	// they launch. As in MonoGame's templates, this class is both the app delegate and the scene
	// delegate: it makes the game when the scene connects, and puts MonoGame's window in the scene.
	class Program : UIResponder, IUIApplicationDelegate, IUIWindowSceneDelegate
	{
		private static Game1 game;

		// This is the main entry point of the application.
		static void Main (string[] args)
		{
			UIApplication.Main (args, null, typeof (Program));
		}

		[Export ("application:configurationForConnectingSceneSession:options:")]
		public UISceneConfiguration GetConfiguration (UIApplication application, UISceneSession connectingSceneSession, UISceneConnectionOptions options)
		{
			var configuration = new UISceneConfiguration ("Default Configuration", connectingSceneSession.Role);

			// The game has one window, so only the app's own scene gets this class as its delegate.
			// Another role, such as a non-interactive external display, gets none, so it never
			// takes the window.
			if (connectingSceneSession.Role == UIWindowSceneSessionRole.Application)
			{
				configuration.DelegateType = typeof (Program);
			}

			return configuration;
		}

		[Export ("scene:willConnectToSession:options:")]
		public void WillConnect (UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
		{
			if (scene is not UIWindowScene windowScene || session.Role != UIWindowSceneSessionRole.Application)
			{
				return;
			}

			// UIKit can connect the app's scene again after it disconnects it, but there's one game,
			// and it runs once. MonoGame makes its window when the game is made, so the window can
			// join the scene only after that, and has to before Run shows it. On a reconnect, Run
			// has shown it already, in the scene that went, so it's shown again here.
			var firstRun = game == null;
			game ??= new Game1 ();

			var window = game.Services.GetService<UIWindow> ();
			window.WindowScene = windowScene;

			if (firstRun)
			{
				game.Run ();
			}
			else
			{
				window.MakeKeyAndVisible ();
			}
		}
	}
#endif
	#if MACOS
	class Program : NSApplicationDelegate 
	{
		private Game1 game;

		public override void FinishedLaunching (MonoMac.Foundation.NSObject notification)
		{
#if DEBUG
			/* Create a listener that outputs to the console screen, and 
			* add it to the debug listeners. */
			TextWriterTraceListener debugConsoleWriter = new 
				TextWriterTraceListener(System.Console.Out);
			Debug.Listeners.Add(debugConsoleWriter);
#endif
			// Fun begins..
			game = new Game1();
			game.Run();
		}

		public override bool ApplicationShouldTerminateAfterLastWindowClosed (NSApplication sender)
		{
			return true;
		}

		// This is the main entry point of the application.
		static void Main (string[] args)
		{
			NSApplication.Init ();
			
			using (var p = new MonoMac.Foundation.NSAutoreleasePool ()) {
				NSApplication.SharedApplication.Delegate = new Program();
				NSApplication.Main(args);
			}
			
		}
	}
	#endif
	#if WINDOWS || WINDOWSGL || XBOX || PSM || LINUX || MACOS

#if !NETFX_CORE
static class Program
{
#if WINDOWS || WINDOWSGL || LINUX || MACOS
    private static Game1 game;
#endif
    /// <summary>
    /// The main entry point for the application.
    /// </summary>
#if WINDOWS || WINDOWSGL || LINUX || MACOS
    [STAThread]
#endif
    static void Main(string[] args)
    {
        using (game = new Game1())
        {
            game.Run();
        }
    }
}
#endif
#endif

#if ANDROID
[Activity(
    Label = "Tests",
    AlwaysRetainTaskState = true,
    Icon = "@drawable/Icon",
    Theme = "@style/Theme.NoTitleBar",
    ScreenOrientation = Android.Content.PM.ScreenOrientation.SensorLandscape,
    LaunchMode = Android.Content.PM.LaunchMode.SingleInstance,
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden)
]
public class Activity1 : AndroidGameActivity
{
    protected override void OnCreate(Bundle bundle)
    {
        base.OnCreate(bundle);

        if (Build.VERSION.SdkInt >= BuildVersionCodes.P)
        {
            Window.Attributes.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
        }

        Window.AddFlags(WindowManagerFlags.Fullscreen);
        Window.AddFlags(WindowManagerFlags.LayoutNoLimits);

        View decorView = Window.DecorView;
        var uiOptions = (int)SystemUiFlags.LayoutStable
                      | (int)SystemUiFlags.LayoutFullscreen
                      | (int)SystemUiFlags.LayoutHideNavigation
                      | (int)SystemUiFlags.Fullscreen
                      | (int)SystemUiFlags.HideNavigation
                      | (int)SystemUiFlags.ImmersiveSticky;
        decorView.SystemUiVisibility = (StatusBarVisibility)uiOptions;

        var game = new Game1();

        var frameLayout = new FrameLayout(this);
        frameLayout.AddView((View)game.Services.GetService(typeof(View)));
        this.SetContentView(frameLayout);

        //SetContentView(game.Window);
        game.Run(GameRunBehavior.Asynchronous);
    }
}
#endif
#if NETFX_CORE 
public static class Program {
    /// <summary>
    /// The main entry point for the application.
    /// </summary>
    static void Main() {
        var factory = new MonoGame.Framework.GameFrameworkViewSource<Game1>();
        Windows.ApplicationModel.Core.CoreApplication.Run(factory);
    }
}
#endif

