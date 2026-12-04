import { useRef, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { useDialogFocus } from '../../shared/ui/useDialogFocus';
import type { CustomerInputData, CustomerItem, UpdateCustomerData } from './customerGateway';
import { CustomerApiError } from './customerGateway';
import { translateCustomerFieldError, validateCustomerForm } from './httpCustomerGateway';

type Props = {
  mode: 'create' | 'edit';
  customer?: CustomerItem;
  onClose: () => void;
  onCreate?: (data: CustomerInputData) => Promise<void>;
  onUpdate?: (id: string, data: UpdateCustomerData) => Promise<void>;
  onReloadCustomer?: (id: string) => Promise<void>;
};

export function CustomerFormModal({
  mode,
  customer,
  onClose,
  onCreate,
  onUpdate,
  onReloadCustomer,
}: Props) {
  const focusTrap = useDialogFocus<HTMLDivElement>();
  const nameRef = useRef<HTMLInputElement>(null);

  const [name, setName] = useState(customer?.name ?? '');
  const [taxCode, setTaxCode] = useState(customer?.taxCode ?? '');
  const [address, setAddress] = useState(customer?.address ?? '');
  const [representative, setRepresentative] = useState(customer?.representative ?? '');
  const [contactEmail, setContactEmail] = useState(customer?.contactEmail ?? '');
  const [contactPhone, setContactPhone] = useState(customer?.contactPhone ?? '');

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

    const input: CustomerInputData = {
      name,
      taxCode,
      address,
      representative,
      contactEmail,
      contactPhone,
    };

    const clientErrors = validateCustomerForm(input);
    if (Object.keys(clientErrors).length > 0) {
      setFieldErrors(clientErrors);
      return;
    }

    setFieldErrors({});
    setBusy(true);
    try {
      if (mode === 'create' && onCreate) {
        await onCreate(input);
      } else if (mode === 'edit' && customer && onUpdate) {
        await onUpdate(customer.id, { ...input, version: customer.version });
      }
      onClose();
    } catch (err) {
      if (err instanceof CustomerApiError) {
        if (err.code === 'CONCURRENT_UPDATE') {
          setIsConflict(true);
          setGeneralError(err.message);
        } else if (err.fields && Object.keys(err.fields).length > 0) {
          const mapped: Record<string, string> = {};
          for (const [field, code] of Object.entries(err.fields)) {
            mapped[field] = translateCustomerFieldError(field, code);
          }
          setFieldErrors(mapped);
          setGeneralError(err.message);
        } else {
          setGeneralError(err.message);
        }
      } else {
        setGeneralError(err instanceof Error ? err.message : 'Không thể lưu thông tin khách hàng.');
      }
    } finally {
      setBusy(false);
    }
  }

  async function handleReload() {
    if (!customer || !onReloadCustomer) {
      onClose();
      return;
    }
    setBusy(true);
    try {
      await onReloadCustomer(customer.id);
      onClose();
    } finally {
      setBusy(false);
    }
  }

  const isEdit = mode === 'edit' && Boolean(customer);
  const titleId = isEdit ? 'customer-edit-title' : 'customer-create-title';

  return (
    <div
      className="cust-modal-backdrop"
      role="presentation"
      onClick={() => {
        if (!busy) onClose();
      }}
    >
      <div
        ref={focusTrap.ref}
        className="cust-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        tabIndex={-1}
        onKeyDown={(e) => {
          if (e.key === 'Escape' && !busy) {
            e.preventDefault();
            onClose();
            return;
          }
          focusTrap.onKeyDown(e);
        }}
        onClick={(e) => e.stopPropagation()}
      >
        <div className="cust-modal__header">
          <div>
            <h2 id={titleId}>{isEdit ? 'Cập nhật khách hàng' : 'Tạo khách hàng'}</h2>
            <p className="cust-modal__subtitle">
              {isEdit ? 'UC01-04 · Thông tin khách hàng' : 'UC01-03 · Hồ sơ khách hàng mới'}
            </p>
          </div>
          <button
            type="button"
            className="cust-modal__close"
            aria-label="Đóng hộp thoại"
            disabled={busy}
            onClick={onClose}
          >
            <Icon name="close" size={18} />
          </button>
        </div>

        <form className="cust-modal__form" onSubmit={handleSubmit} noValidate>
          <div className="cust-modal__body">
            {!isEdit && (
              <div className="cust-info-box">
                <p>Mã KH-YYYY-000001 tự sinh; người tạo là phụ trách ban đầu.</p>
              </div>
            )}

            {isEdit && customer && (
              <>
                <div className="cust-form-row-2">
                  <div className="cust-field">
                    <label htmlFor="cust-ro-code" className="cust-field__label--muted">
                      Mã KH
                    </label>
                    <input
                      id="cust-ro-code"
                      type="text"
                      value={customer.code}
                      readOnly
                      disabled
                      className="cust-input cust-input--readonly"
                    />
                  </div>
                  <div className="cust-field">
                    <label htmlFor="cust-ro-owner" className="cust-field__label--muted">
                      Người phụ trách
                    </label>
                    <input
                      id="cust-ro-owner"
                      type="text"
                      value={customer.ownerUserName ?? '—'}
                      readOnly
                      disabled
                      className="cust-input cust-input--readonly"
                    />
                  </div>
                </div>

                {customer.status === 'Suspended' && (
                  <div className="cust-warning-box" role="note">
                    Sửa thông tin không tự kích hoạt lại.
                  </div>
                )}
              </>
            )}

            {generalError && (
              <div className="cust-alert cust-alert--error" role="alert">
                <Icon name="triangleAlert" size={16} />
                <span>{generalError}</span>
              </div>
            )}

            <div className="cust-field">
              <label htmlFor="cust-name">
                Tên khách hàng <span className="cust-required">*</span>
              </label>
              <input
                ref={nameRef}
                id="cust-name"
                type="text"
                className={`cust-input${fieldErrors.name ? ' is-error' : ''}`}
                placeholder="VD: Công ty TNHH An Phát"
                value={name}
                maxLength={200}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.name)}
                aria-describedby={fieldErrors.name ? 'cust-name-error' : undefined}
                onChange={(e) => {
                  setName(e.target.value);
                  clearFieldError('name');
                }}
              />
              {fieldErrors.name && (
                <p id="cust-name-error" className="cust-field__error" role="alert">
                  {fieldErrors.name}
                </p>
              )}
            </div>

            <div className="cust-field">
              <label htmlFor="cust-tax-code">
                Mã số thuế <span className="cust-required">*</span>
              </label>
              <input
                id="cust-tax-code"
                type="text"
                className={`cust-input${fieldErrors.taxCode ? ' is-error' : ''}`}
                placeholder="VD: 0102345678"
                value={taxCode}
                maxLength={50}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.taxCode)}
                aria-describedby={
                  fieldErrors.taxCode ? 'cust-tax-hint cust-tax-error' : 'cust-tax-hint'
                }
                onChange={(e) => {
                  setTaxCode(e.target.value);
                  clearFieldError('taxCode');
                }}
              />
              <p id="cust-tax-hint" className="cust-field__hint">
                Giữ số 0 đầu, bỏ khoảng trắng khi so trùng.
              </p>
              {fieldErrors.taxCode && (
                <p id="cust-tax-error" className="cust-field__error" role="alert">
                  {fieldErrors.taxCode}
                </p>
              )}
            </div>

            <div className="cust-field">
              <label htmlFor="cust-address">Địa chỉ</label>
              <input
                id="cust-address"
                type="text"
                className={`cust-input${fieldErrors.address ? ' is-error' : ''}`}
                placeholder="VD: 125 Nguyễn Văn Linh, Hà Nội"
                value={address}
                maxLength={500}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.address)}
                onChange={(e) => {
                  setAddress(e.target.value);
                  clearFieldError('address');
                }}
              />
              {fieldErrors.address && (
                <p className="cust-field__error" role="alert">
                  {fieldErrors.address}
                </p>
              )}
            </div>

            <div className="cust-field">
              <label htmlFor="cust-representative">Người đại diện</label>
              <input
                id="cust-representative"
                type="text"
                className={`cust-input${fieldErrors.representative ? ' is-error' : ''}`}
                placeholder="VD: Trần Hoàng Nam"
                value={representative}
                maxLength={200}
                disabled={busy}
                aria-invalid={Boolean(fieldErrors.representative)}
                onChange={(e) => {
                  setRepresentative(e.target.value);
                  clearFieldError('representative');
                }}
              />
              {fieldErrors.representative && (
                <p className="cust-field__error" role="alert">
                  {fieldErrors.representative}
                </p>
              )}
            </div>

            <div className="cust-form-row-2">
              <div className="cust-field">
                <label htmlFor="cust-email">Email</label>
                <input
                  id="cust-email"
                  type="email"
                  className={`cust-input${fieldErrors.contactEmail ? ' is-error' : ''}`}
                  placeholder="VD: nam@anphat.vn"
                  value={contactEmail}
                  maxLength={254}
                  disabled={busy}
                  aria-invalid={Boolean(fieldErrors.contactEmail)}
                  aria-describedby={fieldErrors.contactEmail ? 'cust-email-error' : undefined}
                  onChange={(e) => {
                    setContactEmail(e.target.value);
                    clearFieldError('contactEmail');
                  }}
                />
                {fieldErrors.contactEmail && (
                  <p id="cust-email-error" className="cust-field__error" role="alert">
                    {fieldErrors.contactEmail}
                  </p>
                )}
              </div>

              <div className="cust-field">
                <label htmlFor="cust-phone">SĐT</label>
                <input
                  id="cust-phone"
                  type="text"
                  className={`cust-input${fieldErrors.contactPhone ? ' is-error' : ''}`}
                  placeholder="VD: 0912 345 678"
                  value={contactPhone}
                  maxLength={30}
                  disabled={busy}
                  aria-invalid={Boolean(fieldErrors.contactPhone)}
                  onChange={(e) => {
                    setContactPhone(e.target.value);
                    clearFieldError('contactPhone');
                  }}
                />
                {fieldErrors.contactPhone && (
                  <p className="cust-field__error" role="alert">
                    {fieldErrors.contactPhone}
                  </p>
                )}
              </div>
            </div>
          </div>

          <div className="cust-modal__footer">
            <button
              type="button"
              className="cust-btn cust-btn--secondary"
              disabled={busy}
              onClick={onClose}
            >
              Hủy
            </button>
            {isConflict ? (
              <button
                type="button"
                className="cust-btn cust-btn--primary"
                disabled={busy}
                onClick={handleReload}
              >
                {busy ? 'Đang tải lại...' : 'Tải lại hồ sơ'}
              </button>
            ) : (
              <button type="submit" className="cust-btn cust-btn--primary" disabled={busy}>
                {busy ? 'Đang lưu...' : isEdit ? 'Lưu thay đổi' : 'Lưu khách hàng'}
              </button>
            )}
          </div>
        </form>
      </div>
    </div>
  );
}
