// Label + control + server error. Pair the control with controlProps(id, error) for aria wiring:
//   <FormField id="title" label="Title" error={fields.title}>
//     <input {...controlProps('title', fields.title)} ... />
//   </FormField>
export default function FormField({ id, label, error, hint, className = '', children }) {
  return (
    <div className={`field ${error ? 'has-error' : ''} ${className}`.trim()}>
      <label htmlFor={id}>{label}</label>
      {children}
      {hint && !error ? <p className="field-hint" id={`${id}-hint`}>{hint}</p> : null}
      {error ? <p className="field-error" id={`${id}-error`} role="alert">{error}</p> : null}
    </div>
  );
}
