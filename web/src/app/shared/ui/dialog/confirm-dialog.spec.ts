import { InteractivityChecker } from '@angular/cdk/a11y';
import { Dialog } from '@angular/cdk/dialog';
import { TestBed } from '@angular/core/testing';
import { fireEvent, screen, waitFor } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { provideI18nTesting } from '@testing/i18n';
import { ConfirmDialog } from './confirm-dialog';

describe('ConfirmDialog', () => {
  afterEach(() => TestBed.inject(Dialog).closeAll());

  function open() {
    TestBed.configureTestingModule({
      providers: [
        provideI18nTesting(),
        // jsdom has no layout, so the CDK would treat every element as hidden and never move the focus.
        {
          provide: InteractivityChecker,
          useValue: {
            isFocusable: () => true,
            isTabbable: () => true,
            isVisible: () => true,
            isDisabled: () => false,
          },
        },
      ],
    });
    return TestBed.inject(ConfirmDialog).open({
      title: 'Anulować rezerwację?',
      message: 'Tej operacji nie można cofnąć.',
      confirmLabel: 'Anuluj rezerwację',
      tone: 'danger',
    });
  }

  it('is a labelled alert dialog with the focus on the confirm button', async () => {
    const result = open();

    const dialog = await screen.findByRole('alertdialog', { name: 'Anulować rezerwację?' });
    expect(dialog).toHaveAccessibleDescription('Tej operacji nie można cofnąć.');
    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Anuluj rezerwację' })).toHaveFocus(),
    );

    await userEvent.click(screen.getByRole('button', { name: 'Anuluj rezerwację' }));
    await expect(result).resolves.toBe(true);
  });

  it('resolves to false on Escape', async () => {
    const result = open();
    await screen.findByRole('alertdialog');
    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Anuluj rezerwację' })).toHaveFocus(),
    );

    // The CDK reads keyCode, which user-event does not set.
    fireEvent.keyDown(document.activeElement!, { key: 'Escape', code: 'Escape', keyCode: 27 });

    await expect(result).resolves.toBe(false);
  });

  it('resolves to false on the cancel button', async () => {
    const result = open();
    await screen.findByRole('alertdialog');

    await userEvent.click(screen.getByRole('button', { name: 'Anuluj' }));

    await expect(result).resolves.toBe(false);
  });
});
