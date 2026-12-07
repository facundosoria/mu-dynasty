import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { ItemLink } from './item-link';

describe('ItemLink', () => {
  async function show() {
    await render('<a mu-item-link itemId="8-1">Dragon Armor</a>', {
      imports: [ItemLink],
      providers: [provideRouter([])],
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    return { link: screen.getByRole('link', { name: 'Dragon Armor' }), navigate };
  }

  it('leads to the card of the item by its id', async () => {
    const { link, navigate } = await show();

    expect(link.getAttribute('href')).toBe('/wiki/items/8-1');
    expect(fireEvent.click(link)).toBe(false);
    expect(navigate).toHaveBeenCalledWith('/wiki/items/8-1');
  });

  it.each([{ ctrlKey: true }, { metaKey: true }, { shiftKey: true }, { button: 1 }])(
    'leaves a click with %o to the browser',
    async (modifier) => {
      const { link, navigate } = await show();

      fireEvent.click(link, modifier);

      expect(navigate).not.toHaveBeenCalled();
    },
  );
});
