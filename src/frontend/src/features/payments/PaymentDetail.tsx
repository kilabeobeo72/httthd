import { ActionDialog, ConfirmAction } from '../../shared/ui/ActionDialog';
import { PaperButton } from '../papers/PaperButton';
import { paymentPaper } from '../papers/businessPapers';
import { StepBar } from '../../shared/ui/StepBar';
import { errorText } from '../userError';
import { useEffect, useState } from 'react';
import { ApprovalProgress } from '../workflow/ApprovalProgress';
import { useWorkflowCommand } from '../workflow/useWorkflowCommand';
import { DocumentSigningPanel } from '../signing/DocumentSigningPanel';
import {
  formatDecimal,
  paymentApprovalGateway,
  paymentGateway,
  paymentStatus,
  type Payment,
  type PaymentLine,
  type Cancellation,
} from './paymentGateway';
import './payments.css';

const approvalGateway = paymentApprovalGateway();
const cancellationGateway = paymentApprovalGateway(true);

export function PaymentLines({ lines, currency }: { lines: PaymentLine[]; currency: string }) {
  return (
    <div className="payment-table">
      <table>
        <thead>
          <tr>
            <th>Dịch vụ</th>
            <th>Sản lượng</th>
            <th>Đơn giá</th>
            <th>Thuế %</th>
            <th>Thành tiền</th>
            <th>Thuế</th>
            <th>Tổng {currency}</th>
          </tr>
        </thead>
        <tbody>
          {lines.map((line) => (
            <tr key={line.id}>
              <td>
                {line.serviceName}
                {line.isRequired && ' *'}
                {!line.isIncluded && ' · Đã loại'}
              </td>
              <td>
                {formatDecimal(line.quantity)} {line.unit}
              </td>
              <td>{formatDecimal(line.unitPrice)}</td>
              <td>{formatDecimal(line.taxRate)}</td>
              <td>{formatDecimal(line.net, 2)}</td>
              <td>{formatDecimal(line.tax, 2)}</td>
              <td>{formatDecimal(line.total, 2)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export function PaymentDetail({
  id,
  accountId,
  permissions,
  onBack,
  openApproval,
  onOpen = () => {},
  gateway = paymentGateway,
}: {
  id: string;
  accountId?: string;
  permissions: readonly string[];
  onBack: () => void;
  onOpen?: (id: string) => void;
  openApproval?: boolean;
  gateway?: typeof paymentGateway;
}) {
  const [page, setPage] = useState(openApproval ? 1 : 0);
  const [payment, setPayment] = useState<Payment | null>(null);
  const [error, setError] = useState('');
  const [editing, setEditing] = useState(false);
  const [change, setChange] = useState<'adjust' | 'cancel'>();
  const [lines, setLines] = useState<PaymentLine[]>([]);
  const [reason, setReason] = useState('');
  const [cancellationId, setCancellationId] = useState<string | null>(null);
  const command = useWorkflowCommand();
  useEffect(() => {
    let active = true;
    setPayment(null);
    setError('');
    setEditing(false);
    setCancellationId(null);
    gateway
      .get(id)
      .then((row) => {
        if (active) setPayment(row);
      })
      .catch((cause) => {
        if (active) setError(errorText(cause));
      });
    return () => {
      active = false;
    };
  }, [id, gateway]);
  async function refresh() {
    setPayment(await gateway.get(id));
  }
  async function execute(operation: string, action: (key: string) => Promise<Payment>) {
    const result = await command.execute(
      `${operation}:${id}:${payment?.version}:${reason}:${JSON.stringify(lines)}`,
      action
    );
    if (result) {
      setPayment(result);
      if (operation === 'reconcile' && permissions.includes('PAYMENT_SUBMIT')) setPage(1);
      setEditing(false);
      setReason('');
    }
  }
  if (cancellationId)
    return (
      <CancellationDetail
        id={cancellationId}
        accountId={accountId}
        permissions={permissions}
        gateway={gateway}
        onBack={() => {
          setCancellationId(null);
          void refresh().catch((cause) => setError(errorText(cause)));
        }}
      />
    );
  if (!payment)
    return (
      <section className="wf-panel">
        <button onClick={onBack}>Quay lại</button>
        {error ? <p role="alert">{error}</p> : <p role="status">Đang tải bảng thanh toán…</p>}
      </section>
    );
  const owner = payment.ownerAccountId === accountId;
  const editable =
    owner &&
    permissions.includes('PAYMENT_UPDATE') &&
    ['Draft', 'RevisionRequested'].includes(payment.status) &&
    payment.signingStatus === 'NotRequested';
  const changeable =
    owner &&
    permissions.includes('PAYMENT_ADJUST') &&
    payment.status === 'Approved' &&
    !payment.replacedById &&
    !payment.openChangeId;
  const hasChanges = changeable || !!payment.openChangeId || payment.cancellations.length > 0;
  const currentPage = page === 2 && !hasChanges ? 0 : page;
  let reconciliationLabel = 'Chưa đối soát';
  if (
    payment.reconciledVersion !== null &&
    ['Submitted', 'Approved', 'Rejected', 'Cancelled'].includes(payment.status)
  )
    reconciliationLabel = 'Đã đối soát nội dung đã trình';
  if (payment.reconciledVersion === payment.version) reconciliationLabel = 'Đã đối soát';
  return (
    <>
      <section className="wf-panel">
        <div className="wf-panel__heading">
          <h2>{payment.code}</h2>
          <PaperButton paper={() => paymentPaper(payment)} />
          <button onClick={onBack}>Quay lại danh sách</button>
        </div>
        <dl className="record-summary" aria-label="Tổng quan thanh toán">
          <div><dt>Khách hàng</dt><dd>{payment.customerName}</dd></div>
          <div><dt>Hợp đồng</dt><dd>{payment.contractCode}</dd></div>
          <div><dt>Kỳ thanh toán</dt><dd>{payment.periodStart.split('-').reverse().join('/')} – {payment.periodEnd.split('-').reverse().join('/')}</dd></div>
          <div><dt>Tổng cộng</dt><dd className="record-amount">{formatDecimal(payment.total, 2)} {payment.currencyCode}</dd></div>
          <div><dt>Trạng thái</dt><dd>{paymentStatus[payment.status] ?? 'Chưa xác định'}</dd></div>
        </dl>
        <p>{reconciliationLabel} · {paymentStatus[payment.signingStatus] ?? 'Chưa xác định'}</p>
        {payment.reason && <p>Lý do lập hồ sơ · {payment.reason}</p>}
        <div className="wf-actions">
          {payment.originalId && (
            <button onClick={() => onOpen(payment.originalId!)}>Mở bảng gốc</button>
          )}
          {payment.replacedById && (
            <button onClick={() => onOpen(payment.replacedById!)}>Mở bảng thay thế</button>
          )}
        </div>
        <StepBar sections current={currentPage} onChange={setPage} disabled={editing || command.busy} steps={[
          { title: 'Nội dung thanh toán' },
          { title: 'Phê duyệt' },
          ...(hasChanges ? [{ title: 'Điều chỉnh' }] : []),
        ]} />
        <div className="step-page" hidden={currentPage === 2}>
        {editing && <ActionDialog title={'Sửa bảng thanh toán ' + payment.code} busy={command.busy} onClose={() => setEditing(false)}>
          {command.error && <p role="alert" className="wf-error">{command.error}</p>}
          <form
            onSubmit={(event) => {
              event.preventDefault();
              void execute('save', (key) =>
                gateway.update(id, { version: payment.version, reason, lines }, key)
              );
            }}
          >
            {lines.map((line, index) => (
              <fieldset key={line.id} disabled={command.busy}>
                <legend>{line.serviceName}</legend>
                <p>
                  Nguồn · {line.originalQuantity} {line.unit} × {line.originalUnitPrice}
                </p>
                <label>
                  Sản lượng ({line.unit})
                  <input
                    inputMode="decimal"
                    required
                    value={line.quantity}
                    onChange={(e) =>
                      setLines((rows) =>
                        rows.map((row, i) =>
                          i === index ? { ...row, quantity: e.target.value } : row
                        )
                      )
                    }
                  />
                </label>
                <label>
                  Đơn giá
                  <input
                    inputMode="decimal"
                    required
                    value={line.unitPrice}
                    onChange={(e) =>
                      setLines((rows) =>
                        rows.map((row, i) =>
                          i === index ? { ...row, unitPrice: e.target.value } : row
                        )
                      )
                    }
                  />
                </label>
                <label>
                  <input
                    type="checkbox"
                    checked={line.isIncluded}
                    onChange={(e) =>
                      setLines((rows) =>
                        rows.map((row, i) =>
                          i === index ? { ...row, isIncluded: e.target.checked } : row
                        )
                      )
                    }
                  />{' '}
                  Tính dòng này{line.isRequired && ' (bắt buộc)'}
                </label>
              </fieldset>
            ))}
            <label>
              Lý do sửa
              <textarea
                required
                maxLength={1000}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
              />
            </label>
            <div className="wf-actions">
              <button disabled={command.busy}>Lưu thay đổi</button>
              <button type="button" disabled={command.busy} onClick={() => setEditing(false)}>
                Bỏ sửa
              </button>
            </div>
          </form>
        </ActionDialog>}
            <PaymentLines lines={payment.lines} currency={payment.currencyCode} />
            <p className="payment-total">
              Thuế {formatDecimal(payment.tax, 2)} {payment.currencyCode}
            </p>
            {editable && (currentPage === 0 || openApproval) && (
              <div className="wf-actions">
                <button
                  disabled={command.busy}
                  onClick={() => {
                    setLines(payment.lines.map((line) => ({ ...line })));
                    setReason('');
                    command.setError('');
                    setEditing(true);
                  }}
                >
                  Sửa các dòng
                </button>
                <ConfirmAction label="Xác nhận đối soát" subject={payment.code}
                  disabled={command.busy || payment.reconciledVersion === payment.version}
                  onConfirm={() => execute('reconcile', key => gateway.reconcile(id, payment.version, key))} />
              </div>
            )}
        </div>
        <div className="step-page" hidden={currentPage !== 2}>
        {changeable && (
          <div className="payment-change wf-actions">
            {(['adjust', 'cancel'] as const).map(kind => (
              <button key={kind} disabled={command.busy} onClick={() => {
                setReason('');
                command.setError('');
                setChange(kind);
              }}>{kind === 'adjust' ? 'Lập bảng thay thế đầy đủ' : 'Lập yêu cầu hủy'}</button>
            ))}
            {change && <ActionDialog compact title={(change === 'adjust' ? 'Thay thế ' : 'Yêu cầu hủy ') + payment.code}
              busy={command.busy} onClose={() => setChange(undefined)}>
              <label>
                {change === 'adjust' ? 'Lý do điều chỉnh' : 'Lý do yêu cầu hủy'}
                <textarea maxLength={1000} value={reason} disabled={command.busy} onChange={e => setReason(e.target.value)} />
              </label>
              {command.error && <p role="alert" className="wf-error">{command.error}</p>}
              <div className="wf-actions">
                <button disabled={command.busy} onClick={() => setChange(undefined)}>Hủy</button>
                <button disabled={command.busy || !reason.trim()} onClick={async () => {
                  const keyPrefix = [change, id, payment.version, reason].join(':');
                  const result = await command.execute(keyPrefix, async key => {
                    const row = change === 'adjust'
                      ? await gateway.adjust(id, payment.version, reason, key)
                      : await gateway.cancel(id, payment.version, reason, key);
                    return row.id;
                  });
                  if (result) {
                    setChange(undefined);
                    if (change === 'adjust') onOpen(result);
                    else setCancellationId(result);
                  }
                }}>Xác nhận</button>
              </div>
            </ActionDialog>}
          </div>
        )}
        {payment.openChangeId && <p>Đang có hồ sơ điều chỉnh hoặc yêu cầu hủy chờ xử lý.</p>}
        {payment.cancellations.map((row) => (
          <p key={row.id}>
            <button onClick={() => setCancellationId(row.id)}>{row.code}</button> ·{' '}
            {paymentStatus[row.status] ?? 'Chưa xác định'}
          </p>
        ))}
        </div>
        {!editing && !change && command.error && <p role="alert" className="wf-error">{command.error}</p>}
        {error && <p role="alert">{error}</p>}
      </section>
      <div className="step-page" hidden={editing || currentPage !== 1}>
      <ApprovalProgress
        contract={payment}
        accountId={accountId}
        permissions={editing ? [] : permissions}
        submitPermission="PAYMENT_SUBMIT"
        onRefresh={refresh}
        gateway={approvalGateway}
      />
      </div>
      <DocumentSigningPanel
        documentType={payment.kind === 'Original' ? 'PaymentStatement' : 'PaymentAdjustment'}
        documentId={payment.id}
        documentCode={payment.code}
        documentStatus={payment.status}
        permissions={editing ? [] : permissions}
        onChanged={refresh}
      />
    </>
  );
}

export function CancellationDetail({
  id,
  accountId,
  permissions,
  onBack,
  gateway = paymentGateway,
}: {
  id: string;
  accountId?: string;
  permissions: readonly string[];
  onBack: () => void;
  gateway?: typeof paymentGateway;
}) {
  const [editingReason, setEditingReason] = useState(false);
  const [row, setRow] = useState<Cancellation | null>(null);
  const [original, setOriginal] = useState<Payment | null>(null);
  const [reason, setReason] = useState('');
  const [error, setError] = useState('');
  const command = useWorkflowCommand();
  async function refresh() {
    const item = await gateway.cancellation(id);
    setRow(item);
    setReason(item.reason);
    setOriginal(await gateway.get(item.originalPaymentId));
  }
  useEffect(() => {
    let active = true;
    setRow(null);
    setOriginal(null);
    setError('');
    gateway
      .cancellation(id)
      .then(async (item) => {
        const payment = await gateway.get(item.originalPaymentId);
        if (active) {
          setRow(item);
          setReason(item.reason);
          setOriginal(payment);
        }
      })
      .catch((cause) => {
        if (active) setError(errorText(cause));
      });
    return () => {
      active = false;
    };
  }, [id, gateway]);
  return (
    <>
      <section className="wf-panel">
        <button onClick={onBack}>Quay lại</button>
        {error && <p role="alert">{error}</p>}
        {row ? (
          <>
            <h2>
              {row.code} · {paymentStatus[row.status] ?? 'Chưa xác định'}
            </h2>
            <p>Yêu cầu hủy {original?.code}</p>
            {original && original.id === row.originalPaymentId && <PaperButton paper={() => paymentPaper(original, row)} />}
            <p>{row.reason}</p>
            {original && (
              <details><summary>Chi tiết bảng thanh toán gốc</summary>
                <PaymentLines lines={original.lines} currency={original.currencyCode} />
                <p>
                  Tổng {formatDecimal(original.total, 2)} {original.currencyCode}
                </p>
              </details>
            )}
            {row.ownerAccountId === accountId &&
              permissions.includes('PAYMENT_ADJUST') &&
              ['Draft', 'RevisionRequested'].includes(row.status) && (
                <>
                  <button onClick={() => { command.setError(''); setReason(row.reason); setEditingReason(true); }}>Sửa lý do</button>
                  {editingReason && <ActionDialog compact title={'Sửa yêu cầu ' + row.code} busy={command.busy} onClose={() => setEditingReason(false)}>
                  <label>
                    Lý do yêu cầu hủy
                    <textarea
                      value={reason}
                      maxLength={1000}
                      onChange={(e) => setReason(e.target.value)}
                    />
                  </label>
                  <button
                    disabled={command.busy || !reason.trim()}
                    onClick={async () => {
                      const result = await command.execute(
                        `cancel-edit:${id}:${row.version}:${reason}`,
                        (key) => gateway.updateCancellation(id, row.version, reason, key)
                      );
                      if (result) { setRow(result); setEditingReason(false); }
                    }}
                  >
                    Lưu lý do
                  </button>
                  <button disabled={command.busy} onClick={() => setEditingReason(false)}>Hủy</button>
                  {command.error && <p role="alert">{command.error}</p>}
                  </ActionDialog>}
                </>
              )}
            {!editingReason && command.error && <p role="alert">{command.error}</p>}
          </>
        ) : (
          !error && <p role="status">Đang tải yêu cầu hủy…</p>
        )}
      </section>
      {row && (
        <ApprovalProgress
          contract={row}
          accountId={accountId}
          permissions={permissions}
          submitPermission="PAYMENT_SUBMIT"
          onRefresh={refresh}
          gateway={cancellationGateway}
        />
      )}
    </>
  );
}
