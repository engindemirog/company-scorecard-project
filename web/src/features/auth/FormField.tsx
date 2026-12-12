import { forwardRef, useId, type InputHTMLAttributes } from "react";

interface FormFieldProps extends Omit<
  InputHTMLAttributes<HTMLInputElement>,
  "id" | "aria-invalid" | "aria-describedby"
> {
  label: string;
  help?: string;
  error?: string;
}

/** Etiketli alan: yardım ve hata metni alana bağlı (aria-describedby), hatalı alan aria-invalid (spec 0002, AC-15). */
export const FormField = forwardRef<HTMLInputElement, FormFieldProps>(function FormField(
  { label, help, error, ...input },
  ref,
) {
  const id = useId();
  const helpId = `${id}-help`;
  const errorId = `${id}-error`;
  const describedBy = [error ? errorId : null, help ? helpId : null].filter(Boolean).join(" ") || undefined;
  return (
    <div className="field">
      <label className="field-label" htmlFor={id}>
        {label}
      </label>
      <input
        {...input}
        ref={ref}
        id={id}
        className="field-input"
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
      />
      {error && (
        <p id={errorId} className="field-error">
          {error}
        </p>
      )}
      {help && (
        <p id={helpId} className="field-help">
          {help}
        </p>
      )}
    </div>
  );
});
