// Label + control + server error. Pair the control with controlProps(id, error) for aria wiring:
//   <FormField id="title" label="Title" error={fields.title}>
//     <input {...controlProps('title', fields.title)} ... />
//   </FormField>
// `aside` is a small note on the label's right (a character counter, say) that costs no extra height.
export default function FormField({ id, label, error, hint, aside, className = '', children }) {
  return (
    <div className={`field ${error ? 'has-error' : ''} ${className}`.trim()}>
      {aside != null ? (
        <div className="field-label-row"><label htmlFor={id}>{label}</label><span className="field-aside">{aside}</span></div>
      ) : <label htmlFor={id}>{label}</label>}
      {children}
      {hint && !error ? <p className="field-hint" id={`${id}-hint`}>{hint}</p> : null}
      {error ? <p className="field-error" id={`${id}-error`} role="alert">{error}</p> : null}
    </div>
  );
}
