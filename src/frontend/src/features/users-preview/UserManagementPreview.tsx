import { useState } from 'react';
import { Icon, type IconName } from '../../shared/ui/Icon';
import { UserPreviewDialog, type PreviewDialog, type PreviewState } from './UserPreviewDialog';
import { filterPreviewUsers, maskCitizenId, pagePreviewUsers, previewUsers,
  roleLabels, type PreviewRole, type PreviewStatus } from './usersPreviewData';
import './usersPreview.css';

const navigation: { label: string; icon: IconName; active?: boolean }[] = [
  { label: 'Tổng quan', icon: 'chart' },
  { label: 'Hợp đồng', icon: 'file' },
  { label: 'Bảng giá', icon: 'calculator' },
  { label: 'Sản lượng', icon: 'box' },
  { label: 'Quản lý người dùng', icon: 'users', active: true },
  { label: 'Vai trò & phân quyền', icon: 'shield' },
  { label: 'Nhật ký hoạt động', icon: 'settings' },
];

const total = previewUsers.length;
const active = previewUsers.filter(user => user.status === 'Active').length;
const locked = total - active;

export type DemoSessionControls = {
  displayName: string;
  onChangePassword: () => void;
  onLogout: () => void;
  logoutError: string;
};

function initials(name: string) {
  return name.split(' ').slice(-2).map(part => part[0]).join('').toLocaleUpperCase('vi');
}

