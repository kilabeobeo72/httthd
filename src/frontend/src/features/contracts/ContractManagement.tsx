import { ActionDialog } from '../../shared/ui/ActionDialog';
import type { WorkItem } from '../workflow/PersonalTasks';
import { ContractChangeDetail } from './ContractChangeDetail';
import { Notification } from '../../shared/ui/Notification';
import { errorText } from '../userError';
import { useCallback, useEffect, useState } from 'react';
import { AppSidebar } from '../../shared/ui/AppSidebar';
import { Icon } from '../../shared/ui/Icon';
import type { CustomerGateway, CustomerItem } from '../customers/customerGateway';
import { httpCustomerGateway } from '../customers/httpCustomerGateway';
import type { SessionControls } from '../users/UserManagement';
import { ContractDetailView } from './ContractDetailView';
import { ContractFormView } from './ContractFormView';
import { contractStatusLabel } from './contractStatusLabel';
import type {
  ContractGateway,
  ContractInputData,
  ContractItem,
  ContractPage,
  CurrencyItem,
  UpdateContractData,
} from './contractGateway';
import { httpContractGateway } from './httpContractGateway';
import './contractManagement.css';

type SubView =
  | { kind: 'list' }
  | { kind: 'opening'; id: string }
  | { kind: 'change'; id: string; type: 'ContractAddendum' | 'ContractCancellation' }
  | { kind: 'create' }

  | { kind: 'detail'; contract: ContractItem };

function formatDate(isoDate: string): string {
  const parts = isoDate.split('-');
  if (parts.length !== 3) return isoDate;
  return `${parts[2]}/${parts[1]}/${parts[0]}`;
}

function formatMoney(amount: number, currency: string): string {
  return `${new Intl.NumberFormat('vi-VN').format(amount)} ${currency}`;
}

function buildPageNumbers(current: number, total: number): (number | 'ellipsis')[] {
  if (total <= 5) return Array.from({ length: total }, (_, idx) => idx + 1);
  const pages: (number | 'ellipsis')[] = [1];
  if (current > 3) pages.push('ellipsis');
  for (let p = Math.max(2, current - 1); p <= Math.min(total - 1, current + 1); p++) {
    pages.push(p);
  }
  if (current < total - 2) pages.push('ellipsis');
  pages.push(total);
  return pages;
}

