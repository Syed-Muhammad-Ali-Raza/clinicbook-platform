import { z } from 'zod';

export const passwordSchema = z
  .string()
  .min(12, 'Use at least 12 characters.')
  .regex(/[a-z]/, 'Include a lowercase letter.')
  .regex(/[A-Z]/, 'Include an uppercase letter.')
  .regex(/\d/, 'Include a number.')
  .regex(/[^A-Za-z0-9]/, 'Include a symbol.');

export const loginSchema = z.object({
  email: z.string().trim().email('Enter a valid email address.'),
  password: z.string().min(1, 'Password is required.'),
  twoFactorCode: z.string().optional(),
  recoveryCode: z.string().optional()
});

export type LoginValues = z.infer<typeof loginSchema>;

export const registerSchema = z
  .object({
    firstName: z.string().trim().min(2, 'Enter your first name.'),
    lastName: z.string().trim().min(2, 'Enter your last name.'),
    email: z.string().trim().email('Enter a valid email address.'),
    phoneNumber: z.string().trim().max(32).optional(),
    password: passwordSchema,
    confirmPassword: z.string()
  })
  .refine((values) => values.password === values.confirmPassword, {
    message: 'Passwords do not match.',
    path: ['confirmPassword']
  });

export type RegisterValues = z.infer<typeof registerSchema>;

export const forgotPasswordSchema = z.object({
  email: z.string().trim().email('Enter a valid email address.')
});

export type ForgotPasswordValues = z.infer<typeof forgotPasswordSchema>;

export const resetPasswordSchema = z.object({
  userId: z.string().uuid('Invalid user id.'),
  token: z.string().min(10, 'Invalid reset token.'),
  newPassword: passwordSchema
});

export type ResetPasswordValues = z.infer<typeof resetPasswordSchema>;

export const verifyEmailSchema = z.object({
  userId: z.string().uuid('Invalid user id.'),
  token: z.string().min(10, 'Invalid verification token.')
});

export type VerifyEmailValues = z.infer<typeof verifyEmailSchema>;

export const mfaSchema = z.object({
  code: z.string().regex(/^\d{6}$/, 'Enter the 6-digit authenticator code.')
});

export type MfaValues = z.infer<typeof mfaSchema>;