export function UserManagementPreview({ sessionControls }: { sessionControls?: DemoSessionControls }) {
  const [query, setQuery] = useState('');
  const [status, setStatus] = useState<PreviewStatus | 'all'>('all');
  const [role, setRole] = useState<PreviewRole | 'all'>('all');
  const [page, setPage] = useState(1);
  const [dialog, setDialog] = useState<PreviewDialog | null>(null);
  const [previewState, setPreviewState] = useState<PreviewState>('default');
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const filtered = filterPreviewUsers(previewUsers, { query, status, role });
  const paged = pagePreviewUsers(filtered, page);
  const first = paged.total === 0 ? 0 : (paged.page - 1) * 10 + 1;
  const last = Math.min(paged.page * 10, paged.total);
  const showData = previewState !== 'loading' && previewState !== 'listError';
  const displayName = sessionControls?.displayName ?? 'Quản trị Demo';

  return <div className="users-preview">
    <div className="users-preview__shell" inert={Boolean(dialog)}>
      {sidebarOpen && <button className="users-preview__scrim" aria-label="Đóng điều hướng" onClick={() => setSidebarOpen(false)}/>}
      <aside className={`users-sidebar${sidebarOpen ? ' is-open' : ''}`}>
        <div className="users-sidebar__brand"><span className="users-sidebar__logo"><Icon name="box" size={20}/></span>
          <span><strong>ABC Logistics</strong><small>Business platform</small></span></div>
        <nav aria-label="Điều hướng hệ thống">
          <p className="users-sidebar__section">HỆ THỐNG</p>
          {navigation.map(item => <span key={item.label} className={`users-sidebar__item${item.active ? ' is-active' : ''}`}
            aria-current={item.active ? 'page' : undefined}><Icon name={item.icon} size={18}/>{item.label}</span>)}
        </nav>
        <div className="users-sidebar__account"><span className="users-sidebar__avatar">{initials(displayName)}</span>
          <span><strong>{displayName}</strong><small>{sessionControls ? 'Phiên đăng nhập demo' : 'Quản trị hệ thống'}</small></span></div>
      </aside>

      <div className="users-preview__workspace">
        <header className="users-topbar">
          <button className="users-topbar__menu" aria-label="Mở điều hướng" onClick={() => setSidebarOpen(true)}><Icon name="menu" size={20}/></button>
          <div className="users-topbar__crumb">Hệ thống <Icon name="chevronRight" size={15}/> <strong>Quản lý người dùng</strong></div>
          {sessionControls ? <div className="users-topbar__session">
            <span className="users-topbar__session-name">{displayName}</span>
            <button type="button" className="users-topbar__session-button" aria-label="Đổi mật khẩu" onClick={sessionControls.onChangePassword}>
              <Icon name="key" size={17}/><span>Đổi mật khẩu</span></button>
            <button type="button" className="users-topbar__session-button" aria-label="Đăng xuất" onClick={sessionControls.onLogout}>
              <Icon name="login" size={17}/><span>Đăng xuất</span></button>
          </div> : <div className="users-topbar__profile"><span className="users-topbar__profile-icon"><Icon name="user" size={18}/></span><span>{displayName}</span></div>}
        </header>

        <main className="users-content">
          <div className="users-preview__notice" role="note"><Icon name="info" size={17}/>
            <span><strong>Bản xem trước · Dữ liệu minh họa.</strong> Các thao tác thay đổi tài khoản chỉ hiển thị giao diện.</span>
            <label>Trạng thái minh họa <select value={previewState}
              onChange={event => setPreviewState(event.target.value as PreviewState)}>
              <option value="default">Danh sách</option><option value="loading">Đang tải</option>
              <option value="listError">Lỗi tải dữ liệu</option><option value="success">Thao tác thành công</option>
              <option value="actionError">Lỗi thao tác</option>
            </select></label>
          </div>
          {sessionControls?.logoutError && <div className="users-preview__auth-error" role="alert">{sessionControls.logoutError}</div>}
          <div className="users-content__heading">
            <div><h1>Quản lý tài khoản người dùng</h1><p>Theo dõi, tìm kiếm và quản lý tài khoản nhân sự trong hệ thống.</p></div>
          </div>

          <div className="users-summary" aria-label="Thống kê tài khoản">
            <div className="users-summary__item"><span className="users-summary__number">{total}</span><span>Tổng tài khoản</span></div>
            <div className="users-summary__item"><span className="users-summary__number users-summary__number--active">{active}</span><span>Đang hoạt động</span></div>
            <div className="users-summary__item"><span className="users-summary__number users-summary__number--locked">{locked}</span><span>Đã khóa</span></div>
          </div>

          <div className="users-toolbar">
            <label className="users-toolbar__search"><Icon name="search" size={18}/><input type="search" aria-label="Tìm người dùng"
              placeholder="Tìm theo tên, username, email, CCCD, SĐT..." value={query}
              onChange={event => { setQuery(event.target.value); setPage(1); }}/></label>
            <label className="users-toolbar__filter"><span>Trạng thái</span><select value={status}
              onChange={event => { setStatus(event.target.value as PreviewStatus | 'all'); setPage(1); }}>
              <option value="all">Tất cả</option><option value="Active">Hoạt động</option><option value="Locked">Đã khóa</option>
            </select></label>
            <label className="users-toolbar__filter"><span>Vai trò</span><select value={role}
              onChange={event => { setRole(event.target.value as PreviewRole | 'all'); setPage(1); }}>
              <option value="all">Tất cả vai trò</option>{Object.entries(roleLabels).map(([code, label]) => <option key={code} value={code}>{label}</option>)}
            </select></label>
            <button className="user-preview-primary users-toolbar__add" onClick={() => setDialog({ kind: 'create' })}><Icon name="plus" size={18}/>Thêm tài khoản mới</button>
          </div>

          <div className="users-table-shell">
            <div className="users-table-scroll" role="region" aria-label="Bảng tài khoản, có thể cuộn ngang" tabIndex={0}><table className="users-table">
              <thead><tr><th scope="col">Người dùng</th><th scope="col">Email</th><th scope="col">Số điện thoại</th>
                <th scope="col">CCCD</th><th scope="col">Vai trò</th><th scope="col">Trạng thái</th><th scope="col">Thao tác</th></tr></thead>
              <tbody>{showData && paged.items.map(user => <tr key={user.id}>
                <td><div className="users-table__person"><span className="users-table__avatar">{initials(user.fullName)}</span>
                  <span><strong>{user.fullName}</strong><small>{user.userName}</small></span></div></td>
                <td>{user.email}</td><td>{user.phoneNumber}</td><td className="users-table__id">{maskCitizenId(user.citizenId)}</td>
                <td><span className="users-table__role">{user.roles.map(item => roleLabels[item]).join(', ')}</span></td>
                <td><span className={`users-table__status users-table__status--${user.status.toLowerCase()}`}><span/>{user.status === 'Active' ? 'Hoạt động' : 'Đã khóa'}</span></td>
                <td>{user.roles.includes('ADMIN') ? <span className="users-table__protected">Tài khoản hệ thống</span>
                  : <div className="users-table__actions">
                    <button className="user-preview-icon-button" title={`Đặt lại mật khẩu ${user.userName}`}
                      aria-label={`Đặt lại mật khẩu ${user.userName}`} onClick={() => setDialog({ kind: 'reset', user })}><Icon name="key" size={17}/></button>
                    <button className="user-preview-icon-button" title={`${user.status === 'Active' ? 'Khóa' : 'Mở khóa'} tài khoản ${user.userName}`}
                      aria-label={`${user.status === 'Active' ? 'Khóa' : 'Mở khóa'} tài khoản ${user.userName}`}
                      onClick={() => setDialog({ kind: user.status === 'Active' ? 'lock' : 'unlock', user })}>
                      <Icon name={user.status === 'Active' ? 'lock' : 'unlock'} size={17}/></button>
                  </div>}</td>
              </tr>)}
              {previewState === 'loading' && <tr><td colSpan={7} className="users-table__empty" role="status"><Icon name="users" size={24}/>
                <strong>Đang tải danh sách tài khoản</strong><span>Trạng thái minh họa trong lúc chờ dữ liệu.</span></td></tr>}
              {previewState === 'listError' && <tr><td colSpan={7} className="users-table__empty" role="alert"><Icon name="info" size={24}/>
                <strong>Không tải được danh sách tài khoản</strong><span>Trạng thái minh họa khi máy chủ trả lỗi. Vui lòng thử lại.</span></td></tr>}
              {showData && paged.items.length === 0 && <tr><td colSpan={7} className="users-table__empty"><Icon name="search" size={24}/>
                <strong>Không tìm thấy người dùng</strong><span>Thử từ khóa hoặc bộ lọc khác.</span></td></tr>}
              </tbody>
            </table></div>
            <div className="users-pagination"><span>{showData ? `Hiển thị ${first}–${last} / ${paged.total} tài khoản` : 'Danh sách chưa sẵn sàng'}</span>
              {showData &&
              <div><button className="user-preview-icon-button" aria-label="Trang trước" disabled={paged.page === 1}
                onClick={() => setPage(paged.page - 1)}><Icon name="chevronLeft" size={18}/></button>
                <span>Trang {paged.page} / {paged.totalPages}</span>
                <button className="user-preview-icon-button" aria-label="Trang sau" disabled={paged.page === paged.totalPages}
                  onClick={() => setPage(paged.page + 1)}><Icon name="chevronRight" size={18}/></button></div>}
            </div>
          </div>
        </main>
      </div>
    </div>
    {dialog && <UserPreviewDialog dialog={dialog} previewState={previewState} onClose={() => setDialog(null)}/>}
  </div>;
}
