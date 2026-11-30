import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';

import { FormField } from '../../components/FormField';
import { Alert, PageHeader } from '../../components/ui';
import { authApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { forgotPasswordSchema, type ForgotPasswordValues } from './schemas';

export function ForgotPasswordPage() {
  const [error, setError] = useState<string | undefined>();
  const [message, setMessage] = useState<string | undefined>();

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<ForgotPasswordValues>({
    resolver: zodResolver(forgotPasswordSchema),
    defaultValues: { email: '' }
  });

  const onSubmit = handleSubmit(async (values) => {
    setError(undefined);
    setMessage(undefined);
    try {
      setMessage(await authApi.forgotPassword(values.email));
    } catch (caught) {
      setError(getErrorMessage(caught));
    }
  });

  return (
    <main className="container narrow">
      <PageHeader
        title="Reset your password"
        description="We’ll email you a single-use reset link."
      />
      {error && <Alert tone="error">{error}</Alert>}
      {message && <Alert tone="success">{message}</Alert>}
      <form className="card form-stack" onSubmit={onSubmit} noValidate>
        <FormField label="Email" htmlFor="forgot-email" error={errors.email?.message}>
          <input id="forgot-email" type="email" autoComplete="email" {...register('email')} />
        </FormField>
        <button className="button button-primary" type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Sending…' : 'Send reset link'}
        </button>
      </form>
      <div className="form-links">
        <Link to="/login">Back to sign in</Link>
      </div>
    </main>
  );
}
