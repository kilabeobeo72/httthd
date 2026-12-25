import { PaperButton } from '../papers/PaperButton';
import { permissionLabel } from './permissionLabel';
import { useMemo, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import type { PermissionItem, RoleItem } from './roleGateway';

export function RoleCatalogGrid({
  roles,
  permissions = [],
  loading,
  error,
  onRetry,
  onCreateRole,
  onEditRole,
  onConfigurePermissions,
  onViewDetails,
  canManage = true,
  canAssignPermissions = true,
}: {
  roles: RoleItem[];
  permissions?: PermissionItem[];
  loading: boolean;
  error: string | null;
  onRetry: () => void;
  onCreateRole: () => void;
  onEditRole: (role: RoleItem) => void;
  onConfigurePermissions: (role: RoleItem) => void;
  onViewDetails: (role: RoleItem) => void;
  canManage?: boolean;
  canAssignPermissions?: boolean;
}) {
  const [search, setSearch] = useState('');
  const [filter, setFilter] = useState<'all' | 'system' | 'custom'>('all');

  const filteredRoles = useMemo(() => {
    return roles.filter((role) => {
      const q = search.trim().toLowerCase();
      const matchesSearch =
        !q ||
        role.name.toLowerCase().includes(q) ||
        role.description.toLowerCase().includes(q);

      if (!matchesSearch) return false;

      if (filter === 'system') return role.isSystem;
      if (filter === 'custom') return !role.isSystem;
      return true;
    });
  }, [roles, search, filter]);

  // Metrics
  const systemRoleCount = roles.filter((r) => r.isSystem).length;
  const totalUsersAssigned = roles.reduce((sum, r) => sum + r.userCount, 0);
  const protectedCount = roles.filter((r) => r.code === 'ADMIN').length;

  return (
    <div className="role-catalog-shell">
      {/* Page Heading */}
      <div className="role-catalog-header">
        <div className="role-catalog-header__info">
          <h1 className="sr-only">Quản lý Vai trò Hệ thống</h1>
        </div>
        {canManage && <button
          type="button"
          className="role-btn role-btn--primary"
          onClick={onCreateRole}
        >
          <Icon name="plus" size={16} />
          <span>Tạo vai trò mới</span>
        </button>}
      </div>

      {/* Catalog Overview Metrics */}
      <div className="role-overview-bar">
        <div className="role-overview-bar__metric">
          <strong>{roles.length}</strong>
          <span>vai trò hệ thống</span>
        </div>
        <div className="role-overview-bar__divider" />
        <div className="role-overview-bar__metric">
          <strong>{totalUsersAssigned}</strong>
          <span>nhân sự được phân vai trò</span>
        </div>
        <div className="role-overview-bar__divider" />
        <div className="role-overview-bar__metric">
          <strong>{protectedCount}</strong>
          <span>vai trò được bảo vệ</span>
        </div>
      </div>

      {/* Catalog Toolbar */}
      <div className="role-catalog-toolbar">
        <div className="role-catalog-toolbar__left">
          <span className="role-catalog-toolbar__title">Kết quả</span>
          <span className="role-catalog-toolbar__count">
            {String(filteredRoles.length).padStart(2, '0')}
          </span>
        </div>

        <div className="role-catalog-toolbar__controls">
          <div className="role-search-box">
            <Icon name="search" size={16} />
            <input
              type="search"
              aria-label="Tìm theo tên vai trò"
              placeholder="Tìm theo tên vai trò"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          </div>

          <label className="role-filter-box">
            <select
              aria-label="Lọc theo loại vai trò"
              value={filter}
              onChange={(e) => setFilter(e.target.value as 'all' | 'system' | 'custom')}
            >
              <option value="all">Tất cả vai trò</option>
              <option value="system">Vai trò hệ thống</option>
              <option value="custom">Vai trò tùy biến</option>
            </select>
          </label>
        </div>
      </div>

      {/* Error state */}
      {error && (
        <div className="role-catalog__error" role="alert">
          <Icon name="info" size={24} />
          <strong>Không thể tải danh sách vai trò</strong>
          <p>{error}</p>
          <button type="button" className="role-btn role-btn--secondary" onClick={onRetry}>
            Thử lại
          </button>
        </div>
      )}

      {/* Loading state */}
      {loading && !error && (
        <div className="role-catalog__loading" role="status">
          <Icon name="shield" size={32} />
          <p>Đang tải danh sách vai trò hệ thống...</p>
        </div>
      )}

      {/* Empty state */}
      {!loading && !error && filteredRoles.length === 0 && (
        <div className="role-catalog__empty">
          <Icon name="search" size={32} />
          <strong>Không tìm thấy vai trò phù hợp</strong>
        </div>
      )}

      {/* Role Cards Grid */}
      {!loading && !error && filteredRoles.length > 0 && (
        <div className="role-grid">
          {filteredRoles.map((role) => {
            const isAdmin = role.code === 'ADMIN';
            const badgeType = isAdmin ? 'core' : role.isSystem ? 'business' : 'custom';
            const badgeText = isAdmin ? 'Hệ thống' : role.isSystem ? 'Nghiệp vụ' : 'Tùy biến';

            return (
              <div key={role.id} className="role-card">
                <div className="role-card__top">
                  <div className={`role-card__icon role-card__icon--${badgeType}`}>
                    <Icon name={isAdmin ? 'shield' : 'users'} size={20} />
                  </div>
                  <span className={`role-card__badge role-card__badge--${badgeType}`}>
                    <span className="role-card__badge-dot" />
                    <span>{badgeText}</span>
                  </span>
                </div>

                <div className="role-card__details">
                  <h3 className="role-card__name">{role.name}</h3>
                  <p className="role-card__desc">
                    {role.description || 'Chưa có mô tả chi tiết chức năng.'}
                  </p>
                </div>

                <div className="role-card__stats">
                  <Icon name="users" size={16} />
                  <span>
                    {role.userCount} nhân sự | {role.permissions.length} quyền
                  </span>
                  {isAdmin && (
                    <span className="role-card__lock-icon" title="Vai trò hệ thống được bảo vệ">
                      <Icon name="lock" size={14} />
                    </span>
                  )}
                </div>

                <div className="role-card__actions">
                  <PaperButton paper={() => ({
                    title: 'Phiếu phân quyền', sections: [{ rows: [['Vai trò', role.name], ['Mô tả', role.description],
                      ['Số nhân sự', String(role.userCount)], ['Ngày xác nhận', '', 'Ngày xác nhận']] }],
                    table: { labels: ['Thứ tự', 'Quyền đã cấp'], widths: [64, 439],
                      rows: role.permissions.map((p, i) => [String(i + 1), permissions.find(item => item.code === p)?.name ?? permissionLabel(p)]) },
                    signatures: ['Người lập', 'Người phê duyệt'],
                  })} />
                  {isAdmin || !canManage && !canAssignPermissions ? (
                    <button
                      type="button"
                      className="role-btn role-btn--secondary role-btn--full"
                      onClick={() => onViewDetails(role)}
                    >
                      Xem chi tiết
                    </button>
                  ) : (
                    <>
                      {canAssignPermissions && <button
                        type="button"
                        className="role-btn role-btn--primary role-btn--flex"
                        onClick={() => onConfigurePermissions(role)}
                      >
                        Cấu hình phân quyền
                      </button>}
                      {canManage && <button
                        type="button"
                        className="role-btn role-btn--secondary role-btn--icon-text"
                        onClick={() => onEditRole(role)}
                        title={`Sửa thông tin vai trò ${role.name}`}
                      >
                        <Icon name="pencil" size={14} />
                        <span>Chỉnh sửa</span>
                      </button>}
                    </>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
