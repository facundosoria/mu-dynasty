import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  Alert,
  type AlertTone,
  AsyncView,
  Badge,
  type BadgeTone,
  Button,
  type ButtonSize,
  type ButtonVariant,
  Card,
  Chip,
  Countdown,
  EmptyState,
  EmptyTemplate,
  ErrorState,
  ICONS,
  Icon,
  type IconName,
  Link,
  LoadingTemplate,
  Logo,
  type LogoVariant,
  Ornament,
  Panel,
  Picture,
  PreloadOnIntent,
  ReadyTemplate,
  RichText,
  SectionHeader,
  Skeleton,
  Stat,
  StatStrip,
  ZonedTime,
} from '@shared/ui';
import { type Problem, type ViewState, toCountdownParts } from '@shared/util';

type DemoStatus = ViewState<string>['status'] | 'refreshing';

const SECOND_MS = 1000;
/** 46 days, 3 hours, 12 minutes and 10 seconds. */
const START_MS = 3_985_930 * SECOND_MS;

const PROBLEM: Problem = {
  kind: 'unexpected',
  status: 500,
  code: 'unexpected',
  title: $localize`Algo salió mal`,
  detail: $localize`Probá de nuevo.`,
  traceId: '4bf92f3577b34da6a3ce929d0e0e4736',
  fieldErrors: [],
  retryAfterSeconds: null,
  extensions: {},
};

const ARTICLE = `<h4 id="refinamiento">Refinamiento</h4>
<p>Cada tier sube distinto. Mirá <a href="/informacion">la info del servidor</a> o
<a href="https://example.com" target="_blank" rel="noopener noreferrer">un sitio externo</a>.</p>
<ul><li>Curva de +0 a +15</li><li>Sin resets</li></ul>
<aside class="note"><p>Los valores son de ejemplo.</p></aside>
<table><thead><tr><th scope="col">Nivel</th><th scope="col">Éxito</th></tr></thead>
<tbody><tr><td>+9</td><td>50 %</td></tr></tbody></table>`;

/** Every primitive of the design system, in all its variants and states. */
@Component({
  selector: 'mu-primitives-section',
  imports: [
    Alert,
    AsyncView,
    Badge,
    Button,
    Card,
    Chip,
    Countdown,
    EmptyState,
    EmptyTemplate,
    ErrorState,
    Icon,
    Link,
    LoadingTemplate,
    Logo,
    Ornament,
    Panel,
    Picture,
    PreloadOnIntent,
    ReadyTemplate,
    RichText,
    RouterLink,
    SectionHeader,
    Skeleton,
    Stat,
    StatStrip,
    ZonedTime,
  ],
  templateUrl: './primitives-section.html',
  styleUrl: './primitives-section.css',
})
export class PrimitivesSection {
  protected readonly variants: readonly ButtonVariant[] = ['primary', 'glow', 'outline', 'quiet'];
  protected readonly sizes: readonly ButtonSize[] = ['sm', 'md', 'lg'];
  protected readonly icons = Object.keys(ICONS) as IconName[];
  protected readonly logos: readonly LogoVariant[] = ['full', 'horizontal', 'emblem', 'mono'];
  protected readonly badges: readonly BadgeTone[] = [
    'amethyst',
    'rose',
    'neutral',
    'success',
    'warning',
  ];
  protected readonly alerts: readonly AlertTone[] = ['info', 'success', 'warning', 'danger'];
  protected readonly statuses: readonly DemoStatus[] = [
    'loading',
    'ready',
    'refreshing',
    'empty',
    'error',
    'offline',
  ];
  protected readonly problem = PROBLEM;
  protected readonly article = ARTICLE;

  protected readonly clicks = signal(0);
  protected readonly intent = signal('');
  protected readonly filter = signal(true);

  private readonly left = signal(START_MS);
  protected readonly remaining = computed(() => toCountdownParts(this.left()));

  protected readonly status = signal<DemoStatus>('ready');
  protected readonly view = computed<ViewState<string>>(() => {
    const status = this.status();
    switch (status) {
      case 'ready':
      case 'refreshing':
        return {
          status: 'ready',
          value: $localize`Contenido listo.`,
          refreshing: status === 'refreshing',
        };
      case 'error':
        return { status, problem: PROBLEM };
      case 'loading':
      case 'empty':
      case 'offline':
        return { status };
    }
  });

  protected press(): void {
    this.clicks.update((count) => count + 1);
  }

  protected advance(): void {
    this.left.update((ms) => ms - SECOND_MS);
  }
}