export function ContractManagement({
  initialWork,
  gateway = httpContractGateway,
  customerGateway = httpCustomerGateway,
  sessionControls,
  onNavigateTab,
  permissions,
  visibleNavItems,
  accountId,
}: {
  initialWork?: WorkItem;
  gateway?: ContractGateway;
  customerGateway?: CustomerGateway;
  sessionControls?: SessionControls;
  onNavigateTab?: (tab: string) => void;
  permissions?: readonly string[];
  visibleNavItems?: readonly string[];
  accountId?: string;
}) {
  const allowed = (code: string) => permissions === undefined || permissions.includes(code);
  const canCreate = allowed('CONTRACT_CREATE');
  const canUpdate = allowed('CONTRACT_UPDATE');

  const [editing, setEditing] = useState<ContractItem>();
  const [view, setView] = useState<SubView>(() => {
    if (initialWork?.type === 'Contract') return { kind: 'opening', id: initialWork.id };
    if (initialWork?.type === 'ContractAddendum' || initialWork?.type === 'ContractCancellation') {
      return { kind: 'change', id: initialWork.id, type: initialWork.type };
    }
    return { kind: 'list' };
  });
  const [query, setQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [customerFilter, setCustomerFilter] = useState('all');
  const [page, setPage] = useState(1);
  const pageSize = 10;

  const [data, setData] = useState<ContractPage | null>(null);
  const [loading, setLoading] = useState(false);
  const [listError, setListError] = useState<string | null>(null);
  const [customers, setCustomers] = useState<CustomerItem[]>([]);
  const [customerSearch, setCustomerSearch] = useState('');
  const [currencies, setCurrencies] = useState<CurrencyItem[]>([]);
  const [banner, setBanner] = useState<{ type: 'success' | 'error'; message: string } | null>(null);
  const [sidebarOpen, setSidebarOpen] = useState(false);

  const displayName = sessionControls?.displayName ?? 'Nhân viên Kinh doanh';
  const roleTitle = canCreate || canUpdate ? 'Kinh doanh' : '';

  const loadContracts = useCallback(async () => {
    setLoading(true);
    setListError(null);
    try {
      const result = await gateway.list({
        page,
        pageSize,
        search: query.trim() || undefined,
        status: statusFilter !== 'all' ? statusFilter : undefined,
        customerId: customerFilter !== 'all' ? customerFilter : undefined,
      });
      setData(result);
    } catch (err) {
      setListError(errorText(err, 'Không thể tải danh sách hợp đồng.'));
      setData(null);
    } finally {
      setLoading(false);
    }
  }, [gateway, page, pageSize, query, statusFilter, customerFilter]);

  const opening = view.kind === 'opening' ? view.id : undefined;
  useEffect(() => {
    if (!opening) return;
    let active = true;
    gateway.get(opening).then(contract => {
      if (active) setView({ kind: 'detail', contract });
    }).catch(cause => {
      if (!active) return;
      setBanner({ type: 'error', message: errorText(cause, 'Không thể mở hợp đồng.') });
      setView({ kind: 'list' });
    });
    return () => { active = false; };
  }, [gateway, opening]);

  useEffect(() => {
    if (view.kind === 'list') void loadContracts();
  }, [loadContracts, view.kind]);

  useEffect(() => {
    let current = true;
    const timeout = window.setTimeout(() => {
      customerGateway
        .list({ page: 1, pageSize: 100, search: customerSearch.trim() || undefined })
        .then((res) => {
          if (current) setCustomers(res.items);
        })
        .catch(() => {
          if (current) setCustomers([]);
        });
    }, customerSearch ? 250 : 0);
    return () => {
      current = false;
      window.clearTimeout(timeout);
    };
  }, [customerGateway, customerSearch]);

  useEffect(() => {
    gateway
      .listCurrencies()
      .then(setCurrencies)
      .catch(() => {});
  }, [gateway]);

  async function openDetail(item: ContractItem) {
    setView({ kind: 'detail', contract: item });
    try {
      const fresh = await gateway.get(item.id);
      setView({ kind: 'detail', contract: fresh });
    } catch {
      // keep existing item
    }
  }

  async function openEdit(item: ContractItem) {
    try {
      const fresh = await gateway.get(item.id);
      setEditing(fresh);
    } catch {
      setEditing(item);
    }
  }

  async function refreshCurrentContract(id: string) {
    const fresh = await gateway.get(id);
    setView((prev) =>
      prev.kind === 'detail' ? { kind: prev.kind, contract: fresh } : prev,
    );
    await loadContracts();
  }

  async function handleCreateDraft(input: ContractInputData) {
    const created = await gateway.create(input);
    setBanner({ type: 'success', message: 'Đã lập hợp đồng nháp ' + created.code + '.' });
    await loadContracts();
    setView({ kind: 'detail', contract: created });
  }

  async function handleUpdateDraft(id: string, input: UpdateContractData) {
    const updated = await gateway.update(id, input);
    setBanner({
      type: 'success',
      message: `Đã cập nhật hợp đồng ${updated.code}.`,
    });
    setEditing(undefined);
    setView(prev => prev.kind === 'detail' && prev.contract.id === id ? { ...prev, contract: updated } : prev);
    setData(current => current && {
      ...current, items: current.items.map(item => item.id === id ? updated : item),
    });
  }

  const total = data?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(total / pageSize));
  const first = total === 0 ? 0 : (page - 1) * pageSize + 1;
  const last = Math.min(page * pageSize, total);

  const draftCount = data?.items.filter((i) => i.status === 'Draft').length ?? 0;
  const revisionCount = data?.items.filter((i) => i.status === 'RevisionRequested').length ?? 0;
  const activeCount = data?.items.filter((i) => i.status === 'Active').length ?? 0;

  const activeCustomers = customers.filter((c) => c.status === 'Active');

  return (
    <div className="ctr-page">
      <div className="ctr-shell">
        <AppSidebar
          currentTab="contracts"
          onNavigateTab={(tab) => {
            setView({ kind: 'list' });
            onNavigateTab?.(tab);
          }}
          visibleItems={visibleNavItems}
          displayName={displayName}
          roleTitle={roleTitle}
          sidebarOpen={sidebarOpen}
          onCloseSidebar={() => setSidebarOpen(false)}
        />

        <div className="ctr-workspace">
          <header className="ctr-topbar">
            <span className="ctr-topbar__brand">ABC <small>LOGISTICS</small></span>
            <button
              type="button"
              className="ctr-topbar__menu"
              aria-label="Mở điều hướng"
              onClick={() => setSidebarOpen(true)}
            >
              <Icon name="menu" size={20} />
            </button>

            {sessionControls ? (
              <div className="ctr-topbar__session">
                <span className="ctr-topbar__session-name">{displayName}</span>
                <button
                  type="button"
                  className="ctr-topbar__session-btn"
                  aria-label="Đổi mật khẩu"
                  onClick={sessionControls.onChangePassword}
                >
                  <Icon name="key" size={16} />
                  <span>Đổi mật khẩu</span>
                </button>
                <button
                  type="button"
                  className="ctr-topbar__session-btn"
                  aria-label="Đăng xuất"
                  onClick={sessionControls.onLogout}
                >
                  <Icon name="login" size={16} />
                  <span>Đăng xuất</span>
                </button>
              </div>
            ) : (
              <div className="ctr-topbar__user">{displayName}</div>
            )}
          </header>

          <main className="ctr-content">
            {banner && <Notification {...banner} onClose={() => setBanner(null)} />}

            {sessionControls?.logoutError && (
              <div className="ctr-banner ctr-banner--error" role="alert">
                <span>{sessionControls.logoutError}</span>
              </div>
            )}

            {editing && <ActionDialog title="Sửa hợp đồng" ownHeading onClose={() => setEditing(undefined)}>
              <ContractFormView
                key={`${editing.id}:${editing.version}`}
                mode="edit"
                contract={editing}
                activeCustomers={activeCustomers}
                currencies={currencies}
                onCancel={() => setEditing(undefined)}
                onUpdate={handleUpdateDraft}
                onReloadContract={async id => setEditing(await gateway.get(id))}
              />
            </ActionDialog>}
            {view.kind === 'opening' ? (
              <p role="status">Đang mở hợp đồng…</p>
            ) : view.kind === 'change' ? (
              <ContractChangeDetail id={view.id} type={view.type} accountId={accountId}
                permissions={permissions ?? []} onBack={() => setView({ kind: 'list' })} />
            ) : view.kind === 'create' ? (
              <ContractFormView
                mode="create"
                activeCustomers={activeCustomers}
                customerSearch={customerSearch}
                onCustomerSearch={setCustomerSearch}
                currencies={currencies}
                onCancel={() => {
                  setCustomerSearch('');
                  setView({ kind: 'list' });
                }}
                onCreate={handleCreateDraft}
              />
            ) : view.kind === 'detail' ? (
              <ContractDetailView key={view.contract.id} customerGateway={customerGateway}
                contract={view.contract}
                canUpdate={canUpdate && (!accountId || accountId === view.contract.ownerAccountId)}
                accountId={accountId}
                permissions={permissions}
                gateway={gateway}
                onBack={() => {
                  setView({ kind: 'list' });
                }}
                onEdit={() => void openEdit(view.contract)}
                onOpenContract={(link) => void gateway.get(link.id).then((contract) => {
                  setView({ kind: 'detail', contract });
                  void loadContracts();
                }).catch((error: Error) => setBanner({ type: 'error', message: errorText(error) }))}
                onRefreshContract={() => refreshCurrentContract(view.contract.id)}
                onBanner={setBanner}
              />
            ) : (
              <>
                <div className="ctr-heading">
                  <div>
                    <h1 className="sr-only">Quản lý Hợp đồng</h1>
                    <span className="ctr-heading__mobile-total">{total} hợp đồng</span>
                  </div>
                  {canCreate && (
                    <div className="ctr-heading__action">
                      <button
                        type="button"
                        className="ctr-btn ctr-btn--primary"
                        onClick={() => {
                          setBanner(null);
                          setCustomerSearch('');
                          setCustomerFilter('all');
                          setView({ kind: 'create' });
                        }}
                      >
                        <Icon name="plus" size={16} />
                        <span>Lập hợp đồng</span>
                      </button>
                    </div>
                  )}
                </div>

                {/* KPI Strip */}
                <div className="ctr-kpi-strip" aria-label="Thống kê hợp đồng">
                  <div className="ctr-kpi-item">
                    <strong>{total}</strong>
                    <span>Hợp đồng phù hợp</span>
                  </div>
                  <div className="ctr-kpi-item">
                    <strong className="ctr-kpi-blue">{draftCount}</strong>
                    <span>Bản nháp (trang này)</span>
                  </div>
                  <div className="ctr-kpi-item">
                    <strong>{revisionCount}</strong>
                    <span>Yêu cầu chỉnh sửa (trang này)</span>
                  </div>
                  <div className="ctr-kpi-item">
                    <strong>{activeCount}</strong>
                    <span>Đang hiệu lực (trang này)</span>
                  </div>
                </div>

                {/* Toolbar & Table Card */}
                <div className="ctr-panel">
                  <div className="ctr-toolbar">
                    <label className="ctr-search">
                      <Icon name="search" size={16} />
                      <input
                        type="search"
                        aria-label="Tìm mã hợp đồng"
                        placeholder="Tìm theo số hợp đồng"
                        value={query}
                        onChange={(e) => {
                          setQuery(e.target.value);
                          setPage(1);
                        }}
                      />
                    </label>

                    <select
                      className="ctr-filter-select ctr-filter-select--status"
                      aria-label="Lọc theo trạng thái hợp đồng"
                      value={statusFilter}
                      onChange={(e) => {
                        setStatusFilter(e.target.value);
                        setPage(1);
                      }}
                    >
                      <option value="all">Trạng thái: Tất cả</option>
                      <option value="Draft">{contractStatusLabel('Draft')}</option>
                      <option value="RevisionRequested">{contractStatusLabel('RevisionRequested')}</option>
                      <option value="Submitted">{contractStatusLabel('Submitted')}</option>
                      <option value="Approved">{contractStatusLabel('Approved')}</option>
                      <option value="Active">{contractStatusLabel('Active')}</option>
                      <option value="Rejected">{contractStatusLabel('Rejected')}</option>
                      <option value="Cancelled">{contractStatusLabel('Cancelled')}</option>
                      <option value="Expired">{contractStatusLabel('Expired')}</option>
                    </select>

                    <input
                      type="search"
                      className="ctr-filter-select ctr-filter-select--lookup"
                      aria-label="Tìm khách hàng để lọc"
                      placeholder="Tìm khách hàng trong danh sách chọn"
                      value={customerSearch}
                      onChange={(e) => {
                        setCustomerSearch(e.target.value);
                        setCustomerFilter('all');
                        setPage(1);
                      }}
                    />
                    <select
                      className="ctr-filter-select ctr-filter-select--customer"
                      aria-label="Lọc theo khách hàng"
                      value={customerFilter}
                      onChange={(e) => {
                        setCustomerFilter(e.target.value);
                        setPage(1);
                      }}
                    >
                      <option value="all">Khách hàng: Tất cả</option>
                      {customers.map((c) => (
                        <option key={c.id} value={c.id}>
                          {c.code} — {c.name}
                        </option>
                      ))}
                    </select>
                  </div>

                  {loading ? (
                    <div className="ctr-loading-box" role="status" aria-label="Đang tải danh sách hợp đồng">
                      <div className="ctr-skeleton-row" />
                      <div className="ctr-skeleton-row" />
                      <div className="ctr-skeleton-row" />
                      <p className="ctr-loading-text">Đang tải danh sách hợp đồng...</p>
                    </div>
                  ) : listError ? (
                    <div className="ctr-state-card ctr-state-card--error" role="alert">
                      <Icon name="triangleAlert" size={24} />
                      <p>{listError}</p>
                      <button
                        type="button"
                        className="ctr-btn ctr-btn--primary"
                        onClick={() => void loadContracts()}
                      >
                        <Icon name="refresh" size={15} />
                        <span>Thử lại</span>
                      </button>
                    </div>
                  ) : !data || data.items.length === 0 ? (
                    <div className="ctr-state-card">
                      <Icon name="file" size={28} />
                      <h3>
                        {query.trim() || statusFilter !== 'all' || customerFilter !== 'all'
                          ? 'Không tìm thấy hợp đồng'
                          : 'Chưa có hợp đồng'}
                      </h3>
                      {canCreate && !query.trim() && statusFilter === 'all' && customerFilter === 'all' && (
                        <button
                          type="button"
                          className="ctr-btn ctr-btn--primary"
                          onClick={() => setView({ kind: 'create' })}
                        >
                          <Icon name="plus" size={16} />
                          <span>Lập hợp đồng</span>
                        </button>
                      )}
                    </div>
                  ) : (
                    <>
                      <div className="ctr-table-wrap">
                        <table className="ctr-table ctr-table--contracts">
                          <thead>
                            <tr>
                              <th>Mã HĐ</th>
                              <th>Khách hàng</th>
                              <th>Hiệu lực</th>
                              <th>Giá trị &amp; Tiền tệ</th>
                              <th>Số kỳ</th>
                              <th>Phụ trách</th>
                              <th>Trạng thái</th>
                              <th>Thao tác</th>
                            </tr>
                          </thead>
                          <tbody>
                            {data.items.map((item) => {
                              const canRowEdit =
                                canUpdate &&
                                (item.status === 'Draft' || item.status === 'RevisionRequested') &&
                                !item.onHold;
                              return (
                                <tr key={item.id}>
                                  <td>
                                    <button
                                      type="button"
                                      className="ctr-code-link"
                                      onClick={() => void openDetail(item)}
                                    >
                                      {item.code}
                                    </button>
                                  </td>
                                  <td className="ctr-customer-cell">{item.customerName}</td>
                                  <td className="ctr-dates-cell">
                                    <span>{formatDate(item.startDate)}</span>
                                    <span>{formatDate(item.endDate)}</span>
                                  </td>
                                  <td className="ctr-money-cell">
                                    {formatMoney(item.value, item.currencyCode)}
                                  </td>
                                  <td>{item.paymentPeriods}</td>
                                  <td>{(item.ownerFullName || item.ownerUserName) ?? '—'}</td>
                                  <td>
                                    <div className="ctr-status-stack">
                                      <span
                                        className={`ctr-badge ctr-badge--${item.status.toLowerCase()}`}
                                      >
                                        {contractStatusLabel(item.status)}
                                      </span>
                                      {item.onHold && (
                                        <span className="ctr-badge ctr-badge--hold">
                                          Tạm dừng (KH tạm ngưng)
                                        </span>
                                      )}
                                    </div>
                                  </td>
                                  <td>
                                    <div className="ctr-row-actions">
                                      <button
                                        type="button"
                                        className="ctr-action-link"
                                        aria-label={`Xem ${item.code}`}
                                        onClick={() => void openDetail(item)}
                                      >
                                        Xem
                                      </button>
                                      {canRowEdit && (
                                        <button
                                          type="button"
                                          className="ctr-action-link"
                                          aria-label={`Sửa ${item.code}`}
                                          onClick={() => void openEdit(item)}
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

                      <div className="ctr-pagination">
                        <span className="ctr-pagination__info">
                          Hiển thị {first}–{last} trong {total} hợp đồng
                        </span>
                        <div className="ctr-pagination__controls">
                          <button
                            type="button"
                            className="ctr-page-btn"
                            aria-label="Trang trước"
                            disabled={page <= 1}
                            onClick={() => setPage((p) => Math.max(1, p - 1))}
                          >
                            <Icon name="chevronLeft" size={14} />
                          </button>
                          {buildPageNumbers(page, totalPages).map((entry, idx) =>
                            entry === 'ellipsis' ? (
                              <span key={`e-${idx}`} className="ctr-page-ellipsis">
                                …
                              </span>
                            ) : (
                              <button
                                key={entry}
                                type="button"
                                className={`ctr-page-btn${entry === page ? ' is-active' : ''}`}
                                aria-current={entry === page ? 'page' : undefined}
                                onClick={() => setPage(entry)}
                              >
                                {entry}
                              </button>
                            ),
                          )}
                          <button
                            type="button"
                            className="ctr-page-btn"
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
    </div>
  );
}
