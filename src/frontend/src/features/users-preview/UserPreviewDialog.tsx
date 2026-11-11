import { Icon } from '../../shared/ui/Icon';
import { useDialogFocus } from '../../shared/ui/useDialogFocus';
import { assignableRoles, roleLabels, type PreviewUser } from './usersPreviewData';

export type PreviewDialog =
  | { kind: 'create' }
  | { kind: 'lock' | 'unlock' | 'reset'; user: PreviewUser };

export type PreviewState = 'default' | 'loading' | 'listError' | 'success' | 'actionError';

const titles = {
  create: 'Thêm tài khoản mới', lock: 'Khóa tài khoản',
  unlock: 'Mở khóa tài khoản', reset: 'Đặt lại mật khẩu',
};

const actions = {
  create: 'Tạo tài khoản', lock: 'Xác nhận khóa',
  unlock: 'Xác nhận mở khóa', reset: 'Xác nhận đặt lại',
};

export function UserPreviewDialog({ dialog, previewState, onClose }: {
  dialog: PreviewDialog; previewState: PreviewState; onClose: () => void;
}) {
  const focus = useDialogFocus<HTMLElement>();
  const account = 'user' in dialog ? dialog.user : null;

  return <div className="user-preview-backdrop">
    <section className="user-preview-dialog" role="dialog" aria-modal="true"
      aria-labelledby="user-preview-dialog-title" ref={focus.ref}
      onKeyDown={event => { focus.onKeyDown(event); if (event.key === 'Escape') onClose(); }}>
      <div className="user-preview-dialog__body">
        <div className="user-preview-dialog__top">
          <span className="user-preview-dialog__symbol"><Icon name={dialog.kind === 'create' ? 'users' : dialog.kind === 'reset' ? 'key' : dialog.kind === 'unlock' ? 'unlock' : 'lock'} size={22}/></span>
          <button type="button" className="user-preview-icon-button" aria-label="Đóng" onClick={onClose}><Icon name="close" size={18}/></button>
        </div>
        <h2 id="user-preview-dialog-title">{titles[dialog.kind]}</h2>
        <p className="user-preview-dialog__description">{dialog.kind === 'create'
          ? 'Nhập thông tin định danh và vai trò ban đầu cho nhân sự mới.'
          : dialog.kind === 'lock'
            ? `Khóa ${account?.fullName} (${account?.userName}) và thu hồi ngay các phiên đang hoạt động.`
            : dialog.kind === 'unlock'
              ? `Mở khóa ${account?.fullName} (${account?.userName}) để cho phép đăng nhập mới. Phiên cũ không được khôi phục.`
              : `Cấp mật khẩu tạm cho ${account?.fullName} (${account?.userName}). Người dùng phải đổi mật khẩu ở lần đăng nhập tiếp theo.`}</p>

        {dialog.kind === 'create' && <div className="user-preview-dialog__fields user-preview-dialog__fields--two">
          <label>Tên đăng nhập <span>*</span><input placeholder="Ví dụ: nguyen.an" autoComplete="off"/></label>
          <label>Họ và tên <span>*</span><input placeholder="Họ và tên nhân sự" autoComplete="off"/></label>
          <label>CCCD <span>*</span><input inputMode="numeric" placeholder="12 chữ số" autoComplete="off"/></label>
          <label>Số điện thoại <span>*</span><input inputMode="tel" placeholder="10 chữ số" autoComplete="off"/></label>
          <label className="user-preview-dialog__wide">Email <span>*</span><input type="email" placeholder="ten@example.test" autoComplete="off"/></label>
          <label className="user-preview-dialog__wide">Mật khẩu khởi tạo <span>*</span><input type="password" placeholder="Ít nhất 8 ký tự, có chữ hoa, chữ thường và số" autoComplete="new-password"/></label>
          <fieldset className="user-preview-dialog__wide user-preview-dialog__roles">
            <legend>Vai trò ban đầu</legend>
            <div>{assignableRoles.map(role => <label key={role}><input type="checkbox" value={role}/>{roleLabels[role]}</label>)}</div>
          </fieldset>
        </div>}

        {dialog.kind === 'lock' && <div className="user-preview-dialog__fields">
          <label>Lý do khóa <span>*</span><textarea rows={3} placeholder="Nhập lý do để lưu vào nhật ký kiểm toán"/></label>
        </div>}

        {dialog.kind === 'reset' && <div className="user-preview-dialog__fields">
          <label>Mật khẩu tạm mới <span>*</span><input type="password" placeholder="Ít nhất 8 ký tự, có chữ hoa, chữ thường và số" autoComplete="new-password"/></label>
          {account?.status === 'Locked' && <p className="user-preview-dialog__warning">Đặt lại mật khẩu thành công sẽ đồng thời mở khóa tài khoản.</p>}
        </div>}

        <p className="user-preview-dialog__hint"><Icon name="info" size={17}/>
          {dialog.kind === 'create' ? 'Tài khoản mới sẽ phải đổi mật khẩu ở lần đăng nhập đầu tiên.'
            : dialog.kind === 'lock' ? 'Khóa tài khoản sẽ làm mọi phiên hiện tại hết hiệu lực.'
              : dialog.kind === 'reset' ? 'Mọi phiên cũ sẽ bị thu hồi; không gửi mật khẩu qua email tự động.'
                : 'Chỉ các lượt đăng nhập mới được phép sau khi mở khóa.'}</p>
        {previewState === 'success' && <p className="user-preview-dialog__result user-preview-dialog__result--success" role="status">
          Minh họa kết quả thành công: {titles[dialog.kind].toLocaleLowerCase('vi')} đã hoàn tất.
        </p>}
        {previewState === 'actionError' && <p className="user-preview-dialog__result user-preview-dialog__result--error" role="alert">
          Minh họa lỗi thao tác: không thể {titles[dialog.kind].toLocaleLowerCase('vi')}. Vui lòng thử lại.
        </p>}
        <p className="user-preview-dialog__preview-note">Bản xem trước giao diện. Chức năng lưu thay đổi chưa được kết nối.</p>
      </div>
      <div className="user-preview-dialog__footer">
        <button type="button" className="user-preview-secondary" onClick={onClose}>Hủy</button>
        <button type="button" className="user-preview-primary" disabled>{actions[dialog.kind]}</button>
      </div>
    </section>
  </div>;
}
