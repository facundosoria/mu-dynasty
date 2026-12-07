import { fireEvent, render, screen } from '@testing-library/angular';
import { Field } from '../field/field';
import { PasswordInput } from './password-input';

async function setup(disabled = false) {
  const values: string[] = [];
  let touches = 0;
  const view = await render(
    `<mu-field label="Contraseña">
       <mu-password-input
         autocomplete="new-password"
         [disabled]="disabled"
         (valueChange)="changed($event)"
         (touch)="touched()"
       />
     </mu-field>
     <button type="button">Afuera</button>`,
    {
      imports: [Field, PasswordInput],
      componentProperties: {
        disabled,
        changed: (value: string) => values.push(value),
        touched: () => touches++,
      },
    },
  );
  return {
    ...view,
    values,
    touches: () => touches,
    box: screen.getByLabelText<HTMLInputElement>('Contraseña'),
    toggle: screen.getByRole<HTMLButtonElement>('button', { name: 'Mostrar contraseña' }),
  };
}

describe('PasswordInput', () => {
  it('is a password box named by its field, with its autocomplete', async () => {
    const { box, values } = await setup();

    expect(box.type).toBe('password');
    expect(box.getAttribute('autocomplete')).toBe('new-password');
    fireEvent.input(box, { target: { value: 'secreta' } });
    expect(values).toEqual(['secreta']);
  });

  it('shows and hides the password with a pressed button', async () => {
    const { box, toggle, fixture } = await setup();
    expect(toggle.getAttribute('aria-pressed')).toBe('false');

    fireEvent.click(toggle);
    await fixture.whenStable();
    expect(box.type).toBe('text');
    expect(toggle.getAttribute('aria-pressed')).toBe('true');

    fireEvent.click(toggle);
    await fixture.whenStable();
    expect(box.type).toBe('password');
  });

  it('counts as touched only when the focus leaves the whole control', async () => {
    const { box, toggle, touches } = await setup();

    fireEvent.focusOut(box, { relatedTarget: toggle });
    expect(touches()).toBe(0);

    fireEvent.focusOut(toggle, { relatedTarget: screen.getByRole('button', { name: 'Afuera' }) });
    expect(touches()).toBe(1);
  });

  it('can be focused from the form and disabled', async () => {
    const { box, toggle, fixture } = await setup(true);

    expect(box.disabled).toBe(true);
    expect(toggle.disabled).toBe(true);
    const control = fixture.debugElement.query((node) => node.name === 'mu-password-input')
      .componentInstance as PasswordInput;
    const focus = vi.spyOn(box, 'focus');
    control.focus();
    expect(focus).toHaveBeenCalled();
  });
});
