// The size of the response graph and the capture of the pointer that drags an EQ band.

/** Reports the content size of `element` to `receiver.Resize(width, height)` whenever it changes; returns the observer. */
export function observeSize(element, receiver) {
  const observer = new ResizeObserver(([entry]) => {
    const { width, height } = entry.contentRect;
    if (width > 0 && height > 0) {
      receiver.invokeMethodAsync('Resize', width, height);
    }
  });
  observer.observe(element);
  return observer;
}

/** Sends the further events of the pointer to `element` until it is released. */
export function capturePointer(element, pointerId) {
  element.setPointerCapture(pointerId);
}
