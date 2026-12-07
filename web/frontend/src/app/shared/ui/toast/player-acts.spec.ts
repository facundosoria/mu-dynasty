import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { fetchOnFirstAct, whenPlayerActs } from './player-acts';

async function settled(promise: Promise<void>): Promise<boolean> {
  let done = false;
  void promise.then(() => (done = true));
  await Promise.resolve();
  return done;
}

describe('whenPlayerActs', () => {
  it.each(['pointerdown', 'keydown'])('waits for a %s', async (type) => {
    const page = TestBed.inject(DOCUMENT).implementation.createHTMLDocument();
    const acted = whenPlayerActs(page);
    expect(await settled(acted)).toBe(false);

    page.body.dispatchEvent(new Event(type, { bubbles: true }));

    expect(await settled(acted)).toBe(true);
  });

  it('stops listening after the first act', async () => {
    const page = TestBed.inject(DOCUMENT).implementation.createHTMLDocument();
    const remove = vi.spyOn(AbortController.prototype, 'abort');
    const acted = whenPlayerActs(page);

    page.body.dispatchEvent(new Event('keydown', { bubbles: true }));
    page.body.dispatchEvent(new Event('keydown', { bubbles: true }));
    await acted;

    expect(remove).toHaveBeenCalledTimes(1);
    remove.mockRestore();
  });
});

describe('fetchOnFirstAct', () => {
  const act = (fetch: () => Promise<unknown>): Document => {
    const page = TestBed.inject(DOCUMENT).implementation.createHTMLDocument();
    fetchOnFirstAct(page, fetch);
    return page;
  };

  it('fetches once the player acts, and not before', async () => {
    const fetch = vi.fn(() => Promise.resolve());
    const page = act(fetch);
    await Promise.resolve();
    expect(fetch).not.toHaveBeenCalled();

    page.body.dispatchEvent(new Event('pointerdown', { bubbles: true }));

    await vi.waitFor(() => {
      expect(fetch).toHaveBeenCalledTimes(1);
    });
  });

  // A rejection nobody handles fails the whole run.
  it('keeps to itself a fetch that is cancelled', async () => {
    const fetch = vi.fn(() => Promise.reject(new TypeError('Load request cancelled')));
    const page = act(fetch);

    page.body.dispatchEvent(new Event('keydown', { bubbles: true }));

    await vi.waitFor(() => {
      expect(fetch).toHaveBeenCalledTimes(1);
    });
    await new Promise((done) => setTimeout(done));
  });
});
