const officeClock = new Intl.DateTimeFormat('en-CA', {
  timeZone: 'Africa/Cairo',
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
  hourCycle: 'h23',
});

export function officeNow(): string {
  const parts = Object.fromEntries(officeClock.formatToParts().map(({ type, value }) => [type, value]));
  return `${parts['year']}-${parts['month']}-${parts['day']}T${parts['hour']}:${parts['minute']}:${parts['second']}`;
}

export function bookingTimeError(date: string, start: string, end: string, now: string): string {
  if (!start || !end) return 'Enter a start and end time.';
  if (end <= start) return 'End time must be after start time.';
  if (start < '08:00' || end > '20:00') return 'Book between 08:00 and 20:00.';
  const minutes = (time: string) => Number(time.slice(0, 2)) * 60 + Number(time.slice(3, 5));
  if (minutes(end) - minutes(start) > 240) return 'Bookings can last up to four hours.';
  if (`${date}T${start}:00` < now) return 'Start time cannot be in the past.';
  return '';
}
