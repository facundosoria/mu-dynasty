import { TestBed } from '@angular/core/testing';
import { Meta } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { SignInPage } from './sign-in.page';

const show = () => render(SignInPage, { providers: [provideRouter([])] });
const robots = (): string | undefined => TestBed.inject(Meta).getTag('name="robots"')?.content;

describe('SignInPage', () => {
  it('says it is coming soon and shows the two ways on, with nothing to fill in', async () => {
    const { container } = await show();

    expect(screen.getByRole('heading', { level: 1, name: 'Acceder' })).toBeTruthy();
    expect(screen.getByText('Muy pronto')).toBeTruthy();
    const links = screen.getAllByRole('link');
    expect(links.map((link) => [link.textContent.trim(), link.getAttribute('href')])).toEqual([
      ['Descargar cliente', '/descargas'],
      ['Crear cuenta', '/registro'],
    ]);
    expect(container.querySelector('input, form')).toBeNull();
  });

  it('asks not to be indexed, only while it is shown', async () => {
    const { fixture } = await show();
    expect(robots()).toBe('noindex');

    fixture.destroy();

    expect(robots()).toBeUndefined();
  });
});
