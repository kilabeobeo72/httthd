import { PaperButton } from '../papers/PaperButton';
import { customerPaper } from '../papers/businessPapers';
import { errorText } from '../userError';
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
  if (item.action === 'CUSTOMER_CREATE') return '— → Đang hoạt động';
  if (item.action === 'CUSTOMER_SUSPEND') return 'Đang hoạt động → Tạm ngưng';
  if (item.action === 'CUSTOMER_REACTIVATE') return 'Tạm ngưng → Đang hoạt động';
  if (item.action === 'CUSTOMER_UPDATE') return 'Cập nhật trường hồ sơ';
  return '—';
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
          setAuditError(errorText(err, 'Không thể tải lịch sử thay đổi.'));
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
              {isSuspended ? 'Tạm ngưng' : 'Đang hoạt động'}
            </span>
          </div>
        </div>

        <PaperButton paper={() => customerPaper(customer)} />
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
      {isSuspended && (
        <div className="cust-status-banner cust-status-banner--suspended" role="note">
          <span className="cust-status-banner__icon cust-status-banner__icon--suspended" aria-hidden="true">
            !
          </span>
          <span>
            Khách hàng đang tạm ngưng. Các hợp đồng hiện có tạm dừng và chưa thể lập hợp đồng mới.
          </span>
        </div>
      )}

      {/* Business Information Card */}
      <section className="cust-card" aria-labelledby="cust-info-heading">
        <div className="cust-card__header">
          <h2 id="cust-info-heading">Thông tin khách hàng</h2>
        </div>

        <dl className="cust-info-grid">
          <div className="cust-info-item">
            <dt>Mã số thuế</dt>
            <dd className="cust-mono">{customer.taxCode}</dd>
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
            <dt>Thư điện tử</dt>
            <dd>{customer.contactEmail || '—'}</dd>
          </div>
          <div className="cust-info-item">
            <dt>SĐT</dt>
            <dd>{customer.contactPhone || '—'}</dd>
          </div>
          <div className="cust-info-item">
            <dt>Người phụ trách · Chỉ đọc</dt>
            <dd>{(customer.ownerFullName || customer.ownerUserName) || '—'}</dd>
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
                      <td>{entry.actorDisplayName ?? entry.actorUserName ?? 'Hệ thống'}</td>
                      <td>{formatDateTime(entry.occurredAtUtc)}</td>
                      <td>{AUDIT_ACTION_LABELS[entry.action] ?? 'Thao tác khác'}</td>
                      <td>{summarizeAuditChange(entry)}</td>
                      <td>{entry.reason || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )
          ) : null}
      </section>
    </div>
  );
}
