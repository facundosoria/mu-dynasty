import { Component, signal } from '@angular/core';
import {
  type Breadcrumb,
  Breadcrumbs,
  Disclosure,
  LoadMore,
  Pagination,
  Tab,
  Tabs,
  Toc,
  type TocEntry,
} from '@shared/ui';

const PAGE_SIZE = 10;
const TOTAL = 30;

@Component({
  selector: 'mu-navigation-demo',
  imports: [Breadcrumbs, Disclosure, LoadMore, Pagination, Tab, Tabs, Toc],
  templateUrl: './navigation-demo.html',
  styleUrl: './demo.css',
})
export class NavigationDemo {
  protected readonly tab = signal('level');
  protected readonly page = signal(7);
  protected readonly count = signal(PAGE_SIZE);
  protected readonly total = TOTAL;

  protected readonly crumbs: readonly Breadcrumb[] = [
    { label: $localize`Inicio`, href: '/' },
    { label: $localize`Wiki`, href: '/wiki' },
    { label: $localize`Sets`, href: null },
    { label: $localize`Dragon`, href: null },
  ];

  protected readonly entries: readonly TocEntry[] = [
    { id: 'controles-formulario', label: $localize`Formulario` },
    { id: 'controles-navegacion', label: $localize`Navegación` },
    { id: 'controles-avisos', label: $localize`Superposiciones` },
    { id: 'controles-entradas', label: $localize`Entradas` },
    { id: 'controles-tabla', label: $localize`Tabla` },
  ];

  protected loadMore(): void {
    this.count.update((count) => Math.min(TOTAL, count + PAGE_SIZE));
  }
}
