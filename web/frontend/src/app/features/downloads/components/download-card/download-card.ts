import { Component, computed, input } from '@angular/core';
import type { DownloadFile } from '@data-access/models';
import { Badge, Button, Card, CopyButton, Disclosure, Icon } from '@shared/ui';
import { formatBytes, formatDate } from '@shared/util';

interface KindText {
  /** Replaces the name of the file, or null to show it. */
  readonly title: string | null;
  readonly hint: string | null;
  readonly action: string;
}

const TEXTS: Record<DownloadFile['kind'], KindText> = {
  'full-client': { title: null, hint: null, action: $localize`Descargar cliente completo` },
  patch: {
    title: $localize`Parche`,
    hint: $localize`Si ya tenés el cliente, bajá solo el parche`,
    action: $localize`Descargar parche`,
  },
  launcher: {
    title: $localize`Launcher`,
    hint: $localize`Se actualiza solo: descargalo una vez`,
    action: $localize`Descargar launcher`,
  },
};

/** One file of the downloads. The web never serves it: the button leads to where it is hosted. */
@Component({
  selector: 'mu-download-card',
  imports: [Badge, Button, Card, CopyButton, Disclosure, Icon],
  templateUrl: './download-card.html',
  styleUrl: './download-card.css',
  host: { '[attr.data-size]': 'compact() ? "compact" : "wide"' },
})
export class DownloadCard {
  readonly file = input.required<DownloadFile>();
  /** The main action of the page: only one card has it. */
  readonly primary = input(false);
  /** A smaller card, for what goes along the main download. */
  readonly compact = input(false);

  protected readonly text = computed(() => TEXTS[this.file().kind]);
  protected readonly title = computed(() => this.text().title ?? this.file().name);
  protected readonly size = computed(() => formatBytes(this.file().sizeBytes));
  // A date without a time of day: reading it in another zone could show the day before.
  protected readonly released = computed(() => formatDate(this.file().releasedAt, 'long', 'UTC'));
}
