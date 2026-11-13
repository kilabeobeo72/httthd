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
import { AppSidebar } from '../../shared/ui/AppSidebar';
import './roleManagement.css';

export function RoleManagement({
  gateway = httpRoleGateway,
  sessionControls,
  onNavigateTab,
  grantedPermissions,
  visibleNavItems,
}: {
  gateway?: RoleGateway;
  sessionControls?: SessionControls;
  onNavigateTab?: (tab: string) => void;
  grantedPermissions?: readonly string[];
  visibleNavItems?: readonly string[];
}) {
  const canManage = grantedPermissions === undefined || grantedPermissions.includes('ROLE_MANAGE');
  const canAssignPermissions = grantedPermissions === undefined || grantedPermissions.includes('PERM_ASSIGN');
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
        <AppSidebar
          currentTab="roles"
          onNavigateTab={onNavigateTab}
          visibleItems={visibleNavItems}
          displayName={displayName}
          roleTitle={sessionControls ? 'Tài khoản đang đăng nhập' : 'Quản trị hệ thống'}
          sidebarOpen={sidebarOpen}
          onCloseSidebar={() => setSidebarOpen(false)}
        />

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
              canManage={canManage}
              canAssignPermissions={canAssignPermissions}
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
