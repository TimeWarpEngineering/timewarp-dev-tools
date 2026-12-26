// #region Purpose
// Keyboard and scroll help for the Repo Explorer sidebar tree: the / shortcut to the filter, no
// page scroll on the tree's arrow, Home and End keys, and bringing a row into view (and focus) even
// when <Virtualize> has not rendered it yet.
// #endregion
// #region Design
// Task 023. The tree's logic (which row a key moves to, what folds) is C# in RepoExplorerTree; this
// module only does what the server cannot: preventDefault on a key, focus an element, scroll.
// attach(root) puts two listeners on the sidebar root: keydown on the document for "/" (outside text
// fields and only when no aria-modal="true" element is present) and keydown on the root that stops the
// browser's own scroll for the tree's navigation keys. Blazor's @onkeydown still sees the key.
// showRow(root, key, index, focus, center, restoreOnly) finds the row button by data-row-key. When the row is not
// in the DOM (virtualized away) it scrolls the sidebar to an estimate of where row `index` sits,
// from the rows that are rendered (data-row-index and their measured height, so wrapped route rows
// are counted), waits for Virtualize to render, and tries again. A found row is scrolled into the
// part of the sidebar under the sticky filter tools: centred when center is set (a URL selection)
// and only when it is not already in view, else moved the least distance (keyboard focus). The
// sidebar carries data-revealed with the last key it showed (set once the row held still under the
// new range Virtualize draws after the scroll), so a browser test can wait for it.
// restoreOnly (the refocus after a fold) gives up as soon as focus is on another live element. A
// newer showRow on the same sidebar (the next key) ends an older one, so it never scrolls back.
// #endregion

