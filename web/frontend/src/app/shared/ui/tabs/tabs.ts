import { _IdGenerator } from '@angular/cdk/a11y';
import {
  Component,
  type ElementRef,
  computed,
  contentChildren,
  forwardRef,
  inject,
  input,
  model,
  viewChildren,
} from '@angular/core';
import { QuietButtonStyles } from '../toggle/quiet-button-styles';

/** Where a key moves in a list of `count` tabs, or null if it is not a navigation key. */
export function tabKeyTarget(key: string, index: number, count: number): number | null {
  switch (key) {
    case 'ArrowRight':
      return (index + 1) % count;
    case 'ArrowLeft':
      return (index - 1 + count) % count;
    case 'Home':
      return 0;
    case 'End':
      return count - 1;
    default:
      return null;
  }
}

/** One tab and its panel; the content is only in the page while the tab is selected. */
@Component({
  selector: 'mu-tab',
  template: `@if (active()) {
    <ng-content />
  }`,
  styleUrl: './tab.css',
  host: {
    '[attr.role]': "active() ? 'tabpanel' : null",
    '[attr.id]': 'active() ? tabs.panelId(value()) : null',
    '[attr.aria-labelledby]': 'active() ? tabs.tabId(value()) : null',
    '[attr.tabindex]': 'active() ? 0 : null',
    '[class.is-active]': 'active()',
  },
})
export class Tab {
  readonly value = input.required<string>();
  readonly label = input.required<string>();

  protected readonly tabs = inject<Tabs>(forwardRef(() => Tabs));
  protected readonly active = computed(() => this.tabs.active() === this.value());
}

/** The tabs pattern of ARIA, with automatic activation. */
@Component({
  selector: 'mu-tabs',
  templateUrl: './tabs.html',
  styleUrl: './tabs.css',
})
export class Tabs {
  readonly selected = model.required<string>();
  readonly label = input.required<string>();

  protected readonly items = contentChildren(Tab);
  /** A value that matches no tab (a stale link, say) shows the first one. */
  readonly active = computed(() => {
    const values = this.items().map((tab) => tab.value());
    return values.includes(this.selected()) ? this.selected() : values[0];
  });

  private readonly buttons = viewChildren<ElementRef<HTMLButtonElement>>('button');
  private readonly baseId = inject(_IdGenerator).getId('mu-tabs-');

  tabId(value: string): string {
    return `${this.baseId}-tab-${value}`;
  }

  panelId(value: string): string {
    return `${this.baseId}-panel-${value}`;
  }

  constructor() {
    QuietButtonStyles.load();
  }

  protected navigate(event: KeyboardEvent, index: number): void {
    const target = tabKeyTarget(event.key, index, this.items().length);
    if (target === null) return;
    const tab = this.items()[target];
    if (!tab) return;
    event.preventDefault();
    this.selected.set(tab.value());
    this.buttons()[target]?.nativeElement.focus();
  }
}
