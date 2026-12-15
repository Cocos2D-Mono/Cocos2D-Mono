#if IOS || __IOS__
using System.Threading.Tasks;
using CoreFoundation;
using UIKit;

namespace Cocos2D;

/// <summary>
/// Asks the player for text with a <see cref="UIAlertController"/>, on iOS, Mac Catalyst and tvOS.
/// </summary>
/// <remarks>
/// <see cref="CCTextFieldTTF"/> uses it there instead of MonoGame's <c>KeyboardInput.Show</c>.
/// MonoGame 3.8.6.1 shows that dialog with a <c>UIAlertView</c>, and UIKit refuses
/// <c>UIAlertView</c> in an app that uses the scene life cycle, which apps built with the
/// Xcode 27 SDK have to.
/// </remarks>
internal static class CCKeyboardDialog
{
    // The dialog this class last presented. Only the main thread uses it.
    private static UIAlertController? _dialog;

    /// <summary>
    /// Shows the dialog, on the main thread. The task completes with the text when the player taps
    /// OK, and with <see langword="null"/> when they cancel, when a dialog is already open, or when
    /// there's no view controller to show the dialog from. Its continuations run on the thread
    /// pool, not in UIKit's handler.
    /// </summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="description">The message under the title.</param>
    internal static Task<string?> Show(string title, string description)
    {
        var result = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);

        DispatchQueue.MainQueue.DispatchAsync(() =>
        {
            // MonoGame's KeyboardInput.Show throws while its dialog is open, so a second Edit did
            // nothing, and it still does nothing rather than open a second dialog over the first.
            // The test is whether the last dialog is on screen, so one that UIKit refused to
            // present, or that went away without an answer, doesn't stop the next.
            var presenter = _dialog?.PresentingViewController == null ? FindPresenter() : null;

            if (presenter == null)
            {
                result.TrySetResult(null);
                return;
            }

            var alert = UIAlertController.Create(title, description, UIAlertControllerStyle.Alert);

            // UIKit calls this before AddTextField returns. The OK handler holds the field, not the
            // alert: the alert holds its actions, so holding the alert would keep both alive.
            UITextField? input = null;
            alert.AddTextField(field =>
            {
                input = field;
                field.KeyboardType = UIKeyboardType.ASCIICapable;
                field.AutocorrectionType = UITextAutocorrectionType.No;
                field.AutocapitalizationType = UITextAutocapitalizationType.Sentences;
            });

            alert.AddAction(UIAlertAction.Create("Cancel", UIAlertActionStyle.Cancel, _ =>
            {
                _dialog = null;
                result.TrySetResult(null);
            }));
            alert.AddAction(UIAlertAction.Create("OK", UIAlertActionStyle.Default, _ =>
            {
                _dialog = null;
                result.TrySetResult(input?.Text ?? string.Empty);
            }));

            _dialog = alert;
            presenter.PresentViewController(alert, true, null);
        });

        return result.Task;
    }

    /// <summary>
    /// Finds the view controller to show the dialog from: the topmost one over the key window, or
    /// over the first window if none is key. The windows come from the app's scenes, so this works
    /// for a <c>CCGameView</c> in the app's own views too. MonoGame's view controller is the
    /// fallback.
    /// </summary>
    private static UIViewController? FindPresenter()
    {
        UIWindow? window = null;

        foreach (var scene in UIApplication.SharedApplication.ConnectedScenes)
        {
            if (scene is not UIWindowScene windowScene)
            {
                continue;
            }

            foreach (var candidate in windowScene.Windows)
            {
                if (candidate.IsKeyWindow)
                {
                    window = candidate;
                    break;
                }

                window ??= candidate;
            }

            if (window?.IsKeyWindow == true)
            {
                break;
            }
        }

        var controller = window?.RootViewController
            ?? CCApplication.SharedApplication?.Game.Services.GetService(typeof(UIViewController)) as UIViewController;

        while (controller?.PresentedViewController != null)
        {
            controller = controller.PresentedViewController;
        }

        return controller;
    }
}
#endif
