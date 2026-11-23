import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { provideI18nTesting } from '@testing/i18n';
import { Pagination, visiblePages } from './pagination';

describe('visiblePages', () => {
  it('shows every page of a short list', () => {
    expect(visiblePages(1, 4)).toEqual([1, 2, 3, 4]);
  });

  it('shows the ends and the neighbours of the current page, gaps as null', () => {
    expect(visiblePages(1, 16)).toEqual([1, 2, null, 16]);
    expect(visiblePages(8, 16)).toEqual([1, null, 7, 8, 9, null, 16]);
    expect(visiblePages(3, 16)).toEqual([1, 2, 3, 4, null, 16]);
  });
});

describe('Pagination', () => {
  async function setup(page: number) {
    const pageChange = vi.fn<(page: number) => void>();
    await render(Pagination, {
      inputs: { page, pageSize: 8, totalCount: 128 },
      on: { pageChange },
      providers: [provideI18nTesting()],
    });
    return pageChange;
  }

  it('summarises the shown range and marks the current page', async () => {
    await setup(2);

    expect(screen.getByText('Pokazano 9–16 z 128 wyników')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Strona 2 z 16' })).toHaveAttribute(
      'aria-current',
      'page',
    );
  });

  it('emits the chosen page and blocks going before the first page', async () => {
    const pageChange = await setup(1);

    expect(screen.getByRole('button', { name: 'Poprzednia strona' })).toBeDisabled();
    await userEvent.click(screen.getByRole('button', { name: 'Następna strona' }));
    await userEvent.click(screen.getByRole('button', { name: 'Strona 16 z 16' }));

    expect(pageChange.mock.calls).toEqual([[2], [16]]);
  });
});
