import { useCallback, useEffect, useState } from 'react';
import { Icon, type IconName } from '../../shared/ui/Icon';
import type { SessionControls } from '../users/UserManagement';
import { CreateRoleModal, EditRoleModal } from './RoleModals';
import { RoleCatalogGrid } from './RoleCatalogGrid';
import { RolePermissionsMatrix } from './RolePermissionsMatrix';
import type {
  CreateRoleData,
  PermissionItem,
  RoleGateway,
  RoleItem,
  UpdateRoleData,
} from './roleGateway';
import { httpRoleGateway } from './httpRoleGateway';
import './roleManagement.css';

const navigation: { label: string; icon: IconName; id: string }[] = [
  { label: 'Tổng quan', icon: 'chart', id: 'overview' },
  { label: 'Hợp đồng', icon: 'file', id: 'contracts' },
  { label: 'Bảng giá', icon: 'calculator', id: 'prices' },
  { label: 'Sản lượng', icon: 'box', id: 'volume' },
  { label: 'Quản lý người dùng', icon: 'users', id: 'users' },
  { label: 'Vai trò & phân quyền', icon: 'shield', id: 'roles' },
  { label: 'Nhật ký hoạt động', icon: 'settings', id: 'audit' },
];

function initials(name: string) {
  return name.split(' ').slice(-2).map((p) => p[0]).join('').toLocaleUpperCase('vi');
}

