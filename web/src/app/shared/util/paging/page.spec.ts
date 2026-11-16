import { pageCount } from './page';

describe('pageCount', () => {
  it('rounds partial pages up', () => {
    expect(pageCount({ pageSize: 20, totalCount: 41 })).toBe(3);
    expect(pageCount({ pageSize: 20, totalCount: 40 })).toBe(2);
  });

  it('counts an empty list as one page', () => {
    expect(pageCount({ pageSize: 20, totalCount: 0 })).toBe(1);
  });
});
