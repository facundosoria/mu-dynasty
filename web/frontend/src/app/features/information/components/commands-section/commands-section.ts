import { Component, input, output } from '@angular/core';
import type { ServerInfo } from '@data-access/models';
import { AsyncView, LoadingTemplate, ReadyTemplate, Table } from '@shared/ui';
import type { ViewState } from '@shared/util';
import { injectAtLeast } from '@widgets/content';
import { TableSkeleton } from '../table-skeleton/table-skeleton';

@Component({
  selector: 'mu-commands-section',
  imports: [AsyncView, LoadingTemplate, ReadyTemplate, Table, TableSkeleton],
  templateUrl: './commands-section.html',
  styleUrl: './commands-section.css',
})
export class CommandsSection {
  readonly state = input.required<ViewState<ServerInfo>>();
  readonly retry = output();

  /** A table needs room; narrower, the same commands are a list. */
  protected readonly asTable = injectAtLeast('md');
  protected readonly free = $localize`Gratis`;
}
