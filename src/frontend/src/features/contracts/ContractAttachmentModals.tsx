import { errorText } from '../userError';
import { useRef, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { useDialogFocus } from '../../shared/ui/useDialogFocus';
import type { AttachmentItem } from './contractGateway';
import { ContractApiError } from './contractGateway';
import { validatePdfFileClient } from './httpContractGateway';

function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

export function PdfFileModal({
  attachment,
  onClose,
  onConfirm,
}: {
  attachment?: AttachmentItem;
  onClose: () => void;
  onConfirm: (file: File) => Promise<void>;
}) {
  const focusTrap = useDialogFocus<HTMLDivElement>();
  const fileInputRef = useRef<HTMLInputElement>(null);

  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  function handleFileChange(file: File | null) {
    setError('');
    if (!file) {
      setSelectedFile(null);
      return;
    }
    const validationErr = validatePdfFileClient(file);
    if (validationErr) {
      setSelectedFile(null);
      setError(validationErr);
      return;
    }
    setSelectedFile(file);
  }

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    const validationErr = validatePdfFileClient(selectedFile);
    if (validationErr || !selectedFile) {
      setError(validationErr ?? 'Thiếu tệp PDF mới.');
      return;
    }

    setBusy(true);
    setError('');
    try {
      await onConfirm(selectedFile);
      onClose();
    } catch (err) {
      if (err instanceof ContractApiError) {
        setError(errorText(err));
      } else {
        setError(errorText(err, attachment ? 'Không thể thay thế tệp PDF.' : 'Không thể tải tệp PDF lên.'));
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <div
      className="ctr-modal-backdrop"
      role="presentation"
      onClick={() => {
        if (!busy) onClose();
      }}
    >
      <div
        ref={focusTrap.ref}
        className="ctr-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="ctr-replace-pdf-title"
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
        <h2 id="ctr-replace-pdf-title" className="ctr-modal__title">
          {attachment ? 'Thay tệp PDF' : 'Tải PDF lên'}
        </h2>
        {attachment && <p className="ctr-modal__desc">{attachment.fileName}</p>}

        <form onSubmit={handleSubmit} className="ctr-modal__form" noValidate>
          <div
            className="ctr-pdf-picker"
            role="button"
            tabIndex={0}
            onClick={() => fileInputRef.current?.click()}
            onKeyDown={(e) => {
              if (e.key === 'Enter' || e.key === ' ') {
                e.preventDefault();
                fileInputRef.current?.click();
              }
            }}
          >
            <input
              ref={fileInputRef}
              type="file"
              accept="application/pdf,.pdf"
              aria-label="Chọn PDF mới"
              className="ctr-sr-file"
              disabled={busy}
              onChange={(e) => handleFileChange(e.target.files?.[0] ?? null)}
            />
            <span className="ctr-pdf-picker__link">Chọn tệp PDF</span>
            {selectedFile && (
              <span className="ctr-pdf-picker__selected">
                {selectedFile.name} • {formatBytes(selectedFile.size)}
              </span>
            )}
          </div>

          {error && (
            <div className="ctr-alert ctr-alert--error" role="alert">
              <Icon name="triangleAlert" size={16} />
              <span>{error}</span>
            </div>
          )}

          <div className="ctr-modal__actions">
            <button
              type="button"
              className="ctr-btn ctr-btn--secondary"
              disabled={busy}
              onClick={onClose}
            >
              Hủy
            </button>
            <button type="submit" className="ctr-btn ctr-btn--primary" disabled={busy || !selectedFile}>
              {busy ? 'Đang tải…' : attachment ? 'Xác nhận thay' : 'Tải lên'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

export function DeletePdfModal({
  attachment,
  onClose,
  onConfirm,
}: {
  attachment: AttachmentItem;
  onClose: () => void;
  onConfirm: () => Promise<void>;
}) {
  const focusTrap = useDialogFocus<HTMLDivElement>();
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  async function handleConfirm() {
    setBusy(true);
    setError('');
    try {
      await onConfirm();
      onClose();
    } catch (err) {
      setError(errorText(err, 'Không thể xóa tệp PDF.'));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div
      className="ctr-modal-backdrop"
      role="presentation"
      onClick={() => {
        if (!busy) onClose();
      }}
    >
      <div
        ref={focusTrap.ref}
        className="ctr-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="ctr-delete-pdf-title"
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
        <h2 id="ctr-delete-pdf-title" className="ctr-modal__title">
          Xóa tệp PDF
        </h2>
        <p className="ctr-modal__desc">
          Gỡ <strong>{attachment.fileName}</strong> khỏi danh sách. Lịch sử thao tác vẫn được lưu.
        </p>

        {error && (
          <div className="ctr-alert ctr-alert--error" role="alert">
            <Icon name="triangleAlert" size={16} />
            <span>{error}</span>
          </div>
        )}

        <div className="ctr-modal__actions">
          <button
            type="button"
            className="ctr-btn ctr-btn--secondary"
            disabled={busy}
            onClick={onClose}
          >
            Hủy
          </button>
          <button
            type="button"
            className="ctr-btn ctr-btn--danger"
            disabled={busy}
            onClick={handleConfirm}
          >
            {busy ? 'Đang xóa...' : 'Xác nhận xóa'}
          </button>
        </div>
      </div>
    </div>
  );
}
