import { FocusTrapFactory, InteractivityChecker } from '@angular/cdk/a11y';
import { Injectable, type Provider } from '@angular/core';

const PRESSABLE = 'button, input, a[href]';

/**
 * On iOS the CDK counts only text fields and selects as tabbable. A modal would then leave
 * its first button without the focus, and Shift+Tab would stay on the panel itself.
 */
@Injectable()
class ModalInteractivityChecker extends InteractivityChecker {
  override isTabbable(element: HTMLElement): boolean {
    return super.isTabbable(element) || (element.matches(PRESSABLE) && element.tabIndex >= 0);
  }
}

/** What the focus trap of a modal is built with. */
export const MODAL_FOCUS_PROVIDERS: Provider[] = [
  { provide: InteractivityChecker, useClass: ModalInteractivityChecker },
  FocusTrapFactory,
];
