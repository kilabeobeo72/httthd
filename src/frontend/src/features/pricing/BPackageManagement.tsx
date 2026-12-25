import { useEffect, useState, type FormEvent } from 'react';
import { pricingGateway as api, priceApproval, type Option, type PriceList, type Volume } from './pricingGateway';
import { ApprovalProgress } from '../workflow/ApprovalProgress';
import './b-package.css';

type Access = { accountId?: string; permissions: readonly string[] };
type Mode = 'prices' | 'volume';
type Editor = { price?: PriceList; volume?: Volume; next?: boolean };
const labels: Record<string, string> = {
  Draft: 'Nháp', RevisionRequested: 'Cần sửa', Rejected: 'Đã từ chối', Approved: 'Đã duyệt',
  Submitted: 'Chờ duyệt', Confirmed: 'Đã xác nhận', Locked: 'Đã khóa',
};
const message = (cause: unknown) => cause instanceof Error ? cause.message : 'Không thể xử lý yêu cầu.';
const number = (s: string) => Number(s).toLocaleString('vi-VN', { maximumFractionDigits: 6 });
const date = (s: string) => s.split('-').reverse().join('/');

function ScopePicker({ prices }: { prices: boolean }) {
  const [path, setPath] = useState(prices ? 'pricelists/contracts' : 'volumes/contracts');
  const [search, setSearch] = useState('');
  const [options, setOptions] = useState<Option[]>([]);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    setOptions([]);
    setError('');
    const timer = setTimeout(() => {
      api.options(path, search).then(rows => { if (active) setOptions(rows); })
        .catch(e => { if (active) setError(message(e)); });
    }, 180);
    return () => { active = false; clearTimeout(timer); };
  }, [path, search]);
  const customer = path.endsWith('customers');
  return <>
    {prices && <label>Áp dụng theo<select value={path} onChange={e => setPath(e.target.value)}>
      <option value="pricelists/contracts">Hợp đồng</option>
      <option value="pricelists/customers">Khách hàng</option>
    </select></label>}
    <label>Tìm mã hoặc tên khách hàng<input type="search" value={search} onChange={e => setSearch(e.target.value)} /></label>
    <label>{customer ? 'Khách hàng' : prices ? 'Hợp đồng' : 'Hợp đồng được giao'}
      <select key={path + search} name={customer ? 'customerId' : 'contractId'} required>
        <option value="">{options.length ? 'Chọn trong danh sách' : 'Chưa có kết quả'}</option>
        {options.map(x => <option key={x.id} value={x.id}>{x.code} · {x.name}</option>)}
      </select>
    </label>
    {error && <p role="alert">{error}</p>}
  </>;
}

function EntryForm({ prices, editor, close, saved }: {
  prices: boolean; editor: Editor; close: () => void; saved: (s: string) => void;
}) {
  const { price, volume, next } = editor;
  const row = price ?? volume;
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [start, setStart] = useState(next ? '' : price?.effectiveFrom ?? volume?.periodStart ?? '');
  async function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const data = new FormData(e.currentTarget);
    const get = (name: string) => String(data.get(name) ?? '').trim();
    const service = { serviceCode: get('serviceCode'), serviceName: get('serviceName'), unit: get('unit') };
    setBusy(true);
    setError('');
    try {
      if (prices) {
        const input = { ...service, customerId: price ? price.customerId : get('customerId') || null,
          contractId: price ? price.contractId : get('contractId') || null,
          unitPrice: get('unitPrice').replace(',', '.'), taxRate: get('taxRate').replace(',', '.'),
          effectiveFrom: start, effectiveTo: get('end'), supersedesId: next ? price?.id : price?.supersedesId };
        const result = price && !next ? await api.updatePrice(price.id, { ...input, version: price.version })
          : await api.createPrice(input);
        saved('Đã lưu bảng giá ' + result.code + '.');
      } else {
        const input = { ...service, contractId: volume?.contractId ?? get('contractId'),
          quantity: get('quantity').replace(',', '.'), sourceDocument: get('sourceDocument'),
          periodStart: start, periodEnd: get('end') };
        const result = volume ? await api.updateVolume(volume.id, volume.version, input) : await api.createVolume(input);
        saved('Đã lưu sản lượng ' + result.code + '.');
      }
    } catch (cause) { setError(message(cause)); } finally { setBusy(false); }
  }
  const fixed = !!next || !!price?.supersedesId;
  const decimal = { required: true, inputMode: 'decimal' as const, pattern: '[0-9]+([.,][0-9]{1,6})?' };
  return <form className="b-package__form" onSubmit={save}>
    <h3>{next ? 'Tạo phiên bản tiếp theo của ' : row ? 'Cập nhật ' : prices ? 'Tạo bảng giá' : 'Nhập sản lượng'}{row?.code}</h3>
    <p className="b-package__hint">{prices ? 'Nhập số không có dấu phân cách hàng nghìn. Giá mới bắt đầu sau ngày hết hạn của giá cũ.'
      : 'Nhập riêng từng đoạn nếu giá thay đổi giữa kỳ. Có thể lưu nháp, nhưng khi xác nhận phải dùng đúng đơn vị của bảng giá đã duyệt.'}</p>
    <div className="b-package__grid">
      {row ? <label>{row.contractId ? 'Hợp đồng' : 'Khách hàng'}<input readOnly value={row.scopeCode ?? ''} /></label>
        : <ScopePicker prices={prices} />}
      <label>Mã dịch vụ<input required name="serviceCode" maxLength={80} readOnly={fixed} defaultValue={row?.serviceCode} /></label>
      <label>Tên dịch vụ<input required name="serviceName" maxLength={200} defaultValue={row?.serviceName} /></label>
      <label>Đơn vị<input required name="unit" maxLength={40} readOnly={fixed} defaultValue={row?.unit} /></label>
      {prices ? <>
        <label>Đơn giá<input {...decimal} name="unitPrice" defaultValue={price?.unitPrice} /></label>
        <label>VAT (%)<input required type="number" min="0" max="100" step="0.01" name="taxRate" defaultValue={price?.taxRate ?? '0'} /></label>
      </> : <>
        <label>Số lượng<input {...decimal} name="quantity" defaultValue={volume?.quantity} /></label>
        <label>Chứng từ nguồn<input name="sourceDocument" maxLength={200} defaultValue={volume?.sourceDocument ?? ''} /></label>
      </>}
      <label>Từ ngày<input required type="date" value={start} onChange={e => setStart(e.target.value)} /></label>
      <label>Đến ngày<input required type="date" name="end" min={start} defaultValue={next ? '' : price?.effectiveTo ?? volume?.periodEnd} /></label>
    </div>
    {error && <p role="alert" className="b-package__error">{error}</p>}
    <button disabled={busy} className="b-primary">Lưu bản nháp</button>
    <button disabled={busy} type="button" onClick={close}>Hủy</button>
  </form>;
}

