import { NgTemplateOutlet } from '@angular/common';
import {
  ApplicationRef,
  Component,
  type ElementRef,
  afterRenderEffect,
  computed,
  inject,
  signal,
  viewChildren,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { toViewState } from '@core';
import { getContentPageResource, listFaqResource } from '@data-access/content';
import { listEventsResource } from '@data-access/events';
import { LaunchStore } from '@data-access/launch';
import type { ContentPageSlug } from '@data-access/models';
import { getServerInfoResource } from '@data-access/server';
import { SiteStore } from '@data-access/site';
import { Button, Disclosure, Skeleton, Toc, type TocEntry } from '@shared/ui';
import { injectAtLeast } from '@widgets/content';
import { CommandsSection } from './components/commands-section/commands-section';
import { EventsSection } from './components/events-section/events-section';
import { FaqSection } from './components/faq-section/faq-section';
import { RatesSection } from './components/rates-section/rates-section';
import { RulesSection } from './components/rules-section/rules-section';
import { SystemSection } from './components/system-section/system-section';
import { VersionSection } from './components/version-section/version-section';
import { INFORMATION_SECTIONS } from './information-sections';

@Component({
  selector: 'mu-information-page',
  imports: [
    Button,
    CommandsSection,
    Disclosure,
    EventsSection,
    FaqSection,
    NgTemplateOutlet,
    RatesSection,
    RouterLink,
    RulesSection,
    Skeleton,
    SystemSection,
    Toc,
    VersionSection,
  ],
  templateUrl: './information.page.html',
  styleUrl: './information.page.css',
  host: { class: 'mu-container mu-section mu-stack' },
})
export class InformationPage {
  protected readonly sections = INFORMATION_SECTIONS;
  protected readonly toc: readonly TocEntry[] = INFORMATION_SECTIONS.map(({ id, title }) => ({
    id,
    label: title,
  }));
  protected readonly wide = injectAtLeast('lg');
  protected readonly fragment = toSignal(inject(ActivatedRoute).fragment, { initialValue: null });

  protected readonly launch = inject(LaunchStore);
  private readonly site = inject(SiteStore);
  protected readonly discordUrl = computed(() => this.site.community()?.discordUrl ?? null);

  // The resources live here, so changing the layout does not ask for them again.
  protected readonly infoResource = getServerInfoResource();
  protected readonly eventsResource = listEventsResource();
  protected readonly systemResource = getContentPageResource(page('sistema'));
  protected readonly rulesResource = getContentPageResource(page('reglas'));
  protected readonly faqResource = listFaqResource();

  protected readonly info = toViewState(this.infoResource);
  protected readonly events = toViewState(this.eventsResource, {
    isEmpty: ({ events }) => events.length === 0,
  });
  protected readonly system = toViewState(this.systemResource);
  protected readonly rules = toViewState(this.rulesResource);
  protected readonly faq = toViewState(this.faqResource, {
    isEmpty: ({ items }) => items.length === 0,
  });

  private readonly anchors = viewChildren<ElementRef<HTMLElement>>('anchor');
  private reached: string | null = null;

  constructor() {
    const app = inject(ApplicationRef);
    // The browser jumps to an anchor before what is above it has its final height, and
    // before the narrow layout replaces the one the server drew: jump once more then.
    afterRenderEffect(() => {
      const fragment = this.fragment();
      const states = [this.info(), this.events(), this.system(), this.rules(), this.faq()];
      this.wide();
      const target = this.anchors().find((anchor) => anchor.nativeElement.id === fragment);
      if (!target || states.some((state) => state.status === 'loading')) return;
      const key = `${String(fragment)}:${String(this.wide())}`;
      if (this.reached === key) return;
      this.reached = key;
      // The layout the server drew stays in the document until the application is stable.
      void app.whenStable().then(() => {
        target.nativeElement.scrollIntoView();
      });
    });
  }
}

function page(slug: ContentPageSlug) {
  return signal(slug).asReadonly();
}
