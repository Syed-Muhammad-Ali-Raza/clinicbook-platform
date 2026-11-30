const utcDateFormatter = new Intl.DateTimeFormat('en-GB', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  timeZone: 'UTC'
});

const utcTimeFormatter = new Intl.DateTimeFormat('en-GB', {
  hour: '2-digit',
  minute: '2-digit',
  hour12: false,
  timeZone: 'UTC'
});

export function formatMoney(minorUnits: number, currencyCode: string): string {
  return new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency: currencyCode || 'USD'
  }).format(minorUnits / 100);
}

export function formatDateUtc(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }
  return utcDateFormatter.format(new Date(value));
}

export function formatDateTimeUtc(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }
  const date = new Date(value);
  return `${utcDateFormatter.format(date)} ${utcTimeFormatter.format(date)} UTC`;
}

export function formatTimeUtc(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }
  return `${utcTimeFormatter.format(new Date(value))} UTC`;
}

export function formatPercent(value: number): string {
  return `${value.toFixed(2)}%`;
}

export function todayIsoDate(): string {
  return new Date().toISOString().slice(0, 10);
}

export function addDaysIsoDate(date: string, days: number): string {
  const value = new Date(`${date}T00:00:00Z`);
  value.setUTCDate(value.getUTCDate() + days);
  return value.toISOString().slice(0, 10);
}
