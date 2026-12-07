import { fireEvent, render, screen } from '@testing-library/angular';
import { Input } from '../input/input';
import { Field } from './field';
import { leftElement } from './focus';

const { document } = globalThis;

const TEMPLATE = `<mu-field label="Usuario" [hint]="hint" [error]="error" [required]="required">
  <input muInput />
</mu-field>`;

async function setup(properties: { hint?: string; error?: string; required?: boolean } = {}) {
  return render(TEMPLATE, {
    imports: [Field, Input],
    componentProperties: { hint: null, error: null, required: false, ...properties },
  });
}

describe('Field', () => {
  it('links the label to the projected control', async () => {
    await setup();
    const control = screen.getByRole('textbox', { name: 'Usuario' });

    expect(control.id).toMatch(/^mu-field-/);
    expect(screen.getByText('Usuario').getAttribute('for')).toBe(control.id);
    expect(control.hasAttribute('aria-describedby')).toBe(false);
    expect(control.hasAttribute('aria-invalid')).toBe(false);
    expect(control.hasAttribute('aria-required')).toBe(false);
  });

  it('describes the control with the hint', async () => {
    await setup({ hint: 'Cuatro letras' });

    const hint = screen.getByText('Cuatro letras');
    expect(screen.getByRole('textbox').getAttribute('aria-describedby')).toBe(hint.id);
  });

  it('marks the control invalid and describes it with hint and error', async () => {
    const { rerender } = await setup({ hint: 'Cuatro letras', error: 'Es muy corto' });
    const control = screen.getByRole('textbox');
    const ids = control.getAttribute('aria-describedby')?.split(' ') ?? [];

    expect(ids.map((id) => document.getElementById(id)?.textContent.trim())).toEqual([
      'Cuatro letras',
      'Es muy corto',
    ]);
    expect(control.getAttribute('aria-invalid')).toBe('true');
    expect(screen.getByRole('alert').textContent).toContain('Es muy corto');

    await rerender({ componentProperties: { hint: null, error: null, required: false } });

    expect(control.hasAttribute('aria-invalid')).toBe(false);
    expect(control.hasAttribute('aria-describedby')).toBe(false);
  });

  it('tells that the control is required, without changing its name', async () => {
    await setup({ required: true });

    const control = screen.getByRole('textbox', { name: 'Usuario' });
    expect(control.getAttribute('aria-required')).toBe('true');
  });

  it('knows whether the focus left an element or moved inside it', () => {
    const box = document.createElement('div');
    const inner = box.appendChild(document.createElement('button'));
    const outside = document.createElement('button');
    const left: boolean[] = [];
    box.addEventListener('focusout', (event) => left.push(leftElement(event)));

    for (const relatedTarget of [inner, outside, null]) {
      fireEvent.focusOut(box, { relatedTarget });
    }

    expect(left).toEqual([false, true, true]);
  });
});
