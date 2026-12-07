import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { toViewState } from '@core';
import { listFaqResource } from '@data-access/content';
import { getDownloadsResource } from '@data-access/downloads';
import type { ListFaqParams } from '@data-access/models';
import { SiteStore } from '@data-access/site';
import {
  AsyncView,
  Badge,
  Button,
  Icon,
  Link,
  LoadingTemplate,
  Panel,
  PreloadOnIntent,
  ReadyTemplate,
  SectionHeader,
  Skeleton,
} from '@shared/ui';
import { FaqList, FaqListSkeleton } from '@widgets/content';
import { DownloadCard } from './components/download-card/download-card';
import { DownloadsSkeleton } from './components/downloads-skeleton/downloads-skeleton';
import { MobileNotice } from './components/mobile-notice/mobile-notice';
import { RequirementsTable } from './components/requirements-table/requirements-table';
import { INSTALL_STEPS } from './install-steps';

const FAQ_PARAMS: ListFaqParams = { topic: 'descargas' };

@Component({
  selector: 'mu-downloads-page',
  imports: [
    AsyncView,
    Badge,
    Button,
    DownloadCard,
    DownloadsSkeleton,
    FaqList,
    FaqListSkeleton,
    Icon,
    Link,
    LoadingTemplate,
    MobileNotice,
    Panel,
    PreloadOnIntent,
    ReadyTemplate,
    RequirementsTable,
    RouterLink,
    SectionHeader,
    Skeleton,
  ],
  templateUrl: './downloads.page.html',
  styleUrl: './downloads.page.css',
  host: { class: 'mu-container mu-section mu-stack' },
})
export class DownloadsPage {
  private readonly site = inject(SiteStore);

  protected readonly steps = INSTALL_STEPS;
  protected readonly faqGroup = 'descargas-faq';
  protected readonly resource = getDownloadsResource();
  protected readonly state = toViewState(this.resource);
  protected readonly faqResource = listFaqResource(signal(FAQ_PARAMS).asReadonly());
  protected readonly faq = toViewState(this.faqResource, {
    isEmpty: ({ items }) => items.length === 0,
  });
  protected readonly discordUrl = computed(() => this.site.community()?.discordUrl ?? null);

  /** The launcher, only while the site offers it and there is a file to give. */
  protected readonly launcher = computed(() => {
    const state = this.state();
    if (state.status !== 'ready' || !this.site.features()?.launcher) return null;
    return state.value.launcher;
  });
}
