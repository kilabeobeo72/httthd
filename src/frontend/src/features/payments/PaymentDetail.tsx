import { useEffect, useState } from 'react';
import { ApprovalProgress } from '../workflow/ApprovalProgress';
import { useWorkflowCommand } from '../workflow/useWorkflowCommand';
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
                <small>
                  Giá {line.priceVersion} · SL {line.volumeRevision}
                </small>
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
  onOpen = () => {},
  gateway = paymentGateway,
}: {
  id: string;
  accountId?: string;
  permissions: readonly string[];
  onBack: () => void;
  onOpen?: (id: string) => void;
  gateway?: typeof paymentGateway;
}) {
  const [payment, setPayment] = useState<Payment | null>(null);
  const [error, setError] = useState('');
  const [editing, setEditing] = useState(false);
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
        if (active) setError(cause.message);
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
          void refresh().catch((cause) => setError(cause.message));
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
  let reconciliationLabel = 'Chưa đối soát phiên bản hiện tại';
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
          <button onClick={onBack}>Quay lại danh sách</button>
        </div>
        <p>
          {payment.customerName} · {payment.contractCode} ·{' '}
          {paymentStatus[payment.status] ?? payment.status} ·{' '}
          {paymentStatus[payment.signingStatus] ?? payment.signingStatus}
        </p>
        <p>
          Kỳ {payment.periodStart} – {payment.periodEnd} · Phiên bản {payment.version} ·{' '}
          {reconciliationLabel}
        </p>
        {payment.reason && <p>Lý do lập hồ sơ · {payment.reason}</p>}
        <div className="wf-actions">
          {payment.originalId && (
            <button onClick={() => onOpen(payment.originalId!)}>Mở bảng gốc</button>
          )}
          {payment.replacedById && (
            <button onClick={() => onOpen(payment.replacedById!)}>Mở bảng thay thế</button>
          )}
        </div>
        {editing ? (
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
                  Sản lượng {line.serviceCode}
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
                  Đơn giá {line.serviceCode}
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
            <p>Dùng dấu chấm cho phần thập phân.</p>
            <div className="wf-actions">
              <button disabled={command.busy}>Lưu thay đổi</button>
              <button type="button" disabled={command.busy} onClick={() => setEditing(false)}>
                Bỏ sửa
              </button>
            </div>
          </form>
        ) : (
          <>
            <PaymentLines lines={payment.lines} currency={payment.currencyCode} />
            <p className="payment-total">
              Tổng cộng {formatDecimal(payment.total, 2)} {payment.currencyCode} · Thuế{' '}
              {formatDecimal(payment.tax, 2)}
            </p>
            {editable && (
              <div className="wf-actions">
                <button
                  disabled={command.busy}
                  onClick={() => {
                    setLines(payment.lines.map((line) => ({ ...line })));
                    setReason('');
                    setEditing(true);
                  }}
                >
                  Sửa các dòng
                </button>
                <button
                  disabled={command.busy || payment.reconciledVersion === payment.version}
                  onClick={() =>
                    void execute('reconcile', (key) => gateway.reconcile(id, payment.version, key))
                  }
                >
                  Xác nhận đối soát
                </button>
              </div>
            )}
          </>
        )}
        {changeable && (
          <div className="payment-change">
            <label>
              Lý do điều chỉnh hoặc hủy
              <textarea
                maxLength={1000}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
              />
            </label>
            <div className="wf-actions">
              <button
                disabled={command.busy || !reason.trim()}
                onClick={async () => {
                  const row = await command.execute(
                    `adjust:${id}:${payment.version}:${reason}`,
                    (key) => gateway.adjust(id, payment.version, reason, key)
                  );
                  if (row) onOpen(row.id);
                }}
              >
                Lập bảng thay thế đầy đủ
              </button>
              <button
                disabled={command.busy || !reason.trim()}
                onClick={async () => {
                  const row = await command.execute(
                    `cancel:${id}:${payment.version}:${reason}`,
                    (key) => gateway.cancel(id, payment.version, reason, key)
                  );
                  if (row) setCancellationId(row.id);
                }}
              >
                Lập yêu cầu hủy
              </button>
            </div>
          </div>
        )}
        {payment.openChangeId && <p>Đang có hồ sơ điều chỉnh hoặc yêu cầu hủy chờ xử lý.</p>}
        {payment.cancellations.map((row) => (
          <p key={row.id}>
            <button onClick={() => setCancellationId(row.id)}>{row.code}</button> ·{' '}
            {paymentStatus[row.status] ?? row.status}
          </p>
        ))}
        {command.error && (
          <p role="alert" className="wf-error">
            {command.error}
          </p>
        )}
        {error && <p role="alert">{error}</p>}
      </section>
      <ApprovalProgress
        contract={payment}
        accountId={accountId}
        permissions={editing ? [] : permissions}
        submitPermission="PAYMENT_SUBMIT"
        onRefresh={refresh}
        gateway={approvalGateway}
        renderSnapshot={(instance) => {
          const snapshot = instance.documentSnapshot as Payment;
          return (
            <details>
              <summary>Nội dung đã trình</summary>
              <p>
                {snapshot.code} · {snapshot.periodStart} – {snapshot.periodEnd}
              </p>
              <PaymentLines lines={snapshot.lines} currency={snapshot.currencyCode} />
              <p>
                Tổng {formatDecimal(snapshot.total, 2)} {snapshot.currencyCode}
              </p>
            </details>
          );
        }}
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
        if (active) setError(cause.message);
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
              {row.code} · {paymentStatus[row.status] ?? row.status}
            </h2>
            <p>Yêu cầu hủy {original?.code}</p>
            <p>{row.reason}</p>
            {original && (
              <>
                <PaymentLines lines={original.lines} currency={original.currencyCode} />
                <p>
                  Tổng {formatDecimal(original.total, 2)} {original.currencyCode}
                </p>
              </>
            )}
            {row.ownerAccountId === accountId &&
              permissions.includes('PAYMENT_ADJUST') &&
              ['Draft', 'RevisionRequested'].includes(row.status) && (
                <>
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
                      if (result) setRow(result);
                    }}
                  >
                    Lưu lý do
                  </button>
                </>
              )}
            {command.error && <p role="alert">{command.error}</p>}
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
          renderSnapshot={(instance) => {
            const snapshot = instance.documentSnapshot as {
              request: Cancellation;
              original: Payment;
            };
            return (
              <details>
                <summary>Nội dung đã trình</summary>
                <p>{snapshot.request.reason}</p>
                <p>
                  {snapshot.original.code} · Tổng {formatDecimal(snapshot.original.total, 2)}{' '}
                  {snapshot.original.currencyCode}
                </p>
              </details>
            );
          }}
        />
      )}
    </>
  );
}
