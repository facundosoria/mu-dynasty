import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { claimEntrance, entrancePlayed } from './home-entrance.state';

const claim = (): boolean => TestBed.runInInjectionContext(claimEntrance);

describe('entrance of the hero', () => {
  beforeEach(() => {
    entrancePlayed.set(false);
  });

  it('is made the first time and not once it has been seen', async () => {
    expect(claim()).toBe(true);
    TestBed.tick();
    await TestBed.inject(ApplicationRef).whenStable();

    expect(entrancePlayed()).toBe(true);
    expect(claim()).toBe(false);
  });
});
