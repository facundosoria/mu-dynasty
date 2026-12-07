import { whatsappShareUrl } from './share-links';

describe('whatsappShareUrl', () => {
  it('encodes the text into the share link', () => {
    expect(whatsappShareUrl('Sumate & jugá: https://x.example/?a=1')).toBe(
      'https://wa.me/?text=Sumate%20%26%20jug%C3%A1%3A%20https%3A%2F%2Fx.example%2F%3Fa%3D1',
    );
  });
});
