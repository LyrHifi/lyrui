using Microsoft.FluentUI.AspNetCore.Components;

namespace LyrHifi.Ui.Services;

/// <summary>
/// The outcomes of the actions, shown as Fluent toasts at the top end of the page. A toast closes after seven seconds,
/// hover and focus excluded; one with an action stays until it is closed, and its action closes it. The body carries
/// data, such as the error of the server, and is left out when it is empty or repeats the title.
/// </summary>
/// <param name="notifications">The Fluent notification service.</param>
public sealed class Toasts(INotificationService notifications)
{
    /// <summary>Time a toast without an action stays open.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(7);

    /// <summary>Shows a success.</summary>
    /// <param name="title">What succeeded.</param>
    /// <param name="body">Details.</param>
    /// <returns>A task that completes when the toast is queued.</returns>
    public Task SuccessAsync(string title, string? body = null) => ShowAsync(ToastIntent.Success, title, body, null);

    /// <summary>Shows a failure; errors interrupt the screen reader.</summary>
    /// <param name="title">What failed.</param>
    /// <param name="body">The error.</param>
    /// <param name="action">A button that does something more than closing the toast.</param>
    /// <returns>A task that completes when the toast is queued.</returns>
    public Task ErrorAsync(string title, string? body = null, ToastAction? action = null) => ShowAsync(ToastIntent.Error, title, body, action);

    /// <summary>Shows a warning.</summary>
    /// <param name="title">The warning.</param>
    /// <param name="body">Details.</param>
    /// <returns>A task that completes when the toast is queued.</returns>
    public Task WarningAsync(string title, string? body = null) => ShowAsync(ToastIntent.Warning, title, body, null);

    /// <summary>Shows a piece of information.</summary>
    /// <param name="title">The information.</param>
    /// <param name="body">Details.</param>
    /// <returns>A task that completes when the toast is queued.</returns>
    public Task InfoAsync(string title, string? body = null) => ShowAsync(ToastIntent.Info, title, body, null);

    private async Task ShowAsync(ToastIntent intent, string title, string? body, ToastAction? action)
    {
        await notifications.ShowToastAsync(options =>
        {
            options.Intent = intent;
            options.Title = title;
            options.Message = string.IsNullOrEmpty(body) || body == title ? null : body;
            options.Politeness = intent == ToastIntent.Error ? ToastPoliteness.Assertive : ToastPoliteness.Polite;
            options.Lifetime = action is null ? Lifetime : TimeSpan.Zero;
            options.ResultTiming = ToastResultTiming.Queued;
            if (action is not null)
            {
                options.QuickAction1.Label = action.Label;
                options.QuickAction1.OnClickAsync = async click =>
                {
                    var running = action.RunAsync();
                    await click.Instance.CloseAsync(ToastCloseReason.QuickAction, null);
                    await running;
                };
            }
        });
    }
}

/// <summary>A button of a toast that does something more than closing it.</summary>
/// <param name="Label">The text of the button.</param>
/// <param name="RunAsync">What the button does; the toast closes as soon as it starts.</param>
public sealed record ToastAction(string Label, Func<Task> RunAsync);
