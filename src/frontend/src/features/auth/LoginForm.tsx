import { errorText } from '../userError';
import { useState, type FormEvent } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { PasswordField } from '../../shared/ui/PasswordField';
import type { AuthGateway, Session } from './authGateway';

export function LoginForm({ gateway, onSession, notice }: { gateway: AuthGateway; onSession: (session: Session) => void; notice: string }) {
  const [identifier, setIdentifier] = useState('');
  const [password, setPassword] = useState('');
  const [remember, setRemember] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [fieldErrors, setFieldErrors] = useState({ identifier: '', password: '' });

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (busy) return;
    const nextErrors = { identifier: identifier.trim() ? '' : 'Thiếu tên đăng nhập hoặc thư điện tử', password: password ? '' : 'Thiếu mật khẩu' };
    setFieldErrors(nextErrors);
    setError('');
    if (nextErrors.identifier || nextErrors.password) return;
    setBusy(true);
    try { onSession(await gateway.login(identifier.trim(), password, remember)); }
    catch (cause) { setError(errorText(cause, 'Không thể đăng nhập.')); }
    finally { setBusy(false); }
  }

  return <main className="auth-main"><div className="login-card">
    <span className="section-mark"><Icon name="login" size={23}/></span>
    <h2>Đăng nhập hệ thống</h2>
    {notice && <div className="notice notice--success" role="status">{notice}</div>}
    <form onSubmit={submit} noValidate>
      <label className="field"><span className="field__label">Tên đăng nhập hoặc thư điện tử</span><span className="field__control"><Icon name="user" size={17}/><input value={identifier} onChange={event => setIdentifier(event.target.value)} autoComplete="username" autoFocus /></span>{fieldErrors.identifier && <span className="field__error">{fieldErrors.identifier}</span>}</label>
      <PasswordField label="Mật khẩu" value={password} onChange={setPassword} autoComplete="current-password" error={fieldErrors.password}/>
      <label className="remember"><input type="checkbox" checked={remember} onChange={event => setRemember(event.target.checked)} aria-describedby="remember-hint"/><span>Ghi nhớ phiên làm việc</span></label>
      <span id="remember-hint" className="sr-only">Giữ đăng nhập tối đa 7 ngày sau khi đóng trình duyệt.</span>
      {error && <div className="notice notice--error" role="alert">{error}</div>}
      <button type="submit" className="button button--primary login-submit" disabled={busy}>{busy ? 'Đang đăng nhập...' : 'Đăng nhập'} {!busy && <Icon name="arrow" size={18}/>}</button>
    </form>
  </div></main>;
}
