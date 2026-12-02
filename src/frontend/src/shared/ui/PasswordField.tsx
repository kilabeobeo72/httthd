import { useId, useState } from 'react';
import { Icon } from './Icon';

export function PasswordField({ label, value, onChange, autoComplete, error }: { label: string; value: string; onChange: (value: string) => void; autoComplete: string; error?: string }) {
  const [visible, setVisible] = useState(false);
  const id = useId();
  return <div className="field">
    <label className="field__label" htmlFor={id}>{label}</label>
    <span className="field__control">
      <Icon name="lock" size={17} />
      <input id={id} type={visible ? 'text' : 'password'} value={value} onChange={event => onChange(event.target.value)} autoComplete={autoComplete} aria-invalid={error ? true : undefined} aria-describedby={error ? `${id}-error` : undefined} />
      <button className="field__toggle" type="button" aria-label={visible ? `Ẩn ${label.toLowerCase()}` : `Hiện ${label.toLowerCase()}`} onClick={() => setVisible(!visible)}><Icon name={visible ? 'eye' : 'eyeOff'} size={17}/></button>
    </span>
    {error && <span id={`${id}-error`} className="field__error">{error}</span>}
  </div>;
}
