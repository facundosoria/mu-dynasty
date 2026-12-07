import { inject, provideAppInitializer } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { fireEvent, render, screen } from '@testing-library/angular';
import { ModalState } from '../dialog/modal-state';
import { REGION_SETTLE_MS, ToastOutlet } from './toast-outlet';
import { ToastService, type ToastTone } from './toast.service';

async function setup(template = '<mu-toast-outlet />') {
  const view = await render(template, { imports: [ToastOutlet] });
  const toasts = TestBed.inject(ToastService);
  const show = async (message: string, tone?: ToastTone) => {
    toasts.show(message, tone);
    await view.fixture.whenStable();
  };
  return { ...view, toasts, show };
}

describe('ToastOutlet', () => {
  it('is a polite live region that exists before any toast', async () => {
    const { container } = await setup();

    const region = container.querySelector('[aria-live="polite"]');
    expect(region?.getAttribute('role')).toBe('status');
    expect(region?.textContent.trim()).toBe('');
  });

  it('lets its region settle before a toast that was waiting for it', async () => {
    const { container, fixture } = await render('<mu-toast-outlet />', {
      imports: [ToastOutlet],
      // Shown before the outlet exists, as the toast that fetches it is.
      providers: [
        provideAppInitializer(() => {
          inject(ToastService).show('Guardado');
        }),
      ],
    });
    const region = container.querySelector('[aria-live="polite"]');
    expect(region?.textContent.trim()).toBe('');

    await vi.waitFor(
      async () => {
        await fixture.whenStable();
        expect(region?.textContent).toContain('Guardado');
      },
      { timeout: REGION_SETTLE_MS * 20 },
    );
  });

  it.each(['info', 'success', 'danger'] as const)('shows a %s toast', async (tone) => {
    const { show, container } = await setup();

    await show('Guardado', tone);

    expect(screen.getByText('Guardado')).toBeTruthy();
    expect(container.querySelector('.toast')?.getAttribute('data-tone')).toBe(tone);
  });

  it('closes with its button', async () => {
    const { show, fixture } = await setup();
    await show('Guardado');

    fireEvent.click(screen.getByRole('button', { name: 'Cerrar aviso' }));
    await fixture.whenStable();

    expect(screen.queryByText('Guardado')).toBeNull();
  });

  it('holds the toast under the pointer or with the focus', async () => {
    const { show, toasts, container } = await setup();
    const hold = vi.spyOn(toasts, 'hold');
    const release = vi.spyOn(toasts, 'release');
    await show('Guardado');
    const toast = container.querySelector('.toast');
    if (!toast) throw new Error('no toast');
    const close = screen.getByRole('button', { name: 'Cerrar aviso' });

    fireEvent.mouseEnter(toast);
    fireEvent.mouseLeave(toast);
    fireEvent.focusIn(close);
    fireEvent.focusOut(toast, { relatedTarget: close });
    expect(release).toHaveBeenCalledTimes(1);
    fireEvent.focusOut(toast, { relatedTarget: null });

    expect(hold.mock.calls).toEqual([['pointer'], ['focus']]);
    expect(release.mock.calls).toEqual([['pointer'], ['focus']]);
  });

  it('shows each toast once even with two outlets', async () => {
    const { show } = await setup('<mu-toast-outlet /><mu-toast-outlet />');

    await show('Guardado');

    expect(screen.getAllByText('Guardado')).toHaveLength(1);
  });

  it('stays in place as a specimen of the design kit', async () => {
    const { show, container } = await setup('<mu-toast-outlet data-force-preview />');

    await show('Guardado');

    const region = container.querySelector('.toasts');
    expect(region?.hasAttribute('popover')).toBe(false);
    expect(region?.hasAttribute('data-mu-above-modal')).toBe(false);
    expect(screen.getByText('Guardado')).toBeTruthy();
  });

  it('raises itself above an open modal', async () => {
    let shown = false;
    const showPopover = vi.fn(() => (shown = true));
    const hidePopover = vi.fn(() => (shown = false));
    const matches = Reflect.get(Element.prototype, 'matches') as (
      this: Element,
      selector: string,
    ) => boolean;
    Object.assign(HTMLElement.prototype, { showPopover, hidePopover });
    vi.spyOn(HTMLElement.prototype, 'matches').mockImplementation(function (
      this: HTMLElement,
      selector: string,
    ) {
      return selector === ':popover-open' ? shown : matches.call(this, selector);
    });

    try {
      const { show, toasts, fixture } = await setup();
      expect(showPopover).toHaveBeenCalledTimes(1);

      await show('Uno');
      expect(hidePopover).not.toHaveBeenCalled();

      TestBed.inject(ModalState).enter();
      toasts.dismiss();
      await show('Dos');
      await fixture.whenStable();

      expect(hidePopover).toHaveBeenCalled();
      expect(shown).toBe(true);
    } finally {
      vi.restoreAllMocks();
      Reflect.deleteProperty(HTMLElement.prototype, 'showPopover');
      Reflect.deleteProperty(HTMLElement.prototype, 'hidePopover');
    }
  });
});
