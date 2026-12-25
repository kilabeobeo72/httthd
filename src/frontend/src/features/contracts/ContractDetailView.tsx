import { useCallback, useEffect, useRef, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { DeletePdfModal, ReplacePdfModal } from './ContractAttachmentModals';
import type { AttachmentItem, ContractGateway, ContractItem, ContractVersionLink } from './contractGateway';
import { ContractApiError } from './contractGateway';
import { contractStatusLabel } from './contractStatusLabel';
import { MAX_PDF_FILES, validatePdfFileClient } from './httpContractGateway';
import { ContractApproval } from '../workflow/ContractApproval';
import { ContractLifecycleActions } from './ContractLifecycleActions';

type Props = {
  contract: ContractItem;
  canUpdate: boolean;
  gateway: ContractGateway;
  onBack: () => void;
  onEdit: () => void;
  onOpenContract?: (link: ContractVersionLink) => void;
  onRefreshContract: () => Promise<void>;
  onBanner: (banner: { type: 'success' | 'error'; message: string }) => void;
  accountId?: string;
  permissions?: readonly string[];
};

function formatDate(isoDate: string): string {
  const parts = isoDate.split('-');
  if (parts.length !== 3) return isoDate;
  return `${parts[2]}/${parts[1]}/${parts[0]}`;
}

function formatDateTime(iso: string): string {
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return iso;
  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).format(d);
}

function formatMoney(amount: number, currency: string): string {
  return `${new Intl.NumberFormat('vi-VN').format(amount)} ${currency}`;
}

function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

