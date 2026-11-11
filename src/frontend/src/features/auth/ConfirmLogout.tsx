import { Icon } from '../../shared/ui/Icon';
import { useDialogFocus } from '../../shared/ui/useDialogFocus';

export function ConfirmLogout({ onCancel, onConfirm, busy }: { onCancel: () => void; onConfirm: () => void; busy: boolean }) {
  const focus = useDialogFocus<HTMLElement>();
  return <div className="dialog-backdrop"><section className="password-dialog confirm-dialog" role="dialog" aria-modal="true" aria-labelledby="logout-title" ref={focus.ref} onKeyDown={focus.onKeyDown}>
    <div className="password-dialog__body"><span className="section-mark"><Icon name="login" size={23}/></span><h2 id="logout-title">Xác nhận đăng xuất</h2><p className="intro">Bạn muốn kết thúc phiên làm việc hiện tại?</p></div>
    <div className="password-dialog__footer"><button type="button" className="button button--secondary" onClick={onCancel} disabled={busy}>Hủy</button><button type="button" className="button button--primary" onClick={onConfirm} disabled={busy}>{busy ? 'Đang đăng xuất...' : 'Xác nhận đăng xuất'}</button></div>
  </section></div>;
}
