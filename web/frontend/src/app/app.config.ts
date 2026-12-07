import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeEsAr from '@angular/common/locales/es-AR';
import {
  type ApplicationConfig,
  ErrorHandler,
  Injector,
  LOCALE_ID,
  inject,
  provideBrowserGlobalErrorListeners,
  effect,
  provideAppInitializer,
} from '@angular/core';
import {
  provideClientHydration,
  withEventReplay,
  withHttpTransferCacheOptions,
  withI18nSupport,
} from '@angular/platform-browser';
import {
  TitleStrategy,
  provideRouter,
  withComponentInputBinding,
  withInMemoryScrolling,
  withPreloading,
  withViewTransitions,
} from '@angular/router';
import {
  ClipboardService,
  GlobalErrorHandler,
  ERROR_NOTIFIER,
  type ProblemMessage,
  HoverPreloadStrategy,
  MuTitleStrategy,
  PreferencesStore,
  SEARCH_LAUNCHER,
  apiBaseUrlInterceptor,
  isTransferable,
  problemInterceptor,
  retryInterceptor,
} from '@core';
import { MotionService } from '@shared/motion';
import { COPY_HANDLER } from '@shared/ui/copy-button/copy-button';
import { LINK_PRELOADER } from '@shared/ui/link';
import { ToastService } from '@shared/ui/toast/toast.service';
import { DEFAULT_LOCALE } from '@shared/util';
import { APP_ROUTES } from './app.routes';
import { openSearch, provideSearchShortcut } from './features/search';
import { skipSamePageTransition } from './view-transitions';

registerLocaleData(localeEsAr);

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    { provide: ErrorHandler, useClass: GlobalErrorHandler },
    {
      provide: ERROR_NOTIFIER,
      useFactory: () => {
        // Asked for late: the error handler is created before the application is.
        const injector = inject(Injector);
        return ({ title, action }: ProblemMessage) => {
          injector.get(ToastService).show(`${title}. ${action}`, 'danger');
        };
      },
    },
    {
      provide: COPY_HANDLER,
      useFactory: () => {
        const clipboard = inject(ClipboardService);
        return (text: string) => clipboard.copy(text);
      },
    },
    { provide: LOCALE_ID, useValue: DEFAULT_LOCALE },
    provideRouter(
      APP_ROUTES,
      withComponentInputBinding(),
      withViewTransitions({
        skipInitialTransition: true,
        onViewTransitionCreated: skipSamePageTransition,
      }),
      withInMemoryScrolling({ anchorScrolling: 'enabled', scrollPositionRestoration: 'enabled' }),
      withPreloading(HoverPreloadStrategy),
    ),
    { provide: TitleStrategy, useExisting: MuTitleStrategy },
    // `shared/ui` cannot see `core`: its links reach the strategy through this token.
    { provide: LINK_PRELOADER, useExisting: HoverPreloadStrategy },
    // `fetch` is the default backend since Angular 22.
    provideHttpClient(
      withInterceptors([apiBaseUrlInterceptor, retryInterceptor, problemInterceptor]),
    ),
    // Incremental hydration is on by default since Angular 22.
    provideClientHydration(
      // Without it, every template with `i18n` is thrown away and rendered again.
      withI18nSupport(),
      withEventReplay(),
      withHttpTransferCacheOptions({ filter: isTransferable }),
    ),
    {
      provide: SEARCH_LAUNCHER,
      useFactory: () => {
        const injector = inject(Injector);
        return {
          open: (initialQuery?: string) => {
            openSearch(injector, initialQuery);
          },
        };
      },
    },
    provideSearchShortcut(),
    // The stored "reduce animations" choice reaches the motion engine, at start and on change.
    provideAppInitializer(() => {
      const preferences = inject(PreferencesStore);
      const motion = inject(MotionService);
      effect(() => {
        motion.setUserPreference(preferences.reducedMotion() ? 'reduced' : null);
      });
    }),
  ],
};
