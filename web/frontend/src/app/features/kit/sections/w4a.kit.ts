import { Component } from '@angular/core';
import type { Fact, ServerStatus } from '@data-access/models';
import { ServerFacts, ServerFactsSkeleton, ServerStatusPill } from '@widgets/server';

/** Example values: on the site they come from the API. */
const FACTS: readonly Fact[] = [
  { key: 'version', label: 'Versión', value: 'Season 6 Ep. 3' },
  { key: 'experience', label: 'Experiencia', value: '500%' },
  { key: 'master-experience', label: 'Exp. master', value: '20%' },
  { key: 'drop', label: 'Drop', value: '70%' },
  { key: 'max-level', label: 'Nivel máximo', value: '400' },
];

const ONLINE: ServerStatus = {
  state: 'online',
  playersOnline: 184,
  capacity: 1000,
  updatedAt: '2027-01-20T02:14:05Z',
};

/** The widgets of the server, in each of the states they can be in. */
@Component({
  selector: 'mu-server-section',
  imports: [ServerFacts, ServerFactsSkeleton, ServerStatusPill],
  template: `<h3 i18n>Datos clave</h3>
    <mu-server-facts [facts]="facts" />
    <mu-server-facts-skeleton />
    <h3 i18n>Estado del servidor</h3>
    <div class="mu-cluster">
      @for (status of statuses; track $index) {
        <mu-server-status-pill [status]="status" />
      }
    </div>`,
  host: { class: 'mu-stack' },
})
export class ServerSection {
  protected readonly facts = FACTS;
  protected readonly statuses: readonly (ServerStatus | null)[] = [
    ONLINE,
    { ...ONLINE, state: 'offline', playersOnline: 0 },
    { ...ONLINE, state: 'maintenance', playersOnline: 0 },
    null,
  ];
}
