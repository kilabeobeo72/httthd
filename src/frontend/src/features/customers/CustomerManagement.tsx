import { useCallback, useEffect, useState } from 'react';
import { AppSidebar } from '../../shared/ui/AppSidebar';
import { Icon } from '../../shared/ui/Icon';
import type { SessionControls } from '../users/UserManagement';
import { CustomerDetailView } from './CustomerDetailView';
import { CustomerFormModal } from './CustomerFormModal';
import { CustomerStatusModal } from './CustomerStatusModal';
import type {
  CustomerGateway,
  CustomerInputData,
  CustomerItem,
  CustomerPage,
  UpdateCustomerData,
} from './customerGateway';
import { httpCustomerGateway } from './httpCustomerGateway';
import './customerManagement.css';

type StatusFilter = 'all' | 'active' | 'suspended';

function buildPageNumbers(current: number, total: number): (number | 'ellipsis')[] {
  if (total <= 5) {
    return Array.from({ length: total }, (_, idx) => idx + 1);
  }
  const pages: (number | 'ellipsis')[] = [1];
  if (current > 3) pages.push('ellipsis');
  const start = Math.max(2, current - 1);
  const end = Math.min(total - 1, current + 1);
  for (let p = start; p <= end; p++) pages.push(p);
  if (current < total - 2) pages.push('ellipsis');
  pages.push(total);
  return pages;
}

