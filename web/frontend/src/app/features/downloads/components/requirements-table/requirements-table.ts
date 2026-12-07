import { Component, computed, input } from '@angular/core';
import type { Downloads, SystemSpec } from '@data-access/models';
import { Panel, SectionHeader, Table } from '@shared/ui';
import { injectAtLeast } from '@widgets/content';

const LABELS: Record<keyof SystemSpec, string> = {
  os: $localize`Sistema operativo`,
  cpu: $localize`Procesador`,
  ram: $localize`Memoria`,
  gpu: $localize`Placa de video`,
  storage: $localize`Espacio en disco`,
};

/** What the game needs: a table where there is room, a list on a phone. */
@Component({
  selector: 'mu-requirements-table',
  imports: [Panel, SectionHeader, Table],
  templateUrl: './requirements-table.html',
  styleUrl: './requirements-table.css',
})
export class RequirementsTable {
  readonly requirements = input.required<Downloads['requirements']>();

  protected readonly asTable = injectAtLeast('md');
  protected readonly rows = computed(() => {
    const { minimum, recommended } = this.requirements();
    return (Object.keys(LABELS) as (keyof SystemSpec)[]).map((key) => ({
      key,
      label: LABELS[key],
      minimum: minimum[key],
      recommended: recommended[key],
    }));
  });
}
