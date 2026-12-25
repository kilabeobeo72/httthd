import { errorText } from '../userError';
import { internalCode } from '../displayText';
import { useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import type { CreateRoleData, RoleItem, UpdateRoleData } from './roleGateway';
import { RoleApiError } from './roleGateway';
import { translateRoleFieldError } from './httpRoleGateway';

export function CreateRoleModal({
  onClose,
  onSubmit,
}: {
  onClose: () => void;
  onSubmit: (data: CreateRoleData) => Promise<void>;
}) {
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    setFormError(null);
    setFieldErrors({});

    const errors: Record<string, string> = {};
    const trimmedName = name.trim();


    if (!trimmedName) {
      errors.name = 'Tên vai trò không được để trống.';
    }

    if (Object.keys(errors).length > 0) {
      setFieldErrors(errors);
      return;
    }

    setBusy(true);
    try {
      await onSubmit({
        code: internalCode('R'),
        name: trimmedName,
        description: description.trim() || undefined,
      });
      onClose();
    } catch (err) {
      if (err instanceof RoleApiError && err.fields) {
        const mapped: Record<string, string> = {};
        for (const [f, c] of Object.entries(err.fields)) {
          mapped[f] = translateRoleFieldError(f, c);
        }
        if (mapped.code) setFormError('Không thể lưu vai trò.');
        setFieldErrors(mapped);
      } else {
        setFormError(errorText(err, 'Không thể tạo vai trò.'));
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="role-modal-overlay" role="dialog" aria-modal="true" aria-labelledby="create-role-title">
      <div className="role-modal">
        <div className="role-modal__header">
          <div>
            <h2 id="create-role-title" className="role-modal__title">Tạo vai trò mới</h2>
          </div>
          <button
            type="button"
            className="role-modal__close-btn"
            aria-label="Đóng"
            onClick={onClose}
            disabled={busy}
          >
            <Icon name="close" size={20} />
          </button>
        </div>

        <form onSubmit={handleSubmit} noValidate>
          <div className="role-modal__body">
            {formError && (
              <div className="role-modal__banner role-modal__banner--error" role="alert">
                <Icon name="info" size={16} />
                <span>{formError}</span>
              </div>
            )}

            <div className="role-form-field">
              <label htmlFor="create-role-name">
                Tên vai trò <span className="role-form-field__required">*</span>
              </label>
              <input
                id="create-role-name"
                type="text"
                className={`role-input${fieldErrors.name ? ' is-invalid' : ''}`}

                value={name}
                onChange={(e) => setName(e.target.value)}
                disabled={busy}
              />
              {fieldErrors.name && (
                <span className="role-form-field__error">{fieldErrors.name}</span>
              )}
            </div>

            <div className="role-form-field">
              <label htmlFor="create-role-desc">Mô tả chức năng</label>
              <textarea
                id="create-role-desc"
                className={`role-textarea${fieldErrors.description ? ' is-invalid' : ''}`}

                rows={3}
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                disabled={busy}
              />
              {fieldErrors.description && (
                <span className="role-form-field__error">{fieldErrors.description}</span>
              )}
            </div>

          </div>

          <div className="role-modal__footer">
            <button
              type="button"
              className="role-btn role-btn--secondary"
              onClick={onClose}
              disabled={busy}
            >
              Hủy
            </button>
            <button
              type="submit"
              className="role-btn role-btn--primary"
              disabled={busy}
            >
              {busy ? 'Đang lưu...' : 'Lưu vai trò'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

export function EditRoleModal({
  role,
  onClose,
  onSubmit,
}: {
  role: RoleItem;
  onClose: () => void;
  onSubmit: (id: string, data: UpdateRoleData) => Promise<void>;
}) {
  const [name, setName] = useState(role.name);
  const [description, setDescription] = useState(role.description);
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    setFormError(null);
    setFieldErrors({});

    const trimmedName = name.trim();
    if (!trimmedName) {
      setFieldErrors({ name: 'Tên vai trò không được để trống.' });
      return;
    }

    setBusy(true);
    try {
      await onSubmit(role.id, {
        name: trimmedName,
        description: description.trim() || undefined,
      });
      onClose();
    } catch (err) {
      if (err instanceof RoleApiError && err.fields) {
        const mapped: Record<string, string> = {};
        for (const [f, c] of Object.entries(err.fields)) {
          mapped[f] = translateRoleFieldError(f, c);
        }
        if (mapped.code) setFormError('Không thể lưu vai trò.');
        setFieldErrors(mapped);
      } else {
        setFormError(errorText(err, 'Không thể cập nhật vai trò.'));
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="role-modal-overlay" role="dialog" aria-modal="true" aria-labelledby="edit-role-title">
      <div className="role-modal">
        <div className="role-modal__header">
          <div>
            <h2 id="edit-role-title" className="role-modal__title">Sửa vai trò</h2>
          </div>
          <button
            type="button"
            className="role-modal__close-btn"
            aria-label="Đóng"
            onClick={onClose}
            disabled={busy}
          >
            <Icon name="close" size={20} />
          </button>
        </div>

        <form onSubmit={handleSubmit} noValidate>
          <div className="role-modal__body">
            {formError && (
              <div className="role-modal__banner role-modal__banner--error" role="alert">
                <Icon name="info" size={16} />
                <span>{formError}</span>
              </div>
            )}

            <div className="role-form-field">
              <label htmlFor="edit-role-name">
                Tên vai trò <span className="role-form-field__required">*</span>
              </label>
              <input
                id="edit-role-name"
                type="text"
                className={`role-input${fieldErrors.name ? ' is-invalid' : ''}`}
                value={name}
                onChange={(e) => setName(e.target.value)}
                disabled={busy}
                autoFocus
              />
              {fieldErrors.name && (
                <span className="role-form-field__error">{fieldErrors.name}</span>
              )}
            </div>

            <div className="role-form-field">
              <label htmlFor="edit-role-desc">Mô tả</label>
              <textarea
                id="edit-role-desc"
                className={`role-textarea${fieldErrors.description ? ' is-invalid' : ''}`}
                rows={3}
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                disabled={busy}
              />
              {fieldErrors.description && (
                <span className="role-form-field__error">{fieldErrors.description}</span>
              )}
            </div>

          </div>

          <div className="role-modal__footer">
            <button
              type="button"
              className="role-btn role-btn--secondary"
              onClick={onClose}
              disabled={busy}
            >
              Hủy
            </button>
            <button
              type="submit"
              className="role-btn role-btn--primary"
              disabled={busy}
            >
              {busy ? 'Đang lưu...' : 'Cập nhật'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

export function ConfirmPermissionsModal({
  role,
  onClose,
  onConfirm,
  busy,
}: {
  role: RoleItem;
  onClose: () => void;
  onConfirm: () => Promise<void>;
  busy?: boolean;
}) {
  return (
    <div className="role-modal-overlay" role="dialog" aria-modal="true" aria-labelledby="confirm-perm-title">
      <div className="role-modal role-modal--confirm">
        <div className="role-confirm__header">
          <div className="role-confirm__icon">
            <Icon name="triangleAlert" size={24} />
          </div>
          <button
            type="button"
            className="role-modal__close-btn"
            aria-label="Đóng"
            onClick={onClose}
            disabled={busy}
          >
            <Icon name="close" size={20} />
          </button>
        </div>

        <div className="role-confirm__body">
          <h2 id="confirm-perm-title" className="role-confirm__title">Xác nhận lưu phân quyền</h2>
          <p className="role-confirm__target">
            Áp dụng ngay cho {role.userCount} tài khoản đang giữ vai trò {role.name}?
          </p>
          <p className="role-confirm__note">
            Thay đổi có hiệu lực tức thì, bao gồm các phiên đăng nhập hiện tại.
          </p>
        </div>

        <div className="role-confirm__footer">
          <button
            type="button"
            className="role-btn role-btn--secondary"
            onClick={onClose}
            disabled={busy}
          >
            Hủy
          </button>
          <button
            type="button"
            className="role-btn role-btn--primary"
            onClick={onConfirm}
            disabled={busy}
          >
            {busy ? 'Đang áp dụng...' : 'Xác nhận áp dụng'}
          </button>
        </div>
      </div>
    </div>
  );
}
