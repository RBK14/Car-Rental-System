/**
 * The address to come back to after signing in or saving the account, when it is safe: a path of this application
 * (`/samochody/3?od=…`), never another site (`//evil.example`, `https://…`), which would make an open redirect.
 */
export function safeReturnUrl(value: string | null | undefined): string | null {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) {
    return null;
  }
  return value;
}
