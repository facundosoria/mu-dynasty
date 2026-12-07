import { DOCUMENT, DestroyRef, Injectable, afterNextRender, inject } from '@angular/core';

export type Shortcuts = Readonly<Record<string, () => void>>;

/** A key pressed inside one of these belongs to it: fields and dialogs. */
const OWNERS = 'input, select, textarea, [contenteditable="true"], [role="dialog"]';
/** A region that scrolls keeps the keys while it has the focus itself, not its content. */
const SCROLLER = '[role="region"]';

export function isShortcut(event: KeyboardEvent): boolean {
  if (event.defaultPrevented || event.ctrlKey || event.metaKey || event.altKey) return false;
  const target = event.target as Partial<Element> | null;
  return !target?.closest?.(OWNERS) && !target?.matches?.(SCROLLER);
}

/**
 * The keyboard shortcuts of the wiki: one listener on the document, only while some screen
 * has a shortcut.
 */
@Injectable()
export class WikiShortcuts {
  private readonly document = inject(DOCUMENT);
  private readonly handlers = new Map<string, () => void>();

  /** Returns the function that takes these shortcuts away. */
  register(shortcuts: Shortcuts): () => void {
    if (this.handlers.size === 0) this.document.addEventListener('keydown', this.listener);
    const added = Object.entries(shortcuts);
    for (const [key, handler] of added) this.handlers.set(key, handler);
    return () => {
      for (const [key, handler] of added) {
        if (this.handlers.get(key) === handler) this.handlers.delete(key);
      }
      if (this.handlers.size === 0) this.document.removeEventListener('keydown', this.listener);
    };
  }

  private readonly listener = (event: KeyboardEvent): void => {
    const handler = this.handlers.get(event.key);
    if (!handler || !isShortcut(event)) return;
    event.preventDefault();
    handler();
  };
}

/** The shortcuts of a screen, in the browser and for as long as the screen lives. */
export function useShortcuts(shortcuts: Shortcuts): void {
  const service = inject(WikiShortcuts);
  const destroyRef = inject(DestroyRef);
  afterNextRender(() => {
    destroyRef.onDestroy(service.register(shortcuts));
  });
}
