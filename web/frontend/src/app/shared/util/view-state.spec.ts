import { isReady, type ViewState } from './view-state';

describe('view state predicates', () => {
  const ready: ViewState<number> = { status: 'ready', value: 1, refreshing: false };
  const loading: ViewState<number> = { status: 'loading' };

  it('recognises a ready state', () => {
    expect([isReady(ready), isReady(loading)]).toEqual([true, false]);
  });
});
