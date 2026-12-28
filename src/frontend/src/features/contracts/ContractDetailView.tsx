import './contractManagement.css';
import { ContractPaper, partyFields } from './ContractPaper';
import { CustomerApiError, type CustomerGateway, type CustomerItem } from '../customers/customerGateway';
import { httpCustomerGateway } from '../customers/httpCustomerGateway';
import { errorText, UserError } from '../userError';
import { useCallback, useEffect, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { DeletePdfModal, PdfFileModal } from './ContractAttachmentModals';
import type { AttachmentItem, ContractGateway, ContractItem, ContractVersionLink } from './contractGateway';
import { ContractApiError } from './contractGateway';
import { contractStatusLabel } from './contractStatusLabel';
import { MAX_PDF_FILES } from './httpContractGateway';
import { ContractApproval } from '../workflow/ContractApproval';
import { ContractChangeDetail } from './ContractChangeDetail';
import type { ContractChangeItem } from './contractChangeGateway';
import { ContractLifecycleActions } from './ContractLifecycleActions';
import { DocumentSigningPanel } from '../signing/DocumentSigningPanel';

type Props = {
  contract: ContractItem;
  canUpdate: boolean;
  gateway: ContractGateway;
  customerGateway?: CustomerGateway;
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
  customerGateway = httpCustomerGateway,
  onBack,
  onEdit,
  onOpenContract,
  onRefreshContract,
  onBanner,
  accountId,
  permissions = [],
}: Props) {
  const [change, setChange] = useState<ContractChangeItem>();
  const hasWorkflow = permissions.includes('CONTRACT_VIEW');
  const [uploadOpen, setUploadOpen] = useState(false);
  const canReadCustomer = permissions.includes('CUSTOMER_VIEW');
  const [client, setClient] = useState<CustomerItem | null | false>();
  const customer = canReadCustomer && client && client.id === contract.customerId ? client : undefined;
  useEffect(() => {
    let active = true;
    setClient(undefined);
    if (canReadCustomer) {
      Promise.resolve(customerGateway.get(contract.customerId))
        .then(row => { if (active) setClient(row ?? null); })
        .catch(cause => {
          if (!active) return;
          const restricted = cause instanceof CustomerApiError && (cause.status === 403 || cause.status === 404);
          setClient(restricted ? false : null);
        });
    }
    return () => { active = false; };
  }, [customerGateway, canReadCustomer, contract.customerId]);

  const [attachments, setAttachments] = useState<AttachmentItem[]>([]);
  const paper = attachments.find(file => file.paperVersion != null);
  const files = attachments.filter(file => file.paperVersion == null);
  const [attLoading, setAttLoading] = useState(true);
  const [attError, setAttError] = useState('');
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
      setAttError(errorText(err, 'Không thể tải danh sách tệp PDF.'));
    } finally {
      setAttLoading(false);
    }
  }, [contract.id, contract.version, gateway]);

  useEffect(() => {
    loadAttachments();
  }, [loadAttachments]);

  async function handleUploadFile(file: File, asPaper = false) {
    if (attachments.length >= MAX_PDF_FILES) {
      throw new UserError(`Mỗi hợp đồng chỉ được đính kèm tối đa ${MAX_PDF_FILES} tệp PDF.`);
    }
    let added: AttachmentItem;
    try {
      added = asPaper ? await gateway.uploadAttachment(contract.id, file, contract.version)
        : await gateway.uploadAttachment(contract.id, file);
    } catch (err) {
      if (err instanceof ContractApiError && (err.code === 'CUSTOMER_SUSPENDED' || err.code === 'CONTRACT_NOT_EDITABLE')) {
        await onRefreshContract();
      }
      throw err;
    }
    setAttachments(prev => [...prev, added]);
    if (!asPaper) onBanner({ type: 'success', message: `Đã tải lên tệp ${added.fileName}.` });
    await onRefreshContract().catch(() => setAttError('Đã lưu tệp nhưng chưa cập nhật được thông tin hợp đồng.'));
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

  if (change) return <ContractChangeDetail key={change.id} id={change.id} type={change.documentType}
    accountId={accountId} permissions={permissions} onBack={() => {
      setChange(undefined);
      void onRefreshContract().catch(() => onBanner({ type: 'error', message: 'Không thể tải lại hợp đồng.' }));
    }} />;

  return (
    <div className="ctr-detail">
      <button type="button" className="ctr-back-link" onClick={onBack}>
        <Icon name="chevronLeft" size={16} />
        <span>Danh sách hợp đồng</span>
      </button>

      <div className="ctr-contract-layout">
        <section className="ctr-card ctr-card--contract-info" aria-label="Thông tin hợp đồng">
          <div className="ctr-detail__header">
            <h1>Hợp đồng {contract.code}</h1>
            <ContractPaper key={contract.customerId} contract={contract} customer={customer}
              busy={attLoading || (canReadCustomer && client === undefined)}
              save={canMutate ? file => handleUploadFile(file, true) : undefined}
              savedUrl={paper ? gateway.downloadAttachmentUrl(contract.id, paper.id) + '?preview=true' : undefined} />
          </div>
          {contract.onHold && (
            <div className="ctr-status-banner ctr-status-banner--hold" role="note">
              <Icon name="triangleAlert" size={18} />
              <span>
                Hợp đồng tạm dừng do khách hàng đang tạm ngưng.
              </span>
            </div>
          )}

          <dl className="ctr-info-grid">
            <div className="ctr-info-item"><dt>Khách hàng</dt><dd>{contract.customerName}</dd></div>
            <div className="ctr-info-item"><dt>Thời hạn</dt><dd>{formatDate(contract.effectiveFrom ?? contract.startDate)} – {formatDate(contract.effectiveTo ?? contract.endDate)}</dd></div>
            <div className="ctr-info-item"><dt>Giá trị hợp đồng</dt><dd className="record-amount">{formatMoney(contract.value, contract.currencyCode)}</dd></div>
            <div className="ctr-info-item"><dt>Trạng thái</dt><dd>{contractStatusLabel(contract.status)}</dd></div>
            <div className="ctr-info-item"><dt>Mã khách hàng</dt><dd>{contract.customerCode}</dd></div>
            {customer && Object.entries(partyFields).map(([key, label]) =>
              key !== 'name' && key in customer && <div className="ctr-info-item" key={key}>
                <dt>{label}</dt><dd>{customer[key as keyof CustomerItem] || 'Chưa có'}</dd>
              </div>)}
            {canReadCustomer && client === null && <div className="ctr-info-item">
              <dt>Thông tin liên hệ</dt><dd>Không thể tải hồ sơ khách hàng</dd>
            </div>}
            {(contract.effectiveFrom && contract.effectiveFrom !== contract.startDate ||
              contract.effectiveTo && contract.effectiveTo !== contract.endDate) && (
              <div className="ctr-info-item">
                <dt>Thời hạn trên hợp đồng gốc</dt>
                <dd>{formatDate(contract.startDate)} – {formatDate(contract.endDate)}</dd>
              </div>
            )}
            <div className="ctr-info-item">
              <dt>Số kỳ thanh toán</dt>
              <dd>{contract.paymentPeriods} kỳ</dd>
            </div>

            <div className="ctr-info-item">
              <dt>Phụ trách</dt>
              <dd>{(contract.ownerFullName || contract.ownerUserName) ?? '—'}</dd>
            </div>

            <div className="ctr-info-item">
              <dt>Ngày tạo / Cập nhật</dt>
              <dd>
                {formatDateTime(contract.createdAtUtc)} / {formatDateTime(contract.updatedAtUtc)}
              </dd>
            </div>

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
          </dl>
          {(canMutate || files.length > 0 || attError) && <details className="ctr-documents">
            <summary>Tài liệu hợp đồng</summary>
            <div className="ctr-tools">
              {canMutate && (
                <button type="button" className="ctr-btn ctr-btn--secondary" disabled={attLoading}
                  onClick={() => setUploadOpen(true)}>Tải PDF lên</button>
              )}
            </div>
            {(attLoading || files.length > 0 || attError) && (
              <section className="ctr-card ctr-card--flush ctr-card--attachments" aria-label="Tệp đính kèm">
                {attLoading ? (
                  <div className="ctr-att-empty" role="status">Đang tải danh sách tệp PDF...</div>
                ) : files.length > 0 && (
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
                        {files.map((att) => (
                          <tr key={att.id}>
                            <td className="ctr-att-name">{att.fileName}</td>
                            <td>{formatBytes(att.sizeBytes)}</td>
                            <td className="ctr-muted">
                              {att.uploadedByUserName ?? 'Nhân viên kinh doanh'} - {formatDateTime(att.uploadedAtUtc)}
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
            )}
          </details>}
        </section>

        <div className="ctr-contract-work" role="group" aria-label="Thao tác hợp đồng">
          {hasWorkflow && <ContractApproval contract={contract} accountId={accountId} permissions={permissions}
            onEdit={canMutate ? onEdit : undefined} onRefresh={onRefreshContract} />}
          {hasWorkflow && (
            <ContractLifecycleActions key={contract.id} contract={contract} accountId={accountId}
              permissions={permissions} onOpenContract={onOpenContract} onSelect={setChange} />
          )}
          {hasWorkflow && (
            <DocumentSigningPanel
              documentType="Contract"
              documentId={contract.id}
              documentCode={contract.code}
              documentStatus={contract.status}
              permissions={permissions}
              onChanged={onRefreshContract}
            />
          )}
        </div>
      </div>

      {uploadOpen && canMutate && (
        <PdfFileModal onClose={() => setUploadOpen(false)} onConfirm={handleUploadFile} />
      )}

      {replaceTarget && (
        <PdfFileModal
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
