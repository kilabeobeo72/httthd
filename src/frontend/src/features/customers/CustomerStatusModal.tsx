import { useRef, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { useDialogFocus } from '../../shared/ui/useDialogFocus';
import type { CustomerItem } from './customerGateway';
import { CustomerApiError } from './customerGateway';
import { translateCustomerFieldError } from './httpCustomerGateway';

type Props = {
  mode: 'suspend' | 'reactivate';
  customer: CustomerItem;
  onClose: () => void;
  onConfirm: (reason: string) => Promise<void>;
  onReloadCustomer: (id: string) => Promise<void>;
};

export function CustomerStatusModal({
  mode,
  customer,
  onClose,
  onConfirm,
  onReloadCustomer,
}: Props) {
  const focusTrap = useDialogFocus<HTMLDivElement>();
  const reasonRef = useRef<HTMLTextAreaElement>(null);

  const [reason, setReason] = useState('');
  const [reasonError, setReasonError] = useState('');
  const [serverError, setServerError] = useState('');
  const [isConflict, setIsConflict] = useState(false);
  const [canRetry, setCanRetry] = useState(false);
  const [busy, setBusy] = useState(false);

  const isSuspend = mode === 'suspend';

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    setReasonError('');
    setServerError('');
    setIsConflict(false);
    setCanRetry(false);

    const trimmed = reason.trim();
    if (!isSuspend && !trimmed) {
      setReasonError('Vui lòng nhập lý do kích hoạt lại khách hàng.');
      reasonRef.current?.focus();
      return;
    }
    if (trimmed.length > 500) {
      setReasonError('Lý do không được vượt quá 500 ký tự.');
      return;
    }

    setBusy(true);
    try {
      await onConfirm(trimmed);
      onClose();
    } catch (err) {
      if (err instanceof CustomerApiError) {
        if (err.code === 'STATE_CONFLICT') {
          setIsConflict(true);
          setServerError(err.message);
        } else if (err.fields?.reason) {
          setReasonError(translateCustomerFieldError('reason', err.fields.reason));
        } else if (err.status === undefined || err.status >= 500) {
          setServerError('Không thể lưu trạng thái. Vui lòng thử lại. Dữ liệu bạn nhập được giữ nguyên.');
          setCanRetry(true);
        } else {
          setServerError(err.message);
        }
      } else {
        setServerError(
          err instanceof Error ? err.message : 'Không thể cập nhật trạng thái khách hàng.',
        );
      }
    } finally {
      setBusy(false);
    }
  }

  async function handleReload() {
    setBusy(true);
    try {
      await onReloadCustomer(customer.id);
      onClose();
    } finally {
      setBusy(false);
    }
  }

  const title = isSuspend
    ? `Tạm ngưng: ${customer.code}`
    : `Kích hoạt lại: ${customer.code}`;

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
        className="cust-status-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="cust-status-title"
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
        {isSuspend && !isConflict && (
          <div className="cust-status-modal__badge-icon" aria-hidden="true">
            !
          </div>
        )}

        <h2 id="cust-status-title" className="cust-status-modal__title">
          {title}
        </h2>
        <p className="cust-status-modal__name">{customer.name}</p>

        {isConflict ? (
          <>
            <div className="cust-alert cust-alert--error" role="alert">
              <Icon name="triangleAlert" size={16} />
              <span>{serverError}</span>
            </div>
            <p className="cust-status-modal__footnote">
              {isSuspend
                ? 'Trạng thái vòng đời của hợp đồng được giữ nguyên.'
                : 'Lý do kích hoạt lại được lưu trong lịch sử thay đổi.'}
            </p>
            <div className="cust-status-modal__actions">
              <button
                type="button"
                className="cust-btn cust-btn--secondary"
                disabled={busy}
                onClick={onClose}
              >
                Hủy
              </button>
              <button
                type="button"
                className="cust-btn cust-btn--primary"
                disabled={busy}
                onClick={handleReload}
              >
                {busy ? 'Đang tải lại...' : 'Tải lại hồ sơ'}
              </button>
            </div>
          </>
        ) : (
          <form onSubmit={handleSubmit} className="cust-status-modal__form" noValidate>
            {isSuspend ? (
              <div className="cust-alert cust-alert--error">
                <span>
                  Chặn hợp đồng mới và TẠM DỪNG khả năng sử dụng hợp đồng hiện có. Hồ sơ và tệp vẫn
                  xem được, không hủy (Cancelled) hay xóa.
                </span>
              </div>
            ) : null}

            {!isSuspend && <div className="cust-field">
              <label htmlFor="cust-status-reason">
                Lý do kích hoạt lại <span className="cust-required">*</span>
              </label>
              <textarea
                ref={reasonRef}
                id="cust-status-reason"
                className={`cust-textarea${reasonError ? ' is-error' : ''}`}
                rows={4}
                maxLength={500}
                disabled={busy}
                placeholder="Nhập lý do kích hoạt lại khách hàng..."
                value={reason}
                aria-invalid={Boolean(reasonError)}
                aria-describedby={reasonError ? 'cust-reason-error' : undefined}
                onChange={(e) => {
                  setReason(e.target.value);
                  if (reasonError) setReasonError('');
                  if (serverError) {
                    setServerError('');
                    setCanRetry(false);
                  }
                }}
              />
              {reasonError && (
                <p id="cust-reason-error" className="cust-field__error" role="alert">
                  {reasonError}
                </p>
              )}
            </div>}

            {!isSuspend && (
              <div className="cust-alert cust-alert--info">
                <span>
                  Chuyển về Active. Chỉ hợp đồng còn hợp lệ trạng thái/thời hạn được tiếp tục;
                  Cancelled/Expired không tự khôi phục.
                </span>
              </div>
            )}

            {serverError && (
              <div className="cust-alert cust-alert--error" role="alert">
                <Icon name="triangleAlert" size={16} />
                <span>{serverError}</span>
              </div>
            )}

            <p className="cust-status-modal__footnote">
              {isSuspend
                ? 'Trạng thái vòng đời của hợp đồng được giữ nguyên.'
                : 'Lý do kích hoạt lại được lưu trong lịch sử thay đổi.'}
            </p>

            <div className="cust-status-modal__actions">
              <button
                type="button"
                className="cust-btn cust-btn--secondary"
                disabled={busy}
                onClick={onClose}
              >
                Hủy
              </button>
              <button
                type="submit"
                className={isSuspend ? 'cust-btn cust-btn--danger' : 'cust-btn cust-btn--primary'}
                disabled={busy}
              >
                {busy
                  ? 'Đang xử lý...'
                  : canRetry
                    ? 'Thử lại'
                  : isSuspend
                    ? 'Xác nhận tạm ngưng'
                    : 'Xác nhận kích hoạt lại'}
              </button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}
