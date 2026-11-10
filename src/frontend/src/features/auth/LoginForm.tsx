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
    const nextErrors = { identifier: identifier.trim() ? '' : 'Vui lòng nhập tên đăng nhập/email', password: password ? '' : 'Vui lòng nhập mật khẩu' };
    setFieldErrors(nextErrors);
    setError('');
    if (nextErrors.identifier || nextErrors.password) return;
    setBusy(true);
    try { onSession(await gateway.login(identifier.trim(), password, remember)); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Không thể đăng nhập. Vui lòng thử lại.'); }
    finally { setBusy(false); }
  }

  return <main className="auth-main"><div className="login-card">
    <span className="section-mark"><Icon name="login" size={23}/></span>
    <h2>Đăng nhập hệ thống</h2>
    <p className="intro">Sử dụng tài khoản được cấp để truy cập nền tảng.</p>
    {notice && <div className="notice notice--success" role="status">{notice}</div>}
    <form onSubmit={submit} noValidate>
      <label className="field"><span className="field__label">Tên đăng nhập hoặc Email</span><span className="field__control"><Icon name="user" size={17}/><input value={identifier} onChange={event => setIdentifier(event.target.value)} autoComplete="username" placeholder="username or email" autoFocus /></span>{fieldErrors.identifier && <span className="field__error">{fieldErrors.identifier}</span>}</label>
      <PasswordField label="Mật khẩu" value={password} onChange={setPassword} autoComplete="current-password"/>
      {fieldErrors.password && <span className="field__error">{fieldErrors.password}</span>}
      <label className="remember"><input type="checkbox" checked={remember} onChange={event => setRemember(event.target.checked)} aria-describedby="remember-hint"/><span>Ghi nhớ phiên làm việc</span></label>
      <span id="remember-hint" className="sr-only">Giữ đăng nhập tối đa 7 ngày sau khi đóng trình duyệt.</span>
      {error && <div className="notice notice--error" role="alert">{error}</div>}
      <button type="submit" className="button button--primary login-submit" disabled={busy}>{busy ? 'Đang đăng nhập...' : 'Đăng nhập'} {!busy && <Icon name="arrow" size={18}/>}</button>
    </form>
    <div className="help-text"><Icon name="headphones" size={17}/><span>Cần cấp tài khoản hoặc mở khóa? Liên hệ Quản trị hệ thống (IT Helpdesk).</span></div>
  </div></main>;
}
