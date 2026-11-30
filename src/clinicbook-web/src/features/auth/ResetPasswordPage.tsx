import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useSearchParams } from 'react-router-dom';

import { FormField } from '../../components/FormField';
import { Alert, PageHeader } from '../../components/ui';
import { authApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { resetPasswordSchema, type ResetPasswordValues } from './schemas';

export function ResetPasswordPage() {
  const [searchParams] = useSearchParams();
  const [error, setError] = useState<string | undefined>();
  const [done, setDone] = useState(false);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<ResetPasswordValues>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: {
      userId: searchParams.get('userId') ?? '',
      token: searchParams.get('token') ?? '',
      newPassword: ''
    }
  });

  const onSubmit = handleSubmit(async (values) => {
    setError(undefined);
    try {
      await authApi.resetPassword(values.userId, values.token, values.newPassword);
      setDone(true);
    } catch (caught) {
      setError(getErrorMessage(caught));
    }
  });

  return (
    <main className="container narrow">
      <PageHeader
        title="Choose a new password"
        description="Reset links expire after 15 minutes."
      />
      {error && <Alert tone="error">{error}</Alert>}
      {done ? (
        <Alert tone="success" title="Password updated">
          <Link to="/login">Sign in with your new password</Link>
        </Alert>
      ) : (
        <form className="card form-stack" onSubmit={onSubmit} noValidate>
          <FormField label="User id" htmlFor="reset-user" error={errors.userId?.message}>
            <input id="reset-user" {...register('userId')} />
          </FormField>
          <FormField label="Reset token" htmlFor="reset-token" error={errors.token?.message}>
            <input id="reset-token" {...register('token')} />
          </FormField>
          <FormField
            label="New password"
            htmlFor="reset-password"
            error={errors.newPassword?.message}
            hint="At least 12 characters with upper/lowercase letters, a number, and a symbol."
          >
            <input
              id="reset-password"
              type="password"
              autoComplete="new-password"
              {...register('newPassword')}
            />
          </FormField>
          <button className="button button-primary" type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Updating…' : 'Update password'}
          </button>
        </form>
      )}
    </main>
  );
}
