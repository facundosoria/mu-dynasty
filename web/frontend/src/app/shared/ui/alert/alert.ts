import { Component, computed, input } from '@angular/core';
import { Icon, type IconName } from '../icon';

export type AlertTone = 'info' | 'success' | 'warning' | 'danger';

const ICON_OF_TONE: Record<AlertTone, IconName> = {
  info: 'info',
  success: 'check',
  warning: 'alert',
  danger: 'alert',
};

/** A message inside a page. `danger` interrupts the screen reader; the rest wait. */
@Component({
  selector: 'mu-alert',
  imports: [Icon],
  templateUrl: './alert.html',
  styleUrl: './alert.css',
  host: {
    '[attr.data-tone]': 'tone()',
    '[attr.role]': "tone() === 'danger' ? 'alert' : 'status'",
    '[attr.title]': 'null',
  },
})
export class Alert {
  readonly tone = input<AlertTone>('info');
  readonly title = input<string | null>(null);

  protected readonly icon = computed(() => ICON_OF_TONE[this.tone()]);

  /** Says in words what the colour and the icon say. */
  protected readonly kind = computed(() => {
    const kinds: Record<AlertTone, string> = {
      info: $localize`Información:`,
      success: $localize`Listo:`,
      warning: $localize`Atención:`,
      danger: $localize`Error:`,
    };
    return kinds[this.tone()];
  });
}
