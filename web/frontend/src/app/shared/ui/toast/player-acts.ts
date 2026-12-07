const ACTS = ['pointerdown', 'keydown'] as const;

/**
 * Resolves with the first press of a pointer or a key: someone is using the page, not only
 * loading it. What the page may need later is fetched then, while the network is known to work.
 */
export function whenPlayerActs(document: Document): Promise<void> {
  return new Promise((resolve) => {
    const listening = new AbortController();
    const act = (): void => {
      listening.abort();
      resolve();
    };
    for (const type of ACTS) {
      document.addEventListener(type, act, {
        capture: true,
        passive: true,
        signal: listening.signal,
      });
    }
  });
}

/**
 * Fetches ahead, at the first act, a script that may be needed later. A fetch that fails is not
 * reported: that act may be the one that leaves for another document, which cancels it (WebKit
 * rejects it while the page still runs), and whoever needs the script asks for it again.
 */
export function fetchOnFirstAct(document: Document, fetch: () => Promise<unknown>): void {
  void whenPlayerActs(document)
    .then(fetch)
    .catch(() => undefined);
}
