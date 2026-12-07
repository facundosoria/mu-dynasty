import type { Page } from '@playwright/test';

// The code of the pages is written as text: these sources are type checked without the DOM.

/**
 * Tabs through the page from its start. Answers what went wrong: a stop that cannot be seen or
 * has no mark of the focus, one that goes back in the document, or a focus that never leaves.
 */
export async function tabThrough(page: Page, key = 'Tab'): Promise<readonly string[]> {
  await page.evaluate(`(() => {
    window.__muStops = [];
    document.activeElement?.blur();
    scrollTo({ top: 0, behavior: 'instant' });
  })()`);
  const wrong: string[] = [];
  for (let presses = 0; presses < 600; presses++) {
    await page.keyboard.press(key);
    const stop = await page.evaluate<{ done: boolean; problems: string[] }>(`(async () => {
      await new Promise((done) => requestAnimationFrame(() => done()));
      const at = document.activeElement;
      if (!at || at === document.body) return { done: true, problems: [] };
      const stops = window.__muStops;
      if (stops.includes(at)) {
        return {
          done: true,
          problems: at === stops[0] ? [] : ['trap at ' + at.outerHTML.slice(0, 120)],
        };
      }
      const previous = stops.at(-1);
      stops.push(at);
      const named = at.tagName.toLowerCase() + ' «' +
        (at.getAttribute('aria-label') || at.textContent || at.id).trim().slice(0, 40) + '»';
      const problems = [];
      // A control drawn by its label or its wrapper is measured and marked there.
      const drawn = [at, at.labels?.[0], at.parentElement, at.nextElementSibling].filter(Boolean);
      const seen = (node) => {
        const box = node.getBoundingClientRect();
        const style = getComputedStyle(node);
        return box.width > 2 && box.height > 2 && style.visibility !== 'hidden' &&
          style.opacity !== '0' && box.bottom > 0 && box.top < innerHeight &&
          box.right > 0 && box.left < innerWidth;
      };
      if (!drawn.slice(0, 2).some(seen)) problems.push('not on screen: ' + named);
      const marked = (node) => {
        for (const pseudo of [null, '::before', '::after']) {
          const style = getComputedStyle(node, pseudo);
          if (style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) > 0) return true;
          if (style.boxShadow !== 'none') return true;
        }
        return false;
      };
      if (!drawn.some(marked)) problems.push('no mark of the focus: ' + named);
      if (previous && previous.isConnected &&
          previous.compareDocumentPosition(at) & Node.DOCUMENT_POSITION_PRECEDING) {
        problems.push('goes back: ' + named);
      }
      return { done: false, problems };
    })()`);
    wrong.push(...stop.problems);
    if (stop.done) return wrong;
  }
  return [...wrong, 'the focus never came back to the start'];
}

/**
 * The texts that are cut: an element that hides what overflows it and has more text than fits.
 * What is only there for screen readers is a pixel wide, and left out.
 */
export function cutTexts(page: Page): Promise<readonly string[]> {
  return page.evaluate<string[]>(`[...document.querySelectorAll('body *')].flatMap((node) => {
    const style = getComputedStyle(node);
    if (node.clientWidth <= 2 || node.clientHeight <= 2) return [];
    if (node.closest('[aria-hidden="true"], mu-scenario-panel, .mu-sr-only, .cdk-visually-hidden')) return [];
    const hides = (value) => value === 'hidden' || value === 'clip';
    const wide = hides(style.overflowX) && node.scrollWidth > node.clientWidth + 1;
    const tall = hides(style.overflowY) && node.scrollHeight > node.clientHeight + 4;
    if (!(wide || tall) || !node.innerText?.trim()) return [];
    return [node.tagName.toLowerCase() + '.' + node.className + ' «' +
      node.innerText.trim().slice(0, 60) + '» ' + (wide ? 'wide ' : '') + (tall ? 'tall' : '')];
  })`);
}

/** The faults of the outline: headings that skip a level, and landmarks that share a name. */
export function outlineProblems(page: Page): Promise<readonly string[]> {
  return page.evaluate<string[]>(`(() => {
    const shown = (node) => node.checkVisibility();
    const problems = [];
    let level = 0;
    for (const heading of [...document.querySelectorAll('h1, h2, h3, h4, h5, h6')].filter(shown)) {
      const own = Number(heading.tagName[1]);
      if (level === 0 && own !== 1 && heading.closest('main')) problems.push('starts at h' + own);
      if (own > level + 1 && level > 0) {
        problems.push('h' + level + ' to h' + own + ': ' + heading.textContent.trim().slice(0, 50));
      }
      level = own;
    }
    const nameOf = (node) => node.getAttribute('aria-label') ||
      (node.getAttribute('aria-labelledby') || '').split(' ')
        .map((id) => document.getElementById(id)?.textContent ?? '').join(' ').trim();
    for (const kind of ['nav', 'aside', 'form[role="search"], [role="search"]', '[role="region"]']) {
      // The callouts written inside a text are asides of the author, without a title to name them.
      const nodes = [...document.querySelectorAll(kind)]
        .filter((node) => shown(node) && !node.closest('mu-rich-text'));
      const names = nodes.map(nameOf);
      if (nodes.length > 1 && names.some((name) => !name)) problems.push('unnamed ' + kind);
      const repeated = names.filter((name, index) => name && names.indexOf(name) !== index);
      if (repeated.length > 0) problems.push('repeated ' + kind + ': ' + repeated.join(', '));
    }
    return problems;
  })()`);
}
