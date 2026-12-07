import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { PreferencesStore } from '@core';
import { SiteStore } from '@data-access/site';
import { Link, PRELOAD_ON_CONTACT_ONLY, PreloadOnIntent } from '@shared/ui/link';
import { Logo } from '@shared/ui/logo';
import { Toggle } from '@shared/ui/toggle/toggle';

interface FooterLink {
  readonly href: string;
  readonly label: string;
  /** Where it leads: a page of the site, another site, or a file of this one. */
  readonly kind: 'page' | 'external' | 'file';
}

interface Column {
  readonly id: string;
  readonly title: string;
  readonly links: readonly FooterLink[];
}

const page = (href: string, label: string): FooterLink => ({ href, label, kind: 'page' });

/** The foot of every page: where to play, the community, the legal pages and the credits. */
@Component({
  selector: 'mu-footer',
  providers: [PRELOAD_ON_CONTACT_ONLY],
  imports: [Link, Logo, PreloadOnIntent, RouterLink, RouterLinkActive, Toggle],
  templateUrl: './footer.html',
  styleUrl: './footer.css',
})
export class Footer {
  protected readonly site = inject(SiteStore);
  protected readonly preferences = inject(PreferencesStore);

  protected readonly columns = computed<readonly Column[]>(() => {
    const community = this.site.community();
    // Until the settings of the site arrive, the column has the pages of the site alone.
    const invitations: readonly FooterLink[] = community
      ? [
          { href: community.discordUrl, label: 'Discord', kind: 'external' },
          {
            href: community.whatsappChannelUrl,
            label: $localize`Canal de WhatsApp`,
            kind: 'external',
          },
        ]
      : [];
    return [
      {
        id: 'pie-jugar',
        title: $localize`Jugar`,
        links: [
          page('/descargas', $localize`Descargas`),
          page('/registro', $localize`Crear cuenta`),
          page('/informacion', $localize`Información`),
          page('/ranking', $localize`Ranking`),
        ],
      },
      {
        id: 'pie-comunidad',
        title: $localize`Comunidad`,
        links: [...invitations, page('/noticias', $localize`Noticias`), page('/wiki', 'Wiki')],
      },
      {
        id: 'pie-legal',
        title: $localize`Legal`,
        links: [
          page('/legal/terminos', $localize`Términos`),
          page('/legal/privacidad', $localize`Privacidad`),
          page('/legal/reglas', $localize`Reglas`),
          { href: '/.well-known/security.txt', label: 'security.txt', kind: 'file' },
        ],
      },
    ];
  });
}
