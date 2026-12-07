import { expectNoA11yViolations } from '../fixtures/axe';
import { test } from '../fixtures/scenario';

test('the application root has no accessibility violations @w1', async ({ page }) => {
  // At rest: a section that is half revealed would be judged for its contrast.
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/');

  await expectNoA11yViolations(page);
});
