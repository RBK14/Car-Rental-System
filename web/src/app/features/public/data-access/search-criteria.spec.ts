import { parseSearchCriteria, toQueryParams, toSearchRequest } from './search-criteria';

describe('search criteria', () => {
  it('reads the period, filters, order and page from the URL', () => {
    const criteria = parseSearchCriteria({
      od: '2026-11-20T10:00',
      do: '2026-11-23T10:00',
      kategoria: '2',
      marka: '1',
      skrzynia: 'Automatic',
      naped: 'Awd',
      paliwo: 'Hybrid',
      miejsca: '5',
      cenaMax: '300',
      sort: '-price',
      strona: '3',
    });

    expect(criteria).toEqual({
      pickup: { date: '2026-11-20', time: '10:00' },
      return: { date: '2026-11-23', time: '10:00' },
      categoryId: 2,
      makeId: 1,
      transmission: 'Automatic',
      drivetrain: 'Awd',
      fuelType: 'Hybrid',
      seats: 5,
      priceMin: null,
      priceMax: 300,
      sort: '-price',
      page: 3,
    });
  });

  it('ignores invalid values of a hand-edited address', () => {
    const criteria = parseSearchCriteria({
      od: 'jutro',
      kategoria: '-1',
      skrzynia: 'Turbo',
      miejsca: 'dużo',
      sort: 'random',
      strona: '0',
    });

    expect(criteria).toMatchObject({
      pickup: null,
      categoryId: null,
      transmission: null,
      seats: null,
      sort: 'price',
      page: 1,
    });
  });

  it('writes a short address: no defaults, no empty filters', () => {
    const params = toQueryParams({
      ...parseSearchCriteria({ od: '2026-11-20T10:00', do: '2026-11-23T10:00' }),
      fuelType: 'Diesel',
    });

    expect(params).toEqual({ od: '2026-11-20T10:00', do: '2026-11-23T10:00', paliwo: 'Diesel' });
  });

  it('sends no request without a period, and business-time moments with one', () => {
    expect(toSearchRequest(parseSearchCriteria({ kategoria: '2' }))).toBeUndefined();

    const request = toSearchRequest(
      parseSearchCriteria({ od: '2026-11-20T10:00', do: '2026-11-23T10:00', kategoria: '2' }),
    );
    expect(request).toMatchObject({
      from: '2026-11-20T10:00:00+01:00',
      to: '2026-11-23T10:00:00+01:00',
      categoryId: 2,
      page: 1,
      sort: 'price',
    });
    expect(request).not.toHaveProperty('makeId', expect.anything());
  });
});
