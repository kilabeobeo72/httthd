import { useCallback, useEffect, useState } from 'react';
import { ActionDialog } from '../../shared/ui/ActionDialog';
import { StepBar } from '../../shared/ui/StepBar';
import { errorText } from '../userError';
import { useWorkflowCommand } from '../workflow/useWorkflowCommand';
import {
  signingDocumentTypeLabel,
  signingGateway,
  signingStatusLabel,
  type DocumentIssuance,
  type DocumentIssuancePage,
  type EligibleSigningDocument,
  type SigningGateway,
  type SigningSession,
  type SigningSessionPage,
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

export function SigningManagement({
  permissions,
  gateway = signingGateway,
}: {
  permissions: readonly string[];
  gateway?: SigningGateway;
}) {
  const canEsign = permissions.includes('ESIGN_REQUEST');
  const [section, setSection] = useState(0);
  const [eligible, setEligible] = useState<EligibleSigningDocument[]>([]);
  const [sessionPage, setSessionPage] = useState<SigningSessionPage | null>(null);
  const [issuancePage, setIssuancePage] = useState<DocumentIssuancePage | null>(null);
  const [statusFilter, setStatusFilter] = useState('');
  const [sessionSearch, setSessionSearch] = useState('');
  const [issuanceTypeFilter, setIssuanceTypeFilter] = useState('');
  const [issuanceSearch, setIssuanceSearch] = useState('');
  const [selectedSession, setSelectedSession] = useState<SigningSession | null>(null);
  const [selectedIssuance, setSelectedIssuance] = useState<DocumentIssuance | null>(null);
  const [requestTarget, setRequestTarget] = useState<EligibleSigningDocument | null>(null);
  const [signerName, setSignerName] = useState('');
  const [signerEmail, setSignerEmail] = useState('');
  const [issueNotes, setIssueNotes] = useState('');
  const [issueTarget, setIssueTarget] = useState<SigningSession | null>(null);
  const [cancelTarget, setCancelTarget] = useState<SigningSession | null>(null);
  const [cancelReason, setCancelReason] = useState('');
  const [failTarget, setFailTarget] = useState<SigningSession | null>(null);
  const [failReason, setFailReason] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const command = useWorkflowCommand();

  const loadSessions = useCallback(async () => {
    setError('');
    try {
      const [docs, sessions] = await Promise.all([
        gateway.eligible(),
        gateway.listSessions(1, { status: statusFilter || undefined, search: sessionSearch || undefined }),
      ]);
      setEligible(docs);
      setSessionPage(sessions);
      if (selectedSession) {
        const updated = sessions.items.find((row) => row.id === selectedSession.id);
        if (updated) setSelectedSession(updated);
      }
    } catch (cause) {
      setError(errorText(cause, 'Không thể tải danh sách ký điện tử.'));
    }
  }, [gateway, statusFilter, sessionSearch, selectedSession]);

  const loadIssuances = useCallback(async () => {
    setError('');
    try {
      const res = await gateway.listIssuances(1, {
        documentType: issuanceTypeFilter || undefined,
        search: issuanceSearch || undefined,
      });
      setIssuancePage(res);
    } catch (cause) {
      setError(errorText(cause, 'Không thể tải kho lưu trữ bản phát hành.'));
    }
  }, [gateway, issuanceTypeFilter, issuanceSearch]);

  useEffect(() => {
    if (section === 0) void loadSessions();
    else void loadIssuances();
  }, [section, statusFilter, issuanceTypeFilter]);

  async function runSessionHelper(fn: () => Promise<SigningSession>) {
    setBusy(true);
    setError('');
    try {
      const updated = await fn();
      setSelectedSession(updated);
      await loadSessions();
    } catch (cause) {
      setError(errorText(cause, 'Thao tác ký điện tử thất bại.'));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div>
      <h1>Ký điện tử &amp; phát hành lưu trữ</h1>

      <StepBar
        sections
        current={section}
        onChange={setSection}
        steps={[
          { title: 'Ký điện tử (F7)' },
          { title: 'Phát hành & Lưu trữ (F8)' },
        ]}
      />

      {error && <p role="alert" className="wf-error">{error}</p>}
      {command.error && !requestTarget && !issueTarget && !cancelTarget && (
        <p role="alert" className="wf-error">{command.error}</p>
      )}

      {section === 0 && (
        <>
          <section className="wf-panel">
            <div className="wf-panel__heading">
              <h2>Hồ sơ đã duyệt đủ điều kiện gửi ký</h2>
              <button type="button" onClick={() => void loadSessions()}>Làm mới</button>
            </div>
            {eligible.length === 0 ? (
              <p className="wf-meta">Chưa có hồ sơ Approved nào khả dụng trong phạm vi truy cập.</p>
            ) : (
              <div className="sign-table-wrap">
                <table className="sign-table">
                  <thead>
                    <tr>
                      <th>Mã hồ sơ</th>
                      <th>Loại hồ sơ</th>
                      <th>Khách hàng / Nội dung</th>
                      <th>Trạng thái ký</th>
                      <th>Số phát hành</th>
                      <th>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {eligible.map((doc) => {
                      const canSend =
                        canEsign &&
                        !doc.issuanceNumber &&
                        (!doc.latestSigningStatus ||
                          ['NotRequested', 'Failed', 'Cancelled'].includes(doc.latestSigningStatus));
                      return (
                        <tr key={`${doc.documentType}:${doc.documentId}`}>
                          <td><strong>{doc.documentCode}</strong></td>
                          <td>{signingDocumentTypeLabel[doc.documentType] ?? doc.documentType}</td>
                          <td>{doc.customerName ? `${doc.customerName} · ` : ''}{doc.summary}</td>
                          <td>
                            <span className={`sign-badge sign-badge--${doc.latestSigningStatus ?? 'NotRequested'}`}>
                              {signingStatusLabel[doc.latestSigningStatus ?? 'NotRequested'] ?? doc.latestSigningStatus}
                            </span>
                          </td>
                          <td>{doc.issuanceNumber ?? '—'}</td>
                          <td>
                            {canSend ? (
                              <button
                                type="button"
                                className="wf-primary"
                                onClick={() => {
                                  setSignerName('');
                                  setSignerEmail('');
                                  command.setError('');
                                  setRequestTarget(doc);
                                }}
                              >
                                Gửi ký
                              </button>
                            ) : (
                              <span className="wf-meta">Đã tạo phiên / chỉ xem</span>
                            )}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          <section className="wf-panel">
            <h2>Danh sách phiên ký điện tử</h2>
            <div className="sign-toolbar">
              <input
                aria-label="Tìm phiên ký"
                placeholder="Tìm mã phiên, mã hồ sơ, người ký..."
                value={sessionSearch}
                onChange={(e) => setSessionSearch(e.target.value)}
              />
              <select
                aria-label="Lọc trạng thái ký"
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
              >
                <option value="">Tất cả trạng thái</option>
                <option value="WaitingToSend">Chờ gửi ký</option>
                <option value="Signing">Đang ký</option>
                <option value="Signed">Ký thành công</option>
                <option value="Failed">Ký thất bại</option>
                <option value="Cancelled">Đã hủy ký</option>
              </select>
              <button type="button" onClick={() => void loadSessions()}>Tìm kiếm</button>
            </div>

            {!sessionPage ? (
              <p role="status">Đang tải danh sách phiên ký…</p>
            ) : sessionPage.items.length === 0 ? (
              <p className="wf-meta">Chưa có phiên ký phù hợp.</p>
            ) : (
              <div className="sign-table-wrap">
                <table className="sign-table">
                  <thead>
                    <tr>
                      <th>Mã phiên</th>
                      <th>Hồ sơ</th>
                      <th>Người ký</th>
                      <th>Trạng thái</th>
                      <th>Lần thử</th>
                      <th>Phát hành</th>
                      <th>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {sessionPage.items.map((row) => (
                      <tr key={row.id}>
                        <td><strong>{row.code}</strong></td>
                        <td>{row.documentCode} ({signingDocumentTypeLabel[row.documentType] ?? row.documentType})</td>
                        <td>{row.signerName}<br /><small>{row.signerEmail}</small></td>
                        <td>
                          <span className={`sign-badge sign-badge--${row.status}`}>
                            {signingStatusLabel[row.status] ?? row.status}
                          </span>
                        </td>
                        <td>{row.attemptCount}</td>
                        <td>{row.issuanceNumber ?? '—'}</td>
                        <td>
                          <button type="button" onClick={() => setSelectedSession(row)}>Chi tiết</button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          {selectedSession && (
            <section className="wf-panel" aria-label="Chi tiết phiên ký">
              <div className="wf-panel__heading">
                <h2>Chi tiết phiên ký {selectedSession.code}</h2>
                <button type="button" onClick={() => setSelectedSession(null)}>Đóng chi tiết</button>
              </div>
              <dl className="sign-grid">
                <div><dt>Hồ sơ</dt><dd>{selectedSession.documentCode} · v{selectedSession.documentVersion}</dd></div>
                <div><dt>Loại hồ sơ</dt><dd>{signingDocumentTypeLabel[selectedSession.documentType] ?? selectedSession.documentType}</dd></div>
                <div><dt>Trạng thái phiên ký</dt><dd>{signingStatusLabel[selectedSession.status] ?? selectedSession.status}</dd></div>
                <div><dt>Người yêu cầu</dt><dd>{selectedSession.requestedByName}</dd></div>
                <div><dt>Người ký</dt><dd>{selectedSession.signerName} ({selectedSession.signerEmail})</dd></div>
                <div><dt>Mã giao dịch</dt><dd>{selectedSession.externalTransactionId ?? '—'}</dd></div>
                <div><dt>SHA-256 tài liệu gửi ký</dt><dd className="sign-hash">{selectedSession.payloadSha256}</dd></div>
                <div><dt>Hoàn tất lúc</dt><dd>{formatDateTime(selectedSession.completedAtUtc)}</dd></div>
              </dl>
              {selectedSession.failureReason && (
                <p className="sign-note sign-note--error" role="alert">
                  Nguyên nhân thất bại: {selectedSession.failureReason}
                </p>
              )}
              {selectedSession.cancelReason && (
                <p className="sign-note">Lý do hủy: {selectedSession.cancelReason}</p>
              )}
              {canEsign && (
                <div className="wf-actions">
                  {selectedSession.status === 'WaitingToSend' && (
                    <button
                      type="button"
                      disabled={busy}
                      onClick={() => void runSessionHelper(() => gateway.dispatchSession(selectedSession.id))}
                    >
                      Đẩy sang dịch vụ ký
                    </button>
                  )}
                  {selectedSession.status === 'Signing' && (
                    <>
                      <button
                        type="button"
                        className="wf-primary"
                        disabled={busy}
                        onClick={() =>
                          void runSessionHelper(() =>
                            gateway.simulateCallback(selectedSession.id, {
                              version: selectedSession.version,
                              outcome: 'Signed',
                            })
                          )
                        }
                      >
                        Xác nhận ký thành công
                      </button>
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() => {
                          setFailReason('');
                          setFailTarget(selectedSession);
                        }}
                      >
                        Báo ký thất bại
                      </button>
                    </>
                  )}
                  {selectedSession.status === 'Failed' && (
                    <button
                      type="button"
                      className="wf-primary"
                      disabled={command.busy}
                      onClick={() =>
                        void command
                          .execute(`retry:${selectedSession.id}:${selectedSession.version}`, (key) =>
                            gateway.retrySession(selectedSession.id, { version: selectedSession.version }, key)
                          )
                          .then((res) => {
                            if (res) {
                              setSelectedSession(res);
                              void loadSessions();
                            }
                          })
                      }
                    >
                      Gửi lại phiên ký
                    </button>
                  )}
                  {['WaitingToSend', 'Signing'].includes(selectedSession.status) && (
                    <button
                      type="button"
                      disabled={command.busy}
                      onClick={() => {
                        setCancelReason('');
                        command.setError('');
                        setCancelTarget(selectedSession);
                      }}
                    >
                      Hủy phiên ký
                    </button>
                  )}
                  {selectedSession.status === 'Signed' && !selectedSession.issuanceId && (
                    <button
                      type="button"
                      className="wf-primary"
                      disabled={command.busy}
                      onClick={() => {
                        setIssueNotes('');
                        command.setError('');
                        setIssueTarget(selectedSession);
                      }}
                    >
                      Phát hành bản chính thức
                    </button>
                  )}
                </div>
              )}
            </section>
          )}
        </>
      )}

      {section === 1 && (
        <>
          <section className="wf-panel">
            <div className="wf-panel__heading">
              <h2>Kho lưu trữ &amp; tra cứu bản phát hành chính thức</h2>
              <button type="button" onClick={() => void loadIssuances()}>Làm mới</button>
            </div>
            <div className="sign-toolbar">
              <input
                aria-label="Tìm bản phát hành"
                placeholder="Tìm số phát hành (PH-...), mã hồ sơ..."
                value={issuanceSearch}
                onChange={(e) => setIssuanceSearch(e.target.value)}
              />
              <select
                aria-label="Lọc loại hồ sơ phát hành"
                value={issuanceTypeFilter}
                onChange={(e) => setIssuanceTypeFilter(e.target.value)}
              >
                <option value="">Tất cả loại hồ sơ</option>
                <option value="Contract">Hợp đồng</option>
                <option value="ContractAddendum">Phụ lục hợp đồng</option>
                <option value="PaymentStatement">Bảng thanh toán</option>
                <option value="PaymentAdjustment">Điều chỉnh thanh toán</option>
              </select>
              <button type="button" onClick={() => void loadIssuances()}>Tra cứu</button>
            </div>

            {!issuancePage ? (
              <p role="status">Đang tải bản phát hành…</p>
            ) : issuancePage.items.length === 0 ? (
              <p className="wf-meta">Chưa có hồ sơ nào được phát hành trong phạm vi truy cập.</p>
            ) : (
              <div className="sign-table-wrap">
                <table className="sign-table">
                  <thead>
                    <tr>
                      <th>Số phát hành</th>
                      <th>Hồ sơ</th>
                      <th>Phiên ký</th>
                      <th>Người ký</th>
                      <th>Ngày phát hành</th>
                      <th>Tệp chính thức</th>
                    </tr>
                  </thead>
                  <tbody>
                    {issuancePage.items.map((item) => (
                      <tr key={item.id}>
                        <td><strong>{item.issuanceNumber}</strong></td>
                        <td>{item.documentCode} ({signingDocumentTypeLabel[item.documentType] ?? item.documentType})</td>
                        <td>{item.signingSessionCode}</td>
                        <td>{item.signerName}</td>
                        <td>{formatDateTime(item.issuedAtUtc)}</td>
                        <td className="wf-actions">
                          <button type="button" onClick={() => setSelectedIssuance(item)}>Chi tiết</button>
                          <a
                            className="wf-link"
                            href={gateway.downloadIssuanceUrl(item.id, true)}
                            target="_blank"
                            rel="noopener noreferrer"
                          >
                            Xem PDF
                          </a>
                          <a
                            className="wf-link"
                            href={gateway.downloadIssuanceUrl(item.id, false)}
                            download={item.artifactFileName}
                          >
                            Tải xuống
                          </a>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          {selectedIssuance && (
            <section className="wf-panel" aria-label="Chi tiết bản phát hành">
              <div className="wf-panel__heading">
                <h2>Hồ sơ phát hành {selectedIssuance.issuanceNumber}</h2>
                <button type="button" onClick={() => setSelectedIssuance(null)}>Đóng</button>
              </div>
              <dl className="sign-grid">
                <div><dt>Số phát hành</dt><dd>{selectedIssuance.issuanceNumber}</dd></div>
                <div><dt>Hồ sơ gốc</dt><dd>{selectedIssuance.documentCode} · v{selectedIssuance.documentVersion}</dd></div>
                <div><dt>Khách hàng</dt><dd>{selectedIssuance.customerName ?? '—'}</dd></div>
                <div><dt>Phiên ký liên kết</dt><dd>{selectedIssuance.signingSessionCode}</dd></div>
                <div><dt>Người ký</dt><dd>{selectedIssuance.signerName} ({selectedIssuance.signerEmail})</dd></div>
                <div><dt>Người phát hành</dt><dd>{selectedIssuance.issuedByName}</dd></div>
                <div><dt>Thời điểm phát hành</dt><dd>{formatDateTime(selectedIssuance.issuedAtUtc)}</dd></div>
                <div><dt>SHA-256 lưu trữ</dt><dd className="sign-hash">{selectedIssuance.artifactSha256}</dd></div>
              </dl>
              {selectedIssuance.notes && <p className="sign-note">Ghi chú: {selectedIssuance.notes}</p>}
            </section>
          )}
        </>
      )}

      {requestTarget && (
        <ActionDialog
          title={`Gửi ký điện tử ${requestTarget.documentCode}`}
          busy={command.busy}
          onClose={() => setRequestTarget(null)}
        >
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void command
                .execute(
                  `create:${requestTarget.documentType}:${requestTarget.documentId}:${signerName}:${signerEmail}`,
                  (key) =>
                    gateway.createSession(
                      {
                        documentType: requestTarget.documentType,
                        documentId: requestTarget.documentId,
                        signerName,
                        signerEmail,
                      },
                      key
                    )
                )
                .then((res) => {
                  if (res) {
                    setRequestTarget(null);
                    setSelectedSession(res);
                    void loadSessions();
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
              <button type="button" disabled={command.busy} onClick={() => setRequestTarget(null)}>Đóng</button>
              <button type="submit" className="wf-primary" disabled={command.busy}>Xác nhận gửi ký</button>
            </div>
          </form>
        </ActionDialog>
      )}

      {cancelTarget && (
        <ActionDialog
          compact
          title={`Hủy phiên ký ${cancelTarget.code}`}
          busy={command.busy}
          onClose={() => setCancelTarget(null)}
        >
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void command
                .execute(`cancel:${cancelTarget.id}:${cancelTarget.version}:${cancelReason}`, (key) =>
                  gateway.cancelSession(cancelTarget.id, { version: cancelTarget.version, reason: cancelReason }, key)
                )
                .then((res) => {
                  if (res) {
                    setCancelTarget(null);
                    setSelectedSession(res);
                    void loadSessions();
                  }
                });
            }}
          >
            {command.error && <p role="alert" className="wf-error">{command.error}</p>}
            <label>
              Lý do hủy phiên ký
              <textarea required maxLength={1000} value={cancelReason} onChange={(e) => setCancelReason(e.target.value)} />
            </label>
            <div className="wf-actions">
              <button type="button" disabled={command.busy} onClick={() => setCancelTarget(null)}>Quay lại</button>
              <button type="submit" className="wf-primary" disabled={command.busy || !cancelReason.trim()}>Xác nhận hủy</button>
            </div>
          </form>
        </ActionDialog>
      )}

      {failTarget && (
        <ActionDialog
          compact
          title={`Mô phỏng lỗi ký ${failTarget.code}`}
          busy={busy}
          onClose={() => setFailTarget(null)}
        >
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void runSessionHelper(() =>
                gateway.simulateCallback(failTarget.id, {
                  version: failTarget.version,
                  outcome: 'Failed',
                  failureReason: failReason,
                })
              ).then(() => setFailTarget(null));
            }}
          >
            <label>
              Nguyên nhân thất bại
              <textarea required maxLength={1000} value={failReason} onChange={(e) => setFailReason(e.target.value)} />
            </label>
            <div className="wf-actions">
              <button type="button" disabled={busy} onClick={() => setFailTarget(null)}>Đóng</button>
              <button type="submit" className="wf-primary" disabled={busy || !failReason.trim()}>Ghi nhận thất bại</button>
            </div>
          </form>
        </ActionDialog>
      )}

      {issueTarget && (
        <ActionDialog
          compact
          title={`Phát hành ${issueTarget.documentCode}`}
          busy={command.busy}
          onClose={() => setIssueTarget(null)}
        >
          <form
            onSubmit={(e) => {
              e.preventDefault();
              void command
                .execute(`issue:${issueTarget.id}:${issueNotes}`, (key) =>
                  gateway.issueDocument({ signingSessionId: issueTarget.id, notes: issueNotes || undefined }, key)
                )
                .then((res) => {
                  if (res) {
                    setIssueTarget(null);
                    setSelectedIssuance(res);
                    setSection(1);
                    void loadIssuances();
                  }
                });
            }}
          >
            {command.error && <p role="alert" className="wf-error">{command.error}</p>}
            <label>
              Ghi chú phát hành (tùy chọn)
              <textarea maxLength={1000} value={issueNotes} onChange={(e) => setIssueNotes(e.target.value)} />
            </label>
            <div className="wf-actions">
              <button type="button" disabled={command.busy} onClick={() => setIssueTarget(null)}>Đóng</button>
              <button type="submit" className="wf-primary" disabled={command.busy}>Xác nhận phát hành</button>
            </div>
          </form>
        </ActionDialog>
      )}
    </div>
  );
}
