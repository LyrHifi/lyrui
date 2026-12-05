// The functions of the page that have no .NET API.

let unloadGuarded = false;
window.addEventListener('beforeunload', (event) => {
  if (unloadGuarded) {
    event.preventDefault();
  }
});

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

/**
 * Sends the events of a pressed pointer to an element until the pointer is released, wherever it moves; a pointer
 * released already has nothing to send.
 */
export function capturePointer(element, pointerId) {
  try {
    element.setPointerCapture(pointerId);
  } catch {
    // The pointer was released before the capture.
  }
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

/**
 * Lets the rows of a list be reordered by their handles, with the mouse, a pen or a finger, and with the arrow keys
 * on a focused handle. Each row carries its position in `data-index` and its handle `data-drag-handle`; the list may
 * render only some of its rows. While a row is dragged a copy follows the pointer, the other rows make room, and the
 * scrolling container of the list scrolls near its edges. A drop calls `MoveAsync(from, to)` of the .NET object, `to`
 * being the position of the row once moved.
 */
export function reorderRows(list, dotnet) {
  let drag = null;
  // A move by the keys on its way: the rows carry their positions again once it is shown.
  let moving = false;
  const rows = () => Array.from(list.querySelectorAll('[data-index]'));
  const indexOf = (row) => Number(row.dataset.index);
  const scroller = () => {
    for (let node = list.parentElement; node; node = node.parentElement) {
      const overflow = getComputedStyle(node).overflowY;
      if ((overflow === 'auto' || overflow === 'scroll') && node.scrollHeight > node.clientHeight) {
        return node;
      }
    }
    return document.scrollingElement;
  };

  /** Places the rows around the gap at the target position, and finds that position under the pointer. */
  const layout = () => {
    const others = rows().filter((row) => indexOf(row) !== drag.from);
    // The rows are placed by their layout, which their transforms leave as it is, as if the dragged row were gone.
    const top = list.getBoundingClientRect().top;
    let before = 0;
    let first = Infinity;
    for (const row of others) {
      first = Math.min(first, indexOf(row));
      const gone = indexOf(row) > drag.from ? drag.height : 0;
      if (top + row.offsetTop - gone + row.offsetHeight / 2 < drag.y) {
        before++;
      }
    }
    const preceding = first === Infinity ? 0 : first - (drag.from < first ? 1 : 0);
    drag.to = Math.max(0, Math.min(drag.count - 1, preceding + before));
    for (const row of others) {
      const index = indexOf(row);
      const position = index - (index > drag.from ? 1 : 0);
      const shift = ((position >= drag.to ? position + 1 : position) - index) * drag.height;
      row.style.transform = shift ? `translateY(${shift}px)` : '';
      row.style.transition = 'transform 120ms ease';
    }
    const dragged = list.querySelector(`[data-index="${drag.from}"]`);
    if (dragged) {
      dragged.style.visibility = 'hidden';
    }
    drag.ghost.style.top = `${drag.y - drag.grip}px`;
  };

  const step = () => {
    if (!drag) {
      return;
    }
    const container = drag.scroller;
    // The page scrolls within its scroll padding, between the bars fixed at its edges.
    const style = getComputedStyle(container);
    const top = container === document.scrollingElement ? parseFloat(style.scrollPaddingTop) || 0 : container.getBoundingClientRect().top;
    const bottom = container === document.scrollingElement
      ? innerHeight - (parseFloat(style.scrollPaddingBottom) || 0)
      : container.getBoundingClientRect().bottom;
    const edge = 48;
    const speed = drag.y < top + edge ? -(top + edge - drag.y) / 3 : drag.y > bottom - edge ? (drag.y - bottom + edge) / 3 : 0;
    if (speed) {
      container.scrollBy(0, speed);
    }
    layout();
    drag.frame = requestAnimationFrame(step);
  };

  const finish = (drop) => {
    cancelAnimationFrame(drag.frame);
    const { from, to } = drag;
    drag.ghost.remove();
    for (const row of rows()) {
      row.style.transform = '';
      row.style.transition = '';
      row.style.visibility = '';
    }
    list.classList.remove('dragging');
    drag = null;
    if (drop && to !== from) {
      // The click that follows the release of a mouse does not reach the row; a touch is followed by none.
      const swallow = (event) => event.stopPropagation();
      window.addEventListener('click', swallow, { capture: true, once: true });
      setTimeout(() => {
        window.removeEventListener('click', swallow, { capture: true });
        dotnet.invokeMethodAsync('MoveAsync', from, to).catch((error) => console.error(error));
      }, 0);
    }
  };

  const controller = new AbortController();
  const { signal } = controller;
  list.addEventListener('pointerdown', (event) => {
    const handle = event.target.closest('[data-drag-handle]');
    const row = handle?.closest('[data-index]');
    if (!row || drag || event.button !== 0 || handle.hasAttribute('disabled')) {
      return;
    }
    event.preventDefault();
    const bounds = row.getBoundingClientRect();
    const ghost = row.cloneNode(true);
    ghost.removeAttribute('data-index');
    ghost.classList.add('drag-ghost');
    Object.assign(ghost.style, { position: 'fixed', left: `${bounds.left}px`, width: `${bounds.width}px`, height: `${bounds.height}px`, margin: '0', zIndex: '1000', pointerEvents: 'none' });
    document.body.appendChild(ghost);
    list.setPointerCapture(event.pointerId);
    list.classList.add('dragging');
    drag = {
      pointer: event.pointerId, from: indexOf(row), to: indexOf(row), y: event.clientY, grip: event.clientY - bounds.top,
      height: bounds.height, count: Number(list.dataset.count), ghost, scroller: scroller(), frame: 0,
    };
    drag.frame = requestAnimationFrame(step);
  }, { signal });
  list.addEventListener('pointermove', (event) => {
    if (drag?.pointer === event.pointerId) {
      drag.y = event.clientY;
    }
  }, { signal });
  list.addEventListener('pointerup', (event) => drag?.pointer === event.pointerId && finish(true), { signal });
  list.addEventListener('pointercancel', (event) => drag?.pointer === event.pointerId && finish(false), { signal });
  list.addEventListener('keydown', async (event) => {
    const handle = event.target.closest('[data-drag-handle]');
    const row = handle?.closest('[data-index]');
    const delta = event.key === 'ArrowUp' ? -1 : event.key === 'ArrowDown' ? 1 : 0;
    if (!row || !delta || drag || handle.hasAttribute('disabled')) {
      return;
    }
    event.preventDefault();
    const from = indexOf(row);
    const to = from + delta;
    if (moving || to < 0 || to >= Number(list.dataset.count)) {
      return;
    }
    moving = true;
    try {
      await dotnet.invokeMethodAsync('MoveAsync', from, to);
      await new Promise((shown) => requestAnimationFrame(shown));
      list.querySelector(`[data-index="${to}"] [data-drag-handle]`)?.focus();
    } catch (error) {
      console.error(error);
    } finally {
      moving = false;
    }
  }, { signal });

  return {
    dispose: () => {
      if (drag) {
        finish(false);
      }
      controller.abort();
    },
  };
}
