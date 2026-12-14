// #region Purpose
// Pan, zoom, Fit, Reset, exports and click-to-copy for the Diagrams plugin's viewport.
// #endregion
// #region Design
// One state object per viewport root, in a WeakMap. The transform lives on the canvas
// element's style, which Blazor never renders, so a live reload that swaps the SVG keeps the view.
// A MutationObserver sees the SVG change (normalize its size) and a new data-diagram-id (save the
// old view, restore or fit the new one). The stage carries data-scale, data-x and data-y so a
// browser test can read the view. A copy writes the clipboard when it can and always records the
// text on the status element (data-copied), so the page and a test can both see what was copied.
// A ResizeObserver on the stage refits the drawing when the stage changes size (Show source, Hide
// list, an error banner, a window resize) while the view is still the automatic fit. A zoom, pan or
// Reset makes the view manual, and a resize leaves a manual view alone; Fit makes it automatic again.
// #endregion

const states = new WeakMap();
const MinScale = 0.05;
const MaxScale = 8;
const ClickSlop = 4;
const PeleVariables = ['--pele-bg', '--pele-fg', '--pele-muted', '--pele-line', '--pele-surface', '--pele-surface-alt', '--pele-border', '--pele-accent', '--pele-critical', '--pele-font'];

export function attach(root) {
  if (!root || states.has(root)) {
    return;
  }

  const state = { scale: 1, x: 0, y: 0, autoFit: true, diagramId: root.dataset.diagramId, views: new Map(), drag: null, rawSvg: '', observer: null, resizeObserver: null, stageSize: null, listeners: [] };
  states.set(root, state);

  const on = (target, type, handler, options) => {
    target.addEventListener(type, handler, options);
    state.listeners.push(() => target.removeEventListener(type, handler, options));
  };

  on(root, 'wheel', event => onWheel(root, state, event), { passive: false });
  on(root, 'pointerdown', event => onPointerDown(root, state, event));
  on(root, 'pointermove', event => onPointerMove(root, state, event));
  on(root, 'pointerup', event => onPointerUp(root, state, event));
  on(root, 'pointercancel', () => endDrag(root, state));
  on(root, 'click', event => onAction(root, state, event));

  state.observer = new MutationObserver(mutations => onMutations(root, state, mutations));
  state.observer.observe(root, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-diagram-id'] });

  const stageElement = stage(root);
  if (stageElement && typeof ResizeObserver === 'function') {
    state.stageSize = { width: stageElement.clientWidth, height: stageElement.clientHeight };
    state.resizeObserver = new ResizeObserver(() => onStageResize(root, state));
    state.resizeObserver.observe(stageElement);
  }

  normalize(root, state);
  fit(root, state);
}

export function detach(root) {
  const state = states.get(root);
  if (!state) {
    return;
  }

  state.observer?.disconnect();
  state.resizeObserver?.disconnect();
  state.listeners.forEach(remove => remove());
  states.delete(root);
}

export function attachCopy(scope) {
  if (!scope || scope.dataset.copyAttached === 'true') {
    return;
  }

  scope.dataset.copyAttached = 'true';
  scope.addEventListener('click', event => {
    const source = event.target.closest('[data-copy], [data-copy-from]');
    if (!source || !scope.contains(source)) {
      return;
    }

    let text = source.dataset.copy;
    if (text === undefined && source.dataset.copyFrom) {
      const from = scope.querySelector(source.dataset.copyFrom);
      text = from ? [...from.querySelectorAll('[data-line-text]')].map(line => line.textContent).join('\n') : '';
    }

    copy(text ?? '', scope.querySelector('[data-copy-status]'), source.dataset.copyLabel);
  });
}

function stage(root) {
  return root.querySelector('[data-viewport-stage]');
}

function canvas(root) {
  return root.querySelector('[data-viewport-canvas]');
}

function svgOf(root) {
  return canvas(root)?.querySelector('svg') ?? null;
}

function onMutations(root, state, mutations) {
  const idChanged = mutations.some(mutation => mutation.type === 'attributes' && mutation.target === root);
  const svgChanged = mutations.some(mutation => mutation.type === 'childList' && canvas(root)?.contains(mutation.target));
  if (svgChanged || idChanged) {
    normalize(root, state);
  }

  if (idChanged && root.dataset.diagramId !== state.diagramId) {
    state.views.set(state.diagramId, { scale: state.scale, x: state.x, y: state.y, autoFit: state.autoFit });
    state.diagramId = root.dataset.diagramId;
    const view = state.views.get(state.diagramId);
    if (view && !view.autoFit) {
      Object.assign(state, view);
      apply(root, state);
    } else {
      fit(root, state);
    }
  } else if (svgChanged) {
    apply(root, state);
  }
}

// The stage is sized by flex, so it changes with Show source, Hide list, a banner or the window.
function onStageResize(root, state) {
  const stageElement = stage(root);
  if (!stageElement) {
    return;
  }

  const size = { width: stageElement.clientWidth, height: stageElement.clientHeight };
  const previous = state.stageSize;
  state.stageSize = size;
  if (previous && previous.width === size.width && previous.height === size.height) {
    return;
  }

  if (state.autoFit && !state.drag) {
    fit(root, state);
  }
}

// Pele's SVG is responsive (width 100%); the viewport draws it at its natural size and scales it.
function normalize(root, state) {
  const svg = svgOf(root);
  if (!svg || svg.dataset.viewportNormalized === 'true') {
    return;
  }

  state.rawSvg = svg.outerHTML;
  const size = naturalSize(svg);
  svg.setAttribute('width', String(size.width));
  svg.setAttribute('height', String(size.height));
  svg.style.maxWidth = 'none';
  svg.dataset.viewportNormalized = 'true';
}

function naturalSize(svg) {
  const viewBox = svg.viewBox?.baseVal;
  if (viewBox && viewBox.width > 0 && viewBox.height > 0) {
    return { width: viewBox.width, height: viewBox.height };
  }

  const box = svg.getBBox ? svg.getBBox() : { width: 800, height: 600 };
  return { width: Math.max(1, box.width), height: Math.max(1, box.height) };
}

function apply(root, state) {
  const element = canvas(root);
  const stageElement = stage(root);
  if (!element || !stageElement) {
    return;
  }

  element.style.transform = `translate(${state.x}px, ${state.y}px) scale(${state.scale})`;
  stageElement.dataset.scale = state.scale.toFixed(4);
  stageElement.dataset.x = state.x.toFixed(1);
  stageElement.dataset.y = state.y.toFixed(1);
  const zoom = root.querySelector('[data-qa=viewport-zoom]');
  if (zoom) {
    zoom.textContent = `${Math.round(state.scale * 100)}%`;
  }
}

function fit(root, state) {
  state.autoFit = true;
  const svg = svgOf(root);
  const stageElement = stage(root);
  if (!svg || !stageElement) {
    apply(root, state);
    return;
  }

  const size = naturalSize(svg);
  const padding = 16;
  const width = Math.max(1, stageElement.clientWidth - padding * 2);
  const height = Math.max(1, stageElement.clientHeight - padding * 2);
  state.scale = clamp(Math.min(width / size.width, height / size.height, 2));
  state.x = (stageElement.clientWidth - size.width * state.scale) / 2;
  state.y = (stageElement.clientHeight - size.height * state.scale) / 2;
  apply(root, state);
}

function reset(root, state) {
  const svg = svgOf(root);
  const stageElement = stage(root);
  state.autoFit = false;
  state.scale = 1;
  if (svg && stageElement) {
    const size = naturalSize(svg);
    state.x = Math.max(16, (stageElement.clientWidth - size.width) / 2);
    state.y = Math.max(16, (stageElement.clientHeight - size.height) / 2);
  } else {
    state.x = 0;
    state.y = 0;
  }

  apply(root, state);
}

function zoomAt(root, state, factor, clientX, clientY) {
  const stageElement = stage(root);
  if (!stageElement) {
    return;
  }

  const rect = stageElement.getBoundingClientRect();
  const pointX = clientX === undefined ? rect.width / 2 : clientX - rect.left;
  const pointY = clientY === undefined ? rect.height / 2 : clientY - rect.top;
  state.autoFit = false;
  const scale = clamp(state.scale * factor);
  const ratio = scale / state.scale;
  state.x = pointX - (pointX - state.x) * ratio;
  state.y = pointY - (pointY - state.y) * ratio;
  state.scale = scale;
  apply(root, state);
}

function clamp(scale) {
  return Math.min(MaxScale, Math.max(MinScale, scale));
}

function onWheel(root, state, event) {
  if (!stage(root)?.contains(event.target)) {
    return;
  }

  event.preventDefault();
  const factor = Math.exp(-event.deltaY * (event.deltaMode === 1 ? 0.05 : 0.0015));
  zoomAt(root, state, factor, event.clientX, event.clientY);
}

function onPointerDown(root, state, event) {
  const stageElement = stage(root);
  if (event.button !== 0 || !stageElement?.contains(event.target)) {
    return;
  }

  state.drag = { id: event.pointerId, startX: event.clientX, startY: event.clientY, x: state.x, y: state.y, moved: false, target: event.target };
  stageElement.setPointerCapture?.(event.pointerId);
}

function onPointerMove(root, state, event) {
  const drag = state.drag;
  if (!drag || drag.id !== event.pointerId) {
    return;
  }

  const dx = event.clientX - drag.startX;
  const dy = event.clientY - drag.startY;
  if (!drag.moved && Math.hypot(dx, dy) < ClickSlop) {
    return;
  }

  drag.moved = true;
  state.autoFit = false;
  stage(root)?.classList.add('dragging');
  state.x = drag.x + dx;
  state.y = drag.y + dy;
  apply(root, state);
}

function onPointerUp(root, state, event) {
  const drag = state.drag;
  if (!drag || drag.id !== event.pointerId) {
    return;
  }

  endDrag(root, state);
  if (!drag.moved) {
    copyElement(root, drag.target);
  }
}

function endDrag(root, state) {
  const drag = state.drag;
  state.drag = null;
  const stageElement = stage(root);
  stageElement?.classList.remove('dragging');
  if (drag && stageElement?.hasPointerCapture?.(drag.id)) {
    stageElement.releasePointerCapture(drag.id);
  }
}

// A click on a drawn element copies its `path:line — Name` reference. Pele's data-id is the
// element's id; class and package ids can carry a prefix or suffix, so the tokens of the id and the
// element's first text are tried too.
function copyElement(root, target) {
  const element = target?.closest?.('[data-id]');
  if (!element || !canvas(root)?.contains(element)) {
    return;
  }

  let references = {};
  try {
    references = JSON.parse(root.dataset.elementRefs || '{}');
  } catch {
    references = {};
  }

  const id = element.getAttribute('data-id') || '';
  const text = (element.querySelector('text')?.textContent || '').trim();
  const candidates = [id, ...id.split(/[^A-Za-z0-9_.-]+/), text, ...text.split(/\s+/)].filter(candidate => candidate);
  const key = candidates.find(candidate => Object.prototype.hasOwnProperty.call(references, candidate));
  if (key !== undefined) {
    copy(references[key], root.querySelector('[data-viewport-status]'));
  }
}

function onAction(root, state, event) {
  const button = event.target.closest('[data-viewport-action]');
  if (!button || !root.contains(button)) {
    return;
  }

  const status = root.querySelector('[data-viewport-status]');
  switch (button.dataset.viewportAction) {
    case 'zoom-in':
      zoomAt(root, state, 1.25);
      break;
    case 'zoom-out':
      zoomAt(root, state, 0.8);
      break;
    case 'fit':
      fit(root, state);
      break;
    case 'reset':
      reset(root, state);
      break;
    case 'copy-svg':
      copy(state.rawSvg || svgOf(root)?.outerHTML || '', status, 'SVG');
      break;
    case 'copy-mermaid':
      copy(root.dataset.mermaid || '', status, 'Mermaid');
      break;
    case 'download-svg':
      download(new Blob([themedSvg(root, state)], { type: 'image/svg+xml' }), `${fileName(root)}.svg`, status);
      break;
    case 'download-png':
      downloadPng(root, state, status);
      break;
  }
}

function fileName(root) {
  return (root.dataset.downloadName || 'diagram').replace(/[^A-Za-z0-9._-]+/g, '-');
}

// The exported SVG carries the resolved theme colours, since a file has no DevTools page around it.
function themedSvg(root, state) {
  const svg = svgOf(root);
  if (!svg) {
    return '';
  }

  const holder = document.createElement('div');
  holder.innerHTML = state.rawSvg || svg.outerHTML;
  const clone = holder.querySelector('svg');
  const style = getComputedStyle(root);
  const size = naturalSize(svg);
  const declarations = PeleVariables.map(name => `${name}:${style.getPropertyValue(name).trim()}`).join(';');
  clone.setAttribute('xmlns', 'http://www.w3.org/2000/svg');
  clone.setAttribute('width', String(size.width));
  clone.setAttribute('height', String(size.height));
  clone.setAttribute('style', `${declarations};${clone.getAttribute('style') || ''};background:${style.getPropertyValue('--pele-bg').trim()}`);
  return clone.outerHTML;
}

function downloadPng(root, state, status) {
  const svg = svgOf(root);
  if (!svg) {
    return;
  }

  const size = naturalSize(svg);
  const ratio = Math.max(2, window.devicePixelRatio || 1);
  const image = new Image();
  image.onload = () => {
    const canvasElement = document.createElement('canvas');
    canvasElement.width = Math.ceil(size.width * ratio);
    canvasElement.height = Math.ceil(size.height * ratio);
    const context = canvasElement.getContext('2d');
    context.fillStyle = getComputedStyle(root).getPropertyValue('--pele-bg').trim() || '#ffffff';
    context.fillRect(0, 0, canvasElement.width, canvasElement.height);
    context.scale(ratio, ratio);
    context.drawImage(image, 0, 0, size.width, size.height);
    canvasElement.toBlob(blob => {
      if (blob) {
        download(blob, `${fileName(root)}.png`, status);
      }
    }, 'image/png');
  };
  image.onerror = () => setStatus(status, 'The PNG could not be drawn.', '');
  image.src = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(themedSvg(root, state))}`;
}

function download(blob, name, status) {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = name;
  document.body.appendChild(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
  setStatus(status, `Downloaded ${name}`, '');
}

async function copy(text, status, label) {
  setStatus(status, `Copied${label ? ' ' + label : ''}: ${text.length > 80 ? text.slice(0, 79) + '…' : text}`, text);
  try {
    await navigator.clipboard.writeText(text);
  } catch {
    const area = document.createElement('textarea');
    area.value = text;
    area.style.position = 'fixed';
    area.style.opacity = '0';
    document.body.appendChild(area);
    area.select();
    try {
      document.execCommand('copy');
    } catch {
    }

    area.remove();
  }
}

function setStatus(status, message, copied) {
  if (!status) {
    return;
  }

  status.textContent = message;
  status.dataset.copied = copied;
}
