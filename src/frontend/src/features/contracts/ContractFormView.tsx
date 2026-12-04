import { useRef, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import type { CustomerItem } from '../customers/customerGateway';
import type {
  ContractInputData,
  ContractItem,
  CurrencyItem,
  UpdateContractData,
} from './contractGateway';
import { ContractApiError } from './contractGateway';
import {
  MAX_PDF_FILES,
  translateContractFieldError,
  validateContractForm,
  validatePdfFileClient,
} from './httpContractGateway';

type Props = {
  mode: 'create' | 'edit';
  contract?: ContractItem;
  activeCustomers: CustomerItem[];
  customerSearch?: string;
  onCustomerSearch?: (search: string) => void;
  currencies: CurrencyItem[];
  onCancel: () => void;
  onCreate?: (data: ContractInputData, queuedFiles: File[]) => Promise<void>;
  onUpdate?: (id: string, data: UpdateContractData) => Promise<void>;
  onReloadContract?: (id: string) => Promise<void>;
};

function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

export function ContractFormView({
  mode,
  contract,
  activeCustomers,
  customerSearch = '',
  onCustomerSearch,
  currencies,
  onCancel,
  onCreate,
  onUpdate,
  onReloadContract,
}: Props) {
  const isEdit = mode === 'edit' && Boolean(contract);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const [customerId, setCustomerId] = useState(contract?.customerId ?? '');
  const [startDate, setStartDate] = useState(contract?.startDate ?? '');
  const [endDate, setEndDate] = useState(contract?.endDate ?? '');
  const [value, setValue] = useState(contract ? String(contract.value) : '');
  const [currencyCode, setCurrencyCode] = useState(
    contract?.currencyCode ?? currencies[0]?.code ?? 'VND',
  );
  const [paymentPeriods, setPaymentPeriods] = useState(
    contract ? String(contract.paymentPeriods) : '',
  );
  const [paymentTerms, setPaymentTerms] = useState(contract?.paymentTerms ?? '');
  const [serviceTerms, setServiceTerms] = useState(contract?.serviceTerms ?? '');

  const [queuedFiles, setQueuedFiles] = useState<File[]>([]);
  const [fileError, setFileError] = useState('');
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [generalError, setGeneralError] = useState('');
  const [isConflict, setIsConflict] = useState(false);
  const [busy, setBusy] = useState(false);

  function clearFieldError(field: string) {
    setFieldErrors((prev) => {
      if (!prev[field]) return prev;
      const next = { ...prev };
      delete next[field];
      return next;
    });
  }

  function handleAddQueuedFiles(fileList: FileList | null) {
    setFileError('');
    if (!fileList || fileList.length === 0) return;
    const incoming = Array.from(fileList);
    if (queuedFiles.length + incoming.length > MAX_PDF_FILES) {
      setFileError(`Tối đa ${MAX_PDF_FILES} tệp PDF đính kèm cho mỗi hợp đồng.`);
      return;
    }
    const valid: File[] = [];
    for (const f of incoming) {
      const err = validatePdfFileClient(f);
      if (err) {
        setFileError(`${f.name}: ${err}`);
        return;
      }
      valid.push(f);
    }
    setQueuedFiles((prev) => [...prev, ...valid]);
  }

  function removeQueuedFile(index: number) {
    setQueuedFiles((prev) => prev.filter((_, idx) => idx !== index));
    setFileError('');
  }

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    setGeneralError('');
    setIsConflict(false);

    const clientErrors = validateContractForm(
      {
        customerId,
        startDate,
        endDate,
        value,
        currencyCode,
        paymentTerms,
        serviceTerms,
        paymentPeriods,
      },
      !isEdit,
    );

    if (Object.keys(clientErrors).length > 0) {
      setFieldErrors(clientErrors);
      return;
    }

    setFieldErrors({});
    setBusy(true);
    try {
      if (isEdit && contract && onUpdate) {
        await onUpdate(contract.id, {
          version: contract.version,
          startDate,
          endDate,
          value: Number(value.trim()),
          currencyCode,
          paymentTerms: paymentTerms.trim(),
          serviceTerms: serviceTerms.trim(),
          paymentPeriods: Number(paymentPeriods.trim()),
        });
      } else if (!isEdit && onCreate) {
        await onCreate(
          {
            customerId,
            startDate,
            endDate,
            value: Number(value.trim()),
            currencyCode,
            paymentTerms: paymentTerms.trim(),
            serviceTerms: serviceTerms.trim(),
            paymentPeriods: Number(paymentPeriods.trim()),
          },
          queuedFiles,
        );
      }
    } catch (err) {
      if (err instanceof ContractApiError) {
        if (err.code === 'CONCURRENT_UPDATE') {
          setIsConflict(true);
          setGeneralError(err.message);
        } else if (err.fields && Object.keys(err.fields).length > 0) {
          const mapped: Record<string, string> = {};
          for (const [field, code] of Object.entries(err.fields)) {
            mapped[field] = translateContractFieldError(field, code);
          }
          setFieldErrors(mapped);
          setGeneralError(err.message);
        } else {
          setGeneralError(err.message);
        }
      } else {
        setGeneralError(err instanceof Error ? err.message : 'Không thể lưu hợp đồng.');
      }
    } finally {
      setBusy(false);
    }
  }

  async function handleReload() {
    if (!contract || !onReloadContract) return;
    setBusy(true);
    try {
      await onReloadContract(contract.id);
      setIsConflict(false);
      setGeneralError('');
    } finally {
      setBusy(false);
    }
  }

  const availableCurrencies =
    currencies.length > 0
      ? currencies
      : [
          { code: 'VND', name: 'VND' },
          { code: 'USD', name: 'USD' },
          { code: 'EUR', name: 'EUR' },
        ];

  return (
    <div className="ctr-form-view">
      <div className="ctr-form-header">
        <div className="ctr-form-header__mobile-crumb">
          Hợp đồng <span>/</span> {isEdit ? 'Chỉnh sửa' : 'Tạo mới'}
        </div>
        <div className="ctr-form-header__title-row">
          <h1>
            {isEdit && contract ? (
              <>Sửa hợp đồng <span className="ctr-form-header__code-inline">{contract.code}</span></>
            ) : 'Lập hợp đồng nháp'}
          </h1>
          <span className="ctr-badge ctr-badge--draft">{contract?.status ?? 'Draft'}</span>
        </div>
        {isEdit && contract && <span className="ctr-form-header__code-mobile">{contract.code}</span>}
        <p className="ctr-form-header__sub">
          {isEdit
            ? 'Mã HD-YYYY-000001 tự sinh • Đang chỉnh sửa bản nháp đã lưu'
            : 'Mã HD-YYYY-000001 tự sinh • Bản nháp chỉ được lưu, chưa gửi phê duyệt'}
        </p>
        <p className="ctr-form-header__sub-mobile">Mã HD-YYYY-000001 tự sinh</p>
      </div>

      {generalError && (
        <div className="ctr-alert ctr-alert--error" role="alert">
          <Icon name="triangleAlert" size={17} />
          <span>{generalError}</span>
        </div>
      )}

      <form onSubmit={handleSubmit} className="ctr-form" noValidate>
        {/* Section 01 */}
        <section className="ctr-card" aria-labelledby="ctr-sec-01">
          <div className="ctr-card__head">
            <h2 id="ctr-sec-01">01 &nbsp;Thông tin hợp đồng</h2>
            <span className="ctr-card__hint">Các trường có dấu * là bắt buộc</span>
          </div>

          <div className="ctr-grid-3 ctr-grid-3--dates">
            <div className="ctr-field">
              <label htmlFor="ctr-customer">
                Khách hàng <span className="ctr-required">*</span>
              </label>
              {isEdit && contract ? (
                <>
                  <div className="ctr-readonly-input">
                    <span>{contract.customerName}</span>
                    <span className="ctr-readonly-tag">Đã khóa</span>
                  </div>
                  <p className="ctr-field__hint">Không thể đổi khách hàng sau khi lưu Draft</p>
                </>
              ) : (
                <>
                  <input
                    type="search"
                    className="ctr-input"
                    aria-label="Tìm khách hàng để lập hợp đồng"
                    placeholder="Tìm theo mã, tên hoặc MST"
                    value={customerSearch}
                    disabled={busy}
                    onChange={(e) => {
                      setCustomerId('');
                      onCustomerSearch?.(e.target.value);
                    }}
                  />
                  <select
                    id="ctr-customer"
                    className={`ctr-input${fieldErrors.customerId ? ' is-error' : ''}`}
                    value={customerId}
                    disabled={busy}
                    aria-invalid={Boolean(fieldErrors.customerId)}
                    aria-describedby={
                      fieldErrors.customerId ? 'ctr-customer-error' : 'ctr-customer-hint'
                    }
                    onChange={(e) => {
                      setCustomerId(e.target.value);
                      clearFieldError('customerId');
                    }}
                  >
                    <option value="">Chọn khách hàng đang Active</option>
                    {activeCustomers.map((c) => (
                      <option key={c.id} value={c.id}>
                        {c.code} — {c.name}
                      </option>
                    ))}
                  </select>
                  <p id="ctr-customer-hint" className="ctr-field__hint">
                    Chỉ hiển thị khách hàng có trạng thái Active
                  </p>
                  {fieldErrors.customerId && (
                    <p id="ctr-customer-error" className="ctr-field__error" role="alert">
                      {fieldErrors.customerId}
                    </p>
                  )}
                </>
              )}
            </div>

            <div className="ctr-field">
              <label htmlFor="ctr-start-date">
                Ngày bắt đầu <span className="ctr-required">*</span>
              </label>
              <input
                id="ctr-start-date"
                type="date"
                className={`ctr-input${fieldErrors.startDate ? ' is-error' : ''}`}
                value={startDate}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.startDate)}
                onChange={(e) => {
                  setStartDate(e.target.value);
                  clearFieldError('startDate');
                }}
              />
              {fieldErrors.startDate && (
                <p className="ctr-field__error" role="alert">
                  {fieldErrors.startDate}
                </p>
              )}
            </div>

            <div className="ctr-field">
              <label htmlFor="ctr-end-date">
                Ngày kết thúc <span className="ctr-required">*</span>
              </label>
              <input
                id="ctr-end-date"
                type="date"
                className={`ctr-input${fieldErrors.endDate ? ' is-error' : ''}`}
                value={endDate}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.endDate)}
                onChange={(e) => {
                  setEndDate(e.target.value);
                  clearFieldError('endDate');
                }}
              />
              {fieldErrors.endDate && (
                <p className="ctr-field__error" role="alert">
                  {fieldErrors.endDate}
                </p>
              )}
            </div>
          </div>

          <div className="ctr-grid-3 ctr-grid-3--finance">
            <div className="ctr-field">
              <label htmlFor="ctr-value">
                Giá trị <span className="ctr-required">*</span>
              </label>
              <input
                id="ctr-value"
                type="text"
                inputMode="numeric"
                className={`ctr-input${fieldErrors.value ? ' is-error' : ''}`}
                placeholder="Nhập giá trị hợp đồng"
                value={value}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.value)}
                onChange={(e) => {
                  setValue(e.target.value);
                  clearFieldError('value');
                }}
              />
              <p className="ctr-field__hint">Số nguyên &gt; 0</p>
              {fieldErrors.value && (
                <p className="ctr-field__error" role="alert">
                  {fieldErrors.value}
                </p>
              )}
            </div>

            <div className="ctr-field">
              <label htmlFor="ctr-currency">
                Đồng tiền <span className="ctr-required">*</span>
              </label>
              <select
                id="ctr-currency"
                className={`ctr-input${fieldErrors.currencyCode ? ' is-error' : ''}`}
                value={currencyCode}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.currencyCode)}
                onChange={(e) => {
                  setCurrencyCode(e.target.value);
                  clearFieldError('currencyCode');
                }}
              >
                {availableCurrencies.map((cur) => (
                  <option key={cur.code} value={cur.code}>
                    {cur.code}
                  </option>
                ))}
              </select>
              <p className="ctr-field__hint">VND / USD / EUR</p>
              {fieldErrors.currencyCode && (
                <p className="ctr-field__error" role="alert">
                  {fieldErrors.currencyCode}
                </p>
              )}
            </div>

            <div className="ctr-field">
              <label htmlFor="ctr-periods">
                Số kỳ thanh toán <span className="ctr-required">*</span>
              </label>
              <input
                id="ctr-periods"
                type="text"
                inputMode="numeric"
                className={`ctr-input${fieldErrors.paymentPeriods ? ' is-error' : ''}`}
                placeholder="Nhập số kỳ"
                value={paymentPeriods}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.paymentPeriods)}
                onChange={(e) => {
                  setPaymentPeriods(e.target.value);
                  clearFieldError('paymentPeriods');
                }}
              />
              <p className="ctr-field__hint">Số nguyên &gt; 0</p>
              {fieldErrors.paymentPeriods && (
                <p className="ctr-field__error" role="alert">
                  {fieldErrors.paymentPeriods}
                </p>
              )}
            </div>
          </div>
        </section>

        {/* Section 02 */}
        <section className="ctr-card" aria-labelledby="ctr-sec-02">
          <div className="ctr-card__head">
            <h2 id="ctr-sec-02">02 &nbsp;Điều khoản hợp đồng</h2>
          </div>

          <div className="ctr-grid-2">
            <div className="ctr-field">
              <label htmlFor="ctr-payment-terms">
                Điều khoản thanh toán <span className="ctr-required">*</span>
              </label>
              <textarea
                id="ctr-payment-terms"
                className={`ctr-textarea${fieldErrors.paymentTerms ? ' is-error' : ''}`}
                rows={4}
                maxLength={4000}
                placeholder="Nhập điều khoản thanh toán..."
                value={paymentTerms}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.paymentTerms)}
                onChange={(e) => {
                  setPaymentTerms(e.target.value);
                  clearFieldError('paymentTerms');
                }}
              />
              {fieldErrors.paymentTerms && (
                <p className="ctr-field__error" role="alert">
                  {fieldErrors.paymentTerms}
                </p>
              )}
            </div>

            <div className="ctr-field">
              <label htmlFor="ctr-service-terms">
                Điều khoản dịch vụ <span className="ctr-required">*</span>
              </label>
              <textarea
                id="ctr-service-terms"
                className={`ctr-textarea${fieldErrors.serviceTerms ? ' is-error' : ''}`}
                rows={4}
                maxLength={4000}
                placeholder="Nhập điều khoản dịch vụ..."
                value={serviceTerms}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.serviceTerms)}
                onChange={(e) => {
                  setServiceTerms(e.target.value);
                  clearFieldError('serviceTerms');
                }}
              />
              {fieldErrors.serviceTerms && (
                <p className="ctr-field__error" role="alert">
                  {fieldErrors.serviceTerms}
                </p>
              )}
            </div>
          </div>
        </section>

        {/* Section 03 */}
        <section className="ctr-card" aria-labelledby="ctr-sec-03">
          <div className="ctr-card__head">
            <h2 id="ctr-sec-03">03 &nbsp;Tài liệu đính kèm</h2>
            <span className="ctr-card__hint">PDF • Không bắt buộc</span>
          </div>

          {!isEdit ? (
            <>
              <div
                className="ctr-dropzone"
                role="button"
                tabIndex={0}
                onClick={() => fileInputRef.current?.click()}
                onKeyDown={(e) => {
                  if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    fileInputRef.current?.click();
                  }
                }}
                onDragOver={(e) => e.preventDefault()}
                onDrop={(e) => {
                  e.preventDefault();
                  handleAddQueuedFiles(e.dataTransfer.files);
                }}
              >
                <input
                  ref={fileInputRef}
                  type="file"
                  accept="application/pdf,.pdf"
                  multiple
                  aria-label="Chọn tệp PDF đính kèm"
                  className="ctr-sr-file"
                  disabled={busy}
                  onChange={(e) => {
                    handleAddQueuedFiles(e.target.files);
                    e.target.value = '';
                  }}
                />
                <span className="ctr-pdf-badge">PDF</span>
                <div className="ctr-dropzone__copy">
                  <strong>Kéo thả PDF vào đây hoặc chọn tệp</strong>
                  <span>Không bắt buộc khi lưu Draft. Tối đa 10 PDF, ≤ 10 MB/tệp.</span>
                </div>
              </div>

              {fileError && (
                <div className="ctr-alert ctr-alert--error" role="alert">
                  <Icon name="triangleAlert" size={16} />
                  <span>{fileError}</span>
                </div>
              )}

              {queuedFiles.length > 0 && (
                <ul className="ctr-queued-list">
                  {queuedFiles.map((file, idx) => (
                    <li key={`${file.name}-${idx}`} className="ctr-queued-item">
                      <span>
                        <strong>{file.name}</strong> ({formatBytes(file.size)})
                      </span>
                      <button
                        type="button"
                        className="ctr-action-link ctr-action-link--danger"
                        disabled={busy}
                        onClick={() => removeQueuedFile(idx)}
                      >
                        Gỡ
                      </button>
                    </li>
                  ))}
                </ul>
              )}
            </>
          ) : (
            <div className="ctr-dropzone ctr-dropzone--readonly">
              <span className="ctr-pdf-badge">PDF</span>
              <div className="ctr-dropzone__copy">
                <strong>Quản lý tệp PDF ở màn Chi tiết hợp đồng</strong>
                <span>
                  Sau khi lưu thay đổi, bạn có thể tải lên, xem, thay thế hoặc gỡ PDF tại màn chi
                  tiết.
                </span>
              </div>
            </div>
          )}
        </section>

        {/* Actions */}
        <div className="ctr-form-actions">
          <span className="ctr-form-actions__note">Thông tin được lưu ở trạng thái Draft.</span>
          <div className="ctr-form-actions__btns">
            <button
              type="button"
              className="ctr-btn ctr-btn--secondary"
              disabled={busy}
              onClick={onCancel}
            >
              Hủy
            </button>
            {isConflict ? (
              <button
                type="button"
                className="ctr-btn ctr-btn--primary"
                disabled={busy}
                onClick={handleReload}
              >
                {busy ? 'Đang tải lại...' : 'Tải lại hồ sơ'}
              </button>
            ) : (
              <button type="submit" className="ctr-btn ctr-btn--primary" disabled={busy}>
                {busy ? 'Đang lưu...' : isEdit ? 'Lưu thay đổi' : 'Lưu bản nháp (Draft)'}
              </button>
            )}
          </div>
        </div>
      </form>
    </div>
  );
}
