import { HOME_BLOCKS } from './home-blocks';

describe('HOME_BLOCKS', () => {
  it('shows the news and the questions before the opening', () => {
    expect(HOME_BLOCKS['pre-launch']).toEqual(['news', 'faq']);
  });

  it('shows the news, the ranking and the next event once the server is live', () => {
    expect(HOME_BLOCKS.live).toEqual(['news', 'ranking', 'next-event']);
  });
});
