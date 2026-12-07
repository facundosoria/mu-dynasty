/** What the production build gets instead of the development tools: nothing. */
import type { HttpInterceptorFn } from '@angular/common/http';
import type { Type } from '@angular/core';

export const DEV_PANEL: Type<unknown> | null = null;

export const DEV_SERVER_INTERCEPTORS: readonly HttpInterceptorFn[] = [];
