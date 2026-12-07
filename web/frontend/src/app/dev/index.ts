/**
 * The development tools. The production build replaces this file with
 * `index.production.ts`, so nothing else in this folder is even read there.
 */
import type { HttpInterceptorFn } from '@angular/common/http';
import type { Type } from '@angular/core';
import { mockScenarioInterceptor } from './mock-scenario.interceptor';
import { DevTools } from './dev-tools';

/** Shown next to the application, where the build has it. */
export const DEV_PANEL: Type<unknown> | null = DevTools;

export const DEV_SERVER_INTERCEPTORS: readonly HttpInterceptorFn[] = [mockScenarioInterceptor];
