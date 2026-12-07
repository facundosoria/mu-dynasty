import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { PreferencesStore } from '@core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { MotionSection } from './motion-section';

describe('MotionSection', () => {
  afterEach(() => {
    globalThis.localStorage.clear();
    Reflect.deleteProperty(globalThis.document, 'getAnimations');
  });

  it('stores the choice of reducing the animations', async () => {
    await render(MotionSection);
    const preferences = TestBed.inject(PreferencesStore);
    const choice = screen.getByRole('checkbox', { name: 'Reducir animaciones' });

    fireEvent.click(choice);
    expect(preferences.reducedMotion()).toBe(true);

    fireEvent.click(choice);
    expect(preferences.reducedMotion()).toBe(false);
  });

  it('takes the entrance samples away and puts them back', async () => {
    const { fixture } = await render(MotionSection);

    fireEvent.click(screen.getByRole('button', { name: 'Quitar los elementos' }));
    await fixture.whenStable();
    await vi.waitFor(() => {
      expect(screen.queryByText('mu-enter-rise')).toBeNull();
    });

    fireEvent.click(screen.getByRole('button', { name: 'Poner los elementos' }));
    await fixture.whenStable();
    expect(screen.getByText('mu-enter-rise')).toBeTruthy();
  });

  it('changes a sample inside a transition', async () => {
    const { fixture } = await render(MotionSection);

    fireEvent.click(screen.getByRole('button', { name: 'Cambiar con transición' }));
    await fixture.whenStable();

    expect(screen.getByText('Segundo estado')).toBeTruthy();
  });

  it('navigates inside the application to show the page transition', async () => {
    await render(MotionSection);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    const followed = fireEvent.click(
      screen.getByRole('link', { name: 'Ir al ranking con transición de página' }),
    );

    expect(followed).toBe(false);
    expect(navigate).toHaveBeenCalledWith('/ranking');
  });

  it('counts the animations in progress after rendering and again only on request', async () => {
    const animation = (playState: string, motion: string | null = null) => ({
      playState,
      effect: { target: { getAttribute: () => motion } },
    });
    const animations = [animation('running'), animation('paused'), animation('running', 'state')];
    Object.defineProperty(globalThis.document, 'getAnimations', {
      configurable: true,
      value: () => animations,
    });
    const { fixture } = await render(MotionSection);
    await fixture.whenStable();
    const output = () => TestBed.inject(DOCUMENT).querySelector('output')?.textContent;
    expect(output()).toBe('1');

    animations.push(animation('running'));
    await fixture.whenStable();
    expect(output()).toBe('1');

    fireEvent.click(screen.getByRole('button', { name: 'Volver a contar' }));
    await fixture.whenStable();
    expect(output()).toBe('2');
  });
});
