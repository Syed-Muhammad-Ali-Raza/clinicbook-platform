import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useLocation, useSearchParams } from 'react-router-dom';

import { FormField } from '../../components/FormField';
import { Alert, PageHeader } from '../../components/ui';
import { authApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { verifyEmailSchema, type VerifyEmailValues } from './schemas';

interface VerifyLocationState {
  email?: string;
  userId?: string;
}

export function VerifyEmailPage() {
  const [searchParams] = useSearchParams();
  const location = useLocation();
  const state = (location.state as VerifyLocationState | null) ?? {};
  const [error, setError] = useState<string | undefined>();
  const [done, setDone] = useState(false);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<VerifyEmailValues>({
    resolver: zodResolver(verifyEmailSchema),
    defaultValues: {
      userId: searchParams.get('userId') ?? state.userId ?? '',
      token: searchParams.get('token') ?? ''
    }
  });

  const onSubmit = handleSubmit(async (values) => {
    setError(undefined);
    try {
      await authApi.verifyEmail(values.userId, values.token);
      setDone(true);
    } catch (caught) {
      setError(getErrorMessage(caught));
    }
  });

  return (
    <main className="container narrow">
      <PageHeader
        title="Verify your email"
        description={
          state.email
            ? `We sent a verification link to ${state.email}.`
            : 'Enter the token from your verification email.'
        }
      />
      {error && <Alert tone="error">{error}</Alert>}
      {done ? (
        <Alert tone="success" title="Email verified">
          <Link to="/login">Continue to sign in</Link>
        </Alert>
      ) : (
        <form className="card form-stack" onSubmit={onSubmit} noValidate>
          <FormField label="User id" htmlFor="verify-user" error={errors.userId?.message}>
            <input id="verify-user" {...register('userId')} />
          </FormField>
          <FormField
            label="Verification token"
            htmlFor="verify-token"
            error={errors.token?.message}
          >
            <input id="verify-token" {...register('token')} />
          </FormField>
          <button className="button button-primary" type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Verifying…' : 'Verify email'}
          </button>
        </form>
      )}
    </main>
  );
}
