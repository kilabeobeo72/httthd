import { StepBar } from '../../shared/ui/StepBar';
import { errorText } from '../userError';
import { useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import type { CustomerItem } from '../customers/customerGateway';
import type {
  ContractInputData,
  ContractItem,
  CurrencyItem,
  UpdateContractData,
} from './contractGateway';
import { ContractApiError } from './contractGateway';
import { contractStatusLabel } from './contractStatusLabel';
import {
  translateContractFieldError,
  validateContractForm,
} from './httpContractGateway';

type Props = {
  mode: 'create' | 'edit';
  contract?: ContractItem;
  activeCustomers: CustomerItem[];
  customerSearch?: string;
  onCustomerSearch?: (search: string) => void;
  currencies: CurrencyItem[];
  onCancel: () => void;
  onCreate?: (data: ContractInputData) => Promise<void>;
  onUpdate?: (id: string, data: UpdateContractData) => Promise<void>;
  onReloadContract?: (id: string) => Promise<void>;
};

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
  const [page, setPage] = useState(0);
  const pages = [
    { title: 'Thông tin chung' },
    { title: 'Điều khoản' },
  ];
  function errorPage(fields: Record<string, string>) {
    return Object.keys(fields).some(field => !['paymentTerms', 'serviceTerms'].includes(field)) ? 0 : 1;
  }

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

    const invalid = Object.keys(clientErrors).length > 0;
    if (!isEdit && page < pages.length - 1 && (!invalid || errorPage(clientErrors) > page)) {
      setFieldErrors({});
      setPage(page + 1);
      return;
    }
    if (invalid) {
      setPage(errorPage(clientErrors));
      setFieldErrors(page === 0 && !isEdit
        ? Object.fromEntries(Object.entries(clientErrors).filter(([key]) => !['serviceTerms', 'paymentTerms'].includes(key)))
        : clientErrors);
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
        );
      }
    } catch (err) {
      if (err instanceof ContractApiError) {
        if (err.code === 'CONCURRENT_UPDATE') {
          setIsConflict(true);
          setGeneralError(errorText(err));
        } else if (err.fields && Object.keys(err.fields).length > 0) {
          const mapped: Record<string, string> = {};
          for (const [field, code] of Object.entries(err.fields)) {
            mapped[field] = translateContractFieldError(field, code);
          }
          setFieldErrors(mapped);
          setPage(errorPage(mapped));
          setGeneralError(errorText(err));
        } else {
          setGeneralError(errorText(err));
        }
      } else {
        setGeneralError(errorText(err, 'Không thể lưu hợp đồng.'));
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
        <div className="ctr-form-header__title-row">
          <h1>
            {isEdit && contract ? (
              <>Sửa hợp đồng <span className="ctr-form-header__code-inline">{contract.code}</span></>
            ) : 'Lập hợp đồng nháp'}
          </h1>
          {isEdit && contract && (
            <span className={'ctr-badge ctr-badge--' + contract.status.toLowerCase()}>
              {contractStatusLabel(contract.status)}
            </span>
          )}
        </div>
        {isEdit && contract && <span className="ctr-form-header__code-mobile">{contract.code}</span>}
      </div>

      {generalError && (
        <div className="ctr-alert ctr-alert--error" role="alert">
          <Icon name="triangleAlert" size={17} />
          <span>{generalError}</span>
        </div>
      )}

      <form aria-busy={busy} onSubmit={handleSubmit} className="ctr-form" noValidate>
        <StepBar steps={pages} current={page} onChange={setPage} disabled={busy || isConflict} />
        <section className="ctr-card step-page" hidden={page !== 0} aria-label="Thông tin chung">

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
                    aria-describedby={fieldErrors.customerId ? 'ctr-customer-error' : undefined}
                    onChange={(e) => {
                      setCustomerId(e.target.value);
                      clearFieldError('customerId');
                    }}
                  >
                    <option value="">Chọn khách hàng đang hoạt động</option>
                    {activeCustomers.map((c) => (
                      <option key={c.id} value={c.id}>
                        {c.code} — {c.name}
                      </option>
                    ))}
                  </select>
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

                value={value}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.value)}
                onChange={(e) => {
                  setValue(e.target.value);
                  clearFieldError('value');
                }}
              />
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

                value={paymentPeriods}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.paymentPeriods)}
                onChange={(e) => {
                  setPaymentPeriods(e.target.value);
                  clearFieldError('paymentPeriods');
                }}
              />
              {fieldErrors.paymentPeriods && (
                <p className="ctr-field__error" role="alert">
                  {fieldErrors.paymentPeriods}
                </p>
              )}
            </div>
          </div>
        </section>

        {/* Section 02 */}
        <section className="ctr-card step-page" hidden={page !== 1} aria-label="Điều khoản">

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

        {/* Actions */}
        <div className="ctr-form-actions">
          <div className="ctr-form-actions__btns">
            <button
              type="button"
              className="ctr-btn ctr-btn--secondary"
              disabled={busy}
              onClick={onCancel}
            >
              Hủy
            </button>
            {page > 0 && !isConflict && (
              <button type="button" className="ctr-btn ctr-btn--secondary" disabled={busy}
                onClick={() => setPage(page - 1)}>Bước trước</button>
            )}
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
                {busy ? 'Đang lưu...' : isEdit ? 'Lưu thay đổi' : page < pages.length - 1 ? 'Tiếp tục' : 'Lưu bản nháp'}
              </button>
            )}
          </div>
        </div>
      </form>
    </div>
  );
}