export function RoleManagement({
  gateway = httpRoleGateway,
  sessionControls,
  onNavigateTab,
}: {
  gateway?: RoleGateway;
  sessionControls?: SessionControls;
  onNavigateTab?: (tab: string) => void;
}) {
  const [roles, setRoles] = useState<RoleItem[]>([]);
  const [permissions, setPermissions] = useState<PermissionItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);

  // Sub-views
  const [activeConfigRole, setActiveConfigRole] = useState<RoleItem | null>(null);
  const [createModalOpen, setCreateModalOpen] = useState(false);
  const [editRole, setEditRole] = useState<RoleItem | null>(null);
  const [viewRole, setViewRole] = useState<RoleItem | null>(null);
  const [sidebarOpen, setSidebarOpen] = useState(false);

  const displayName = sessionControls?.displayName ?? 'Quản trị hệ thống';

  const loadData = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [fetchedRoles, fetchedPermissions] = await Promise.all([
        gateway.listRoles(),
        gateway.listPermissions(),
      ]);
      setRoles(fetchedRoles);
      setPermissions(fetchedPermissions);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không thể tải dữ liệu vai trò.');
    } finally {
      setLoading(false);
    }
  }, [gateway]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  async function handleCreateRole(data: CreateRoleData) {
    const created = await gateway.createRole(data);
    setBanner({
      type: 'success',
      message: `Đã tạo vai trò ${created.name} (${created.code}) thành công.`,
    });
    await loadData();
  }

  async function handleUpdateRole(id: string, data: UpdateRoleData) {
    const updated = await gateway.updateRole(id, data);
    setBanner({
      type: 'success',
      message: `Đã cập nhật thông tin vai trò ${updated.code} thành công.`,
    });
    await loadData();
  }

  async function handleSavePermissions(roleId: string, perms: string[]) {
    await gateway.assignPermissions(roleId, perms);
    await loadData();
    // Update local activeConfigRole if still viewing
    setActiveConfigRole((prev) => (prev && prev.id === roleId ? { ...prev, permissions: perms } : prev));
  }

  const isModalActive = createModalOpen || Boolean(editRole) || Boolean(viewRole);

  return (
    <div className="role-management-page">
      <div className="role-shell" inert={isModalActive}>
        {sidebarOpen && (
          <button
            className="role-sidebar__scrim"
            aria-label="Đóng điều hướng"
            onClick={() => setSidebarOpen(false)}
          />
        )}

        {/* Sidebar */}
        <aside className={`role-sidebar${sidebarOpen ? ' is-open' : ''}`}>
          <div className="role-sidebar__brand">
            <span className="role-sidebar__logo">
              <Icon name="box" size={20} />
            </span>
            <span>
              <strong>ABC Logistics</strong>
              <small>ENTERPRISE PLATFORM</small>
            </span>
          </div>

          <nav aria-label="Điều hướng hệ thống">
            <p className="role-sidebar__section">KHÔNG GIAN LÀM VIỆC</p>
            {navigation.slice(0, 4).map((item) => (
              <span
                key={item.id}
                className="role-sidebar__item"
                onClick={() => onNavigateTab?.(item.id)}
              >
                <Icon name={item.icon} size={18} />
                {item.label}
              </span>
            ))}

            <p className="role-sidebar__section" style={{ marginTop: 24 }}>
              QUẢN TRỊ HỆ THỐNG
            </p>
            {navigation.slice(4).map((item) => {
              const isActive = item.id === 'roles';
              return (
                <span
                  key={item.id}
                  className={`role-sidebar__item${isActive ? ' is-active' : ''}`}
                  aria-current={isActive ? 'page' : undefined}
                  onClick={() => onNavigateTab?.(item.id)}
                >
                  <Icon name={item.icon} size={18} />
                  {item.label}
                </span>
              );
            })}
          </nav>

          <div className="role-sidebar__footer">
            <div className="role-sidebar__account">
              <span className="role-sidebar__avatar">{initials(displayName)}</span>
              <div className="role-sidebar__account-info">
                <strong>{displayName}</strong>
                <small>Quản trị viên</small>
              </div>
            </div>
          </div>
        </aside>

        {/* Main Content Area */}
        <div className="role-main-area">
          {/* Topbar */}
          <header className="role-topbar">
            <button
              type="button"
              className="role-topbar__menu-btn"
              aria-label="Mở menu điều hướng"
              onClick={() => setSidebarOpen(true)}
            >
              <Icon name="menu" size={20} />
            </button>

            <div className="role-topbar__env">
              <span className="role-topbar__dot" />
              <span>Hệ thống nội bộ</span>
            </div>

            <div className="role-topbar__actions">
              {sessionControls && (
                <>
                  <button
                    type="button"
                    className="role-topbar__action-link"
                    onClick={sessionControls.onChangePassword}
                  >
                    Đổi mật khẩu
                  </button>
                  <button
                    type="button"
                    className="role-topbar__action-link role-topbar__action-link--danger"
                    onClick={sessionControls.onLogout}
                  >
                    Đăng xuất
                  </button>
                </>
              )}
            </div>
          </header>

          {/* Banner */}
          {banner && (
            <div
              className={`role-modal__banner role-modal__banner--${banner.type} role-banner-sticky`}
              role={banner.type === 'error' ? 'alert' : 'status'}
            >
              <Icon name={banner.type === 'error' ? 'info' : 'check'} size={18} />
              <span>{banner.message}</span>
              <button
                type="button"
                className="role-banner__close"
                onClick={() => setBanner(null)}
                aria-label="Đóng thông báo"
              >
                <Icon name="close" size={14} />
              </button>
            </div>
          )}

          {/* View: Permissions Matrix or Role Catalog */}
          {activeConfigRole ? (
            <RolePermissionsMatrix
              role={activeConfigRole}
              permissions={permissions}
              onBack={() => setActiveConfigRole(null)}
              onSave={handleSavePermissions}
            />
          ) : (
            <RoleCatalogGrid
              roles={roles}
              loading={loading}
              error={error}
              onRetry={loadData}
              onCreateRole={() => setCreateModalOpen(true)}
              onEditRole={(r) => setEditRole(r)}
              onConfigurePermissions={(r) => setActiveConfigRole(r)}
              onViewDetails={(r) => setViewRole(r)}
            />
          )}
        </div>
      </div>

      {/* Modals */}
      {createModalOpen && (
        <CreateRoleModal
          onClose={() => setCreateModalOpen(false)}
          onSubmit={handleCreateRole}
        />
      )}

      {editRole && (
        <EditRoleModal
          role={editRole}
          onClose={() => setEditRole(null)}
          onSubmit={handleUpdateRole}
        />
      )}

      {viewRole && (
        <div className="role-modal-overlay" role="dialog" aria-modal="true" aria-labelledby="view-role-title">
          <div className="role-modal">
            <div className="role-modal__header">
              <div>
                <h2 id="view-role-title" className="role-modal__title">
                  Chi tiết vai trò {viewRole.code}
                </h2>
                <p className="role-modal__subtitle">Vai trò hệ thống được bảo vệ.</p>
              </div>
              <button
                type="button"
                className="role-modal__close-btn"
                aria-label="Đóng"
                onClick={() => setViewRole(null)}
              >
                <Icon name="close" size={20} />
              </button>
            </div>
            <div className="role-modal__body">
              <div className="role-form-field">
                <label>Tên vai trò</label>
                <div className="role-input-readonly">
                  <span>{viewRole.name}</span>
                </div>
              </div>
              <div className="role-form-field">
                <label>Mô tả</label>
                <div className="role-input-readonly">
                  <span>{viewRole.description}</span>
                </div>
              </div>
              <div className="role-form-field">
                <label>Quyền hạn đã cấp ({viewRole.permissions.length} quyền)</label>
                <div className="role-chips-grid" style={{ maxHeight: 200, overflowY: 'auto' }}>
                  {viewRole.permissions.map((p) => (
                    <div key={p} className="role-perm-chip">
                      <Icon name="check" size={12} />
                      <span>{p}</span>
                    </div>
                  ))}
                </div>
              </div>
            </div>
            <div className="role-modal__footer">
              <button
                type="button"
                className="role-btn role-btn--primary"
                onClick={() => setViewRole(null)}
              >
                Đóng
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
