import { fireEvent, render, screen } from '@testing-library/angular';
import { Field } from '../field/field';
import { Select } from './select';

describe('Select', () => {
  it('stays a native select with the name and state of its field', async () => {
    await render(
      `<mu-field label="Mundo" error="Elegí uno">
         <select muSelect>
           <option value="">Sin elegir</option>
           <option value="noria">Noria</option>
         </select>
       </mu-field>`,
      { imports: [Field, Select] },
    );
    const control = screen.getByRole<HTMLSelectElement>('combobox', { name: 'Mundo' });

    expect(control.getAttribute('aria-invalid')).toBe('true');
    expect(control.classList).toContain('mu-control');
    fireEvent.change(control, { target: { value: 'noria' } });
    expect(control.value).toBe('noria');
  });
});
