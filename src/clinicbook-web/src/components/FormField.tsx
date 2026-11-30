import { cloneElement, isValidElement, type ReactNode } from 'react';

interface FormFieldProps {
  label: string;
  htmlFor: string;
  children: ReactNode;
  error?: string | undefined;
  hint?: string | undefined;
}

type FormControlProps = {
  'aria-describedby'?: string;
  'aria-invalid'?: boolean;
};

export function FormField({ label, htmlFor, children, error, hint }: FormFieldProps) {
  const hintId = hint ? `${htmlFor}-hint` : undefined;
  const errorId = error ? `${htmlFor}-error` : undefined;
  const describedBy = [hintId, errorId].filter(Boolean).join(' ') || undefined;

  const control = isValidElement<FormControlProps>(children)
    ? cloneElement(children, {
        'aria-describedby': describedBy,
        'aria-invalid': error ? true : undefined
      })
    : children;

  return (
    <div className="form-field">
      <label htmlFor={htmlFor}>{label}</label>
      {control}
      {hint && (
        <p className="field-hint" id={hintId}>
          {hint}
        </p>
      )}
      {error && (
        <p className="field-error" id={errorId}>
          {error}
        </p>
      )}
    </div>
  );
}
