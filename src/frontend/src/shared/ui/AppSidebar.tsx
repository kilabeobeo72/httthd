import { Icon, type IconName } from './Icon';
import './appSidebar.css';

export type NavItem = {
  id: string;
  label: string;
  icon: IconName;
};

export type NavSection = {
  title: string;
  items: NavItem[];
};

export const APP_NAV_SECTIONS: NavSection[] = [
  {
    title: 'KHÔNG GIAN LÀM VIỆC',
    items: [
      { id: 'approvals', label: 'Công việc của tôi', icon: 'check' },
      { id: 'overview', label: 'Tổng quan', icon: 'chart' },
      { id: 'customers', label: 'Khách hàng', icon: 'building' },
      { id: 'contracts', label: 'Hợp đồng', icon: 'file' },
      { id: 'payments', label: 'Thanh toán', icon: 'calculator' },
      { id: 'signing', label: 'Ký & phát hành', icon: 'save' },
      { id: 'assistant', label: 'Trợ lý tiến độ', icon: 'file' },
      { id: 'prices', label: 'Bảng giá', icon: 'calculator' },
      { id: 'volume', label: 'Sản lượng', icon: 'box' },
    ],
  },
  {
    title: 'QUẢN TRỊ HỆ THỐNG',
    items: [
      { id: 'users', label: 'Quản lý người dùng', icon: 'users' },
      { id: 'roles', label: 'Vai trò & phân quyền', icon: 'shield' },
      { id: 'workflow', label: 'Cấu hình phê duyệt', icon: 'settings' },
      { id: 'audit', label: 'Nhật ký hoạt động', icon: 'settings' },
    ],
  },
];

function getInitials(name: string): string {
  if (!name) return 'AD';
  const parts = name.trim().split(/\s+/);
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return (parts[parts.length - 2][0] + parts[parts.length - 1][0]).toUpperCase();
}

export type AppSidebarProps = {
  currentTab: 'users' | 'roles' | string;
  onNavigateTab?: (tab: string) => void;
  displayName?: string;
  roleTitle?: string;
  sidebarOpen: boolean;
  onCloseSidebar: () => void;
  visibleItems?: readonly string[];
};

export function AppSidebar({
  currentTab,
  onNavigateTab,
  displayName = 'Quản trị hệ thống',
  roleTitle = 'Quản trị viên',
  sidebarOpen,
  onCloseSidebar,
  visibleItems,
}: AppSidebarProps) {
  const handleItemClick = (id: string) => {
    onCloseSidebar();
    if (id !== currentTab || ['approvals', 'contracts', 'prices', 'payments', 'volume'].includes(id)) {
      onNavigateTab?.(id);
    }
  };

  return (
    <>
      {sidebarOpen && (
        <div
          className="app-sidebar-scrim"
          aria-label="Đóng điều hướng"
          role="button"
          tabIndex={0}
          onClick={onCloseSidebar}
          onKeyDown={(e) => {
            if (e.key === 'Escape' || e.key === 'Enter') onCloseSidebar();
          }}
        />
      )}
      <aside
        className={`app-sidebar${sidebarOpen ? ' is-open' : ''}`}
        aria-label="Điều hướng chính hệ thống"
      >
        {/* Brand */}
        <div className="app-sidebar__brand">
          <div className="app-sidebar__logo" aria-hidden="true">
            <Icon name="box" size={20} />
          </div>
          <div className="app-sidebar__brand-text">
            <strong>ABC Logistics</strong>
            <small>QUẢN TRỊ KINH DOANH</small>
          </div>
        </div>

        {/* Navigation Sections */}
        <nav className="app-sidebar__nav" aria-label="Danh mục chức năng">
          {APP_NAV_SECTIONS.map((section) => ({
            ...section,
            items: section.items.filter((item) => !visibleItems || visibleItems.includes(item.id)),
          })).filter((section) => section.items.length > 0).map((section) => (
            <div key={section.title} className="app-sidebar__section-group">
              <p className="app-sidebar__section">{section.title}</p>
              <div className="app-sidebar__items">
                {section.items.map((item) => {
                  const isActive = item.id === currentTab;
                  return (
                    <button
                      key={item.id}
                      type="button"
                      className={`app-sidebar__item${isActive ? ' is-active' : ''}`}
                      aria-current={isActive ? 'page' : undefined}
                      onClick={() => handleItemClick(item.id)}
                    >
                      <Icon name={item.icon} size={18} />
                      <span>{item.label}</span>
                    </button>
                  );
                })}
              </div>
            </div>
          ))}
        </nav>

        {/* Account Footer */}
        <div className="app-sidebar__footer">
          <div className="app-sidebar__account">
            <span className="app-sidebar__avatar" aria-hidden="true">
              {getInitials(displayName)}
            </span>
            <div className="app-sidebar__account-info">
              <strong title={displayName}>{displayName}</strong>
              {roleTitle && roleTitle !== displayName && <small>{roleTitle}</small>}
            </div>
          </div>
        </div>
      </aside>
    </>
  );
}
