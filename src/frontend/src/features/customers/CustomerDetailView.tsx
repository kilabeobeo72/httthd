import { useEffect, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import type { CustomerAuditItem, CustomerGateway, CustomerItem } from './customerGateway';

type Props = {
  customer: CustomerItem;
  canManage: boolean;
  canViewAudit: boolean;
  gateway: CustomerGateway;
  onBack: () => void;
  onEdit: () => void;
  onSuspend: () => void;
  onReactivate: () => void;
};

function formatDateTime(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso;
  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).format(date);
}

const AUDIT_ACTION_LABELS: Record<string, string> = {
  CUSTOMER_CREATE: 'Tạo khách hàng',
  CUSTOMER_UPDATE: 'Cập nhật thông tin',
  CUSTOMER_SUSPEND: 'Tạm ngưng khách hàng',
  CUSTOMER_REACTIVATE: 'Kích hoạt lại khách hàng',
};

function summarizeAuditChange(item: CustomerAuditItem): string {
  if (item.action === 'CUSTOMER_CREATE') return '— → Active';
  if (item.action === 'CUSTOMER_SUSPEND') return 'Active → Suspended';
  if (item.action === 'CUSTOMER_REACTIVATE') return 'Suspended → Active';
  if (item.action === 'CUSTOMER_UPDATE') return 'Cập nhật trường hồ sơ';
  return item.action;
}

