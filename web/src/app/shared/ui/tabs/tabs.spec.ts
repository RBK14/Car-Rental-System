import { signal } from '@angular/core';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { Tab, Tabs } from './tabs';

describe('Tabs', () => {
  async function setup() {
    const value = signal<string | null>('active');
    await render(
      `<app-tabs label="Grupy rezerwacji" [(value)]="value">
        <app-tab value="active" label="Aktywne" [count]="3" />
        <app-tab value="history" label="Historia" />
        <app-tab value="cancelled" label="Anulowane" />
      </app-tabs>`,
      { imports: [Tab, Tabs], componentProperties: { value } },
    );
    return value;
  }

  it('renders a tab list with the selected tab as the only focus stop', async () => {
    await setup();

    expect(screen.getByRole('tablist', { name: 'Grupy rezerwacji' })).toBeInTheDocument();
    const tabs = screen.getAllByRole('tab');
    expect(tabs).toHaveLength(3);
    expect(tabs[0]).toHaveAttribute('aria-selected', 'true');
    expect(tabs[0]).toHaveAttribute('tabindex', '0');
    expect(tabs[1]).toHaveAttribute('tabindex', '-1');
  });

  it('moves and selects with the arrow keys, Home and End', async () => {
    const value = await setup();
    screen.getByRole('tab', { name: /Aktywne/ }).focus();

    await userEvent.keyboard('{ArrowRight}');
    expect(value()).toBe('history');
    expect(screen.getByRole('tab', { name: 'Historia' })).toHaveFocus();

    await userEvent.keyboard('{End}');
    expect(value()).toBe('cancelled');

    await userEvent.keyboard('{ArrowRight}');
    expect(value()).toBe('active');

    await userEvent.keyboard('{ArrowLeft}{Home}');
    expect(value()).toBe('active');
  });

  it('selects a tab on click', async () => {
    const value = await setup();

    await userEvent.click(screen.getByRole('tab', { name: 'Anulowane' }));

    expect(value()).toBe('cancelled');
  });
});
