import { Component, computed, effect, inject, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { SeoService, pageTitle } from '@core';
import { LaunchStore } from '@data-access/launch';
import type { SiteSettings } from '@data-access/models';
import { SiteStore } from '@data-access/site';
import { AsyncView, EmptyTemplate, LoadingTemplate, ReadyTemplate } from '@shared/ui/async-view';
import { Badge } from '@shared/ui/badge';
import { Button } from '@shared/ui/button';
import { Panel } from '@shared/ui/panel';
import { Skeleton } from '@shared/ui/skeleton';
import type { ViewState } from '@shared/util';
import { RegisterForm } from './components/register-form/register-form';
import { RegisterSuccess } from './components/register-success/register-success';

export function registerDescription(): string {
  return $localize`Creá tu cuenta de MU Dynasty · Reforge en un minuto.`;
}

/** Shows the form, the welcome or «muy pronto». */
@Component({
  selector: 'mu-register-page',
  imports: [
    AsyncView,
    Badge,
    Button,
    EmptyTemplate,
    LoadingTemplate,
    Panel,
    ReadyTemplate,
    RegisterForm,
    RegisterSuccess,
    Skeleton,
  ],
  templateUrl: './register.page.html',
  styleUrl: './register.page.css',
  host: { class: 'mu-container mu-section' },
})
export class RegisterPage {
  protected readonly site = inject(SiteStore);
  protected readonly launch = inject(LaunchStore);

  /** The name of the account that was just created. */
  protected readonly createdName = signal<string | null>(null);
  /** The server refused: registration was turned off after the page loaded. */
  protected readonly refused = signal(false);

  /** «Closed» is the empty state of this view: there is nothing to fill in yet. */
  protected readonly state = computed<ViewState<SiteSettings>>(() => {
    const state = this.site.viewState();
    const closed =
      this.refused() || (state.status === 'ready' && !state.value.features.registration);
    return closed ? { status: 'empty' } : state;
  });

  protected readonly view = computed<'form' | 'success' | 'closed'>(() => {
    if (this.createdName() !== null) return 'success';
    return this.state().status === 'empty' ? 'closed' : 'form';
  });

  protected readonly preRegistration = computed(
    () => this.view() !== 'closed' && this.launch.phase() === 'pre-launch',
  );

  protected readonly heading = computed(() =>
    this.preRegistration() ? $localize`Pre-registro` : $localize`Crear cuenta`,
  );

  constructor() {
    const title = inject(Title);
    const seo = inject(SeoService);
    // The title of this page changes with the phase.
    effect(() => {
      title.setTitle(pageTitle(this.heading()));
      seo.set({ description: registerDescription() });
    });
  }
}
