import { Component, input, output } from '@angular/core';
import type { ServerInfo } from '@data-access/models';
import { AsyncView, LoadingTemplate, ReadyTemplate, Table } from '@shared/ui';
import type { ViewState } from '@shared/util';
import { TableSkeleton } from '../table-skeleton/table-skeleton';

@Component({
  selector: 'mu-rates-section',
  imports: [AsyncView, LoadingTemplate, ReadyTemplate, Table, TableSkeleton],
  templateUrl: './rates-section.html',
  styleUrl: './rates-section.css',
})
export class RatesSection {
  readonly state = input.required<ViewState<ServerInfo>>();
  readonly retry = output();
}
