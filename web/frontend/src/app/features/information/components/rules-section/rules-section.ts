import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { ContentPage } from '@data-access/models';
import { AsyncView, Link, LoadingTemplate, ReadyTemplate, RichText, Skeleton } from '@shared/ui';
import type { ViewState } from '@shared/util';
import { rulesExcerpt } from './rules-excerpt';

const POINTS = 8;

@Component({
  selector: 'mu-rules-section',
  imports: [AsyncView, Link, LoadingTemplate, ReadyTemplate, RichText, RouterLink, Skeleton],
  templateUrl: './rules-section.html',
})
export class RulesSection {
  readonly state = input.required<ViewState<ContentPage>>();
  readonly retry = output();

  protected readonly excerpt = computed(() => {
    const state = this.state();
    return state.status === 'ready' ? rulesExcerpt(state.value.bodyHtml, POINTS) : '';
  });
}
