import { Component, type ElementRef, inject, signal, viewChild } from '@angular/core';
import { CookieService, PageService } from '@core';
import { DEFAULT_SCENARIO, SCENARIO_COOKIE, SCENARIO_OPTIONS } from './scenarios';

/** Floating list of mock scenarios: choosing one stores its cookie and reloads. */
@Component({
  selector: 'mu-scenario-panel',
  templateUrl: './scenario-panel.html',
  styleUrl: './scenario-panel.css',
  host: { '(keydown.escape)': 'close()' },
})
export class ScenarioPanel {
  private readonly cookies = inject(CookieService);
  private readonly page = inject(PageService);
  private readonly toggle = viewChild.required<ElementRef<HTMLButtonElement>>('toggle');

  protected readonly scenarios = SCENARIO_OPTIONS;
  protected readonly open = signal(false);
  protected readonly active = signal<string>(DEFAULT_SCENARIO);

  protected switchPanel(): void {
    this.active.set(this.cookies.read(SCENARIO_COOKIE) ?? DEFAULT_SCENARIO);
    this.open.update((open) => !open);
  }

  protected close(): void {
    if (!this.open()) return;
    this.open.set(false);
    this.toggle().nativeElement.focus();
  }

  protected choose(name: string): void {
    this.cookies.write(SCENARIO_COOKIE, name);
    this.page.reload();
  }
}
