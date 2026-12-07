import { PLATFORM_ID, signal } from '@angular/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { MotionService } from './motion.service';
import { ParallaxScene } from './parallax-scene.directive';

/** A scene of 200 × 100 px at (10, 20), with frames that run only when the test asks. */
async function scene({ ease = 0.5, fine = true, server = false } = {}) {
  const motion = { reduced: signal(false), finePointer: signal(fine) };
  const frames = new Map<number, FrameRequestCallback>();
  let next = 0;
  const page = globalThis.document.defaultView;
  if (!page) throw new Error('The page has no window');
  vi.spyOn(page, 'requestAnimationFrame').mockImplementation((callback) => {
    frames.set(++next, callback);
    return next;
  });
  vi.spyOn(page, 'cancelAnimationFrame').mockImplementation((id) => {
    frames.delete(id);
  });
  const rendered = await render(
    '<div data-testid="scene" muParallaxScene [muParallaxEase]="ease"></div>',
    {
      imports: [ParallaxScene],
      componentProperties: { ease },
      providers: [
        { provide: MotionService, useValue: motion },
        ...(server ? [{ provide: PLATFORM_ID, useValue: 'server' }] : []),
      ],
    },
  );
  await rendered.fixture.whenStable();
  const host = screen.getByTestId('scene');
  vi.spyOn(host, 'getBoundingClientRect').mockReturnValue(new DOMRect(10, 20, 200, 100));
  const frame = (): void => {
    const pending = [...frames.values()];
    frames.clear();
    for (const callback of pending) callback(0);
  };
  return {
    fixture: rendered.fixture,
    motion,
    frames,
    frame,
    move: (clientX: number, clientY: number, pointerType = 'mouse') =>
      fireEvent(host, new PointerEvent('pointermove', { clientX, clientY, pointerType })),
    leave: () => fireEvent(host, new PointerEvent('pointerleave')),
    position: () => ['--px', '--py'].map((name) => host.style.getPropertyValue(name)),
    settle: (): void => {
      for (let count = 0; frames.size > 0 && count < 1000; count++) frame();
    },
  };
}

describe('ParallaxScene', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('eases towards the pointer, one step per frame', async () => {
    const view = await scene();

    view.move(210, 20);
    view.frame();

    expect(view.position()).toEqual(['0.5000', '-0.5000']);
  });

  it('asks for a single frame however many times the pointer moves', async () => {
    const view = await scene();

    view.move(30, 30);
    view.move(60, 40);

    expect(view.frames.size).toBe(1);
  });

  it('arrives at the pointer and stops asking for frames', async () => {
    const view = await scene({ ease: 0.08 });

    view.move(160, 95);
    view.settle();

    expect(view.position()).toEqual(['0.5000', '0.5000']);
    expect(view.frames.size).toBe(0);
  });

  it('stays between -1 and 1', async () => {
    const view = await scene({ ease: 1 });

    view.move(900, -300);
    view.settle();

    expect(view.position()).toEqual(['1.0000', '-1.0000']);
  });

  it('goes back to the middle when the pointer leaves', async () => {
    const view = await scene();
    view.move(210, 120);
    view.settle();

    view.leave();
    view.settle();

    expect(view.position()).toEqual(['0.0000', '0.0000']);
  });

  it('still arrives with an ease of zero', async () => {
    const view = await scene({ ease: 0 });

    view.move(210, 120);
    view.frame();

    expect(view.position()).toEqual(['0.0100', '0.0100']);
  });

  it('ignores touches', async () => {
    const view = await scene();

    view.move(210, 120, 'touch');

    expect(view.frames.size).toBe(0);
  });

  it('does nothing without a fine pointer', async () => {
    const view = await scene({ fine: false });

    view.move(210, 120);

    expect(view.frames.size).toBe(0);
  });

  it('does nothing on the server', async () => {
    const view = await scene({ server: true });

    view.move(210, 120);

    expect(view.frames.size).toBe(0);
  });

  it('lets go and puts the layers back when motion becomes reduced', async () => {
    const view = await scene();
    view.move(210, 120);
    view.frame();

    view.motion.reduced.set(true);
    await view.fixture.whenStable();

    expect(view.position()).toEqual(['', '']);
    expect(view.frames.size).toBe(0);
    view.move(30, 30);
    expect(view.frames.size).toBe(0);
  });

  it('disconnects when it is destroyed', async () => {
    const view = await scene();
    view.move(210, 120);

    view.fixture.destroy();
    view.move(30, 30);

    expect(view.frames.size).toBe(0);
  });
});
