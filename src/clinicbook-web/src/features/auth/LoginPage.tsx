import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useLocation, useNavigate } from 'react-router-dom';

import { FormField } from '../../components/FormField';
import { Alert, PageHeader } from '../../components/ui';
import { getErrorMessage } from '../../lib/api/apiClient';
import { useAuth } from '../../lib/api/useAuth';
import { loginSchema, type LoginValues } from './schemas';

interface LocationState {
  returnTo?: string;
}

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [requiresMfa, setRequiresMfa] = useState(false);
  const [mfaReason, setMfaReason] = useState<string | undefined>();
  const [formError, setFormError] = useState<string | undefined>();

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '', twoFactorCode: '', recoveryCode: '' }
  });

  const onSubmit = handleSubmit(async (values) => {
    setFormError(undefined);
    try {
      const result = await login(
        values.email,
        values.password,
        values.twoFactorCode || undefined,
        values.recoveryCode || undefined
      );
      if (result.requiresMfa) {
        setRequiresMfa(true);
        setMfaReason(result.reason);
        return;
      }

      const returnTo = (location.state as LocationState | null)?.returnTo ?? '/appointments';
      navigate(returnTo, { replace: true });
    } catch (error) {
      setFormError(getErrorMessage(error));
    }
  });

  return (
    <main className="container narrow">
      <PageHeader title="Sign in" description="Access your appointments, records, and alerts." />
      {formError && <Alert tone="error">{formError}</Alert>}
      {requiresMfa && (
        <Alert tone="info" title="Two-factor authentication required">
          {mfaReason ?? 'Enter a code from your authenticator app or use a recovery code.'}
        </Alert>
      )}

      <form className="card form-stack" onSubmit={onSubmit} noValidate>
        <FormField label="Email" htmlFor="login-email" error={errors.email?.message}>
          <input id="login-email" type="email" autoComplete="email" {...register('email')} />
        </FormField>
        <FormField label="Password" htmlFor="login-password" error={errors.password?.message}>
          <input
            id="login-password"
            type="password"
            autoComplete="current-password"
            {...register('password')}
          />
        </FormField>
        {requiresMfa && (
          <>
            <FormField
              label="Authenticator code"
              htmlFor="mfa-code"
              error={errors.twoFactorCode?.message}
            >
              <input
                id="mfa-code"
                inputMode="numeric"
                autoComplete="one-time-code"
                maxLength={6}
                {...register('twoFactorCode')}
              />
            </FormField>
            <FormField
              label="Recovery code"
              htmlFor="recovery-code"
              error={errors.recoveryCode?.message}
            >
              <input id="recovery-code" autoComplete="off" {...register('recoveryCode')} />
            </FormField>
          </>
        )}
        <button className="button button-primary" type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Signing in…' : 'Sign in'}
        </button>
      </form>

      <div className="form-links">
        <Link to="/forgot-password">Forgot your password?</Link>
        <Link to="/register">Create an account</Link>
      </div>
    </main>
  );
}
