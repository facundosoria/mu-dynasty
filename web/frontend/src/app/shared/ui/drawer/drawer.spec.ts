import { fireEvent, render, screen, waitFor } from '@testing-library/angular';
import { Drawer } from './drawer';

const { document } = globalThis;

async function setup(side: 'start' | 'end' = 'end') {
  const changes: boolean[] = [];
  const view = await render(
    `<button type="button" (click)="open = true">Menú</button>
     <mu-drawer label="Navegación" [side]="side" [(open)]="open" (openChange)="changed($event)">
       <a href="#a">Inicio</a>
     </mu-drawer>`,
    {
      imports: [Drawer],
      componentProperties: {
        open: false,
        side,
        changed: (value: boolean) => changes.push(value),
      },
    },
  );
  const trigger = screen.getByRole('button', { name: 'Menú' });
  const open = async () => {
    trigger.focus();
    fireEvent.click(trigger);
    view.fixture.detectChanges();
    await view.fixture.whenStable();
  };
  return { ...view, changes, trigger, open };
}

describe('Drawer', () => {
  // jsdom has no layout, so the CDK would find nothing visible to focus.
  beforeEach(() => {
    const boxes = [new DOMRect(0, 0, 1, 1)] as unknown as DOMRectList;
    vi.spyOn(HTMLElement.prototype, 'getClientRects').mockReturnValue(boxes);
  });
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('renders its content only while open, as a named modal dialog', async () => {
    const { open } = await setup();
    expect(screen.queryByRole('link', { name: 'Inicio' })).toBeNull();

    await open();

    const dialog = screen.getByRole('dialog', { name: 'Navegación' });
    expect(dialog.getAttribute('aria-modal')).toBe('true');
    expect(dialog.textContent).toContain('Inicio');
  });

  it.each(['start', 'end'] as const)('sits on the %s side', async (side) => {
    const { open } = await setup(side);

    await open();

    expect(document.querySelector('.mu-drawer')?.classList).toContain(`mu-drawer-${side}`);
  });

  it('traps the focus and returns it to the trigger on Escape', async () => {
    const { open, trigger, changes } = await setup();
    await open();
    const close = screen.getByRole('button', { name: 'Cerrar' });
    await waitFor(() => {
      expect(document.activeElement).toBe(close);
    });
    const anchors = document.querySelectorAll<HTMLElement>('.cdk-focus-trap-anchor');
    anchors[anchors.length - 1]?.focus();
    expect(document.activeElement).toBe(close);

    fireEvent.keyDown(screen.getByRole('dialog'), { key: 'Escape', keyCode: 27 });

    expect(screen.queryByRole('dialog')).toBeNull();
    expect(document.activeElement).toBe(trigger);
    expect(changes).toEqual([false]);
  });

  it('closes with its button and opens again with the same content', async () => {
    const { open, fixture, changes } = await setup();
    await open();

    fireEvent.click(screen.getByRole('button', { name: 'Cerrar' }));
    await fixture.whenStable();
    expect(screen.queryByRole('dialog')).toBeNull();
    expect(changes).toEqual([false]);

    await open();
    expect(screen.getByRole('dialog').textContent).toContain('Inicio');
  });

  it('can be drawn in place, open and without being modal, for the design kit', async () => {
    const { container } = await render(
      `<mu-drawer data-force-preview label="Muestra"><a href="#a">Inicio</a></mu-drawer>`,
      { imports: [Drawer] },
    );

    expect(screen.queryByRole('dialog')).toBeNull();
    expect(screen.getByRole('link', { name: 'Inicio' })).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Cerrar' })).toBeTruthy();
    expect(container.querySelector('.mu-specimen')?.classList).toContain('mu-drawer-end');
    expect(document.querySelector('[inert]')).toBeNull();
  });

  it('closes when told from outside and when it is destroyed', async () => {
    const view = await render(Drawer, { inputs: { label: 'Filtros', open: true } });
    await view.fixture.whenStable();
    expect(screen.getByRole('dialog')).toBeTruthy();

    view.fixture.componentRef.setInput('open', false);
    await view.fixture.whenStable();
    expect(screen.queryByRole('dialog')).toBeNull();

    view.fixture.componentRef.setInput('open', true);
    await view.fixture.whenStable();
    view.fixture.destroy();
    expect(screen.queryByRole('dialog')).toBeNull();
  });
});
