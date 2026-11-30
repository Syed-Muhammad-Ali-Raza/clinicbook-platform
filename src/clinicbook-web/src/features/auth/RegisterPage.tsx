import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useNavigate } from 'react-router-dom';

import { FormField } from '../../components/FormField';
import { Alert, PageHeader } from '../../components/ui';
import { getErrorMessage } from '../../lib/api/apiClient';
import { useAuth } from '../../lib/api/useAuth';
import { registerSchema, type RegisterValues } from './schemas';

export function RegisterPage() {
  const { register: registerUser } = useAuth();
  const navigate = useNavigate();
  const [formError, setFormError] = useState<string | undefined>();
  const [message, setMessage] = useState<string | undefined>();

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<RegisterValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: {
      firstName: '',
      lastName: '',
      email: '',
      phoneNumber: '',
      password: '',
      confirmPassword: ''
    }
  });

  const onSubmit = handleSubmit(async (values) => {
    setFormError(undefined);
    try {
      const result = await registerUser({
        firstName: values.firstName,
        lastName: values.lastName,
        email: values.email,
        phoneNumber: values.phoneNumber || undefined,
        password: values.password
      });
      setMessage(result.message ?? 'Account created. Check your email to verify your address.');
      navigate('/verify-email', {
        state: { email: values.email, userId: result.user?.id },
        replace: true
      });
    } catch (error) {
      setFormError(getErrorMessage(error));
    }
  });

  return (
    <main className="container narrow">
      <PageHeader
        title="Create your account"
        description="Book and manage appointments in minutes."
      />
      {formError && <Alert tone="error">{formError}</Alert>}
      {message && <Alert tone="success">{message}</Alert>}

      <form className="card form-stack" onSubmit={onSubmit} noValidate>
        <div className="form-grid">
          <FormField label="First name" htmlFor="register-first" error={errors.firstName?.message}>
            <input id="register-first" autoComplete="given-name" {...register('firstName')} />
          </FormField>
          <FormField label="Last name" htmlFor="register-last" error={errors.lastName?.message}>
            <input id="register-last" autoComplete="family-name" {...register('lastName')} />
          </FormField>
        </div>
        <FormField label="Email" htmlFor="register-email" error={errors.email?.message}>
          <input id="register-email" type="email" autoComplete="email" {...register('email')} />
        </FormField>
        <FormField
          label="Phone (optional)"
          htmlFor="register-phone"
          error={errors.phoneNumber?.message}
        >
          <input id="register-phone" type="tel" autoComplete="tel" {...register('phoneNumber')} />
        </FormField>
        <FormField
          label="Password"
          htmlFor="register-password"
          error={errors.password?.message}
          hint="At least 12 characters with upper/lowercase letters, a number, and a symbol."
        >
          <input
            id="register-password"
            type="password"
            autoComplete="new-password"
            {...register('password')}
          />
        </FormField>
        <FormField
          label="Confirm password"
          htmlFor="register-confirm"
          error={errors.confirmPassword?.message}
        >
          <input
            id="register-confirm"
            type="password"
            autoComplete="new-password"
            {...register('confirmPassword')}
          />
        </FormField>
        <button className="button button-primary" type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Creating account…' : 'Create account'}
        </button>
      </form>

      <div className="form-links">
        <span>
          Already have an account? <Link to="/login">Sign in</Link>
        </span>
      </div>
    </main>
  );
}
