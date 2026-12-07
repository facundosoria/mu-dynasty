import { test } from './scenario';

/** Only the first three journeys also run on the phones; call it inside a describe. */
export function desktopBrowsersOnly(): void {
  test.beforeEach(() => {
    test.skip(test.info().project.name.startsWith('mobile-'), 'Not a journey of the phones');
  });
}
