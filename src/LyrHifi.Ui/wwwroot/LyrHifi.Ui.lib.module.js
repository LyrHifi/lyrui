// The initializer of this library: Blazor runs it once when it starts, in a Blazor Web App and in a BlazorWebView.

// A file picker closed without a choice fires "cancel" at its input; the event stops there, so a dialog around the input stays open.
function keepDialogsOnFilePickerCancel() {
  document.addEventListener('cancel', (event) => {
    if (event.target instanceof HTMLInputElement && event.target.type === 'file') {
      event.stopPropagation();
    }
  }, true);
}

export { keepDialogsOnFilePickerCancel as afterWebStarted, keepDialogsOnFilePickerCancel as afterStarted };