export function ContractDetailView({
  contract,
  canUpdate,
  gateway,
  onBack,
  onEdit,
  onOpenContract,
  onRefreshContract,
  onBanner,
  accountId,
  permissions,
}: Props) {
  const uploadInputRef = useRef<HTMLInputElement>(null);

  const [attachments, setAttachments] = useState<AttachmentItem[]>([]);
  const [attLoading, setAttLoading] = useState(false);
  const [attError, setAttError] = useState('');
  const [uploading, setUploading] = useState(false);
  const [replaceTarget, setReplaceTarget] = useState<AttachmentItem | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<AttachmentItem | null>(null);

  const isEditableStatus = contract.status === 'Draft' || contract.status === 'RevisionRequested';
  const canMutate = canUpdate && isEditableStatus && !contract.onHold;

  const loadAttachments = useCallback(async () => {
    setAttLoading(true);
    setAttError('');
    try {
      const items = await gateway.listAttachments(contract.id);
      setAttachments(items);
    } catch (err) {
      setAttError(err instanceof Error ? err.message : 'Không thể tải danh sách tệp PDF.');
    } finally {
      setAttLoading(false);
    }
  }, [contract.id, gateway]);

  useEffect(() => {
    loadAttachments();
  }, [loadAttachments]);

  async function handleUploadFile(file: File | null) {
    if (!file) return;
    setAttError('');

    if (attachments.length >= MAX_PDF_FILES) {
      setAttError(
        `Từ chối: hợp đồng đã đạt tối đa ${MAX_PDF_FILES} tệp PDF. Vui lòng gỡ bớt hoặc dùng chức năng Thay PDF.`,
      );
      return;
    }

    const clientErr = validatePdfFileClient(file);
    if (clientErr) {
      setAttError(`Từ chối: ${clientErr}`);
      return;
    }

    setUploading(true);
    try {
      const added = await gateway.uploadAttachment(contract.id, file);
      setAttachments((prev) => [...prev, added]);
      await onRefreshContract();
      onBanner({ type: 'success', message: `Đã tải lên tệp ${added.fileName}.` });
    } catch (err) {
      if (err instanceof ContractApiError) {
        setAttError(`Từ chối: ${err.message}`);
        if (err.code === 'CUSTOMER_SUSPENDED' || err.code === 'CONTRACT_NOT_EDITABLE') {
          await onRefreshContract();
        }
      } else {
        setAttError(err instanceof Error ? err.message : 'Không thể tải tệp PDF lên.');
      }
    } finally {
      setUploading(false);
    }
  }

  async function handleReplaceConfirm(file: File) {
    if (!replaceTarget) return;
    const updated = await gateway.replaceAttachment(contract.id, replaceTarget.id, file);
    setAttachments((prev) => prev.map((a) => (a.id === replaceTarget.id ? updated : a)));
    await onRefreshContract();
    onBanner({ type: 'success', message: `Đã thay bằng tệp ${updated.fileName}.` });
  }

  async function handleDeleteConfirm() {
    if (!deleteTarget) return;
    const removedName = deleteTarget.fileName;
    await gateway.deleteAttachment(contract.id, deleteTarget.id);
    setAttachments((prev) => prev.filter((a) => a.id !== deleteTarget.id));
    await onRefreshContract();
    onBanner({ type: 'success', message: `Đã gỡ tệp ${removedName} khỏi danh sách hiện hành.` });
  }

  return (
    <div className="ctr-detail">
      <button type="button" className="ctr-back-link" onClick={onBack}>
        <Icon name="chevronLeft" size={16} />
        <span>Danh sách hợp đồng</span>
      </button>

      <div className="ctr-detail__header">
        <div>
          <h1>Hợp đồng {contract.code}</h1>
          <div className="ctr-detail__meta">
            <span className={`ctr-badge ctr-badge--${contract.status.toLowerCase()}`}>
              {contractStatusLabel(contract.status)}
            </span>
            {contract.onHold && (
              <span className="ctr-badge ctr-badge--hold">Tạm dừng (KH Suspended)</span>
            )}
            <span className="ctr-detail__submeta">
              Phụ trách: {contract.ownerUserName ?? '—'}
            </span>
          </div>
        </div>

        {canMutate && (
          <button type="button" className="ctr-btn ctr-btn--primary" onClick={onEdit}>
            Chỉnh sửa
          </button>
        )}
      </div>

      {/* Eligibility / Hold Banner */}
      {contract.onHold ? (
        <div className="ctr-status-banner ctr-status-banner--hold" role="note">
          <Icon name="triangleAlert" size={18} />
          <span>
            Khách hàng đang tạm ngưng (Suspended): hợp đồng tạm dừng sử dụng, không thể chỉnh sửa
            hoặc thay đổi tệp PDF. Bạn vẫn có thể xem hồ sơ và tải PDF hiện có.
          </span>
        </div>
      ) : canMutate ? (
        <div className="ctr-status-banner ctr-status-banner--editable" role="note">
          <Icon name="check" size={18} />
          <span>
            Bạn là Sales phụ trách. Được chỉnh sửa khi Draft / Revision Requested và khách hàng
            Active.
          </span>
        </div>
      ) : (
        <div className="ctr-status-banner ctr-status-banner--readonly" role="note">
          <Icon name="info" size={18} />
          <span>
            {canUpdate
              ? `Nội dung hợp đồng ở trạng thái ${contractStatusLabel(contract.status)} được khóa chỉnh sửa.`
              : 'Chế độ chỉ đọc. Bạn có quyền xem hợp đồng và tải PDF (CONTRACT_VIEW).'}
          </span>
        </div>
      )}

      {permissions?.includes('CONTRACT_VIEW') && <ContractApproval contract={contract} accountId={accountId}
        permissions={permissions} onRefresh={onRefreshContract} />}
      {permissions?.includes('CONTRACT_VIEW') && <ContractLifecycleActions key={contract.id} contract={contract}
        accountId={accountId} permissions={permissions} onOpenContract={onOpenContract} onRefresh={onRefreshContract} />}

      {/* Contract Information Card */}
      <section className="ctr-card ctr-card--contract-info" aria-labelledby="ctr-detail-info">
        <div className="ctr-card__head">
          <h2 id="ctr-detail-info">Thông tin hợp đồng</h2>
          <span className="ctr-card__caption">Hồ sơ hợp đồng • US-03</span>
        </div>

        <dl className="ctr-info-grid">
          <div className="ctr-info-item">
            <dt>Khách hàng</dt>
            <dd>
              <div>{contract.customerName}</div>
              <span
                className={`ctr-badge ctr-badge--sm ${contract.onHold ? 'ctr-badge--hold' : 'ctr-badge--active'}`}
              >
                {contract.onHold ? 'Suspended' : 'Active'}
              </span>
            </dd>
          </div>

          <div className="ctr-info-item">
            <dt>{contract.effectiveTo ? 'Thời hạn trên hợp đồng gốc' : 'Ngày hiệu lực'}</dt>
            <dd>
              {formatDate(contract.startDate)} – {formatDate(contract.endDate)}
            </dd>
          </div>

          <div className="ctr-info-item">
            <dt>Giá trị &amp; Đồng tiền</dt>
            <dd>
              <div>{formatMoney(contract.value, contract.currencyCode)}</div>
            </dd>
          </div>

          <div className="ctr-info-item">
            <dt>Số kỳ thanh toán</dt>
            <dd>{contract.paymentPeriods} kỳ</dd>
          </div>

          <div className="ctr-info-item">
            <dt>Phụ trách</dt>
            <dd>{contract.ownerUserName ?? '—'}</dd>
          </div>

          <div className="ctr-info-item">
            <dt>Ngày tạo / Cập nhật</dt>
            <dd>
              {formatDateTime(contract.createdAtUtc)} / {formatDateTime(contract.updatedAtUtc)}
            </dd>
          </div>
        </dl>

        <div className="ctr-terms-box">
          {contract.effectivePaymentTerms && contract.effectivePaymentTerms !== contract.paymentTerms && (
            <div className="ctr-info-item">
              <dt>Điều khoản thanh toán đang áp dụng</dt>
              <dd>{contract.effectivePaymentTerms}</dd>
            </div>
          )}
          <div className="ctr-info-item">
            <dt>{contract.effectiveFrom ? 'Điều khoản thanh toán trên hợp đồng gốc' : 'Điều khoản thanh toán'}</dt>
            <dd>{contract.paymentTerms}</dd>
          </div>
          <div className="ctr-info-item">
            <dt>Điều khoản dịch vụ</dt>
            <dd>{contract.serviceTerms}</dd>
          </div>
        </div>
      </section>

      {/* PDF Attachments Card */}
      <section className="ctr-card ctr-card--flush ctr-card--attachments" aria-labelledby="ctr-attachments-heading">
        <div className="ctr-attachments-head">
          <div>
            <h2 id="ctr-attachments-heading">
              Tệp PDF đính kèm ({attachments.length} / {MAX_PDF_FILES} tệp)
            </h2>
            <p>Tối đa 10 MB mỗi tệp</p>
          </div>

          {canMutate && (
            <div>
              <input
                ref={uploadInputRef}
                type="file"
                accept="application/pdf,.pdf"
                aria-label="Chọn tệp PDF để tải lên"
                className="ctr-sr-file"
                disabled={uploading}
                onChange={(e) => {
                  const file = e.target.files?.[0] ?? null;
                  e.target.value = '';
                  void handleUploadFile(file);
                }}
              />
              <button
                type="button"
                className="ctr-btn ctr-btn--primary"
                disabled={uploading}
                onClick={() => uploadInputRef.current?.click()}
              >
                <Icon name="plus" size={16} />
                <span>{uploading ? 'Đang tải lên...' : 'Tải PDF lên'}</span>
              </button>
            </div>
          )}
        </div>

        {attLoading ? (
          <div className="ctr-att-empty" role="status">
            Đang tải danh sách tệp PDF...
          </div>
        ) : attachments.length === 0 ? (
          <div className="ctr-att-empty">
            Chưa có tệp PDF đính kèm nào cho hợp đồng này.
          </div>
        ) : (
          <div className="ctr-table-wrap">
            <table className="ctr-table ctr-table--att">
              <thead>
                <tr>
                  <th>Tên tệp</th>
                  <th>Dung lượng</th>
                  <th>Người tải lên · Ngày tải</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {attachments.map((att) => (
                  <tr key={att.id}>
                    <td className="ctr-att-name">{att.fileName}</td>
                    <td>{formatBytes(att.sizeBytes)}</td>
                    <td className="ctr-muted">
                      {att.uploadedByUserName ?? 'Sales'} - {formatDateTime(att.uploadedAtUtc)}
                    </td>
                    <td>
                      <div className="ctr-row-actions">
                        <a
                          href={gateway.downloadAttachmentUrl(contract.id, att.id)}
                          target="_blank"
                          rel="noopener noreferrer"
                          download={att.fileName}
                          className="ctr-action-link"
                        >
                          Xem/Tải
                        </a>
                        {canMutate && (
                          <>
                            <button
                              type="button"
                              className="ctr-action-link"
                              onClick={() => {
                                setAttError('');
                                setReplaceTarget(att);
                              }}
                            >
                              Thay PDF
                            </button>
                            <button
                              type="button"
                              className="ctr-action-link ctr-action-link--danger"
                              onClick={() => {
                                setAttError('');
                                setDeleteTarget(att);
                              }}
                            >
                              Xóa
                            </button>
                          </>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {attError && (
          <div className="ctr-att-error-wrap">
            <div className="ctr-alert ctr-alert--error" role="alert">
              <Icon name="triangleAlert" size={16} />
              <span>{attError}</span>
            </div>
          </div>
        )}
      </section>

      {replaceTarget && (
        <ReplacePdfModal
          attachment={replaceTarget}
          onClose={() => setReplaceTarget(null)}
          onConfirm={handleReplaceConfirm}
        />
      )}

      {deleteTarget && (
        <DeletePdfModal
          attachment={deleteTarget}
          onClose={() => setDeleteTarget(null)}
          onConfirm={handleDeleteConfirm}
        />
      )}
    </div>
  );
}
