import { Directive, TemplateRef, inject, input } from '@angular/core';
import type { Problem, ViewState } from '@shared/util';

export interface ReadyContext<T> {
  readonly $implicit: T;
}

export interface ErrorContext {
  readonly $implicit: Problem;
}

/** The content of a view with data. Bind it to the state to get `let-value` typed. */
@Directive({ selector: 'ng-template[muReady]' })
export class ReadyTemplate<T> {
  /** Only read by the type checker. */
  readonly muReady = input<ViewState<T> | ''>('');
  readonly template = inject<TemplateRef<ReadyContext<T>>>(TemplateRef);

  static ngTemplateContextGuard<T>(
    directive: ReadyTemplate<T>,
    context: unknown,
  ): context is ReadyContext<T> {
    return directive instanceof ReadyTemplate && context !== null;
  }
}

@Directive({ selector: 'ng-template[muLoading]' })
export class LoadingTemplate {
  readonly template = inject<TemplateRef<unknown>>(TemplateRef);
}

@Directive({ selector: 'ng-template[muEmpty]' })
export class EmptyTemplate {
  readonly template = inject<TemplateRef<unknown>>(TemplateRef);
}

@Directive({ selector: 'ng-template[muError]' })
export class ErrorTemplate {
  readonly template = inject<TemplateRef<ErrorContext>>(TemplateRef);

  static ngTemplateContextGuard(
    directive: ErrorTemplate,
    context: unknown,
  ): context is ErrorContext {
    return directive instanceof ErrorTemplate && context !== null;
  }
}

@Directive({ selector: 'ng-template[muOffline]' })
export class OfflineTemplate {
  readonly template = inject<TemplateRef<unknown>>(TemplateRef);
}
