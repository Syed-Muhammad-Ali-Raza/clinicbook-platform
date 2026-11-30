import { describe, expect, it } from 'vitest';

import { cancelSchema, noteSchema, rescheduleSchema } from '../features/appointments/schemas';
import { loginSchema, registerSchema } from '../features/auth/schemas';
import { addDaysIsoDate, formatMoney, formatPercent } from '../lib/format';

describe('validation schemas', () => {
  it('requires a valid login email and password', () => {
    expect(loginSchema.safeParse({ email: 'not-an-email', password: '' }).success).toBe(false);
    expect(
      loginSchema.safeParse({ email: 'patient@example.com', password: 'secret' }).success
    ).toBe(true);
  });

  it('enforces the password policy and matching confirmation', () => {
    const weak = {
      firstName: 'Ada',
      lastName: 'Lovelace',
      email: 'ada@example.com',
      password: 'password',
      confirmPassword: 'password'
    };
    expect(registerSchema.safeParse(weak).success).toBe(false);

    const strong = {
      ...weak,
      password: 'ClinicBook!2026',
      confirmPassword: 'ClinicBook!2026'
    };
    expect(registerSchema.safeParse(strong).success).toBe(true);
    expect(registerSchema.safeParse({ ...strong, confirmPassword: 'Different!2026' }).success).toBe(
      false
    );
  });

  it('validates appointment mutations', () => {
    expect(cancelSchema.safeParse({ reason: 'no' }).success).toBe(false);
    expect(cancelSchema.safeParse({ reason: 'Schedule change' }).success).toBe(true);
    expect(rescheduleSchema.safeParse({ startUtc: '' }).success).toBe(false);
    expect(noteSchema.safeParse({ title: 'Visit', content: 'Stable' }).success).toBe(true);
  });
});

describe('formatting helpers', () => {
  it('formats money and percentages', () => {
    expect(formatMoney(5025, 'USD')).toContain('50.25');
    expect(formatPercent(12.345)).toBe('12.35%');
  });

  it('adds days using UTC calendar dates', () => {
    expect(addDaysIsoDate('2026-12-30', 3)).toBe('2027-01-02');
  });
});
