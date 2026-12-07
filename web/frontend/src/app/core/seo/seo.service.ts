import { DestroyRef, Injectable, Injector, RESPONSE_INIT, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Meta, Title } from '@angular/platform-browser';
import { NavigationStart, Router } from '@angular/router';
import { filter, take } from 'rxjs';
import { APP_ENV } from '../config/app-env';
import { HeadService } from '../platform/head.service';

export interface SeoMeta {
  readonly description: string;
  /** Path or address of the image shown when the page is shared. */
  readonly image?: string;
  readonly canonical?: string;
  /** Structured data (schema.org). */
  readonly jsonLd?: object;
}

@Injectable({ providedIn: 'root' })
export class SeoService {
  private readonly meta = inject(Meta);
  private readonly title = inject(Title);
  private readonly head = inject(HeadService);
  private readonly env = inject(APP_ENV);
  private readonly response = inject(RESPONSE_INIT, { optional: true });
  // The router asks for the title strategy, which needs this service: it is looked up later.
  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);

  /** Describes the current page, replacing everything the previous one set. */
  set({ description, image, canonical, jsonLd }: SeoMeta): void {
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: this.title.getTitle() });
    this.meta.updateTag({ property: 'og:description', content: description });
    if (image === undefined) this.meta.removeTag('property="og:image"');
    else this.meta.updateTag({ property: 'og:image', content: this.absolute(image) });
    this.head.setLink('canonical', canonical === undefined ? null : this.absolute(canonical));
    this.head.setJsonLd(jsonLd ?? null);
  }

  /** The page does not exist: it answers 404 and asks not to be indexed. */
  setNotFound(): void {
    if (this.response) this.response.status = 404;
    this.meta.updateTag({ name: 'robots', content: 'noindex' });
    // The mark belongs to this page only.
    this.injector
      .get(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationStart),
        take(1),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        this.meta.removeTag('name="robots"');
      });
  }

  private absolute(address: string): string {
    return new URL(address, this.env.siteOrigin).href;
  }
}
