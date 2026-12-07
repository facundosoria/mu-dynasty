import { isPlatformServer } from '@angular/common';
import { PLATFORM_ID, inject } from '@angular/core';

/** Whether the application is rendering on the server. Call it in an injection context. */
export function injectIsServer(): boolean {
  return isPlatformServer(inject(PLATFORM_ID));
}
