import { Component, input, output } from '@angular/core';
import type { ContentPage } from '@data-access/models';
import { AsyncView, LoadingTemplate, ReadyTemplate, RichText, Skeleton } from '@shared/ui';
import type { ViewState } from '@shared/util';

/** What this server does its own way, written in `content/paginas/sistema.md`. */
@Component({
  selector: 'mu-system-section',
  imports: [AsyncView, LoadingTemplate, ReadyTemplate, RichText, Skeleton],
  templateUrl: './system-section.html',
})
export class SystemSection {
  readonly state = input.required<ViewState<ContentPage>>();
  readonly retry = output();
}
