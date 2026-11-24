import { TestBed } from '@angular/core/testing';
import { provideI18nTesting } from '@testing/i18n';
import { ClientErrorCodes } from '../http/api-error';
import { ErrorMessages } from './error-messages';

describe('ErrorMessages', () => {
  let messages: ErrorMessages;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideI18nTesting()] });
    messages = TestBed.inject(ErrorMessages);
  });

  it('returns the text of a known code from the translation file', () => {
    expect(messages.message('Identity.EmailTaken')).toBe(
      'Konto z tym adresem e-mail już istnieje.',
    );
  });

  it('returns the generic text for unknown or missing codes', () => {
    const generic = messages.message(ClientErrorCodes.unexpected);

    expect(generic).toBe('Wystąpił nieoczekiwany błąd. Spróbuj ponownie później.');
    expect(messages.message('Fleet.SomethingNew')).toBe(generic);
    expect(messages.message(null)).toBe(generic);
    expect(messages.message(undefined)).toBe(generic);
  });
});
