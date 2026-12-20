// #region Purpose
// Exports and the clipboard for the Diagrams plugin's viewport: Copy SVG, Download .svg and .png, and
// the copy that every click-to-copy uses.
// #endregion
// #region Design
// Split from diagrams-viewport.js (task 028, the 500-line cap); that module imports these. Each
// function takes the root, the SVG element and the SVG as first drawn (rawSvg), so it holds no view
// state. A copy writes the clipboard when it can, falls back to execCommand, and always records the
// text on the status element (data-copied), so the page and a test can both see what was copied.
// #endregion

const PeleVariables = ['--pele-bg', '--pele-fg', '--pele-muted', '--pele-line', '--pele-surface', '--pele-surface-alt', '--pele-border', '--pele-accent', '--pele-critical', '--pele-font'];

// Pele's SVG is responsive (width 100%); its natural size is its viewBox, else its bounding box.
export function naturalSize(svg) {
  const viewBox = svg.viewBox?.baseVal;
  if (viewBox && viewBox.width > 0 && viewBox.height > 0) {
    return { width: viewBox.width, height: viewBox.height };
  }

  const box = svg.getBBox ? svg.getBBox() : { width: 800, height: 600 };
  return { width: Math.max(1, box.width), height: Math.max(1, box.height) };
}

export function fileName(root) {
  return (root.dataset.downloadName || 'diagram').replace(/[^A-Za-z0-9._-]+/g, '-');
}

// The exported SVG carries the resolved theme colours, since a file has no DevTools page around it.
export function themedSvg(root, svg, rawSvg) {
  if (!svg) {
    return '';
  }

  const holder = document.createElement('div');
  holder.innerHTML = rawSvg || svg.outerHTML;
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

export function downloadPng(root, svg, rawSvg, status) {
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
  image.src = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(themedSvg(root, svg, rawSvg))}`;
}

export function download(blob, name, status) {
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

export async function copy(text, status, label) {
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

export function setStatus(status, message, copied) {
  if (!status) {
    return;
  }

  status.textContent = message;
  status.dataset.copied = copied;
}
