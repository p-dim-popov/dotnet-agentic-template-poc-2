// The app has one language, so the formats are fixed and tests can rely on them.
const locale = 'en-GB';

const dateTime = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' });

export function formatMoney(amount: number, currency: string): string {
  return new Intl.NumberFormat(locale, { style: 'currency', currency }).format(amount);
}

export function formatDateTime(value: string | Date): string {
  return dateTime.format(new Date(value));
}
