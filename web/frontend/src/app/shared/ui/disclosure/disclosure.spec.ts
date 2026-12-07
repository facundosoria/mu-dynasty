import { fireEvent, render, screen } from '@testing-library/angular';
import { Disclosure } from './disclosure';

describe('Disclosure', () => {
  it('is a native details with its summary, closed by default', async () => {
    const { container } = await render(
      `<mu-disclosure summary="¿Es gratis?"><p>Sí</p></mu-disclosure>`,
      { imports: [Disclosure] },
    );
    const details = container.querySelector('details');

    expect(screen.getByText('¿Es gratis?').closest('summary')).toBeTruthy();
    expect(details?.open).toBe(false);
    expect(details?.hasAttribute('name')).toBe(false);
    expect(details?.textContent).toContain('Sí');
  });

  it('opens from outside and reports what the browser does', async () => {
    const changes: boolean[] = [];
    const { container, fixture } = await render(
      `<mu-disclosure summary="Uno" group="faq" [open]="true" (openChange)="changed($event)">
         Texto
       </mu-disclosure>`,
      {
        imports: [Disclosure],
        componentProperties: { changed: (value: boolean) => changes.push(value) },
      },
    );
    const details = container.querySelector('details');
    if (!details) throw new Error('no details');
    expect(details.open).toBe(true);
    expect(details.getAttribute('name')).toBe('faq');

    details.open = false;
    fireEvent(details, new Event('toggle'));
    await fixture.whenStable();

    expect(changes.at(-1)).toBe(false);
  });
});