export function PriceListReview({ id, onBack, ...access }: Access & { id: string; onBack: () => void }) {
  const [price, setPrice] = useState<PriceList>();
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    api.getPrice(id).then(p => { if (active) setPrice(p); }).catch(e => { if (active) setError(message(e)); });
    return () => { active = false; };
  }, [id]);
  function summary(p: PriceList) {
    return <p>{p.serviceCode} · {p.serviceName} · {number(p.unitPrice)} / {p.unit} · VAT {number(p.taxRate)}%
      {' · '}{date(p.effectiveFrom)} – {date(p.effectiveTo)}</p>;
  }
  return <>
    <section className="wf-panel">
      <button type="button" className="wf-button" onClick={onBack}>Quay lại</button>
      {error && <p role="alert">{error}</p>}
      {price && <><h2>{price.code} · Phiên bản {price.revision} · {labels[price.status]}</h2>
        <p>{price.contractId ? 'Hợp đồng' : 'Khách hàng'} {price.scopeCode}</p>{summary(price)}</>}
    </section>
    {price && <ApprovalProgress {...access} contract={price} gateway={priceApproval} submitPermission="PRICELIST_SUBMIT"
      renderSnapshot={a => summary(a.documentSnapshot as PriceList)}
      onRefresh={async () => setPrice(await api.getPrice(id))} />}
  </>;
}

