import type { HttpResourceRef } from '@angular/common/http';
import { PLATFORM_ID, TransferState, makeStateKey, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Clock } from '../platform/clock';
import { keepServerValue } from './keep-server-value';
import { pollWhileVisible } from './poll-while-visible';

const resourceWith = (value: string | undefined) =>
  ({
    value: () => value,
    hasValue: () => value !== undefined,
  }) as unknown as HttpResourceRef<string | undefined>;

const KEY = makeStateKey<string | null>('key');

describe('keepServerValue', () => {
  it.each([
    ['the answer', 'answer', '{"key":"answer"}'],
    ['nothing when there is none', undefined, '{"key":null}'],
  ])('serializes on the server %s', (_case, value, state) => {
    TestBed.configureTestingModule({ providers: [{ provide: PLATFORM_ID, useValue: 'server' }] });
    const create = vi.fn(() => resourceWith(value));

    TestBed.runInInjectionContext(() => keepServerValue('key', create));

    expect(create).toHaveBeenCalledWith(undefined);
    expect(TestBed.inject(TransferState).toJson()).toBe(state);
  });

  it('starts the browser resource with what the server rendered', () => {
    TestBed.inject(TransferState).set(KEY, 'rendered');
    const create = vi.fn(() => resourceWith(undefined));

    TestBed.runInInjectionContext(() => keepServerValue('key', create));

    expect(create).toHaveBeenCalledWith('rendered');
  });
});

describe('pollWhileVisible', () => {
  it('reloads once per interval of the clock', () => {
    const now = signal(0);
    TestBed.configureTestingModule({ providers: [{ provide: Clock, useValue: { now } }] });
    const reload = vi.fn(() => true);
    TestBed.runInInjectionContext(() => {
      pollWhileVisible({ reload, isLoading: signal(false) }, 30_000);
    });
    const advanceTo = (time: number): void => {
      now.set(time);
      TestBed.tick();
    };

    advanceTo(29_000);
    expect(reload).toHaveBeenCalledTimes(0);
    advanceTo(30_000);
    advanceTo(31_000);
    expect(reload).toHaveBeenCalledTimes(1);
    // The clock rested while the tab was hidden: one reload, not one per missed interval.
    advanceTo(600_000);
    expect(reload).toHaveBeenCalledTimes(2);
  });
});
