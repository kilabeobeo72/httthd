import { Notification } from '../../shared/ui/Notification';
import { errorText } from '../userError';
import { personName } from '../displayText';
import { permissionLabel } from './permissionLabel';
import { useMemo, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import type { RoleItem } from './roleGateway';
import { RoleApiError } from './roleGateway';
import type { UserListItem } from '../users/userGateway';
import './roleManagement.css';

export function UserRoleAssignDrawer({
  user,
  roles,
  onClose,
  onSave,
}: {
  user: UserListItem;
  roles: RoleItem[];
  onClose: () => void;
  onSave: (userId: string, selectedRoleCodes: string[]) => Promise<void>;
}) {
  const assignableRoles = useMemo(
    () => roles.filter((r) => r.code !== 'ADMIN'),
    [roles],
  );

  const [selectedCodes, setSelectedCodes] = useState<string[]>(() => {
    return user.roles.filter((code) => code !== 'ADMIN');
  });

  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState(false);

  // Real-time union of permissions from selected roles
  const unionPermissions = useMemo(() => {
    const permSet = new Set<string>();
    for (const r of assignableRoles) {
      if (selectedCodes.includes(r.code)) {
        for (const p of r.permissions) {
          permSet.add(p);
        }
      }
    }
    return Array.from(permSet).sort();
  }, [assignableRoles, selectedCodes]);

  const selectedRoleNames = useMemo(() => {
    return assignableRoles
      .filter((r) => selectedCodes.includes(r.code))
      .map((r) => r.name);
  }, [assignableRoles, selectedCodes]);

  function toggleRole(code: string) {
    setSelectedCodes((prev) =>
      prev.includes(code) ? prev.filter((c) => c !== code) : [...prev, code],
    );
    setSuccess(false);
    setError(null);
  }

  async function handleSave() {
    setBusy(true);
    setError(null);
    setSuccess(false);
    try {
      await onSave(user.id, selectedCodes);
      setSuccess(true);
      setTimeout(() => {
        onClose();
      }, 1200);
    } catch (err) {
      setError(err instanceof RoleApiError ? errorText(err) : 'Không thể lưu gán vai trò.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="role-drawer-backdrop" onClick={onClose} role="dialog" aria-modal="true" aria-labelledby="drawer-title">
      <div className="role-drawer" onClick={(e) => e.stopPropagation()}>
        <div className="role-drawer__header">
          <div className="role-drawer__header-top">
            <h2 id="drawer-title" className="role-drawer__title">
              Gán vai trò: {personName(user.fullName)} ({user.userName})
            </h2>
            <button
              type="button"
              className="role-drawer__close-btn"
              aria-label="Đóng bảng gán vai trò"
              onClick={onClose}
              disabled={busy}
            >
              <Icon name="close" size={20} />
            </button>
          </div>
          <div className={`role-drawer__status-pill role-drawer__status-pill--${user.status.toLowerCase()}`}>
            <span className="role-drawer__status-dot" />
            <span>{user.status === 'Active' ? 'Hoạt động' : 'Đã khóa'}</span>
          </div>
        </div>

        <div className="role-drawer__body">
          {error && (
            <div className="role-modal__banner role-modal__banner--error" role="alert">
              <Icon name="info" size={16} />
              <span>{error}</span>
            </div>
          )}

          <div className="role-drawer__section">
            <div className="role-drawer__section-header">
              <h3 className="role-drawer__section-title">Chọn vai trò áp dụng</h3>
              <span className="role-drawer__selection-count">
                Đã chọn {selectedCodes.length} vai trò
              </span>
            </div>

            <div className="role-options-list">
              {assignableRoles.map((role) => {
                const isChecked = selectedCodes.includes(role.code);
                return (
                  <label
                    key={role.code}
                    className={`role-option-card${isChecked ? ' is-selected' : ''}`}
                  >
                    <input
                      type="checkbox"
                      className="role-checkbox"
                      checked={isChecked}
                      onChange={() => toggleRole(role.code)}
                      disabled={busy}
                    />
                    <div className="role-option-card__info">
                      <strong className="role-option-card__name">
                        {role.name}
                      </strong>
                      {role.description && (
                        <p className="role-option-card__desc">{role.description}</p>
                      )}
                    </div>
                  </label>
                );
              })}
            </div>
          </div>

          <div className="role-drawer__section">
            <div className="role-drawer__section-header">
              <h3 className="role-drawer__section-title">
              Quyền được cấp
              </h3>
            </div>
            <p className="role-drawer__section-subtitle">
              {unionPermissions.length > 0
                ? `${unionPermissions.length} quyền hợp nhất từ ${selectedRoleNames.join(' và ') || 'các vai trò đã chọn'}.`
                : 'Chưa có quyền nào.'}
            </p>

            {unionPermissions.length > 0 && (
              <div className="role-chips-grid">
                {unionPermissions.map((permCode) => (
                  <div key={permCode} className="role-perm-chip">
                    <Icon name="check" size={12} />
                    <span>{permissionLabel(permCode)}</span>
                  </div>
                ))}
              </div>
            )}
          </div>

          {success && <Notification message="Cập nhật thành công! Hiệu lực tức thì với phiên đăng nhập." onClose={() => setSuccess(false)} />}
        </div>

        <div className="role-drawer__footer">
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
            onClick={handleSave}
            disabled={busy}
          >
            {busy ? 'Đang lưu...' : 'Lưu gán vai trò'}
          </button>
        </div>
      </div>
    </div>
  );
}
