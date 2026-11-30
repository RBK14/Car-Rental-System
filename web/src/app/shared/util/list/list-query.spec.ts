import {
  enumFilter,
  flagFilter,
  idFilter,
  parseListQuery,
  textFilter,
  toListQueryParams,
  toPageParams,
  withFilters,
  type ListQueryConfig,
} from './list-query';

interface CarFilters {
  search: string | null;
  categoryId: number | null;
  status: 'Available' | 'Unavailable' | null;
}

const config: ListQueryConfig<CarFilters> = {
  filters: {
    search: textFilter('szukaj'),
    categoryId: idFilter('kategoria'),
    status: enumFilter('status', ['Available', 'Unavailable']),
  },
  sorts: ['registrationNumber', 'mileage'],
  defaultSort: { field: 'registrationNumber', direction: 'asc' },
};

describe('list query', () => {
  it('reads the page, order and filters from the query params', () => {
    const query = parseListQuery(
      { szukaj: ' WA 1 ', kategoria: '3', status: 'Unavailable', strona: '2', sort: '-mileage' },
      config,
    );

    expect(query).toEqual({
      page: 2,
      pageSize: 20,
      sort: { field: 'mileage', direction: 'desc' },
      filters: { search: 'WA 1', categoryId: 3, status: 'Unavailable' },
    });
  });

  it('drops unknown sort fields and invalid values', () => {
    const query = parseListQuery(
      { sort: 'password', kategoria: 'x', status: 'Gone', strona: '-1' },
      config,
    );

    expect(query.sort).toEqual({ field: 'registrationNumber', direction: 'asc' });
    expect(query.filters).toEqual({ search: null, categoryId: null, status: null });
    expect(query.page).toBe(1);
  });

  it('writes only what differs from the defaults', () => {
    const query = parseListQuery({ status: 'Available' }, config);

    expect(toListQueryParams(query, config)).toEqual({ status: 'Available' });
    expect(
      toListQueryParams(
        { ...query, page: 3, sort: { field: 'mileage', direction: 'asc' } },
        config,
      ),
    ).toEqual({
      status: 'Available',
      strona: '3',
      sort: 'mileage',
    });
  });

  it('goes back to the first page when a filter changes', () => {
    const query = { ...parseListQuery({}, config), page: 4 };

    expect(withFilters(query, { categoryId: 2 })).toMatchObject({
      page: 1,
      filters: { categoryId: 2, search: null },
    });
  });

  it('reads a switch as on only for "tak" and leaves it out of the URL when off', () => {
    const flag = flagFilter('zaleglosc');

    expect([flag.parse('tak'), flag.parse('true'), flag.parse(undefined)]).toEqual([
      true,
      false,
      false,
    ]);
    expect([flag.serialize(true), flag.serialize(false)]).toEqual(['tak', null]);
  });

  it('gives the paging and sorting of the API request', () => {
    expect(toPageParams(parseListQuery({ strona: '2' }, config))).toEqual({
      page: 2,
      pageSize: 20,
      sort: 'registrationNumber',
    });
  });
});
