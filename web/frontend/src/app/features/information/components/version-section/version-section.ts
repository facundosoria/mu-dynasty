import { Component, input, output } from '@angular/core';
import type { ServerInfo } from '@data-access/models';
import { AsyncView, LoadingTemplate, ReadyTemplate } from '@shared/ui';
import type { ViewState } from '@shared/util';
import { TableSkeleton } from '../table-skeleton/table-skeleton';

@Component({
  selector: 'mu-version-section',
  imports: [AsyncView, LoadingTemplate, ReadyTemplate, TableSkeleton],
  templateUrl: './version-section.html',
  styleUrl: './version-section.css',
})
export class VersionSection {
  readonly state = input.required<ViewState<ServerInfo>>();
  readonly retry = output();
}
