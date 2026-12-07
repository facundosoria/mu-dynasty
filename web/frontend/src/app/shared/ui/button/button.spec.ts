import { fireEvent, render, screen } from '@testing-library/angular';
import { Button } from './button';

describe('Button', () => {
  it('is a native button, primary and medium by default', async () => {
    const pressed = vi.fn();
    await render('<button mu-button type="button" (click)="pressed()">Guardar</button>', {
      imports: [Button],
      componentProperties: { pressed },
    });
    const button = screen.getByRole('button', { name: 'Guardar' });

    fireEvent.click(button);

    expect(pressed).toHaveBeenCalledTimes(1);
    expect(button.getAttribute('data-variant')).toBe('primary');
    expect(button.getAttribute('data-size')).toBe('md');
    expect(button.hasAttribute('aria-busy')).toBe(false);
    expect(button.querySelector('.surface')?.classList).toContain('mu-cut-slant');
  });

  it.each([
    ['glow', true],
    ['outline', false],
    ['quiet', false],
  ])('cuts the %s variant: %s', async (variant, cut) => {
    await render(`<a mu-button variant="${variant}" size="lg" block href="/x">Ir</a>`, {
      imports: [Button],
    });
    const link = screen.getByRole('link', { name: 'Ir' });

    expect(link.getAttribute('data-variant')).toBe(variant);
    expect(link.getAttribute('data-size')).toBe('lg');
    expect(link.classList).toContain('is-block');
    expect(link.querySelector('.surface')?.classList.contains('mu-cut-slant')).toBe(cut);
  });

  it('says it is busy and ignores clicks while loading', async () => {
    const pressed = vi.fn();
    const { rerender, fixture } = await render(
      '<button mu-button [loading]="loading" (click)="pressed()">Enviar</button>',
      { imports: [Button], componentProperties: { pressed, loading: true } },
    );
    const button = screen.getByRole('button', { name: 'Enviar' });

    const followed = fireEvent.click(button);

    expect(pressed).not.toHaveBeenCalled();
    expect(followed).toBe(false);
    expect(button.getAttribute('aria-busy')).toBe('true');
    expect(button.querySelector('.spinner')).not.toBeNull();

    await rerender({ componentProperties: { pressed, loading: false } });
    fixture.detectChanges();
    fireEvent.click(button);

    expect(pressed).toHaveBeenCalledTimes(1);
    expect(button.querySelector('.spinner')).toBeNull();
  });

  it('does nothing while it is aria-disabled', async () => {
    const pressed = vi.fn();
    await render('<a mu-button href="/x" aria-disabled="true" (click)="pressed()">Pronto</a>', {
      imports: [Button],
      componentProperties: { pressed },
    });

    const followed = fireEvent.click(screen.getByRole('link', { name: 'Pronto' }));

    expect(pressed).not.toHaveBeenCalled();
    expect(followed).toBe(false);
  });

  it('stops listening when it is destroyed', async () => {
    const { fixture } = await render('<button mu-button loading>Enviar</button>', {
      imports: [Button],
    });
    const button = screen.getByRole('button');

    fixture.destroy();

    expect(fireEvent.click(button)).toBe(true);
  });
});
