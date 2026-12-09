import { describe, expect, it } from 'vitest';
import { bookingTimeError } from './office-time';

describe('booking form time validation', () => {
  const day = '2030-01-02';
  const now = '2030-01-02T08:00:00';

  it('allows exactly four hours and an end at closing', () => {
    expect(bookingTimeError(day, '16:00', '20:00', now)).toBe('');
  });

  it.each([
    ['07:59', '09:00', 'between'],
    ['19:00', '20:01', 'between'],
    ['08:00', '12:01', 'four hours'],
    ['10:00', '10:00', 'after'],
  ])('rejects %s to %s', (start, end, message) => {
    expect(bookingTimeError(day, start, end, now)).toContain(message);
  });

  it('rejects past selections in office time', () => {
    expect(bookingTimeError(day, '08:01', '09:00', '2030-01-02T08:01:01')).toContain('past');
  });
});