export function CustomerDetailView({
  customer,
  canManage,
  canViewAudit,
  gateway,
  onBack,
  onEdit,
  onSuspend,
  onReactivate,
}: Props) {
  const [auditItems, setAuditItems] = useState<CustomerAuditItem[]>([]);
  const [auditLoading, setAuditLoading] = useState(false);
  const [auditError, setAuditError] = useState<string | null>(null);

  useEffect(() => {
    if (!canViewAudit || !gateway.listAudit) {
      setAuditItems([]);
      setAuditError(null);
      return;
    }

    let active = true;
    setAuditLoading(true);
    setAuditError(null);
    gateway
      .listAudit(customer.id)
      .then((items) => {
        if (active) setAuditItems(items);
      })
      .catch((err) => {
        if (active) {
          setAuditError(err instanceof Error ? err.message : 'Không thể tải lịch sử thay đổi.');
        }
      })
      .finally(() => {
        if (active) setAuditLoading(false);
      });

    return () => {
      active = false;
    };
  }, [canViewAudit, customer.id, customer.version, customer.status, gateway]);

  const isSuspended = customer.status === 'Suspended';

  return (
    <div className="cust-detail">
      <button type="button" className="cust-back-link" onClick={onBack}>
        <Icon name="chevronLeft" size={16} />
        <span>Danh sách khách hàng</span>
      </button>

      <div className="cust-detail__header">
        <div className="cust-detail__identity">
          <h1>{customer.name}</h1>
          <div className="cust-detail__meta-row">
            <span className="cust-detail__code">{customer.code}</span>
            <span className={`cust-badge cust-badge--${isSuspended ? 'suspended' : 'active'}`}>
              {customer.status}
            </span>
            <span className="cust-detail__status-text">
              {isSuspended ? 'Tạm ngưng' : 'Đang hoạt động'}
            </span>
          </div>
        </div>

        {canManage && (
          <div className="cust-detail__actions">
            <button type="button" className="cust-btn cust-btn--secondary" onClick={onEdit}>
              Chỉnh sửa
            </button>
            {isSuspended ? (
              <button type="button" className="cust-btn cust-btn--primary" onClick={onReactivate}>
                Kích hoạt lại
              </button>
            ) : (
              <button
                type="button"
                className="cust-btn cust-btn--danger-outline"
                onClick={onSuspend}
              >
                Tạm ngưng
              </button>
            )}
          </div>
        )}
      </div>

      {/* Status Banner */}
      {isSuspended ? (
        <div className="cust-status-banner cust-status-banner--suspended" role="note">
          <span className="cust-status-banner__icon cust-status-banner__icon--suspended" aria-hidden="true">
            !
          </span>
          <span>
            Khách hàng đang tạm ngưng: chặn tạo hợp đồng mới; các hợp đồng liên quan đang tạm dừng
            sử dụng.
          </span>
        </div>
      ) : canManage ? (
        <div className="cust-status-banner cust-status-banner--active" role="note">
          <span className="cust-status-banner__icon cust-status-banner__icon--active" aria-hidden="true">
            <Icon name="check" size={16} />
          </span>
          <span>
            Khách hàng đang hoạt động. Chỉ chủ hồ sơ có CUSTOMER_MANAGE được thay đổi trạng thái.
          </span>
        </div>
      ) : (
        <div className="cust-status-banner cust-status-banner--readonly" role="note">
          <span className="cust-status-banner__icon cust-status-banner__icon--readonly" aria-hidden="true">
            <Icon name="info" size={16} />
          </span>
          <span>
            Chế độ chỉ đọc. Bạn có quyền xem hồ sơ (CUSTOMER_VIEW) nhưng không có quyền chỉnh sửa
            hoặc đổi trạng thái.
          </span>
        </div>
      )}

      {/* Business Information Card */}
      <section className="cust-card" aria-labelledby="cust-info-heading">
        <div className="cust-card__header">
          <h2 id="cust-info-heading">Thông tin khách hàng</h2>
          <span className="cust-card__caption">Hồ sơ doanh nghiệp</span>
        </div>

        <dl className="cust-info-grid">
          <div className="cust-info-item">
            <dt>Mã KH</dt>
            <dd>{customer.code}</dd>
          </div>
          <div className="cust-info-item">
            <dt>Tên KH</dt>
            <dd>{customer.name}</dd>
          </div>
          <div className="cust-info-item">
            <dt>Mã số thuế</dt>
            <dd className="cust-mono">{customer.taxCode}</dd>
          </div>
          <div className="cust-info-item">
            <dt>Trạng thái</dt>
            <dd className={isSuspended ? 'cust-text--danger' : 'cust-text--success'}>
              {isSuspended ? 'Suspended · Tạm ngưng' : 'Active · Đang hoạt động'}
            </dd>
          </div>
          <div className="cust-info-item">
            <dt>Địa chỉ</dt>
            <dd>{customer.address || '—'}</dd>
          </div>
          <div className="cust-info-item">
            <dt>Người đại diện</dt>
            <dd>{customer.representative || '—'}</dd>
          </div>
          <div className="cust-info-item">
            <dt>Email</dt>
            <dd>{customer.contactEmail || '—'}</dd>
          </div>
          <div className="cust-info-item">
            <dt>SĐT</dt>
            <dd>{customer.contactPhone || '—'}</dd>
          </div>
          <div className="cust-info-item">
            <dt>Người phụ trách · Chỉ đọc</dt>
            <dd>{customer.ownerUserName || '—'}</dd>
          </div>
          <div className="cust-info-item">
            <dt>Ngày tạo / Cập nhật</dt>
            <dd>
              {formatDateTime(customer.createdAtUtc)} / {formatDateTime(customer.updatedAtUtc)}
            </dd>
          </div>
        </dl>
      </section>

      {/* Audit History Card */}
      <section className="cust-card" aria-labelledby="cust-audit-heading">
        <div className="cust-card__header">
          <h2 id="cust-audit-heading">Lịch sử thay đổi</h2>
          <span className="cust-card__caption">Audit phía máy chủ</span>
        </div>

        {canViewAudit ? (
          auditLoading ? (
            <p className="cust-audit-note">Đang tải lịch sử thay đổi...</p>
          ) : auditError ? (
            <div className="cust-alert cust-alert--error" role="alert">
              <Icon name="triangleAlert" size={16} />
              <span>{auditError}</span>
            </div>
          ) : auditItems.length === 0 ? (
            <p className="cust-audit-note">Chưa có bản ghi nhật ký nào cho khách hàng này.</p>
          ) : (
            <div className="cust-table-wrap">
              <table className="cust-audit-table">
                <thead>
                  <tr>
                    <th>Người thực hiện</th>
                    <th>Thời gian</th>
                    <th>Hành động</th>
                    <th>Trước / Sau</th>
                    <th>Lý do</th>
                  </tr>
                </thead>
                <tbody>
                  {auditItems.map((entry) => (
                    <tr key={entry.id}>
                      <td>{entry.actorUserName ?? 'Hệ thống'}</td>
                      <td>{formatDateTime(entry.occurredAtUtc)}</td>
                      <td>{AUDIT_ACTION_LABELS[entry.action] ?? entry.action}</td>
                      <td>{summarizeAuditChange(entry)}</td>
                      <td>{entry.reason || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )
        ) : (
          <p className="cust-audit-note">
            Thay đổi trạng thái và lý do kích hoạt lại được ghi audit phía máy chủ. Tài khoản có
            quyền AUDIT_VIEW có thể tra cứu bảng nhật ký chi tiết.
          </p>
        )}

        <p className="cust-card__footnote">
          Thay đổi trạng thái và lý do kích hoạt lại được ghi audit phía máy chủ.
        </p>
      </section>
    </div>
  );
}
