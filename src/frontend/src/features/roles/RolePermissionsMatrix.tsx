import { useMemo, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import type { PermissionItem, RoleItem } from './roleGateway';
import { ConfirmPermissionsModal } from './RoleModals';

export function RolePermissionsMatrix({
  role,
  permissions,
  onBack,
  onSave,
}: {
  role: RoleItem;
  permissions: PermissionItem[];
  onBack: () => void;
  onSave: (roleId: string, permissions: string[]) => Promise<void>;
}) {
  const [selected, setSelected] = useState<Set<string>>(() => new Set(role.permissions));
  const [search, setSearch] = useState('');
  const [collapsedModules, setCollapsedModules] = useState<Set<string>>(new Set());
  const [showConfirm, setShowConfirm] = useState(false);
  const [busy, setBusy] = useState(false);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);

  // Group permissions by module
  const modules = useMemo(() => {
    const map = new Map<string, PermissionItem[]>();
    for (const p of permissions) {
      const list = map.get(p.module) ?? [];
      list.push(p);
      map.set(p.module, list);
    }
    return Array.from(map.entries()).map(([moduleName, items]) => ({
      name: moduleName,
      items,
    }));
  }, [permissions]);

  // Filter modules/permissions based on search
  const filteredModules = useMemo(() => {
    const q = search.trim().toLowerCase();
    if (!q) return modules;
    return modules
      .map((mod) => {
        const matchesModName = mod.name.toLowerCase().includes(q);
        const filteredItems = mod.items.filter(
          (item) =>
            matchesModName ||
            item.code.toLowerCase().includes(q) ||
            item.name.toLowerCase().includes(q),
        );
        return { name: mod.name, items: filteredItems };
      })
      .filter((mod) => mod.items.length > 0);
  }, [modules, search]);

  const totalPermissions = permissions.length;
  const grantedCount = selected.size;

  function togglePermission(code: string) {
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(code)) next.delete(code);
      else next.add(code);
      return next;
    });
    setBanner(null);
  }

  function toggleModule(mod: { name: string; items: PermissionItem[] }) {
    const allSelected = mod.items.every((item) => selected.has(item.code));
    setSelected((prev) => {
      const next = new Set(prev);
      if (allSelected) {
        for (const item of mod.items) next.delete(item.code);
      } else {
        for (const item of mod.items) next.add(item.code);
      }
      return next;
    });
    setBanner(null);
  }

  function toggleCollapse(moduleName: string) {
    setCollapsedModules((prev) => {
      const next = new Set(prev);
      if (next.has(moduleName)) next.delete(moduleName);
      else next.add(moduleName);
      return next;
    });
  }

  async function handleConfirmSave() {
    setBusy(true);
    setBanner(null);
    try {
      await onSave(role.id, Array.from(selected));
      setShowConfirm(false);
      setBanner({
        type: 'success',
        message: `Đã lưu phân quyền cho vai trò ${role.code} thành công. Hiệu lực tức thì toàn hệ thống.`,
      });
    } catch (err) {
      setShowConfirm(false);
      setBanner({
        type: 'error',
        message: err instanceof Error ? err.message : 'Không thể lưu phân quyền.',
      });
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="role-matrix-shell">
      <div className="role-matrix-content">
        {/* Breadcrumb & Back button */}
        <div className="role-matrix-top-nav">
          <button
            type="button"
            className="role-back-nav-btn"
            onClick={onBack}
            aria-label="Quay lại danh mục vai trò"
          >
            <Icon name="chevronLeft" size={18} />
            <span>Quay lại danh mục vai trò</span>
          </button>
          <nav className="role-breadcrumb" aria-label="Đường dẫn phân quyền">
            <span className="role-breadcrumb__link">
              <Icon name="shield" size={15} />
              <span>Vai trò</span>
            </span>
            <span className="role-breadcrumb__separator">/</span>
            <span className="role-breadcrumb__current">Phân quyền {role.code}</span>
          </nav>
        </div>

        {/* Header */}
        <div className="role-matrix-header">
          <div className="role-matrix-header__info">
            <h1 className="role-matrix-header__title">
              Cấu hình Phân quyền Vai trò {role.code}
            </h1>
            <p className="role-matrix-header__subtitle">
              {role.name} {role.description ? `· ${role.description}` : ''}
            </p>
          </div>
          <div className="role-matrix-header__actions">
            <button
              type="button"
              className="role-btn role-btn--secondary"
              onClick={onBack}
            >
              <Icon name="chevronLeft" size={16} />
              <span>Quay lại</span>
            </button>
            <button
              type="button"
              className="role-btn role-btn--primary"
              onClick={() => setShowConfirm(true)}
              disabled={busy || (role.isSystem && role.code === 'ADMIN')}
            >
              <Icon name="save" size={16} />
              <span>Lưu phân quyền</span>
            </button>
          </div>
        </div>

        {/* Warning Banner */}
        <div className="role-matrix-warning" role="note">
          <Icon name="info" size={18} />
          <span>
            ⚠️ Thay đổi quyền có HIỆU LỰC TỨC THÌ với tất cả người dùng thuộc vai trò này.
          </span>
        </div>

        {banner && (
          <div
            className={`role-modal__banner role-modal__banner--${banner.type}`}
            role={banner.type === 'error' ? 'alert' : 'status'}
          >
            <Icon name={banner.type === 'error' ? 'info' : 'check'} size={18} />
            <span>{banner.message}</span>
          </div>
        )}

        {/* Toolbar */}
        <div className="role-matrix-toolbar">
          <div className="role-matrix-toolbar__summary">
            <span className="role-matrix-toolbar__label">Danh sách quyền</span>
            <span className="role-matrix-toolbar__badge">
              Đã cấp: {grantedCount}/{totalPermissions} quyền
            </span>
          </div>

          <div className="role-matrix-search">
            <Icon name="search" size={16} />
            <input
              type="search"
              aria-label="Tìm theo mã hoặc nhóm quyền"
              placeholder="Tìm theo mã hoặc nhóm quyền"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
            <kbd className="role-matrix-search__hint">/</kbd>
          </div>
        </div>

        {/* Accordion groups */}
        <div className="role-accordion-list">
          {filteredModules.map((mod) => {
            const isCollapsed = collapsedModules.has(mod.name);
            const grantedInMod = mod.items.filter((item) => selected.has(item.code)).length;
            const totalInMod = mod.items.length;
            const allChecked = grantedInMod === totalInMod && totalInMod > 0;
            const partialChecked = grantedInMod > 0 && grantedInMod < totalInMod;

            return (
              <div key={mod.name} className="role-accordion-item">
                <div
                  className="role-accordion-header"
                  onClick={() => toggleCollapse(mod.name)}
                  role="button"
                  tabIndex={0}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter' || e.key === ' ') {
                      e.preventDefault();
                      toggleCollapse(mod.name);
                    }
                  }}
                  aria-expanded={!isCollapsed}
                >
                  <label
                    className="role-accordion-checkbox-wrapper"
                    onClick={(e) => e.stopPropagation()}
                  >
                    <input
                      type="checkbox"
                      className="role-checkbox"
                      checked={allChecked}
                      ref={(el) => {
                        if (el) el.indeterminate = partialChecked;
                      }}
                      onChange={() => toggleModule(mod)}
                      aria-label={`Chọn tất cả quyền trong nhóm ${mod.name}`}
                    />
                  </label>
                  <span className="role-accordion-title">{mod.name}</span>
                  <span
                    className={`role-accordion-count${grantedInMod > 0 ? ' is-active' : ''}`}
                  >
                    {grantedInMod}/{totalInMod}
                  </span>
                  <span className="role-accordion-chevron">
                    <Icon name={isCollapsed ? 'chevronDown' : 'chevronUp'} size={16} />
                  </span>
                </div>

                {!isCollapsed && (
                  <div className="role-accordion-body">
                    <div className="role-perms-grid">
                      {mod.items.map((perm) => {
                        const isChecked = selected.has(perm.code);
                        return (
                          <label
                            key={perm.code}
                            className={`role-perm-checkbox-item${isChecked ? ' is-checked' : ''}`}
                            title={`${perm.name} (${perm.code})${perm.requiresContext ? ' [Yêu cầu kiểm tra ngữ cảnh/assignee]' : ''}`}
                          >
                            <input
                              type="checkbox"
                              className="role-checkbox"
                              checked={isChecked}
                              onChange={() => togglePermission(perm.code)}
                            />
                            <div className="role-perm-checkbox-item__text">
                              <span className="role-perm-code">{perm.code}</span>
                              <span className="role-perm-name">{perm.name}</span>
                            </div>
                          </label>
                        );
                      })}
                    </div>
                  </div>
                )}
              </div>
            );
          })}
        </div>
      </div>

      {showConfirm && (
        <ConfirmPermissionsModal
          role={role}
          onClose={() => setShowConfirm(false)}
          onConfirm={handleConfirmSave}
          busy={busy}
        />
      )}
    </div>
  );
}
