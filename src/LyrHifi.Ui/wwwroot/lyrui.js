// The functions of the page that have no .NET API.

let unloadGuarded = false;
window.addEventListener('beforeunload', (event) => {
  if (unloadGuarded) {
    event.preventDefault();
  }
});

// A file picker closed without a choice fires "cancel" at its input; the event stops there, so a dialog around the input stays open.
document.addEventListener('cancel', (event) => {
  if (event.target instanceof HTMLInputElement && event.target.type === 'file') {
    event.stopPropagation();
  }
}, true);

/** Makes leaving the page ask for a confirmation, or stop asking. */
export function guardUnload(guard) {
  unloadGuarded = guard;
}

/** Sets the language the document declares. */
export function setDocumentLanguage(language) {
  document.documentElement.lang = language;
}

/** Saves a text as a file the browser downloads. */
export function download(fileName, contentType, text) {
  const url = URL.createObjectURL(new Blob([text], { type: contentType }));
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = fileName;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  setTimeout(() => URL.revokeObjectURL(url), 0);
}

/** A value of the local storage; null when storage is unavailable. */
export function readStorage(key) {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
}

/** Keeps a value in the local storage, when storage is available. */
export function writeStorage(key, value) {
  try {
    localStorage.setItem(key, value);
  } catch {
    // Storage refused: the value is not kept.
  }
}

/** Whether the viewport matches a media query now. */
export function matchesMedia(query) {
  return matchMedia(query).matches;
}

/** Scrolls a list by the least amount that shows one of its children whole. */
export function revealChild(list, index) {
  const row = list?.children[index];
  if (!row || !row.getClientRects().length) {
    return;
  }
  const viewport = list.getBoundingClientRect();
  const bounds = row.getBoundingClientRect();
  const delta = bounds.top < viewport.top ? bounds.top - viewport.top
    : bounds.bottom > viewport.bottom ? bounds.bottom - viewport.bottom : 0;
  if (delta) {
    list.scrollBy({ top: delta });
  }
}

/** Empties a file input, so that choosing the same file again raises a change. */
export function clearFileInput(id) {
  const input = document.getElementById(id);
  if (input) {
    input.value = '';
  }
}
