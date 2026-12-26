// #region Purpose
// Browser help for the Repo Explorer jump box (task 025): the Ctrl+K / Cmd+K shortcut, focus into
// the box and back out of it, keeping Tab inside the open box, and the highlighted result in view.
// #endregion
// #region Design
// The box's logic (what matches, which row is highlighted, what Enter opens) is C# in
// RepoExplorerJumpBox; this module only does what the server cannot: preventDefault on a key,
// focus an element, scroll.
// attach(root, dotNetObjectReference) puts a keydown listener on the document. Ctrl+K or Cmd+K
// (no Alt, no Shift) anywhere on the page stops the browser's own use of the key (its search bar)
// and calls OpenFromShortcut on the component; with the box already open it focuses the input
// again. A second listener on the root keeps ArrowUp and ArrowDown from moving the caret in the
// query (the component moves the highlight), and wraps Tab and Shift+Tab inside the open box.
// Once both listeners are on, the root carries data-shortcut="ready" (detach takes it off), so a
// browser test waits for the shortcut instead of pressing Ctrl+K before the first render's module
// import has attached it (a CI flake).
// focusInput remembers the opener and selects the query on open. After a scope click it
// returns focus without selecting text so typing continues at the caret. On close,
// restoreFocus returns focus to the opener if it is still on the page.
// showActive(root) scrolls the highlighted result into the list's view (nearest edge).
// #endregion

const states = new WeakMap();

export function attach(root, dotNetObjectReference) {
  if (!root || states.has(root)) {
    return;
  }

  const state = { returnTo: null, dotNetObjectReference };
  const onDocumentKeyDown = event => {
    if (!root.isConnected || event.altKey || event.shiftKey || !(event.ctrlKey || event.metaKey) || (event.key !== 'k' && event.key !== 'K')) {
      return;
    }

    event.preventDefault();
    const input = root.querySelector('[data-qa=repo-explorer-jump-input]');
    if (input) {
      input.focus();
      input.select();
      return;
    }

    rememberFocus(root, state);
    state.dotNetObjectReference.invokeMethodAsync('OpenFromShortcut');
  };

  const onRootKeyDown = event => {
    const box = root.querySelector('[data-qa=repo-explorer-jump]');
    if (!box || !(event.target instanceof Element) || !box.contains(event.target)) {
      return;
    }

    if ((event.key === 'ArrowUp' || event.key === 'ArrowDown') && event.target.matches('[data-qa=repo-explorer-jump-input]')) {
      event.preventDefault();
      return;
    }

    if (event.key === 'Tab') {
      const focusable = Array.from(box.querySelectorAll('input, button:not([disabled]), [tabindex="0"]'));
      if (focusable.length === 0) {
        return;
      }

      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    }
  };

  document.addEventListener('keydown', onDocumentKeyDown);
  root.addEventListener('keydown', onRootKeyDown);
  state.remove = () => {
    document.removeEventListener('keydown', onDocumentKeyDown);
    root.removeEventListener('keydown', onRootKeyDown);
  };
  states.set(root, state);
  root.dataset.shortcut = 'ready';
}

export function detach(root) {
  const state = root ? states.get(root) : undefined;
  if (state) {
    state.remove();
    states.delete(root);
    delete root.dataset.shortcut;
  }
}

export function focusInput(root, selectQuery) {
  const state = root ? states.get(root) : undefined;
  if (state) {
    rememberFocus(root, state);
  }

  const input = root?.querySelector('[data-qa=repo-explorer-jump-input]');
  if (input) {
    input.focus();
    if (selectQuery) {
      input.select();
    }
  }
}

export function restoreFocus(root) {
  const state = root ? states.get(root) : undefined;
  if (!state) {
    return;
  }

  const returnTo = state.returnTo;
  state.returnTo = null;
  if (returnTo && returnTo.isConnected && returnTo !== document.body && typeof returnTo.focus === 'function') {
    returnTo.focus({ preventScroll: true });
  }
}

export function showActive(root) {
  const active = root?.querySelector('[data-qa=repo-explorer-jump-result][aria-selected=true]');
  if (active) {
    active.scrollIntoView({ block: 'nearest' });
  }
}

// Keeps the first element focused before the box opened: a focus inside the box is not one.
function rememberFocus(root, state) {
  const active = document.activeElement;
  const box = root.querySelector('[data-qa=repo-explorer-jump]');
  if (state.returnTo && state.returnTo.isConnected) {
    return;
  }

  state.returnTo = active && active !== document.body && !(box && box.contains(active)) ? active : null;
}
