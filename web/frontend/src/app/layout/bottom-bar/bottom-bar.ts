import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { SiteStore } from '@data-access/site';
import { Icon } from '@shared/ui/icon';
import { CommunityLinks } from '@widgets/community';

/** The fields that bring up the keyboard of a phone. */
const TYPING_FIELDS = [
  'textarea',
  'select',
  '[contenteditable]:not([contenteditable="false"])',
  'input:not([type="button"], [type="checkbox"], [type="color"], [type="file"], [type="image"],' +
    ' [type="radio"], [type="range"], [type="reset"], [type="submit"])',
].join(', ');

/** Download, Discord and WhatsApp, always one tap away on narrow screens. */
@Component({
  selector: 'mu-bottom-bar',
  imports: [CommunityLinks, Icon, RouterLink, RouterLinkActive],
  templateUrl: './bottom-bar.html',
  styleUrls: ['../../widgets/community/bar-item.css', './bottom-bar.css'],
  host: {
    '[class.is-hidden]': 'typing() || pressing()',
    '(document:focusin)': 'follow($event.target)',
    '(document:focusout)': 'follow($event.relatedTarget)',
    '(document:pointerdown)': 'press()',
    '(document:pointerup)': 'release()',
    '(document:pointercancel)': 'release()',
  },
})
export class BottomBar {
  protected readonly site = inject(SiteStore);
  /** While the player types, the bar would sit between the field and the keyboard. */
  protected readonly typing = signal(false);

  /**
   * A press that began while the player was typing. The field loses the focus as the button
   * goes down: a bar back at once would sit under the pointer and take the click.
   */
  protected readonly pressing = signal(false);

  protected press(): void {
    this.pressing.set(this.typing());
  }

  protected release(): void {
    this.pressing.set(false);
  }

  protected follow(focused: EventTarget | null): void {
    this.typing.set((focused as Element | null)?.matches(TYPING_FIELDS) ?? false);
  }
}
