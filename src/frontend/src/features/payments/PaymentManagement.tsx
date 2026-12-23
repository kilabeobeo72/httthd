import { useEffect, useState } from 'react';
import { httpContractGateway } from '../contracts/httpContractGateway';
import type { ContractItem } from '../contracts/contractGateway';
import { useWorkflowCommand } from '../workflow/useWorkflowCommand';
import { PaymentDetail, PaymentLines } from './PaymentDetail';
import {
  paymentGateway,
  formatDecimal,
  paymentStatus,
  type PaymentPage,
  type BillingPreview,
} from './paymentGateway';

export function PaymentManagement({
  accountId,
  permissions,
}: {
  accountId?: string;
  permissions: readonly string[];
}) {
  const [data, setData] = useState<PaymentPage | null>(null);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [query, setQuery] = useState('');
  const [reload, setReload] = useState(0);
  const [selected, setSelected] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  useEffect(() => {
    let active = true;
    setLoading(true);
    setError('');
    paymentGateway
      .list(page, query)
      .then((result) => {
        if (active) {
          const last = Math.max(1, Math.ceil(result.totalCount / result.pageSize));
          if (page > last) setPage(last);
          else setData(result);
        }
      })
      .catch((cause) => {
        if (active) setError(cause.message);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [page, query, reload]);
  if (selected)
    return (
      <PaymentDetail
        key={selected}
        id={selected}
        accountId={accountId}
        permissions={permissions}
        onOpen={setSelected}
        onBack={() => {
          setSelected(null);
          setReload((value) => value + 1);
        }}
      />
    );
  if (creating)
    return (
      <CreatePayment
        onBack={() => setCreating(false)}
        onCreated={(id) => {
          setCreating(false);
          setSelected(id);
        }}
      />
    );
  return (
    <section className="wf-panel">
      <div className="wf-panel__heading">
        <h2>Bảng thanh toán</h2>
        {permissions.includes('PAYMENT_CREATE') && (
          <button className="wf-primary" onClick={() => setCreating(true)}>
            Lập bảng thanh toán
          </button>
        )}
      </div>
      <form
        className="wf-actions"
        onSubmit={(event) => {
          event.preventDefault();
          setPage(1);
          setQuery(search);
          setReload((value) => value + 1);
        }}
      >
        <label>
          Tìm theo mã
          <input value={search} onChange={(event) => setSearch(event.target.value)} />
        </label>
        <button disabled={loading}>Tìm kiếm</button>
        <button type="button" disabled={loading} onClick={() => setReload((value) => value + 1)}>
          Tải lại
        </button>
      </form>
      {error && <p role="alert">{error}</p>}
      {loading && <p role="status">Đang tải bảng thanh toán…</p>}
      {!loading && data?.totalCount === 0 && <p>Chưa có bảng thanh toán trong phạm vi của bạn.</p>}
      <ul className="wf-inbox">
        {data?.items.map((row) => (
          <li key={row.id}>
            <div>
              <strong>{row.code}</strong>
              <p>
                {row.customerName} · {row.contractCode}
              </p>
              <p>
                {paymentStatus[row.status] ?? row.status} · {formatDecimal(row.total, 2)}{' '}
                {row.currencyCode}
              </p>
            </div>
            <button disabled={loading} onClick={() => setSelected(row.id)}>
              Mở {row.code}
            </button>
          </li>
        ))}
      </ul>
      {data && data.totalCount > data.pageSize && (
        <div className="wf-actions">
          <button disabled={loading || page === 1} onClick={() => setPage((value) => value - 1)}>
            Trang trước
          </button>
          <span>
            Trang {page} / {Math.ceil(data.totalCount / data.pageSize)}
          </span>
          <button
            disabled={loading || page * data.pageSize >= data.totalCount}
            onClick={() => setPage((value) => value + 1)}
          >
            Trang sau
          </button>
        </div>
      )}
    </section>
  );
}

function CreatePayment({
  onBack,
  onCreated,
}: {
  onBack: () => void;
  onCreated: (id: string) => void;
}) {
  const [contracts, setContracts] = useState<ContractItem[]>([]);
  const [search, setSearch] = useState('');
  const [contractId, setContractId] = useState('');
  const [periodStart, setStart] = useState('');
  const [periodEnd, setEnd] = useState('');
  const [preview, setPreview] = useState<BillingPreview | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const command = useWorkflowCommand();
  async function findContracts() {
    setLoading(true);
    setError('');
    try {
      const result = await httpContractGateway.list({
        page: 1,
        pageSize: 100,
        search,
        status: 'Active',
      });
      setContracts(result.items);
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Không tải được hợp đồng.');
    } finally {
      setLoading(false);
    }
  }
  useEffect(() => {
    void findContracts();
  }, []);
  const input = { contractId, periodStart, periodEnd };
  return (
    <section className="wf-panel">
      <div className="wf-panel__heading">
        <h2>Lập bảng thanh toán</h2>
        <button disabled={command.busy} onClick={onBack}>
          Quay lại
        </button>
      </div>
      <form
        className="wf-actions"
        onSubmit={(event) => {
          event.preventDefault();
          void findContracts();
        }}
      >
        <label>
          Tìm hợp đồng hiệu lực
          <input value={search} onChange={(e) => setSearch(e.target.value)} />
        </label>
        <button disabled={loading}>Tìm hợp đồng</button>
      </form>
      <form
        onSubmit={async (event) => {
          event.preventDefault();
          setError('');
          setLoading(true);
          setPreview(null);
          try {
            setPreview(await paymentGateway.preview(input));
          } catch (cause) {
            setError(cause instanceof Error ? cause.message : 'Không tải được nguồn tính phí.');
          } finally {
            setLoading(false);
          }
        }}
      >
        <fieldset disabled={loading || command.busy} className="payment-create">
          <label>
            Hợp đồng
            <select
              required
              value={contractId}
              onChange={(e) => {
                setContractId(e.target.value);
                setPreview(null);
              }}
            >
              <option value="">Chọn hợp đồng</option>
              {contracts.map((row) => (
                <option key={row.id} value={row.id}>
                  {row.code} · {row.customerName}
                </option>
              ))}
            </select>
          </label>
          <label>
            Từ ngày
            <input
              required
              type="date"
              value={periodStart}
              onChange={(e) => {
                setStart(e.target.value);
                setPreview(null);
              }}
            />
          </label>
          <label>
            Đến ngày
            <input
              required
              type="date"
              min={periodStart}
              value={periodEnd}
              onChange={(e) => {
                setEnd(e.target.value);
                setPreview(null);
              }}
            />
          </label>
        </fieldset>
        <button disabled={loading || command.busy}>Lấy nguồn tính phí</button>
      </form>
      {preview && (
        <>
          <PaymentLines lines={preview.lines} currency={preview.currencyCode} />
          <p>
            Tổng dự kiến {formatDecimal(preview.total, 2)} {preview.currencyCode}
          </p>
          <button
            disabled={command.busy || loading}
            onClick={async () => {
              const row = await command.execute(`create:${JSON.stringify(input)}`, (key) =>
                paymentGateway.create(input, key)
              );
              if (row) onCreated(row.id);
            }}
          >
            Tạo bản nháp
          </button>
        </>
      )}
      {loading && <p role="status">Đang lấy dữ liệu…</p>}
      {error && <p role="alert">{error}</p>}
      {command.error && <p role="alert">{command.error}</p>}
    </section>
  );
}
