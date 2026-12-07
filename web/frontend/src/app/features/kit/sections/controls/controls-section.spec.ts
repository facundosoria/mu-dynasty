import type { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MuDialog, ToastService } from '@shared/ui';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import { Subject } from 'rxjs';
import { ControlsSection } from './controls-section';
import { FormDemo } from './form-demo';
import { demoScore } from './form-demo.model';
import { NavigationDemo } from './navigation-demo';
import { OverlayDemo } from './overlay-demo';
import { PartsDemo } from './parts-demo';
import { StatesDemo } from './states-demo';

const { document } = globalThis;

/** Renders one demo of the section: the whole of it is more than a test needs. */
async function setup(demo: Type<unknown>) {
  const closed = new Subject<string | undefined>();
  const open = vi.fn(() => ({ closed }));
  const view = await render(demo, { providers: [{ provide: MuDialog, useValue: { open } }] });
  await view.fixture.whenStable();
  const click = async (name: string) => {
    fireEvent.click(screen.getByRole('button', { name }));
    await view.fixture.whenStable();
  };
  return { ...view, click, open, closed };
}

async function setupForm() {
  const view = await setup(FormDemo);
  const form = within(screen.getByRole('form', { name: 'Formulario de ejemplo' }));
  const fill = async (values: { name: string; password: string }) => {
    fireEvent.input(form.getByRole('textbox', { name: 'Usuario' }), {
      target: { value: values.name },
    });
    fireEvent.input(form.getByLabelText(/^Contraseña/), { target: { value: values.password } });
    fireEvent.click(form.getByRole('checkbox'));
    fireEvent.input(form.getByRole('combobox', { name: /^Mundo/ }), {
      target: { value: 'noria' },
    });
    await view.fixture.whenStable();
  };
  return { ...view, form, fill };
}

describe('controls section', () => {
  it('puts every demo together, and leaves the toasts to the shell', async () => {
    const demos = [FormDemo, NavigationDemo, OverlayDemo, StatesDemo, PartsDemo];
    const { container } = await render(ControlsSection, {
      configureTestBed: (testBed) => {
        for (const demo of demos) testBed.overrideComponent(demo, { set: { template: '' } });
      },
    });

    for (const selector of [
      'mu-form-demo',
      'mu-navigation-demo',
      'mu-overlay-demo',
      'mu-states-demo',
      'mu-parts-demo',
    ]) {
      expect(container.querySelector(selector), selector).toBeTruthy();
    }
    expect(container.querySelector('mu-toast-outlet')).toBeNull();
  });

  it('validates a field when the player leaves it, not before', async () => {
    const { form, fixture } = await setupForm();
    const name = form.getByRole('textbox', { name: 'Usuario' });
    fireEvent.input(name, { target: { value: 'ab' } });
    await fixture.whenStable();
    expect(form.queryByText('Usá 4 caracteres o más.')).toBeNull();

    fireEvent.blur(name);
    await fixture.whenStable();

    const error = form.getByText('Usá 4 caracteres o más.');
    expect(name.getAttribute('aria-describedby')).toContain(error.id);
    expect(name.getAttribute('aria-invalid')).toBe('true');
  });

  it('shows every error on send and focuses the first field', async () => {
    const { form, click } = await setupForm();

    await click('Enviar');

    for (const text of [
      'Escribí un nombre de usuario.',
      'Escribí una contraseña.',
      'Tenés que aceptar las reglas.',
      'Elegí un mundo.',
    ]) {
      expect(form.getByText(text)).toBeTruthy();
    }
    expect(document.activeElement).toBe(form.getByRole('textbox', { name: 'Usuario' }));
  });

  it('keeps every value when the server rejects the name', async () => {
    const { form, click, fill } = await setupForm();
    await fill({ name: 'ocupado', password: 'Secreta123!' });

    await click('Enviar');

    expect(await form.findByText('Ese usuario ya existe. Elegí otro.')).toBeTruthy();
    expect(form.getByRole<HTMLInputElement>('textbox', { name: 'Usuario' }).value).toBe('ocupado');
    expect(form.getByLabelText<HTMLInputElement>(/^Contraseña/).value).toBe('Secreta123!');
    expect(form.getByRole<HTMLInputElement>('checkbox').checked).toBe(true);
    expect(form.queryByText('Formulario válido.')).toBeNull();
  });

  it('accepts a valid form', async () => {
    const { form, click, fill } = await setupForm();
    await fill({ name: 'kundun', password: 'secreta123' });

    await click('Enviar');

    expect(await form.findByText('Formulario válido.')).toBeTruthy();
  });

  it('opens the dialog and shows the answer', async () => {
    const { click, open, closed, fixture } = await setup(OverlayDemo);

    await click('Abrir diálogo');
    closed.next('ok');
    await fixture.whenStable();

    expect(open).toHaveBeenCalled();
    expect(screen.getByText('Aceptaste.')).toBeTruthy();
    closed.next(undefined);
    await fixture.whenStable();
    expect(screen.queryByText('Aceptaste.')).toBeNull();
  });

  it('shows a toast of each tone', async () => {
    const { click } = await setup(OverlayDemo);
    const toasts = TestBed.inject(ToastService);

    for (const [name, tone] of [
      ['Aviso informativo', 'info'],
      ['Aviso de éxito', 'success'],
      ['Aviso de error', 'danger'],
    ] as const) {
      await click(name);
      expect(toasts.current()?.tone).toBe(tone);
      toasts.dismiss();
    }
  });

  it('loads more results and pages', async () => {
    const { click, fixture } = await setup(NavigationDemo);

    fireEvent.click(screen.getByRole('button', { name: 'Cargar más' }));
    await fixture.whenStable();
    expect(screen.getByText('Se cargaron 10 más. Ya hay 20.')).toBeTruthy();

    await click('Página 8');
    expect(screen.getByRole('button', { name: 'Página 8' }).getAttribute('aria-current')).toBe(
      'page',
    );
  });

  it('searches and moves the slider', async () => {
    const { container, fixture } = await setup(StatesDemo);
    const inControl = (control: string) => {
      const group = container.querySelector<HTMLElement>(`[data-control="${control}"]`);
      if (!group) throw new Error(`no ${control}`);
      return within(group);
    };
    const search = inControl('search-input');
    const slider = inControl('slider');

    fireEvent.keyDown(search.getByRole('searchbox', { name: 'Buscar items' }), { key: 'Enter' });
    fireEvent.input(slider.getByRole('slider', { name: 'Nivel del item' }), {
      target: { value: '12' },
    });
    await fixture.whenStable();

    expect(slider.getByText('+12')).toBeTruthy();
    expect(search.getByText(/Última búsqueda:/).textContent).toContain('Dragon');
  });

  it('opens and closes each drawer', async () => {
    const { click, fixture } = await setup(OverlayDemo);

    for (const name of ['Abrir cajón', 'Abrir cajón a la izquierda']) {
      await click(name);
      const dialog = within(screen.getByRole('dialog'));
      fireEvent.click(dialog.getByRole('button', { name: 'Cerrar' }));
      await fixture.whenStable();
      expect(screen.queryByRole('dialog')).toBeNull();
    }
  });

  it.each([
    ['', 0],
    ['abcdefgh', 1],
    ['Abcdefg1!', 4],
  ])('scores the demo password %s with %i', (password, score) => {
    expect(demoScore(password)).toBe(score);
  });
});