export function BPackageManagement({ mode, ...access }: Access & { mode: Mode }) {
  const prices = mode === 'prices';
  const can = (permission: string) => access.permissions.includes(permission);
  const [rows, setRows] = useState<(PriceList | Volume)[]>([]);
  const [page, setPage] = useState(1);
  const [total, setTotal] = useState(0);
  const [search, setSearch] = useState('');
  const [reload, setReload] = useState(0);
  const [editor, setEditor] = useState<Editor>();
  const [review, setReview] = useState('');
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const refresh = () => { setBusy(true); setReload(x => x + 1); };
  useEffect(() => {
    let active = true;
    setBusy(true);
    setError('');
    const timer = setTimeout(() => {
      (prices ? api.prices(page, search) : api.volumes(page)).then(result => {
        if (active) {
          setRows(result.items);
          setTotal(result.totalCount);
        }
      }).catch(e => { if (active) { setRows([]); setError(message(e)); } })
        .finally(() => { if (active) setBusy(false); });
    }, 150);
    return () => { active = false; clearTimeout(timer); };
  }, [prices, page, search, reload]);
  async function change(row: Volume, action: (id: string, version: number) => Promise<Volume>) {
    setBusy(true);
    setError('');
    setNotice('');
    try {
      const updated = await action(row.id, row.version);
      setNotice(updated.code + ' · ' + labels[updated.status]);
      refresh();
    } catch (e) { setError(message(e)); setBusy(false); }
  }
  if (review) return <PriceListReview id={review} {...access} onBack={() => { setReview(''); refresh(); }} />;
  function actions(row: PriceList | Volume) {
    if ('unitPrice' in row) {
      const owner = access.accountId === row.ownerAccountId;
      const editable = ['Draft', 'RevisionRequested'].includes(row.status);
      return <>
        <button onClick={() => setReview(row.id)}>{editable && owner ? 'Xem và trình duyệt' : 'Xem chi tiết'}</button>
        {owner && editable && can('PRICELIST_UPDATE') &&
          <button onClick={() => setEditor({ price: row })}>Sửa</button>}
        {owner && row.status === 'Approved' && can('PRICELIST_CREATE') &&
          <button onClick={() => setEditor({ price: row, next: true })}>Tạo phiên bản mới</button>}
      </>;
    }
    if (editor) return null;
    if (row.reservedPaymentId) return 'Đã lập thanh toán';
    return <>
      {row.status === 'Draft' && can('VOLUME_INPUT') && <button onClick={() => setEditor({ volume: row })}>Sửa</button>}
      {row.status === 'Draft' && can('VOLUME_CONFIRM_SUBMIT') &&
        <button disabled={busy} onClick={() => change(row, api.confirmVolume)}>Xác nhận</button>}
      {row.status === 'Confirmed' && can('VOLUME_CONFIRM_SUBMIT') &&
        <button disabled={busy} onClick={() => change(row, api.unconfirmVolume)}>Rút xác nhận</button>}
      {row.status === 'Confirmed' && can('VOLUME_LOCK') &&
        <button disabled={busy} onClick={() => change(row, api.lockVolume)}>Khóa kỳ</button>}
      {row.status === 'Locked' && can('VOLUME_UNLOCK') &&
        <button disabled={busy} onClick={() => change(row, api.reopenVolume)}>Mở lại kỳ</button>}
    </>;
  }
  const last = Math.max(1, Math.ceil(total / 15));
  return <section className="b-package">
    <div className="b-package__header">
      <div><h2>{prices ? 'Bảng giá' : 'Sản lượng'}</h2>
        <p>{prices ? 'Theo dõi đơn giá, thời hạn và các lượt phê duyệt.' : 'Đối soát sản lượng theo hợp đồng và kỳ thanh toán.'}</p>
      </div>
      <div>
        {can(prices ? 'PRICELIST_CREATE' : 'VOLUME_INPUT') && !editor &&
          <button className="b-primary" onClick={() => { setEditor({}); setNotice(''); }}>{prices ? 'Tạo bảng giá' : 'Nhập sản lượng'}</button>}
        <button disabled={busy} onClick={refresh}>Tải lại</button>
      </div>
    </div>
    {editor && <EntryForm key={JSON.stringify(editor)} prices={prices} editor={editor} close={() => setEditor(undefined)}
      saved={s => { setEditor(undefined); setRows([]); setNotice(s); setSearch(''); setPage(1); refresh(); }} />}
    {error && <p role="alert" className="b-package__error">{error}</p>}
    {notice && <p role="status" className="b-package__notice">{notice}</p>}
    {prices && <input type="search" aria-label="Tìm bảng giá" placeholder="Tìm theo mã bảng giá, mã hoặc tên dịch vụ"
      value={search} onChange={e => { setSearch(e.target.value); setPage(1); }} />}
    <div className="b-package__table">
      <table><thead><tr><th>Mã</th><th>Dịch vụ</th><th>{prices ? 'Đơn giá' : 'Số lượng'}</th>
        <th>{prices ? 'Hiệu lực' : 'Kỳ'}</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
        <tbody>{rows.map(row => <tr key={row.id}>
          <td>{row.code}<small>{row.contractId ? 'Hợp đồng' : 'Khách hàng'} {row.scopeCode}</small></td>
          <td>{row.serviceCode}<small>{row.serviceName} · {row.unit}</small></td>
          {'unitPrice' in row ? <>
            <td>{number(row.unitPrice)}<small>VAT {number(row.taxRate)}%</small></td>
            <td>{date(row.effectiveFrom)} – {date(row.effectiveTo)}<small>Phiên bản {row.revision}</small></td>
          </> : <>
            <td>{number(row.quantity)}<small>{row.sourceDocument}</small></td>
            <td>{date(row.periodStart)} – {date(row.periodEnd)}</td>
          </>}
          <td><span className={'b-status b-status--' + row.status.toLowerCase()}>{labels[row.status]}</span>
            {'usedInPayment' in row && row.usedInPayment && <small>Đã dùng thanh toán</small>}</td>
          <td>{actions(row)}</td>
        </tr>)}
        {!rows.length && <tr><td colSpan={6}>{busy ? 'Đang tải…' : 'Chưa có dữ liệu.'}</td></tr>}</tbody>
      </table>
      {(last > 1 || page > 1) && <div>
        <button disabled={busy || page === 1} onClick={() => setPage(page - 1)}>Trước</button>
        Trang {page} / {last} · {total} bản ghi
        <button disabled={busy || page >= last} onClick={() => setPage(page + 1)}>Sau</button>
      </div>}
    </div>
  </section>;
}
