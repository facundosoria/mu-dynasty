import { Component, PLATFORM_ID, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ViewportService } from '@core';
import { injectAtLeast } from './at-least';

const seen: boolean[] = [];

@Component({ template: '{{ log() }}' })
class Host {
  private readonly wide = injectAtLeast('lg');

  protected log(): string {
    seen.push(this.wide());
    return '';
  }
}

/** What a narrow window is told, render after render. */
async function answers({ server = false }): Promise<readonly boolean[]> {
  seen.length = 0;
  TestBed.configureTestingModule({
    providers: [
      { provide: ViewportService, useValue: { atLeast: () => signal(false) } },
      ...(server ? [{ provide: PLATFORM_ID, useValue: 'server' }] : []),
    ],
  });
  await TestBed.createComponent(Host).whenStable();
  return seen;
}

describe('injectAtLeast', () => {
  it('answers as the server did on the first render, then as the window is', async () => {
    const told = await answers({});

    expect(told[0]).toBe(true);
    expect(told.at(-1)).toBe(false);
  });

  it('answers true on the server', async () => {
    expect(await answers({ server: true })).not.toContain(false);
  });
});
