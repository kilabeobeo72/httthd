import { useState, type FormEvent } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { PasswordField } from '../../shared/ui/PasswordField';
import { useDialogFocus } from '../../shared/ui/useDialogFocus';
import type { AuthGateway } from './authGateway';
import { passwordChecks } from './passwordRules';

const checkLabels = [
  ['length', 'Tối thiểu 8 ký tự'], ['upper', 'Chữ hoa'], ['lower', 'Chữ thường'], ['digit', 'Chữ số'], ['different', 'Không trùng mật khẩu cũ'],
] as const;

export function ChangePassword({ gateway, forced, onComplete, onLogout, onClose, logoutError, suspended }: { gateway: AuthGateway; forced: boolean; onComplete: () => void; onLogout: () => void; onClose: () => void; logoutError: string; suspended: boolean }) {
  const [current, setCurrent] = useState('');
  const [next, setNext] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const checks = passwordChecks(next, current);
  const focus = useDialogFocus<HTMLElement>();

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (busy) return;
    if (!current) { setError('Vui lòng nhập mật khẩu hiện tại.'); return; }
    if (!Object.values(checks).every(Boolean)) { setError('Mật khẩu mới chưa đạt yêu cầu.'); return; }
    if (next !== confirm) { setError('Xác nhận mật khẩu mới không khớp.'); return; }
    setError('');
    setBusy(true);
    try { await gateway.changePassword(current, next); onComplete(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Không thể đổi mật khẩu. Vui lòng thử lại.'); }
    finally { setBusy(false); }
  }

  return <div className="dialog-backdrop" inert={suspended} aria-hidden={suspended}><section className="password-dialog" role="dialog" aria-modal="true" aria-labelledby="change-title" ref={focus.ref} onKeyDown={focus.onKeyDown}>
    <div className="password-dialog__body">
      <div className="dialog-top"><span className="section-mark"><Icon name="shield" size={23}/></span>{forced && <span className="required-badge">Bắt buộc</span>}</div>
      <h2 id="change-title">{forced ? 'Đổi mật khẩu lần đầu' : 'Đổi mật khẩu'}</h2>
      <p className="intro">{forced ? 'Tài khoản mới hoặc vừa reset bắt buộc đổi mật khẩu trước khi tiếp tục.' : 'Đổi mật khẩu của bạn để bảo vệ tài khoản.'}</p>
      <form id="change-form" onSubmit={submit} noValidate>
        <PasswordField label={forced ? 'Mật khẩu hiện tại (mật khẩu tạm do Admin cấp)' : 'Mật khẩu hiện tại'} value={current} onChange={setCurrent} autoComplete="current-password"/>
        <PasswordField label="Mật khẩu mới" value={next} onChange={setNext} autoComplete="new-password"/>
        <ul className="password-checks">{checkLabels.map(([key, label]) => <li key={key} className={checks[key] ? 'is-valid' : ''}><span className="check-circle"><Icon name="check" size={11}/></span>{label}</li>)}</ul>
        <PasswordField label="Xác nhận mật khẩu mới" value={confirm} onChange={setConfirm} autoComplete="new-password"/>
        {(error || logoutError) && <div className="notice notice--error" role="alert">{error || logoutError}</div>}
        <div className="notice notice--info"><Icon name="info" size={18}/><span>Lưu ý: Đổi mật khẩu thành công sẽ thu hồi mọi phiên cũ và yêu cầu đăng nhập lại.</span></div>
      </form>
    </div>
    <div className="password-dialog__footer"><button type="button" className="button button--secondary" onClick={forced ? onLogout : onClose}>{forced ? 'Đăng xuất' : 'Hủy'}</button><button form="change-form" type="submit" className="button button--primary" disabled={busy}>{busy ? 'Đang xử lý...' : 'Xác nhận đổi mật khẩu'}</button></div>
  </section></div>;
}