const states = new WeakMap();
const calls = new WeakMap();
const NavigationKeys = new Set(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End']);
const Attempts = 40;
const EstimatedRowHeight = 23;
const Margin = 4;
const SettlePasses = 3;

export function attach(root) {
  if (!root || states.has(root)) {
    return;
  }

  const onDocumentKeyDown = event => {
    if (event.key !== '/' || event.ctrlKey || event.metaKey || event.altKey || event.defaultPrevented || !root.isConnected || isTextField(event.target)
        || document.querySelector('[aria-modal="true"]')) {
      return;
    }

    const filter = root.querySelector('[data-qa=repo-explorer-filter]');
    if (!filter) {
      return;
    }

    event.preventDefault();
    filter.focus();
    filter.select();
  };

  const onRootKeyDown = event => {
    if (!NavigationKeys.has(event.key) || event.ctrlKey || event.metaKey || event.altKey || event.shiftKey) {
      return;
    }

    if (event.target instanceof Element && event.target.closest('[data-row-key]')) {
      event.preventDefault();
    }
  };

  document.addEventListener('keydown', onDocumentKeyDown);
  root.addEventListener('keydown', onRootKeyDown);
  states.set(root, () => {
    document.removeEventListener('keydown', onDocumentKeyDown);
    root.removeEventListener('keydown', onRootKeyDown);
  });
}

export function detach(root) {
  const remove = root ? states.get(root) : undefined;
  if (remove) {
    remove();
    states.delete(root);
  }
}

export async function showRow(root, key, index, focus, center, restoreOnly) {
  if (!root || !key) {
    return false;
  }

  const call = (calls.get(root) ?? 0) + 1;
  calls.set(root, call);
  const current = () => calls.get(root) === call;
  for (let attempt = 0; attempt < Attempts; attempt++) {
    if (!current() || (restoreOnly && focusMovedOn(key))) {
      return false;
    }

    const tree = root.querySelector('[data-qa=repo-explorer-tree]');
    if (!tree) {
      return false;
    }

    const row = tree.querySelector(`[data-row-key="${CSS.escape(key)}"]`);
    if (row) {
      reveal(root, row, center);
      if (focus) {
        row.focus({ preventScroll: true });
      }

      if (!await settle(root, tree, key, center, current)) {
        continue;
      }

      if (!current()) {
        return false;
      }

      root.dataset.revealed = key;
      return true;
    }

    root.scrollTop = Math.max(0, estimateTop(root, tree, index) - root.clientHeight / 2);
    await rendered(tree);
  }

  return false;
}

// After a reveal's scroll Virtualize draws a new range, and its spacers (estimated at ItemSize)
// can move the row a few pixels: reveal it again until it holds still. False when the row is gone.
async function settle(root, tree, key, center, current) {
  for (let pass = 0; pass < SettlePasses; pass++) {
    await rendered(tree);
    if (!current()) {
      return true;
    }

    const row = tree.querySelector(`[data-row-key="${CSS.escape(key)}"]`);
    if (!row) {
      return false;
    }

    if (!reveal(root, row, center)) {
      return true;
    }
  }

  return true;
}

// Scrolls the row into the part of the sidebar under the tools; true when it had to scroll.
function reveal(root, row, center) {
  const tools = root.querySelector('[data-qa=repo-explorer-tree-tools]');
  const rootRect = root.getBoundingClientRect();
  const rowRect = row.getBoundingClientRect();
  const viewTop = rootRect.top + (tools ? tools.getBoundingClientRect().height : 0);
  const viewBottom = rootRect.top + root.clientHeight;
  const inView = rowRect.top >= viewTop - 1 && rowRect.bottom <= viewBottom + 1;
  if (inView) {
    return false;
  }

  if (center) {
    root.scrollTop += rowRect.top - viewTop - Math.max(0, (viewBottom - viewTop - rowRect.height) / 2);
  } else if (rowRect.top < viewTop) {
    root.scrollTop -= viewTop - rowRect.top + Margin;
  } else {
    root.scrollTop += rowRect.bottom - viewBottom + Margin;
  }

  return true;
}

// Focus sits on a live element other than the row `key`: the user has moved on, so a restore-only
// showRow neither scrolls nor takes the focus back.
function focusMovedOn(key) {
  const active = document.activeElement;
  return active !== null && active !== document.body && active.isConnected && active.dataset?.rowKey !== key;
}

// Where row `index` would sit, in the root's scroll coordinates: from the rendered row nearest to it
// and the average height of the rendered rows.
function estimateTop(root, tree, index) {
  const rootTop = root.getBoundingClientRect().top - root.scrollTop;
  const rows = Array.from(tree.querySelectorAll('[data-row-index]'));
  if (rows.length === 0) {
    return tree.getBoundingClientRect().top - rootTop + index * EstimatedRowHeight;
  }

  const first = rows[0];
  const last = rows[rows.length - 1];
  const firstIndex = Number(first.dataset.rowIndex);
  const lastIndex = Number(last.dataset.rowIndex);
  const firstTop = first.getBoundingClientRect().top - rootTop;
  const lastBottom = last.getBoundingClientRect().bottom - rootTop;
  const average = lastIndex > firstIndex ? (lastBottom - firstTop) / (lastIndex - firstIndex + 1) : EstimatedRowHeight;
  return index < firstIndex ? firstTop - (firstIndex - index) * average : lastBottom + (index - lastIndex - 1) * average;
}

// Resolves when the tree's rows change (Virtualize rendered the new range) or after a short wait.
function rendered(tree) {
  return new Promise(resolve => {
    const observer = new MutationObserver(() => {
      observer.disconnect();
      requestAnimationFrame(() => resolve());
    });
    observer.observe(tree, { childList: true, subtree: true });
    setTimeout(() => {
      observer.disconnect();
      resolve();
    }, 150);
  });
}

function isTextField(target) {
  if (!(target instanceof Element)) {
    return false;
  }

  if (target.isContentEditable) {
    return true;
  }

  const tagName = target.tagName;
  if (tagName === 'INPUT') {
    return !['checkbox', 'radio', 'button', 'submit', 'reset'].includes(target.type);
  }

  return tagName === 'TEXTAREA' || tagName === 'SELECT';
}
