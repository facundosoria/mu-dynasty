import { Component, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { fireEvent, render, screen } from '@testing-library/angular';
import { Field } from '../field/field';
import { Input } from './input';

@Component({
  imports: [Input, FormField],
  template: `<input muInput aria-label="Nombre" i18n-aria-label [formField]="demo.name" />`,
})
class FormHost {
  readonly model = signal({ name: '' });
  readonly demo = form(this.model, (path) => {
    required(path.name);
  });
}

describe('Input', () => {
  it('keeps the own id and description, and the label of the field follows', async () => {
    await render(
      `<mu-field label="Usuario" hint="Pista">
         <input muInput id="login" aria-describedby="help" />
       </mu-field>`,
      { imports: [Field, Input] },
    );
    const control = screen.getByRole('textbox', { name: 'Usuario' });

    expect(control.id).toBe('login');
    expect(control.getAttribute('aria-describedby')).toMatch(/^help mu-field-\S+-hint$/);
  });

  it('works without a field, also on a text area', async () => {
    await render(`<textarea muInput aria-label="Consulta" [invalid]="true"></textarea>`, {
      imports: [Input],
    });
    const control = screen.getByRole('textbox', { name: 'Consulta' });

    expect(control.classList).toContain('mu-control');
    expect(control.getAttribute('aria-invalid')).toBe('true');
    expect(control.hasAttribute('id')).toBe(false);
  });

  it('shows the state of a signal form only after the field is left', async () => {
    const { fixture } = await render(FormHost);
    const control = screen.getByRole('textbox', { name: 'Nombre' });
    expect(control.hasAttribute('aria-invalid')).toBe(false);

    fireEvent.blur(control);
    await fixture.whenStable();

    expect(control.getAttribute('aria-invalid')).toBe('true');

    fireEvent.input(control, { target: { value: 'Kundun' } });
    await fixture.whenStable();

    expect(fixture.componentInstance.model().name).toBe('Kundun');
    expect(control.hasAttribute('aria-invalid')).toBe(false);
  });
});
