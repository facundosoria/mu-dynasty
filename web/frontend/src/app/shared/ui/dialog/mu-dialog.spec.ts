import { Platform } from '@angular/cdk/platform';
import { Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { fireEvent, render, screen, waitFor } from '@testing-library/angular';
import { makeInert } from './inert-background';
import { ModalState } from './modal-state';
import { DIALOG_DATA, DialogRef, MuDialog } from './mu-dialog';

const { document } = globalThis;

@Component({
  template: `<p>{{ data }}</p>
    <button type="button" (click)="ref.close('ok')" i18n>Aceptar</button>
    <button type="button" i18n>Otro</button>`,
})
class Sample {
  readonly ref = inject<DialogRef<string>>(DialogRef);
  readonly data = inject<string | null>(DIALOG_DATA);
}

async function setup() {
  const view = await render(`<button type="button">Abrir</button>`);
  const trigger = screen.getByRole('button', { name: 'Abrir' });
  trigger.focus();
  const dialogs = TestBed.inject(MuDialog);
  const open = async (config = { label: 'Confirmar', data: '¿Seguro?' }) => {
    const ref = dialogs.open<Sample, string>(Sample, config);
    await view.fixture.whenStable();
    return ref;
  };
  return { ...view, trigger, dialogs, open };
}

describe('MuDialog', () => {
  // jsdom has no layout, so the CDK would find nothing visible to focus.
  beforeEach(() => {
    const boxes = [new DOMRect(0, 0, 1, 1)] as unknown as DOMRectList;
    vi.spyOn(HTMLElement.prototype, 'getClientRects').mockReturnValue(boxes);
  });
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('is a named modal dialog with the data of its caller', async () => {
    const { open } = await setup();

    await open();

    const dialog = screen.getByRole('dialog', { name: 'Confirmar' });
    expect(dialog.getAttribute('aria-modal')).toBe('true');
    expect(dialog.textContent).toContain('¿Seguro?');
  });

  it('focuses its first button on iOS too', async () => {
    TestBed.overrideProvider(Platform, {
      useValue: { isBrowser: true, WEBKIT: true, IOS: true },
    });
    const { open } = await setup();

    await open();

    await waitFor(() => {
      expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Aceptar' }));
    });
  });

  it('takes the focus, traps it and gives it back', async () => {
    const { open, trigger } = await setup();
    const ref = await open();
    const accept = screen.getByRole('button', { name: 'Aceptar' });
    await waitFor(() => {
      expect(document.activeElement).toBe(accept);
    });

    const anchors = document.querySelectorAll<HTMLElement>('.cdk-focus-trap-anchor');
    anchors[anchors.length - 1]?.focus();
    expect(document.activeElement).toBe(accept);
    anchors[0]?.focus();
    expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Otro' }));

    ref.close();
    expect(document.activeElement).toBe(trigger);
  });

  it('leaves the page inert until it closes, and returns the result', async () => {
    const { open, trigger } = await setup();
    const results: (string | undefined)[] = [];
    const ref = await open();
    ref.closed.subscribe((result) => results.push(result));
    const page = trigger.closest('body > *');
    expect(page?.hasAttribute('inert')).toBe(true);
    expect(TestBed.inject(ModalState).isOpen()).toBe(true);

    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }));

    expect(results).toEqual(['ok']);
    expect(screen.queryByRole('dialog')).toBeNull();
    expect(page?.hasAttribute('inert')).toBe(false);
    expect(TestBed.inject(ModalState).isOpen()).toBe(false);
  });

  it('stays inert while another dialog is still open', async () => {
    const { open, trigger } = await setup();
    const first = await open();
    const second = await open();

    second.close();
    expect(trigger.closest('body > *')?.hasAttribute('inert')).toBe(true);

    first.close();
    expect(trigger.closest('body > *')?.hasAttribute('inert')).toBe(false);
  });

  it('closes with Escape and with the backdrop', async () => {
    const { open } = await setup();
    await open();

    fireEvent.keyDown(screen.getByRole('dialog'), { key: 'Escape', keyCode: 27 });
    expect(screen.queryByRole('dialog')).toBeNull();

    await open();
    const backdrop = document.querySelector('.mu-backdrop');
    if (!backdrop) throw new Error('no backdrop');
    fireEvent.click(backdrop);
    expect(screen.queryByRole('dialog')).toBeNull();
  });

  it('opens without a configuration', async () => {
    const { dialogs, fixture } = await setup();

    const ref = dialogs.open(Sample);
    await fixture.whenStable();

    expect(screen.getByRole('dialog')).toBeTruthy();
    ref.close();
  });
});

describe('makeInert', () => {
  it('spares what must stay usable and what was inert already', () => {
    const root = document.createElement('div');
    root.insertAdjacentHTML(
      'beforeend',
      `
      <main id="a"></main>
      <div id="b" inert></div>
      <div id="app"><header id="c"></header><div id="toasts" data-mu-above-modal></div></div>
      <div id="live" class="cdk-live-announcer-element"></div>
      <div id="overlays" class="cdk-overlay-container"></div>`,
    );
    const inert = () => [...root.querySelectorAll('[inert]')].map((element) => element.id);

    const release = makeInert(root);
    expect(inert()).toEqual(['a', 'b', 'c']);

    release();
    expect(inert()).toEqual(['b']);
  });
});
