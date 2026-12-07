import { Location } from '@angular/common';
import { Component, DOCUMENT, afterRenderEffect, inject, input, signal } from '@angular/core';
import { focusWithoutScroll, scrollBehavior } from './scroll-behavior';

export interface TocEntry {
  /** The `id` of the section in the page. */
  readonly id: string;
  readonly label: string;
}

/** The index of a long page; it marks the section that is being read. */
@Component({
  selector: 'mu-toc',
  templateUrl: './toc.html',
  styleUrl: './toc.css',
})
export class Toc {
  readonly entries = input.required<readonly TocEntry[]>();
  readonly label = input.required<string>();

  protected readonly current = signal<string | null>(null);
  private readonly document = inject(DOCUMENT);
  private readonly location = inject(Location);

  constructor() {
    afterRenderEffect((onCleanup) => {
      const observer = this.observe(this.entries().map((entry) => entry.id));
      onCleanup(() => observer?.disconnect());
    });
  }

  /** With `<base href="/">` a bare fragment would lead to the home page. */
  protected href(id: string): string {
    return `${this.location.prepareExternalUrl(this.path())}#${id}`;
  }

  protected go(event: MouseEvent, id: string): void {
    const target = this.document.getElementById(id);
    const newTab = event.ctrlKey || event.metaKey || event.shiftKey || event.button !== 0;
    if (!target || newTab) return;
    event.preventDefault();
    target.scrollIntoView({ behavior: scrollBehavior(this.document), block: 'start' });
    focusWithoutScroll(target);
    this.location.replaceState(`${this.path()}#${id}`);
    this.current.set(id);
  }

  private path(): string {
    const [path = ''] = this.location.path().split('#');
    return path === '' ? '/' : path;
  }

  private observe(ids: readonly string[]): IntersectionObserver | null {
    const view = this.document.defaultView;
    if (!view || !('IntersectionObserver' in view)) return null;
    const visible = new Set<string>();
    // Only the upper part of the window counts as "being read".
    const observer = new view.IntersectionObserver(
      (changes) => {
        for (const { target, isIntersecting } of changes) {
          if (isIntersecting) visible.add(target.id);
          else visible.delete(target.id);
        }
        const first = ids.find((id) => visible.has(id));
        if (first) this.current.set(first);
      },
      { rootMargin: '0px 0px -60% 0px' },
    );
    for (const id of ids) {
      const section = this.document.getElementById(id);
      if (section) observer.observe(section);
    }
    return observer;
  }
}
