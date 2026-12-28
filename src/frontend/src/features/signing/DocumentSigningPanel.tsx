import { useCallback, useEffect, useState } from 'react';
import { ActionDialog } from '../../shared/ui/ActionDialog';
import { errorText } from '../userError';
import { useWorkflowCommand } from '../workflow/useWorkflowCommand';
import {
  signingDocumentTypeLabel,
  signingGateway,
  signingStatusLabel,
  type DocumentIssuance,
  type SigningGateway,
  type SigningSession,
} from './signingGateway';
import './signing.css';

function formatDateTime(iso: string | null | undefined) {
  if (!iso) return '—';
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

export function DocumentSigningPanel({
  documentType,
  documentId,
  documentCode,
  documentStatus,
  permissions,
  gateway = signingGateway,
  onChanged,
}: {
  documentType: 'Contract' | 'ContractAddendum' | 'PaymentStatement' | 'PaymentAdjustment';
  documentId: string;
  documentCode: string;
  documentStatus: string;
  permissions: readonly string[];
  gateway?: SigningGateway;
  onChanged?: () => Promise<void> | void;
}) {
  const canEsign = permissions.includes('ESIGN_REQUEST');
  const eligibleDoc =
    documentStatus === 'Approved' || (documentType === 'Contract' && documentStatus === 'Active');

  const [sessions, setSessions] = useState<SigningSession[]>([]);
  const [issuance, setIssuance] = useState<DocumentIssuance | null>(null);
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [dialog, setDialog] = useState<'request' | 'retry' | 'cancel' | 'fail' | 'issue' | null>(null);
  const [signerName, setSignerName] = useState('');
  const [signerEmail, setSignerEmail] = useState('');
  const [reason, setReason] = useState('');
  const [notes, setNotes] = useState('');
  const [simBusy, setSimBusy] = useState(false);
  const [simError, setSimError] = useState('');
  const command = useWorkflowCommand();

  const shouldLoad =
    eligibleDoc || documentStatus === 'Cancelled' || documentStatus === 'Expired';

  const load = useCallback(async () => {
    if (!shouldLoad) return;
    setLoading(true);
    setLoadError('');
    try {
      const [sessionPage, issuancePage] = await Promise.all([
        gateway.listSessions(1, { documentType, documentId }),
        gateway.listIssuances(1, { documentType, documentId }),
      ]);
      setSessions(Array.isArray(sessionPage?.items) ? sessionPage.items : []);
      setIssuance(Array.isArray(issuancePage?.items) ? (issuancePage.items[0] ?? null) : null);
    } catch (cause) {
      setLoadError(errorText(cause, 'Không thể tải thông tin ký điện tử và phát hành.'));
    } finally {
      setLoading(false);
    }
  }, [shouldLoad, gateway, documentType, documentId]);

  useEffect(() => {
    void load();
  }, [load]);

  if (!shouldLoad) return null;

  const latest = sessions?.[0] ?? null;
  const hasOpenOrSigned =
    latest !== null && ['WaitingToSend', 'Signing', 'Signed'].includes(latest.status);
  const canStartNew = canEsign && eligibleDoc && !hasOpenOrSigned && !issuance;
  const canRetry = canEsign && eligibleDoc && latest?.status === 'Failed';
  const canCancel =
    canEsign && latest !== null && ['WaitingToSend', 'Signing'].includes(latest.status);
  const canIssue = canEsign && eligibleDoc && latest?.status === 'Signed' && !issuance;

  async function refreshAll() {
    await load();
    await onChanged?.();
  }

  async function handleSimulate(outcome: 'Signed' | 'Failed', failureReason?: string) {
    if (!latest) return;
    setSimBusy(true);
    setSimError('');
    try {
      await gateway.simulateCallback(latest.id, {
        version: latest.version,
        outcome,
        failureReason,
      });
      setDialog(null);
      setReason('');
      await refreshAll();
    } catch (cause) {
      setSimError(errorText(cause, 'Không thể cập nhật kết quả ký điện tử.'));
    } finally {
      setSimBusy(false);
    }
  }

  async function handleDispatchNow() {
    if (!latest) return;
    setSimBusy(true);
    setSimError('');
    try {
      await gateway.dispatchSession(latest.id);
      await refreshAll();
    } catch (cause) {
      setSimError(errorText(cause, 'Không thể đẩy yêu cầu sang dịch vụ ký.'));
    } finally {
      setSimBusy(false);
    }
  }

  return (
    <section className="wf-panel" aria-label="Ký điện tử và phát hành">
      <div className="wf-panel__heading">
        <div>
          <h2>Ký điện tử &amp; phát hành ({signingDocumentTypeLabel[documentType] ?? documentType})</h2>
          <p className="wf-meta">
            Hồ sơ {documentCode} ·{' '}
            <span className={`sign-badge sign-badge--${issuance ? 'Issued' : latest?.status ?? 'NotRequested'}`}>
              {issuance ? `Đã phát hành (${issuance.issuanceNumber})` : signingStatusLabel[latest?.status ?? 'NotRequested'] ?? 'Chưa gửi ký'}
            </span>
          </p>
        </div>
        <div className="wf-actions">
          {canStartNew && (
            <button
              type="button"
              className="wf-primary"
              disabled={command.busy || simBusy}
              onClick={() => {
                setSignerName('');
                setSignerEmail('');
                command.setError('');
                setSimError('');
                setDialog('request');
              }}
            >
              Gửi ký điện tử
            </button>
          )}
          {canRetry && latest && (
            <button
              type="button"
              className="wf-primary"
              disabled={command.busy || simBusy}
              onClick={() => {
                setSignerName(latest.signerName);
                setSignerEmail(latest.signerEmail);
                command.setError('');
                setSimError('');
                setDialog('retry');
              }}
            >
              Gửi lại phiên ký
            </button>
          )}
          {canIssue && (
            <button
              type="button"
              className="wf-primary"
              disabled={command.busy || simBusy}
              onClick={() => {
                setNotes('');
                command.setError('');
                setSimError('');
                setDialog('issue');
              }}
            >
              Phát hành &amp; lưu trữ
            </button>
          )}
        </div>
      </div>

      {loading && <p role="status">Đang tải trạng thái ký điện tử…</p>}
      {loadError && <p role="alert" className="wf-error">{loadError}</p>}
      {simError && <p role="alert" className="wf-error">{simError}</p>}
      {!dialog && command.error && <p role="alert" className="wf-error">{command.error}</p>}

      {latest && (
        <>
          <dl className="sign-grid">
            <div><dt>Mã phiên ký</dt><dd>{latest.code}</dd></div>
            <div><dt>Người ký</dt><dd>{latest.signerName} ({latest.signerEmail})</dd></div>
            <div><dt>Dịch vụ ký</dt><dd>{latest.providerCode}</dd></div>
            <div><dt>Mã giao dịch ngoài</dt><dd>{latest.externalTransactionId ?? 'Đang chờ đẩy'}</dd></div>
            <div><dt>Số lần thử</dt><dd>Lần {latest.attemptCount}</dd></div>
            <div><dt>Cập nhật gần nhất</dt><dd>{formatDateTime(latest.updatedAtUtc)}</dd></div>
          </dl>

          {latest.failureReason && (
            <p className="sign-note sign-note--error" role="alert">
              Lý do ký thất bại: {latest.failureReason}
            </p>
          )}
          {latest.cancelReason && (
            <p className="sign-note">
              Lý do hủy phiên ký: {latest.cancelReason}
            </p>
          )}

          {canEsign && (
            <div className="wf-actions">
              {latest.status === 'WaitingToSend' && (
                <button type="button" disabled={simBusy || command.busy} onClick={() => void handleDispatchNow()}>
                  Đẩy sang dịch vụ ký
                </button>
              )}
              {latest.status === 'Signing' && (
                <>
                  <button
                    type="button"
                    className="wf-primary"
                    disabled={simBusy || command.busy}
                    onClick={() => void handleSimulate('Signed')}
                  >
                    Xác nhận ký thành công (Mô phỏng)
                  </button>
                  <button
                    type="button"
                    disabled={simBusy || command.busy}
                    onClick={() => {
                      setReason('');
                      setSimError('');
                      setDialog('fail');
                    }}
                  >
                    Báo ký thất bại (Mô phỏng)
                  </button>
                </>
              )}
              {canCancel && (
                <button
                  type="button"
                  disabled={simBusy || command.busy}
                  onClick={() => {
                    setReason('');
                    command.setError('');
                    setDialog('cancel');
                  }}
                >
                  Hủy phiên ký
                </button>
              )}
            </div>
          )}
        </>
      )}

      {issuance && (
        <div className="sign-note">
          <strong>Bản chính thức đã phát hành: {issuance.issuanceNumber}</strong>
          <dl className="sign-grid">
            <div><dt>Người phát hành</dt><dd>{issuance.issuedByName}</dd></div>
            <div><dt>Thời điểm phát hành</dt><dd>{formatDateTime(issuance.issuedAtUtc)}</dd></div>
            <div><dt>Tệp lưu trữ</dt><dd>{issuance.artifactFileName}</dd></div>
            <div><dt>SHA-256</dt><dd className="sign-hash">{issuance.artifactSha256.slice(0, 24)}…</dd></div>
          </dl>
          <div className="wf-actions">
            <a
              className="wf-link"
              href={gateway.downloadIssuanceUrl(issuance.id, true)}
              target="_blank"
              rel="noopener noreferrer"
            >
              Xem trước PDF chính thức
            </a>
            <a
              className="wf-link"
              href={gateway.downloadIssuanceUrl(issuance.id, false)}
              download={issuance.artifactFileName}
            >
              Tải bản chính thức
            </a>
          </div>
        </div>
      )}

      {dialog === 'request' && (
        <ActionDialog title={`Gửi ký điện tử ${documentCode}`} busy={command.busy} onClose={() => setDialog(null)}>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void command.execute(
                `sign-create:${documentType}:${documentId}:${signerName}:${signerEmail}`,
                (key) => gateway.createSession({ documentType, documentId, signerName, signerEmail }, key)
              ).then((res) => {
                if (res) {
                  setDialog(null);
                  void refreshAll();
                }
              });
            }}
          >
            {command.error && <p role="alert" className="wf-error">{command.error}</p>}
            <label>
              Tên người đại diện ký
              <input required maxLength={200} value={signerName} onChange={(e) => setSignerName(e.target.value)} />
            </label>
            <label>
              Email nhận ký điện tử
              <input type="email" required maxLength={254} value={signerEmail} onChange={(e) => setSignerEmail(e.target.value)} />
            </label>
            <div className="wf-actions">
              <button type="button" disabled={command.busy} onClick={() => setDialog(null)}>Đóng</button>
              <button type="submit" className="wf-primary" disabled={command.busy}>Xác nhận gửi ký</button>
            </div>
          </form>
        </ActionDialog>
      )}

      {dialog === 'retry' && latest && (
        <ActionDialog title={`Gửi lại phiên ký ${latest.code}`} busy={command.busy} onClose={() => setDialog(null)}>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void command.execute(
                `sign-retry:${latest.id}:${latest.version}:${signerName}:${signerEmail}`,
                (key) =>
                  gateway.retrySession(
                    latest.id,
                    { version: latest.version, signerName, signerEmail },
                    key
                  )
              ).then((res) => {
                if (res) {
                  setDialog(null);
                  void refreshAll();
                }
              });
            }}
          >
            {command.error && <p role="alert" className="wf-error">{command.error}</p>}
            <label>
              Tên người ký
              <input required maxLength={200} value={signerName} onChange={(e) => setSignerName(e.target.value)} />
            </label>
            <label>
              Email nhận ký
              <input type="email" required maxLength={254} value={signerEmail} onChange={(e) => setSignerEmail(e.target.value)} />
            </label>
            <div className="wf-actions">
              <button type="button" disabled={command.busy} onClick={() => setDialog(null)}>Đóng</button>
              <button type="submit" className="wf-primary" disabled={command.busy}>Gửi lại</button>
            </div>
          </form>
        </ActionDialog>
      )}

      {dialog === 'cancel' && latest && (
        <ActionDialog compact title={`Hủy phiên ký ${latest.code}`} busy={command.busy} onClose={() => setDialog(null)}>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void command.execute(
                `sign-cancel:${latest.id}:${latest.version}:${reason}`,
                (key) => gateway.cancelSession(latest.id, { version: latest.version, reason }, key)
              ).then((res) => {
                if (res) {
                  setDialog(null);
                  setReason('');
                  void refreshAll();
                }
              });
            }}
          >
            {command.error && <p role="alert" className="wf-error">{command.error}</p>}
            <label>
              Lý do hủy phiên ký
              <textarea required maxLength={1000} value={reason} onChange={(e) => setReason(e.target.value)} />
            </label>
            <div className="wf-actions">
              <button type="button" disabled={command.busy} onClick={() => setDialog(null)}>Quay lại</button>
              <button type="submit" className="wf-primary" disabled={command.busy || !reason.trim()}>Xác nhận hủy</button>
            </div>
          </form>
        </ActionDialog>
      )}

      {dialog === 'fail' && latest && (
        <ActionDialog compact title={`Mô phỏng lỗi ký ${latest.code}`} busy={simBusy} onClose={() => setDialog(null)}>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void handleSimulate('Failed', reason);
            }}
          >
            {simError && <p role="alert" className="wf-error">{simError}</p>}
            <label>
              Nguyên nhân thất bại từ dịch vụ ký
              <textarea required maxLength={1000} value={reason} onChange={(e) => setReason(e.target.value)} />
            </label>
            <div className="wf-actions">
              <button type="button" disabled={simBusy} onClick={() => setDialog(null)}>Đóng</button>
              <button type="submit" className="wf-primary" disabled={simBusy || !reason.trim()}>Ghi nhận thất bại</button>
            </div>
          </form>
        </ActionDialog>
      )}

      {dialog === 'issue' && latest && (
        <ActionDialog compact title={`Phát hành hồ sơ ${documentCode}`} busy={command.busy} onClose={() => setDialog(null)}>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void command.execute(
                `issue:${latest.id}:${notes}`,
                (key) => gateway.issueDocument({ signingSessionId: latest.id, notes: notes || undefined }, key)
              ).then((res) => {
                if (res) {
                  setDialog(null);
                  void refreshAll();
                }
              });
            }}
          >
            {command.error && <p role="alert" className="wf-error">{command.error}</p>}
            <p className="wf-meta">Phiên ký: {latest.code} · Người ký: {latest.signerName}</p>
            <label>
              Ghi chú phát hành (tùy chọn)
              <textarea maxLength={1000} value={notes} onChange={(e) => setNotes(e.target.value)} />
            </label>
            <div className="wf-actions">
              <button type="button" disabled={command.busy} onClick={() => setDialog(null)}>Đóng</button>
              <button type="submit" className="wf-primary" disabled={command.busy}>Xác nhận phát hành</button>
            </div>
          </form>
        </ActionDialog>
      )}
    </section>
  );
}
