import { Component, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { fireEvent, render, screen } from '@testing-library/angular';
import { Checkbox } from './checkbox';

@Component({
  imports: [Checkbox, FormField],
  template: `<mu-checkbox [formField]="demo.terms"><span i18n>Acepto</span></mu-checkbox>`,
})
class FormHost {
  readonly model = signal({ terms: false });
  readonly demo = form(this.model, (path) => {
    required(path.terms);
  });
}

describe('Checkbox', () => {
  it('is a native checkbox named by its content', async () => {
    const changes: boolean[] = [];
    await render(`<mu-checkbox (checkedChange)="changed($event)">Acepto</mu-checkbox>`, {
      imports: [Checkbox],
      componentProperties: { changed: (value: boolean) => changes.push(value) },
    });
    const box = screen.getByRole<HTMLInputElement>('checkbox', { name: 'Acepto' });

    fireEvent.click(box);

    expect(box.checked).toBe(true);
    expect(changes).toEqual([true]);
  });

  it('shows its invalid and disabled states', async () => {
    const { fixture } = await render(
      `<mu-checkbox [invalid]="true" [disabled]="true">Acepto</mu-checkbox>`,
      { imports: [Checkbox] },
    );
    const box = screen.getByRole<HTMLInputElement>('checkbox');
    const host = fixture.nativeElement as HTMLElement;

    expect(box.disabled).toBe(true);
    expect(box.getAttribute('aria-invalid')).toBe('true');
    expect(host.querySelector('mu-checkbox')?.className).toContain('is-invalid');
    expect(host.querySelector('mu-checkbox')?.className).toContain('is-disabled');
  });

  it('works with a signal form: invalid once left, focusable from the form', async () => {
    const { fixture } = await render(FormHost);
    const box = screen.getByRole<HTMLInputElement>('checkbox');
    expect(box.hasAttribute('aria-invalid')).toBe(false);

    fireEvent.blur(box);
    await fixture.whenStable();
    expect(box.getAttribute('aria-invalid')).toBe('true');

    fireEvent.click(box);
    await fixture.whenStable();
    expect(fixture.componentInstance.model().terms).toBe(true);
    expect(box.hasAttribute('aria-invalid')).toBe(false);

    const focus = vi.spyOn(box, 'focus');
    fixture.componentInstance.demo.terms().focusBoundControl();
    expect(focus).toHaveBeenCalled();
  });
});
