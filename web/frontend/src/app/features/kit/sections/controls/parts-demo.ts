import { Component } from '@angular/core';
import {
  BackToTop,
  type Breadcrumb,
  Breadcrumbs,
  CopyButton,
  Disclosure,
  Drawer,
  LoadMore,
  Pagination,
  Tab,
  Table,
  Tabs,
  Toc,
  type TocEntry,
} from '@shared/ui';
import { DialogSpecimen } from './dialog-specimen';
import { Specimen } from './specimen';
import { ToastSpecimen } from './toast-specimen';

/** Navigation, data and overlay controls held still in each state that applies to them. */
@Component({
  selector: 'mu-parts-demo',
  imports: [
    BackToTop,
    Breadcrumbs,
    CopyButton,
    DialogSpecimen,
    Disclosure,
    Drawer,
    LoadMore,
    Pagination,
    Specimen,
    Tab,
    Table,
    Tabs,
    ToastSpecimen,
    Toc,
  ],
  templateUrl: './parts-demo.html',
  styleUrl: './demo.css',
})
export class PartsDemo {
  protected readonly pointerStates = ['normal', 'hover', 'focus'] as const;
  protected readonly buttonDetail = $localize`botón`;
  protected readonly startDetail = $localize`a la izquierda`;
  protected readonly successDetail = $localize`éxito`;
  protected readonly address = 'mu.example.net';

  protected readonly entries: readonly TocEntry[] = [
    { id: 'indice-uno', label: $localize`Primera parte` },
    { id: 'indice-dos', label: $localize`Segunda parte` },
  ];

  protected readonly crumbs: readonly Breadcrumb[] = [
    { label: $localize`Portada`, href: '/' },
    { label: $localize`Armas`, href: null },
  ];

  protected readonly densities = [
    { state: 'normal', value: 'comfortable', label: $localize`Tabla cómoda` },
    { state: 'value', value: 'compact', label: $localize`Tabla compacta` },
    { state: 'hover', value: 'comfortable', label: $localize`Tabla con puntero` },
    { state: 'focus', value: 'comfortable', label: $localize`Tabla con foco` },
  ] as const;

  protected readonly rows = [
    { name: 'Kundun', level: 400, resets: 12 },
    { name: 'Erohim', level: 380, resets: 9 },
  ];
}
