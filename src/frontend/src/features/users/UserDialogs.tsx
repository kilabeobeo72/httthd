import { useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { useDialogFocus } from '../../shared/ui/useDialogFocus';
import { translateFieldError } from './httpUserGateway';
import type { CreateUserData, FieldErrors, UserListItem } from './userGateway';
import { UserApiError } from './userGateway';

export type UserActionDialog =
  | { kind: 'create' }
  | { kind: 'lock' | 'unlock' | 'reset'; user: UserListItem };

interface DialogProps {
  dialog: UserActionDialog;
  onClose: () => void;
  onCreate: (data: CreateUserData) => Promise<void>;
  onLock: (id: string, reason: string) => Promise<void>;
  onUnlock: (id: string, reason?: string) => Promise<void>;
  onResetPassword: (id: string, newPassword: string) => Promise<void>;
}

export function UserDialogs({
  dialog,
  onClose,
  onCreate,
  onLock,
  onUnlock,
  onResetPassword,
}: DialogProps) {
  const focus = useDialogFocus<HTMLElement>();
  const account = 'user' in dialog ? dialog.user : null;

  // Form states
  const [userName, setUserName] = useState('');
  const [fullName, setFullName] = useState('');
  const [citizenId, setCitizenId] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [reason, setReason] = useState('');
  const [newPassword, setNewPassword] = useState('');

  const [submitting, setSubmitting] = useState(false);
  const [generalError, setGeneralError] = useState('');
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});

  const titles = {
    create: 'Thêm tài khoản mới',
    lock: 'Khóa tài khoản',
    unlock: 'Mở khóa tài khoản',
    reset: 'Đặt lại mật khẩu',
  };

  const actions = {
    create: submitting ? 'Đang tạo...' : 'Tạo tài khoản',
    lock: submitting ? 'Đang khóa...' : 'Xác nhận khóa',
    unlock: submitting ? 'Đang mở khóa...' : 'Xác nhận mở khóa',
    reset: submitting ? 'Đang đặt lại...' : 'Xác nhận đặt lại',
  };

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    setGeneralError('');
    setFieldErrors({});
    setSubmitting(true);

    try {
      if (dialog.kind === 'create') {
        const localErrors: FieldErrors = {};
        if (!userName.trim()) localErrors.userName = 'REQUIRED';
        else if (userName.includes(' ') || userName.includes('@')) localErrors.userName = 'INVALID_FORMAT';
        if (!fullName.trim()) localErrors.fullName = 'REQUIRED';
        if (!citizenId.trim()) localErrors.citizenId = 'REQUIRED';
        else if (!/^\d{12}$/.test(citizenId.trim())) localErrors.citizenId = 'INVALID_FORMAT';
        if (!phoneNumber.trim()) localErrors.phoneNumber = 'REQUIRED';
        else if (!/^\d{10}$/.test(phoneNumber.trim())) localErrors.phoneNumber = 'INVALID_FORMAT';
        if (!email.trim()) localErrors.email = 'REQUIRED';
        if (!password) localErrors.password = 'REQUIRED';

        if (Object.keys(localErrors).length > 0) {
          setFieldErrors(localErrors);
          setSubmitting(false);
          return;
        }

        await onCreate({
          userName: userName.trim(),
          fullName: fullName.trim(),
          citizenId: citizenId.trim(),
          phoneNumber: phoneNumber.trim(),
          email: email.trim(),
          password,
        });
      } else if (dialog.kind === 'lock') {
        if (!reason.trim()) {
          setFieldErrors({ reason: 'REQUIRED' });
          setSubmitting(false);
          return;
        }
        await onLock(account!.id, reason.trim());
      } else if (dialog.kind === 'unlock') {
        await onUnlock(account!.id, reason.trim() || undefined);
      } else if (dialog.kind === 'reset') {
        if (!newPassword) {
          setFieldErrors({ newPassword: 'REQUIRED' });
          setSubmitting(false);
          return;
        }
        await onResetPassword(account!.id, newPassword);
      }
      onClose();
    } catch (error) {
      if (error instanceof UserApiError) {
        if (error.fields && Object.keys(error.fields).length > 0) {
          setFieldErrors(error.fields);
        }
        setGeneralError(error.message);
      } else if (error instanceof Error) {
        setGeneralError(error.message);
      } else {
        setGeneralError('Đã xảy ra lỗi không xác định. Vui lòng thử lại.');
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="user-preview-backdrop">
      <section
        className="user-preview-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby="user-dialog-title"
        ref={focus.ref}
        onKeyDown={(event) => {
          focus.onKeyDown(event);
          if (event.key === 'Escape') onClose();
        }}
      >
        <form onSubmit={handleSubmit} noValidate>
          <div className="user-preview-dialog__body">
            <div className="user-preview-dialog__top">
              <span className="user-preview-dialog__symbol">
                <Icon
                  name={
                    dialog.kind === 'create'
                      ? 'users'
                      : dialog.kind === 'reset'
                        ? 'key'
                        : dialog.kind === 'unlock'
                          ? 'unlock'
                          : 'lock'
                  }
                  size={22}
                />
              </span>
              <button
                type="button"
                className="user-preview-icon-button"
                aria-label="Đóng"
                onClick={onClose}
                disabled={submitting}
              >
                <Icon name="close" size={18} />
              </button>
            </div>
            <h2 id="user-dialog-title">{titles[dialog.kind]}</h2>
            <p className="user-preview-dialog__description">
              {dialog.kind === 'create'
                ? 'Nhập thông tin định danh để tạo tài khoản nhân sự mới trong hệ thống.'
                : dialog.kind === 'lock'
                  ? `Khóa tài khoản ${account?.fullName} (${account?.userName}) và thu hồi ngay các phiên đang hoạt động.`
                  : dialog.kind === 'unlock'
                    ? `Mở khóa tài khoản ${account?.fullName} (${account?.userName}) để cho phép đăng nhập mới.`
                    : `Cấp mật khẩu tạm cho ${account?.fullName} (${account?.userName}). Người dùng phải đổi mật khẩu ở lần đăng nhập tiếp theo.`}
            </p>

            {generalError && (
              <div className="user-preview-dialog__result user-preview-dialog__result--error" role="alert">
                {generalError}
              </div>
            )}

            {dialog.kind === 'create' && (
              <div className="user-preview-dialog__fields user-preview-dialog__fields--two">
                <label className={fieldErrors.userName ? 'user-dialog__field-has-error' : undefined}>
                  Tên đăng nhập <span>*</span>
                  <input
                    aria-label="Tên đăng nhập"
                    placeholder="Ví dụ: nguyen.an"
                    value={userName}
                    onChange={(e) => setUserName(e.target.value)}
                    autoComplete="off"
                    disabled={submitting}
                  />
                  {fieldErrors.userName && (
                    <span className="user-dialog__field-error" role="alert">
                      {translateFieldError('userName', fieldErrors.userName)}
                    </span>
                  )}
                </label>

                <label className={fieldErrors.fullName ? 'user-dialog__field-has-error' : undefined}>
                  Họ và tên <span>*</span>
                  <input
                    aria-label="Họ và tên"
                    placeholder="Họ và tên nhân sự"
                    value={fullName}
                    onChange={(e) => setFullName(e.target.value)}
                    autoComplete="off"
                    disabled={submitting}
                  />
                  {fieldErrors.fullName && (
                    <span className="user-dialog__field-error" role="alert">
                      {translateFieldError('fullName', fieldErrors.fullName)}
                    </span>
                  )}
                </label>

                <label className={fieldErrors.citizenId ? 'user-dialog__field-has-error' : undefined}>
                  CCCD <span>*</span>
                  <input
                    aria-label="CCCD"
                    inputMode="numeric"
                    placeholder="12 chữ số"
                    value={citizenId}
                    onChange={(e) => setCitizenId(e.target.value)}
                    autoComplete="off"
                    disabled={submitting}
                  />
                  {fieldErrors.citizenId && (
                    <span className="user-dialog__field-error" role="alert">
                      {translateFieldError('citizenId', fieldErrors.citizenId)}
                    </span>
                  )}
                </label>

                <label className={fieldErrors.phoneNumber ? 'user-dialog__field-has-error' : undefined}>
                  Số điện thoại <span>*</span>
                  <input
                    aria-label="Số điện thoại"
                    inputMode="tel"
                    placeholder="10 chữ số"
                    value={phoneNumber}
                    onChange={(e) => setPhoneNumber(e.target.value)}
                    autoComplete="off"
                    disabled={submitting}
                  />
                  {fieldErrors.phoneNumber && (
                    <span className="user-dialog__field-error" role="alert">
                      {translateFieldError('phoneNumber', fieldErrors.phoneNumber)}
                    </span>
                  )}
                </label>

                <label className={`user-preview-dialog__wide ${fieldErrors.email ? 'user-dialog__field-has-error' : ''}`}>
                  Email <span>*</span>
                  <input
                    aria-label="Email"
                    type="email"
                    placeholder="ten@example.test"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    autoComplete="off"
                    disabled={submitting}
                  />
                  {fieldErrors.email && (
                    <span className="user-dialog__field-error" role="alert">
                      {translateFieldError('email', fieldErrors.email)}
                    </span>
                  )}
                </label>

                <label className={`user-preview-dialog__wide ${fieldErrors.password ? 'user-dialog__field-has-error' : ''}`}>
                  Mật khẩu khởi tạo <span>*</span>
                  <input
                    aria-label="Mật khẩu khởi tạo"
                    type="password"
                    placeholder="Ít nhất 8 ký tự, có chữ hoa, chữ thường và số"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    autoComplete="new-password"
                    disabled={submitting}
                  />
                  {fieldErrors.password && (
                    <span className="user-dialog__field-error" role="alert">
                      {translateFieldError('password', fieldErrors.password)}
                    </span>
                  )}
                </label>
              </div>
            )}

            {dialog.kind === 'lock' && (
              <div className="user-preview-dialog__fields">
                <label className={fieldErrors.reason ? 'user-dialog__field-has-error' : undefined}>
                  Lý do khóa <span>*</span>
                  <textarea
                    aria-label="Lý do khóa"
                    rows={3}
                    placeholder="Nhập lý do để lưu vào nhật ký kiểm toán"
                    value={reason}
                    onChange={(e) => setReason(e.target.value)}
                    disabled={submitting}
                  />
                  {fieldErrors.reason && (
                    <span className="user-dialog__field-error" role="alert">
                      {translateFieldError('reason', fieldErrors.reason)}
                    </span>
                  )}
                </label>
              </div>
            )}

            {dialog.kind === 'unlock' && (
              <div className="user-preview-dialog__fields">
                <label>
                  Lý do mở khóa (tùy chọn)
                  <textarea
                    aria-label="Lý do mở khóa"
                    rows={3}
                    placeholder="Nhập lý do mở khóa (nếu có)"
                    value={reason}
                    onChange={(e) => setReason(e.target.value)}
                    disabled={submitting}
                  />
                </label>
              </div>
            )}

            {dialog.kind === 'reset' && (
              <div className="user-preview-dialog__fields">
                <label className={fieldErrors.newPassword ? 'user-dialog__field-has-error' : undefined}>
                  Mật khẩu tạm mới <span>*</span>
                  <input
                    aria-label="Mật khẩu tạm mới"
                    type="password"
                    placeholder="Ít nhất 8 ký tự, có chữ hoa, chữ thường và số"
                    value={newPassword}
                    onChange={(e) => setNewPassword(e.target.value)}
                    autoComplete="new-password"
                    disabled={submitting}
                  />
                  {fieldErrors.newPassword && (
                    <span className="user-dialog__field-error" role="alert">
                      {translateFieldError('newPassword', fieldErrors.newPassword)}
                    </span>
                  )}
                </label>
                {account?.status === 'Locked' && (
                  <p className="user-preview-dialog__warning">
                    Đặt lại mật khẩu thành công sẽ đồng thời mở khóa tài khoản.
                  </p>
                )}
              </div>
            )}

            <p className="user-preview-dialog__hint">
              <Icon name="info" size={17} />
              {dialog.kind === 'create'
                ? 'Tài khoản mới sẽ ở trạng thái Hoạt động và bắt buộc đổi mật khẩu ở lần đăng nhập đầu tiên.'
                : dialog.kind === 'lock'
                  ? 'Khóa tài khoản sẽ làm mọi phiên làm việc hiện tại hết hiệu lực ngay lập tức.'
                  : dialog.kind === 'reset'
                    ? 'Mọi phiên làm việc cũ sẽ bị thu hồi. Không gửi mật khẩu qua email tự động.'
                    : 'Chỉ các lượt đăng nhập mới sau khi mở khóa mới được chấp nhận.'}
            </p>
          </div>
          <div className="user-preview-dialog__footer">
            <button
              type="button"
              className="user-preview-secondary"
              onClick={onClose}
              disabled={submitting}
            >
              Hủy
            </button>
            <button
              type="submit"
              className="user-preview-primary"
              disabled={submitting}
            >
              {actions[dialog.kind]}
            </button>
          </div>
        </form>
      </section>
    </div>
  );
}