export function CustomerManagement({
  gateway = httpCustomerGateway,
  sessionControls,
  onNavigateTab,
  permissions,
  visibleNavItems,
}: {
  gateway?: CustomerGateway;
  sessionControls?: SessionControls;
  onNavigateTab?: (tab: string) => void;
  permissions?: readonly string[];
  visibleNavItems?: readonly string[];
}) {
  const allowed = (code: string) => permissions === undefined || permissions.includes(code);
  const canManage = allowed('CUSTOMER_MANAGE');
  const canViewAudit = permissions !== undefined && permissions.includes('AUDIT_VIEW');

  const [query, setQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState<StatusFilter>('all');
  const [showMobileColumns, setShowMobileColumns] = useState(false);
  const [page, setPage] = useState(1);
  const pageSize = 10;

  const [data, setData] = useState<CustomerPage | null>(null);
  const [loading, setLoading] = useState(false);
  const [listError, setListError] = useState<string | null>(null);

  const [selectedCustomer, setSelectedCustomer] = useState<CustomerItem | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailError, setDetailError] = useState<string | null>(null);

  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);
  const [createOpen, setCreateOpen] = useState(false);
  const [editingCustomer, setEditingCustomer] = useState<CustomerItem | null>(null);
  const [statusModal, setStatusModal] = useState<{
    mode: 'suspend' | 'reactivate';
    customer: CustomerItem;
  } | null>(null);

  const [sidebarOpen, setSidebarOpen] = useState(false);
  const displayName = sessionControls?.displayName ?? 'Nhân viên Kinh doanh';
  const roleTitle = canManage ? 'Kinh doanh · Sales' : 'Chế độ chỉ đọc';

  const loadCustomers = useCallback(async () => {
    setLoading(true);
    setListError(null);
    try {
      const result = await gateway.list({
        page,
        pageSize,
        search: query.trim() || undefined,
        status: statusFilter !== 'all' ? statusFilter : undefined,
      });
      setData(result);
    } catch (err) {
      setListError(err instanceof Error ? err.message : 'Không thể tải danh sách khách hàng.');
      setData(null);
    } finally {
      setLoading(false);
    }
  }, [gateway, page, pageSize, query, statusFilter]);

  useEffect(() => {
    loadCustomers();
  }, [loadCustomers]);

  async function openDetail(customer: CustomerItem) {
    setDetailError(null);
    setDetailLoading(true);
    setSelectedCustomer(customer);
    try {
      const fresh = await gateway.get(customer.id);
      setSelectedCustomer(fresh);
    } catch (err) {
      setDetailError(err instanceof Error ? err.message : 'Không thể tải chi tiết khách hàng.');
    } finally {
      setDetailLoading(false);
    }
  }

  async function reloadCustomer(id: string) {
    try {
      const fresh = await gateway.get(id);
      setSelectedCustomer((prev) => (prev && prev.id === id ? fresh : prev));
      await loadCustomers();
    } catch (err) {
      setBanner({
        type: 'error',
        message: err instanceof Error ? err.message : 'Không thể tải lại hồ sơ khách hàng.',
      });
    }
  }

  async function handleCreate(input: CustomerInputData) {
    const created = await gateway.create(input);
    setBanner({
      type: 'success',
      message: `Đã tạo khách hàng ${created.code} — ${created.name} thành công.`,
    });
    setPage(1);
    await loadCustomers();
  }

  async function handleUpdate(id: string, input: UpdateCustomerData) {
    const updated = await gateway.update(id, input);
    setBanner({
      type: 'success',
      message: `Đã cập nhật thông tin khách hàng ${updated.code} thành công.`,
    });
    setSelectedCustomer((prev) => (prev && prev.id === id ? updated : prev));
    await loadCustomers();
  }

  async function handleStatusConfirm(reason: string) {
    if (!statusModal) return;
    const { mode, customer } = statusModal;
    const updated =
      mode === 'suspend'
        ? await gateway.suspend(customer.id, reason || undefined)
        : await gateway.reactivate(customer.id, reason);

    setBanner({
      type: 'success',
      message:
        mode === 'suspend'
          ? `Đã tạm ngưng khách hàng ${updated.code}. Các hợp đồng liên quan đã tạm dừng sử dụng.`
          : `Đã kích hoạt lại khách hàng ${updated.code} thành công.`,
    });
    setSelectedCustomer((prev) => (prev && prev.id === updated.id ? updated : prev));
    await loadCustomers();
  }

  const total = data?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const first = total === 0 ? 0 : (page - 1) * pageSize + 1;
  const last = Math.min(page * pageSize, total);
  const modalOpen = createOpen || Boolean(editingCustomer) || Boolean(statusModal);

  return (
    <div className="cust-page">
      <div className="cust-shell" inert={modalOpen}>
        <AppSidebar
          currentTab="customers"
          onNavigateTab={(tab) => {
            setSelectedCustomer(null);
            onNavigateTab?.(tab);
          }}
          visibleItems={visibleNavItems}
          displayName={displayName}
          roleTitle={roleTitle}
          sidebarOpen={sidebarOpen}
          onCloseSidebar={() => setSidebarOpen(false)}
        />

        <div className="cust-workspace">
          {/* Topbar */}
          <header className="cust-topbar">
            <span className="cust-topbar__brand">ABC <small>LOGISTICS</small></span>
            <button
              type="button"
              className="cust-topbar__menu"
              aria-label="Mở điều hướng"
              onClick={() => setSidebarOpen(true)}
            >
              <Icon name="menu" size={20} />
            </button>

            <nav className="cust-topbar__crumb" aria-label="Đường dẫn">
              <span>Không gian làm việc</span>
              <span className="cust-topbar__sep">/</span>
              {selectedCustomer ? (
                <>
                  <button
                    type="button"
                    className="cust-topbar__crumb-link"
                    onClick={() => {
                      setSelectedCustomer(null);
                      setDetailError(null);
                    }}
                  >
                    Khách hàng
                  </button>
                  <span className="cust-topbar__sep">/</span>
                  <strong>Chi tiết</strong>
                </>
              ) : (
                <strong>Khách hàng</strong>
              )}
            </nav>

            {sessionControls ? (
              <div className="cust-topbar__session">
                <span className="cust-topbar__session-name">{displayName}</span>
                <button
                  type="button"
                  className="cust-topbar__session-btn"
                  aria-label="Đổi mật khẩu"
                  onClick={sessionControls.onChangePassword}
                >
                  <Icon name="key" size={16} />
                  <span>Đổi mật khẩu</span>
                </button>
                <button
                  type="button"
                  className="cust-topbar__session-btn"
                  aria-label="Đăng xuất"
                  onClick={sessionControls.onLogout}
                >
                  <Icon name="login" size={16} />
                  <span>Đăng xuất</span>
                </button>
              </div>
            ) : (
              <div className="cust-topbar__user">{displayName}</div>
            )}
          </header>

          {/* Main Content */}
          <main className="cust-content">
            {banner && (
              <div
                className={`cust-banner cust-banner--${banner.type}`}
                role={banner.type === 'success' ? 'status' : 'alert'}
              >
                <div className="cust-banner__body">
                  <Icon name={banner.type === 'success' ? 'check' : 'triangleAlert'} size={17} />
                  <span>{banner.message}</span>
                </div>
                <button
                  type="button"
                  className="cust-banner__close"
                  aria-label="Đóng thông báo"
                  onClick={() => setBanner(null)}
                >
                  <Icon name="close" size={15} />
                </button>
              </div>
            )}

            {sessionControls?.logoutError && (
              <div className="cust-banner cust-banner--error" role="alert">
                <span>{sessionControls.logoutError}</span>
              </div>
            )}

            {selectedCustomer ? (
              detailLoading && !selectedCustomer.code ? (
                <div className="cust-state-card" role="status">
                  <p>Đang tải chi tiết khách hàng...</p>
                </div>
              ) : detailError ? (
                <div className="cust-state-card cust-state-card--error" role="alert">
                  <p>{detailError}</p>
                  <div className="cust-state-card__actions">
                    <button
                      type="button"
                      className="cust-btn cust-btn--secondary"
                      onClick={() => {
                        setSelectedCustomer(null);
                        setDetailError(null);
                      }}
                    >
                      Quay lại danh sách
                    </button>
                    <button
                      type="button"
                      className="cust-btn cust-btn--primary"
                      onClick={() => openDetail(selectedCustomer)}
                    >
                      Thử lại
                    </button>
                  </div>
                </div>
              ) : (
                <CustomerDetailView
                  customer={selectedCustomer}
                  canManage={canManage}
                  canViewAudit={canViewAudit}
                  gateway={gateway}
                  onBack={() => {
                    setSelectedCustomer(null);
                    setDetailError(null);
                  }}
                  onEdit={() => setEditingCustomer(selectedCustomer)}
                  onSuspend={() => setStatusModal({ mode: 'suspend', customer: selectedCustomer })}
                  onReactivate={() =>
                    setStatusModal({ mode: 'reactivate', customer: selectedCustomer })
                  }
                />
              )
            ) : (
              <>
                {/* Page Heading */}
                <div className="cust-heading">
                  <div>
                    <h1>Quản lý thông tin khách hàng</h1>
                    <p>Theo dõi hồ sơ và trạng thái khách hàng trong phạm vi phụ trách.</p>
                  </div>
                  {canManage && (
                    <button
                      type="button"
                      className="cust-btn cust-btn--primary"
                      onClick={() => setCreateOpen(true)}
                    >
                      <Icon name="plus" size={16} />
                      <span>Tạo khách hàng</span>
                    </button>
                  )}
                </div>

                {!canManage && (
                  <div className="cust-readonly-banner" role="note">
                    <Icon name="info" size={16} />
                    <span>
                      Bạn đang xem ở chế độ chỉ đọc (CUSTOMER_VIEW). Chỉ nhân viên Kinh doanh có
                      quyền CUSTOMER_MANAGE mới được tạo, chỉnh sửa hoặc thay đổi trạng thái khách
                      hàng.
                    </span>
                  </div>
                )}

                {/* Toolbar */}
                <div className="cust-toolbar">
                  <div className="cust-toolbar__left">
                    <label className="cust-search">
                      <Icon name="search" size={16} />
                      <input
                        type="search"
                        aria-label="Tìm mã KH, tên, mã số thuế"
                        placeholder="Tìm mã KH, tên, mã số thuế..."
                        value={query}
                        onChange={(e) => {
                          setQuery(e.target.value);
                          setPage(1);
                        }}
                      />
                    </label>

                    <div
                      className="cust-segmented"
                      role="group"
                      aria-label="Lọc theo trạng thái khách hàng"
                    >
                      {(
                        [
                          { id: 'all', label: 'Tất cả' },
                          { id: 'active', label: 'Active' },
                          { id: 'suspended', label: 'Suspended' },
                        ] as const
                      ).map((opt) => (
                        <button
                          key={opt.id}
                          type="button"
                          className={`cust-segmented__btn${statusFilter === opt.id ? ' is-active' : ''}`}
                          aria-pressed={statusFilter === opt.id}
                          onClick={() => {
                            setStatusFilter(opt.id);
                            setPage(1);
                          }}
                        >
                          {opt.label}
                        </button>
                      ))}
                    </div>
                  </div>

                  <div className="cust-toolbar__scope" aria-live="polite">
                    <span>Tổng trong phạm vi: <strong>{total}</strong></span>
                    <button
                      type="button"
                      className="cust-mobile-columns-toggle"
                      aria-expanded={showMobileColumns}
                      onClick={() => setShowMobileColumns((shown) => !shown)}
                    >
                      {showMobileColumns ? 'Thu gọn cột' : 'Xem thêm cột'}
                    </button>
                  </div>
                </div>

                {/* Data Panel */}
                <div className="cust-panel">
                  {loading ? (
                    <div className="cust-loading-box" role="status" aria-label="Đang tải danh sách khách hàng">
                      <div className="cust-skeleton-row" />
                      <div className="cust-skeleton-row" />
                      <div className="cust-skeleton-row" />
                      <div className="cust-skeleton-row" />
                      <p className="cust-loading-text">Đang tải danh sách khách hàng...</p>
                    </div>
                  ) : listError ? (
                    <div className="cust-state-card cust-state-card--error" role="alert">
                      <Icon name="triangleAlert" size={24} />
                      <p>{listError}</p>
                      <button
                        type="button"
                        className="cust-btn cust-btn--primary"
                        onClick={() => loadCustomers()}
                      >
                        <Icon name="refresh" size={15} />
                        <span>Thử lại</span>
                      </button>
                    </div>
                  ) : !data || data.items.length === 0 ? (
                    <div className="cust-empty-panel">
                      <div className={`cust-table-wrap${showMobileColumns ? ' cust-table-wrap--expanded' : ''}`}>
                        <table className="cust-table" aria-label="Cột danh sách khách hàng">
                          <thead><tr>
                            <th>Mã KH</th><th>Tên KH</th><th>Mã số thuế</th>
                            <th>Đại diện / Liên hệ</th><th>Phụ trách</th>
                            <th>Trạng thái</th><th>Thao tác</th>
                          </tr></thead>
                        </table>
                      </div>
                      <div className="cust-state-card">
                        <Icon name="building" size={28} />
                        <h3>Chưa có hồ sơ khách hàng phù hợp</h3>
                        <p>
                          {query.trim() || statusFilter !== 'all'
                            ? 'Không tìm thấy khách hàng nào khớp với từ khóa hoặc bộ lọc hiện tại.'
                            : canManage
                              ? 'Bắt đầu bằng cách tạo hồ sơ khách hàng đầu tiên trong phạm vi phụ trách của bạn.'
                              : 'Chưa có khách hàng nào trong phạm vi hiển thị.'}
                        </p>
                        {query.trim() || statusFilter !== 'all' ? (
                          <button
                            type="button"
                            className="cust-btn cust-btn--secondary"
                            onClick={() => {
                              setQuery('');
                              setStatusFilter('all');
                              setPage(1);
                            }}
                          >
                            Xóa bộ lọc
                          </button>
                        ) : canManage ? (
                          <button
                            type="button"
                            className="cust-btn cust-btn--primary"
                            onClick={() => setCreateOpen(true)}
                          >
                            <Icon name="plus" size={16} />
                            <span>Tạo khách hàng</span>
                          </button>
                        ) : null}
                      </div>
                    </div>
                  ) : (
                    <>
                      <div className={`cust-table-wrap${showMobileColumns ? ' cust-table-wrap--expanded' : ''}`}>
                        <table className="cust-table">
                          <thead>
                            <tr>
                              <th>Mã KH</th>
                              <th>Tên KH</th>
                              <th>Mã số thuế</th>
                              <th>Đại diện / Liên hệ</th>
                              <th>Phụ trách</th>
                              <th>Trạng thái</th>
                              <th>Thao tác</th>
                            </tr>
                          </thead>
                          <tbody>
                            {data.items.map((item) => {
                              const contactLine = item.contactEmail || item.contactPhone || '';
                              const isSuspended = item.status === 'Suspended';
                              return (
                                <tr key={item.id}>
                                  <td>
                                    <button
                                      type="button"
                                      className="cust-code-link"
                                      onClick={() => openDetail(item)}
                                    >
                                      {item.code}
                                    </button>
                                  </td>
                                  <td>
                                    <span className="cust-name-cell">{item.name}</span>
                                  </td>
                                  <td className="cust-mono">{item.taxCode}</td>
                                  <td>
                                    <div className="cust-contact-cell">
                                      <strong>{item.representative || '—'}</strong>
                                      {contactLine && <small>{contactLine}</small>}
                                    </div>
                                  </td>
                                  <td>{item.ownerUserName || '—'}</td>
                                  <td>
                                    <span
                                      className={`cust-badge cust-badge--${isSuspended ? 'suspended' : 'active'}`}
                                    >
                                      {item.status}
                                    </span>
                                  </td>
                                  <td>
                                    <div className="cust-row-actions">
                                      <button
                                        type="button"
                                        className="cust-action-link"
                                        aria-label={`Xem ${item.code}`}
                                        onClick={() => openDetail(item)}
                                      >
                                        Xem
                                      </button>
                                      {canManage && (
                                        <button
                                          type="button"
                                          className="cust-action-link"
                                          aria-label={`Sửa ${item.code}`}
                                          onClick={() => setEditingCustomer(item)}
                                        >
                                          Sửa
                                        </button>
                                      )}
                                    </div>
                                  </td>
                                </tr>
                              );
                            })}
                          </tbody>
                        </table>
                      </div>

                      {/* Pagination */}
                      <div className="cust-pagination">
                        <span className="cust-pagination__info">
                          Hiển thị {first}–{last} trong {total} khách hàng
                        </span>
                        <span className="cust-pagination__info cust-pagination__info--mobile">
                          {first}–{last} / {total} · {pageSize} / trang
                        </span>
                        <div className="cust-pagination__controls">
                          <span className="cust-pagination__size">{pageSize} / trang</span>
                          <button
                            type="button"
                            className="cust-page-btn"
                            aria-label="Trang trước"
                            disabled={page <= 1}
                            onClick={() => setPage((p) => Math.max(1, p - 1))}
                          >
                            <Icon name="chevronLeft" size={14} />
                          </button>
                          {buildPageNumbers(page, totalPages).map((entry, idx) =>
                            entry === 'ellipsis' ? (
                              <span key={`e-${idx}`} className="cust-page-ellipsis">
                                …
                              </span>
                            ) : (
                              <button
                                key={entry}
                                type="button"
                                className={`cust-page-btn${entry === page ? ' is-active' : ''}`}
                                aria-current={entry === page ? 'page' : undefined}
                                onClick={() => setPage(entry)}
                              >
                                {entry}
                              </button>
                            ),
                          )}
                          <button
                            type="button"
                            className="cust-page-btn"
                            aria-label="Trang sau"
                            disabled={page >= totalPages}
                            onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                          >
                            <Icon name="chevronRight" size={14} />
                          </button>
                        </div>
                      </div>
                    </>
                  )}
                </div>
              </>
            )}
          </main>
        </div>
      </div>

      {/* Create Modal */}
      {createOpen && (
        <CustomerFormModal
          mode="create"
          onClose={() => setCreateOpen(false)}
          onCreate={handleCreate}
        />
      )}

      {/* Edit Modal */}
      {editingCustomer && (
        <CustomerFormModal
          mode="edit"
          customer={editingCustomer}
          onClose={() => setEditingCustomer(null)}
          onUpdate={handleUpdate}
          onReloadCustomer={reloadCustomer}
        />
      )}

      {/* Suspend / Reactivate Modal */}
      {statusModal && (
        <CustomerStatusModal
          mode={statusModal.mode}
          customer={statusModal.customer}
          onClose={() => setStatusModal(null)}
          onConfirm={handleStatusConfirm}
          onReloadCustomer={reloadCustomer}
        />
      )}
    </div>
  );
}
