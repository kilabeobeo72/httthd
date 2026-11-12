import { useCallback, useEffect, useState } from 'react';
import { Icon, type IconName } from '../../shared/ui/Icon';
import { maskCitizenId, roleLabels } from '../users-preview/usersPreviewData';
import { httpUserGateway } from './httpUserGateway';
import { UserDialogs, type UserActionDialog } from './UserDialogs';
import type { CreateUserData, UserGateway, UserListItem, UserPage } from './userGateway';
import { UserRoleAssignDrawer } from '../roles/UserRoleAssignDrawer';
import type { RoleGateway, RoleItem } from '../roles/roleGateway';
import { httpRoleGateway } from '../roles/httpRoleGateway';
import './userManagement.css';

const navigation: { label: string; icon: IconName; active?: boolean }[] = [
  { label: 'Tổng quan', icon: 'chart' },
  { label: 'Hợp đồng', icon: 'file' },
  { label: 'Bảng giá', icon: 'calculator' },
  { label: 'Sản lượng', icon: 'box' },
  { label: 'Quản lý người dùng', icon: 'users', active: true },
  { label: 'Vai trò & phân quyền', icon: 'shield' },
  { label: 'Nhật ký hoạt động', icon: 'settings' },
];

export type SessionControls = {
  displayName: string;
  onChangePassword: () => void;
  onLogout: () => void;
  logoutError?: string;
};

function initials(name: string) {
  return name.split(' ').slice(-2).map((part) => part[0]).join('').toLocaleUpperCase('vi');
}

export function UserManagement({
  gateway = httpUserGateway,
  roleGateway = httpRoleGateway,
  sessionControls,
  onNavigateTab,
}: {
  gateway?: UserGateway;
  roleGateway?: RoleGateway;
  sessionControls?: SessionControls;
  onNavigateTab?: (tab: string) => void;
}) {
  const [query, setQuery] = useState('');
  const [status, setStatus] = useState<'all' | 'active' | 'locked'>('all');
  const [role, setRole] = useState<string>('all');
  const [page, setPage] = useState(1);
  const pageSize = 10;

  const [data, setData] = useState<UserPage | null>(null);
  const [loading, setLoading] = useState(false);
  const [listError, setListError] = useState<string | null>(null);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);
  const [dialog, setDialog] = useState<UserActionDialog | null>(null);
  const [assigningUser, setAssigningUser] = useState<UserListItem | null>(null);
  const [availableRoles, setAvailableRoles] = useState<RoleItem[]>([]);
  const [sidebarOpen, setSidebarOpen] = useState(false);

  useEffect(() => {
    roleGateway.listRoles().then(setAvailableRoles).catch(() => {});
  }, [roleGateway]);

  const displayName = sessionControls?.displayName ?? 'Quản trị hệ thống';

  const loadUsers = useCallback(async () => {
    setLoading(true);
    setListError(null);
    try {
      const result = await gateway.list({
        page,
        pageSize,
        search: query.trim() || undefined,
        status: status !== 'all' ? status : undefined,
        role: role !== 'all' ? role : undefined,
      });
      setData(result);
    } catch (error) {
      setListError(error instanceof Error ? error.message : 'Không thể tải danh sách tài khoản.');
      setData(null);
    } finally {
      setLoading(false);
    }
  }, [gateway, page, pageSize, query, status, role]);

  useEffect(() => {
    loadUsers();
  }, [loadUsers]);

  const total = data?.totalCount ?? 0;
  const activeCount = data?.items.filter((item) => item.status === 'Active').length ?? 0;
  const lockedCount = data?.items.filter((item) => item.status === 'Locked').length ?? 0;

  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / pageSize)) : 1;
  const first = total === 0 ? 0 : (page - 1) * pageSize + 1;
  const last = Math.min(page * pageSize, total);

  async function handleCreate(createData: CreateUserData) {
    const created = await gateway.create(createData);
    setBanner({ type: 'success', message: `Đã tạo tài khoản ${created.userName} thành công.` });
    await loadUsers();
  }

  async function handleLock(id: string, reasonText: string) {
    await gateway.lock(id, reasonText);
    setBanner({ type: 'success', message: 'Đã khóa tài khoản thành công.' });
    await loadUsers();
  }

  async function handleUnlock(id: string, reasonText?: string) {
    await gateway.unlock(id, reasonText);
    setBanner({ type: 'success', message: 'Đã mở khóa tài khoản thành công.' });
    await loadUsers();
  }

  async function handleResetPassword(id: string, newPasswordText: string) {
    await gateway.resetPassword(id, newPasswordText);
    setBanner({
      type: 'success',
      message: 'Đã đặt lại mật khẩu thành công. Tài khoản đã được mở khóa (nếu bị khóa) và các phiên cũ đã được thu hồi.',
    });
    await loadUsers();
  }

  return (
    <div className="users-preview">
      <div className="users-preview__shell" inert={Boolean(dialog) || Boolean(assigningUser)}>
        {sidebarOpen && (
          <button
            className="users-preview__scrim"
            aria-label="Đóng điều hướng"
            onClick={() => setSidebarOpen(false)}
          />
        )}
        <aside className={`users-sidebar${sidebarOpen ? ' is-open' : ''}`}>
          <div className="users-sidebar__brand">
            <span className="users-sidebar__logo">
              <Icon name="box" size={20} />
            </span>
            <span>
              <strong>ABC Logistics</strong>
              <small>Business platform</small>
            </span>
          </div>
          <nav aria-label="Điều hướng hệ thống">
            <p className="users-sidebar__section">HỆ THỐNG</p>
            {navigation.map((item) => (
              <span
                key={item.label}
                className={`users-sidebar__item${item.active ? ' is-active' : ''}`}
                aria-current={item.active ? 'page' : undefined}
                onClick={() => {
                  if (item.label === 'Vai trò & phân quyền') {
                    onNavigateTab?.('roles');
                  }
                }}
              >
                <Icon name={item.icon} size={18} />
                {item.label}
              </span>
            ))}
          </nav>
          <div className="users-sidebar__account">
            <span className="users-sidebar__avatar">{initials(displayName)}</span>
            <span>
              <strong>{displayName}</strong>
              <small>{sessionControls ? 'Tài khoản đang đăng nhập' : 'Quản trị hệ thống'}</small>
            </span>
          </div>
        </aside>

        <div className="users-preview__workspace">
          <header className="users-topbar">
            <button
              className="users-topbar__menu"
              aria-label="Mở điều hướng"
              onClick={() => setSidebarOpen(true)}
            >
              <Icon name="menu" size={20} />
            </button>
            <div className="users-topbar__crumb">
              Hệ thống <Icon name="chevronRight" size={15} /> <strong>Quản lý người dùng</strong>
            </div>
            {sessionControls ? (
              <div className="users-topbar__session">
                <span className="users-topbar__session-name">{displayName}</span>
                <button
                  type="button"
                  className="users-topbar__session-button"
                  aria-label="Đổi mật khẩu"
                  onClick={sessionControls.onChangePassword}
                >
                  <Icon name="key" size={17} />
                  <span>Đổi mật khẩu</span>
                </button>
                <button
                  type="button"
                  className="users-topbar__session-button"
                  aria-label="Đăng xuất"
                  onClick={sessionControls.onLogout}
                >
                  <Icon name="login" size={17} />
                  <span>Đăng xuất</span>
                </button>
              </div>
            ) : (
              <div className="users-topbar__profile">
                <span className="users-topbar__profile-icon">
                  <Icon name="user" size={18} />
                </span>
                <span>{displayName}</span>
              </div>
            )}
          </header>

          <main className="users-content">
            {banner && (
              <div
                className={
                  banner.type === 'success'
                    ? 'user-management__banner-success'
                    : 'user-management__banner-error'
                }
                role={banner.type === 'success' ? 'status' : 'alert'}
              >
                <span>{banner.message}</span>
                <button
                  type="button"
                  className="user-management__banner-close"
                  aria-label="Đóng thông báo"
                  onClick={() => setBanner(null)}
                >
                  ✕
                </button>
              </div>
            )}

            {sessionControls?.logoutError && (
              <div className="users-preview__auth-error" role="alert">
                {sessionControls.logoutError}
              </div>
            )}

            <div className="users-content__heading">
              <div>
                <h1>Quản lý tài khoản người dùng</h1>
                <p>Theo dõi, tìm kiếm và quản lý tài khoản nhân sự trong hệ thống.</p>
              </div>
            </div>

            <div className="users-summary" aria-label="Thống kê tài khoản">
              <div className="users-summary__item">
                <span className="users-summary__number">{total}</span>
                <span>Tổng tài khoản</span>
              </div>
              <div className="users-summary__item">
                <span className="users-summary__number users-summary__number--active">{activeCount}</span>
                <span>Đang hoạt động (trang này)</span>
              </div>
              <div className="users-summary__item">
                <span className="users-summary__number users-summary__number--locked">{lockedCount}</span>
                <span>Đã khóa (trang này)</span>
              </div>
            </div>

            <div className="users-toolbar">
              <label className="users-toolbar__search">
                <Icon name="search" size={18} />
                <input
                  type="search"
                  aria-label="Tìm người dùng"
                  placeholder="Tìm theo tên, username, email, CCCD, SĐT..."
                  value={query}
                  onChange={(event) => {
                    setQuery(event.target.value);
                    setPage(1);
                  }}
                />
              </label>
              <label className="users-toolbar__filter">
                <span>Trạng thái</span>
                <select
                  aria-label="Lọc theo trạng thái"
                  value={status}
                  onChange={(event) => {
                    setStatus(event.target.value as 'all' | 'active' | 'locked');
                    setPage(1);
                  }}
                >
                  <option value="all">Tất cả</option>
                  <option value="active">Hoạt động</option>
                  <option value="locked">Đã khóa</option>
                </select>
              </label>
              <label className="users-toolbar__filter">
                <span>Vai trò</span>
                <select
                  aria-label="Lọc theo vai trò"
                  value={role}
                  onChange={(event) => {
                    setRole(event.target.value);
                    setPage(1);
                  }}
                >
                  <option value="all">Tất cả vai trò</option>
                  {Object.entries(roleLabels).map(([code, label]) => (
                    <option key={code} value={code}>
                      {label}
                    </option>
                  ))}
                </select>
              </label>
              <button
                className="user-preview-primary users-toolbar__add"
                onClick={() => setDialog({ kind: 'create' })}
              >
                <Icon name="plus" size={18} />
                Thêm tài khoản mới
              </button>
            </div>

            <div className="users-table-shell">
              <div
                className="users-table-scroll"
                role="region"
                aria-label="Bảng tài khoản, có thể cuộn ngang"
                tabIndex={0}
              >
                <table className="users-table">
                  <thead>
                    <tr>
                      <th scope="col">Người dùng</th>
                      <th scope="col">Email</th>
                      <th scope="col">Số điện thoại</th>
                      <th scope="col">CCCD</th>
                      <th scope="col">Vai trò</th>
                      <th scope="col">Trạng thái</th>
                      <th scope="col">Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {loading && (
                      <tr>
                        <td colSpan={7} className="users-table__empty" role="status">
                          <Icon name="users" size={24} />
                          <strong>Đang tải danh sách tài khoản</strong>
                          <span>Vui lòng chờ trong giây lát...</span>
                        </td>
                      </tr>
                    )}

                    {!loading && listError && (
                      <tr>
                        <td colSpan={7} className="users-table__empty" role="alert">
                          <Icon name="info" size={24} />
                          <strong>Không tải được danh sách tài khoản</strong>
                          <span>{listError}</span>
                          <button
                            type="button"
                            className="user-preview-secondary"
                            style={{ marginTop: 12 }}
                            onClick={() => loadUsers()}
                          >
                            Thử lại
                          </button>
                        </td>
                      </tr>
                    )}

                    {!loading && !listError && data && data.items.length === 0 && (
                      <tr>
                        <td colSpan={7} className="users-table__empty">
                          <Icon name="search" size={24} />
                          <strong>Không tìm thấy người dùng</strong>
                          <span>Thử từ khóa hoặc bộ lọc khác.</span>
                        </td>
                      </tr>
                    )}

                    {!loading &&
                      !listError &&
                      data &&
                      data.items.map((user) => (
                        <tr key={user.id}>
                          <td>
                            <div className="users-table__person">
                              <span className="users-table__avatar">{initials(user.fullName)}</span>
                              <span>
                                <strong>{user.fullName}</strong>
                                <small>{user.userName}</small>
                              </span>
                            </div>
                          </td>
                          <td>{user.email}</td>
                          <td>{user.phoneNumber}</td>
                          <td className="users-table__id">{maskCitizenId(user.citizenId)}</td>
                          <td>
                            <span className="users-table__role">
                              {user.roles.length > 0
                                ? user.roles
                                    .map(
                                      (r) =>
                                        roleLabels[r as keyof typeof roleLabels] ?? r,
                                    )
                                    .join(', ')
                                : 'Chưa phân vai trò'}
                            </span>
                          </td>
                          <td>
                            <span
                              className={`users-table__status users-table__status--${user.status.toLowerCase()}`}
                            >
                              <span />
                              {user.status === 'Active' ? 'Hoạt động' : 'Đã khóa'}
                            </span>
                          </td>
                          <td>
                            {user.isAdmin ? (
                              <span className="users-table__protected">Tài khoản hệ thống</span>
                            ) : (
                              <div className="users-table__actions">
                                <button
                                  className="user-preview-icon-button"
                                  title={`Gán vai trò ${user.userName}`}
                                  aria-label={`Gán vai trò ${user.userName}`}
                                  onClick={() => setAssigningUser(user)}
                                >
                                  <Icon name="shield" size={17} />
                                </button>
                                <button
                                  className="user-preview-icon-button"
                                  title={`Đặt lại mật khẩu ${user.userName}`}
                                  aria-label={`Đặt lại mật khẩu ${user.userName}`}
                                  onClick={() => setDialog({ kind: 'reset', user })}
                                >
                                  <Icon name="key" size={17} />
                                </button>
                                <button
                                  className="user-preview-icon-button"
                                  title={
                                    user.status === 'Active'
                                      ? `Khóa tài khoản ${user.userName}`
                                      : `Mở khóa tài khoản ${user.userName}`
                                  }
                                  aria-label={
                                    user.status === 'Active'
                                      ? `Khóa tài khoản ${user.userName}`
                                      : `Mở khóa tài khoản ${user.userName}`
                                  }
                                  onClick={() =>
                                    setDialog({
                                      kind: user.status === 'Active' ? 'lock' : 'unlock',
                                      user,
                                    })
                                  }
                                >
                                  <Icon
                                    name={user.status === 'Active' ? 'lock' : 'unlock'}
                                    size={17}
                                  />
                                </button>
                              </div>
                            )}
                          </td>
                        </tr>
                      ))}
                  </tbody>
                </table>
              </div>

              <div className="users-pagination">
                <span>
                  {data && !loading && !listError
                    ? `Hiển thị ${first}–${last} / ${total} tài khoản`
                    : 'Danh sách chưa sẵn sàng'}
                </span>
                {data && !loading && !listError && totalPages > 1 && (
                  <div>
                    <button
                      className="user-preview-icon-button"
                      aria-label="Trang trước"
                      disabled={page <= 1}
                      onClick={() => setPage((p) => Math.max(1, p - 1))}
                    >
                      <Icon name="chevronLeft" size={18} />
                    </button>
                    <span>
                      Trang {page} / {totalPages}
                    </span>
                    <button
                      className="user-preview-icon-button"
                      aria-label="Trang sau"
                      disabled={page >= totalPages}
                      onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                    >
                      <Icon name="chevronRight" size={18} />
                    </button>
                  </div>
                )}
              </div>
            </div>
          </main>
        </div>
      </div>

      {dialog && (
        <UserDialogs
          dialog={dialog}
          onClose={() => setDialog(null)}
          onCreate={handleCreate}
          onLock={handleLock}
          onUnlock={handleUnlock}
          onResetPassword={handleResetPassword}
        />
      )}

      {assigningUser && (
        <UserRoleAssignDrawer
          user={assigningUser}
          roles={availableRoles}
          onClose={() => setAssigningUser(null)}
          onSave={async (userId, roleCodes) => {
            await roleGateway.assignUserRoles(userId, roleCodes);
            setBanner({
              type: 'success',
              message: `Đã cập nhật vai trò cho người dùng ${assigningUser.userName} thành công.`,
            });
            await loadUsers();
          }}
        />
      )}
    </div>
  );
}
