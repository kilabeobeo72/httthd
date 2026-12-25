import { useEffect, useState, type FormEvent } from 'react';
import { pricingGateway, type PriceInput, type PriceList, type Volume, type VolumeInput } from './pricingGateway';
import { workflowGateway, type Approval } from '../workflow/workflowGateway';
import './b-package.css';

type Mode = 'prices' | 'volume';

const emptyPrice: PriceInput = { customerId: null, contractId: null, serviceCode: '', serviceName: '', unit: '', unitPrice: '', taxRate: '0', effectiveFrom: '', effectiveTo: '' };
const emptyVolume: VolumeInput = { contractId: '', serviceCode: '', serviceName: '', unit: '', quantity: '', periodStart: '', periodEnd: '', sourceDocument: '' };

export function BPackageManagement({ mode, permissions }: { mode: Mode; permissions: readonly string[] }) {
  const [prices, setPrices] = useState<PriceList[]>([]);
  const [volumes, setVolumes] = useState<Volume[]>([]);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [loading, setLoading] = useState(false);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [priceSearch, setPriceSearch] = useState('');
  const [priceForm, setPriceForm] = useState<PriceInput>(emptyPrice);
  const [volumeForm, setVolumeForm] = useState<VolumeInput>(emptyVolume);
  const [editingPrice, setEditingPrice] = useState<PriceList | null>(null);
  const [editingVolume, setEditingVolume] = useState<Volume | null>(null);

  const canCreatePrice = permissions.includes('PRICELIST_CREATE');
  const canUpdatePrice = permissions.includes('PRICELIST_UPDATE');
  const canSubmitPrice = permissions.includes('PRICELIST_SUBMIT');
  const canInputVolume = permissions.includes('VOLUME_INPUT');
  const canConfirm = permissions.includes('VOLUME_CONFIRM_SUBMIT');
  const canLock = permissions.includes('VOLUME_LOCK');
  const canReopen = permissions.includes('VOLUME_UNLOCK');

  async function reload() {
    setLoading(true); setError('');
    try {
      if (mode === 'prices') { const result = await pricingGateway.prices(priceSearch, page); setPrices(result.items); setTotalCount(result.totalCount); }
      else { const result = await pricingGateway.volumes('', page); setVolumes(result.items); setTotalCount(result.totalCount); }
    }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Không thể tải dữ liệu.'); }
    finally { setLoading(false); }
  }
  useEffect(() => { setEditingPrice(null); setEditingVolume(null); setPage(1); }, [mode]);
  useEffect(() => { void reload(); }, [mode, page, priceSearch]);

  function startPriceEdit(row: PriceList) {
    setEditingPrice(row);
    setPriceForm({ customerId: row.customerId, contractId: row.contractId, serviceId: row.serviceId, serviceCode: row.serviceCode, serviceName: row.serviceName, unit: row.unit, unitPrice: row.unitPrice, taxRate: row.taxRate, effectiveFrom: row.effectiveFrom, effectiveTo: row.effectiveTo, supersedesId: row.supersedesId, version: row.version });
    setError(''); setNotice('');
  }
  function startVolumeEdit(row: Volume) {
    setEditingVolume(row);
    setVolumeForm({ contractId: row.contractId, serviceId: row.serviceId, serviceCode: row.serviceCode, serviceName: row.serviceName, unit: row.unit, quantity: row.quantity, periodStart: row.periodStart, periodEnd: row.periodEnd, sourceDocument: row.sourceDocument, version: row.version });
    setError(''); setNotice('');
  }
  function cancelEdit() { setEditingPrice(null); setEditingVolume(null); setPriceForm(emptyPrice); setVolumeForm(emptyVolume); }

  async function savePrice(event: FormEvent) {
    event.preventDefault(); setError(''); setNotice('');
    try {
      if (editingPrice) { await pricingGateway.updatePrice(editingPrice.id, { ...priceForm, version: editingPrice.version }); setNotice(`Đã cập nhật ${editingPrice.code}.`); }
      else { await pricingGateway.createPrice(priceForm); setNotice('Đã tạo bảng giá Draft.'); }
      cancelEdit(); await reload();
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'Không thể lưu bảng giá.'); }
  }
  async function submitPrice(row: PriceList) {
    setError(''); setNotice('');
    try { await pricingGateway.submitPrice(row.id, row.version, crypto.randomUUID()); setNotice(`Đã trình ${row.code} qua workflow.`); await reload(); }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Không thể trình bảng giá.'); }
  }
  async function saveVolume(event: FormEvent) {
    event.preventDefault(); setError(''); setNotice('');
    try {
      if (editingVolume) { await pricingGateway.updateVolume(editingVolume.id, editingVolume.version, volumeForm); setNotice(`Đã cập nhật ${editingVolume.code}.`); }
      else { await pricingGateway.createVolume(volumeForm); setNotice('Đã ghi nhận sản lượng Draft.'); }
      cancelEdit(); await reload();
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'Không thể lưu sản lượng.'); }
  }
  async function volumeAction(row: Volume, action: 'confirm' | 'lock' | 'reopen') {
    setError(''); setNotice('');
    try {
      if (action === 'confirm') await pricingGateway.confirmVolume(row.id, row.version);
      else if (action === 'lock') await pricingGateway.lockVolume(row.id, row.version);
      else await pricingGateway.reopenVolume(row.id, row.version);
      setNotice(action === 'confirm' ? `Đã xác nhận ${row.code}.` : action === 'lock' ? `Đã khóa kỳ của ${row.code}.` : `Đã mở lại ${row.code} để điều chỉnh.`); await reload();
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'Không thể cập nhật sản lượng.'); }
  }

  return <section className="b-package">
    <div className="b-package__header"><div><p className="b-package__eyebrow">GÓI B · F4 + F5</p><h2>{mode === 'prices' ? 'Bảng giá' : 'Sản lượng'}</h2><p>{mode === 'prices' ? 'Quản lý phiên bản, phạm vi và hiệu lực đơn giá.' : 'Ghi nhận, đối soát và khóa sản lượng theo kỳ.'}</p></div><button type="button" onClick={() => void reload()} disabled={loading}>Tải lại</button></div>
    {error && <p className="b-package__error" role="alert">{error}</p>}{notice && <p className="b-package__notice" role="status">{notice}</p>}
    {mode === 'prices' ? <>
      <div className="b-package__toolbar"><label>Tìm bảng giá<input value={priceSearch} onChange={e => { setPriceSearch(e.target.value); setPage(1); }} placeholder="Mã hoặc dịch vụ" /></label><span>{totalCount} hồ sơ</span></div>
      {(canCreatePrice || (editingPrice && canUpdatePrice)) && <form className="b-package__form" onSubmit={savePrice}><h3>{editingPrice ? `Chỉnh sửa ${editingPrice.code}` : 'Tạo bảng giá Draft'}</h3><p className="b-package__hint">Phải nhập một trong hai phạm vi: ID hợp đồng hoặc ID khách hàng.</p><div className="b-package__grid">
        <label>Hợp đồng (ID)<input value={priceForm.contractId ?? ''} onChange={e => setPriceForm({ ...priceForm, contractId: e.target.value || null })} /></label><label>Khách hàng (ID)<input value={priceForm.customerId ?? ''} onChange={e => setPriceForm({ ...priceForm, customerId: e.target.value || null })} /></label><label>Mã dịch vụ<input required value={priceForm.serviceCode} onChange={e => setPriceForm({ ...priceForm, serviceCode: e.target.value })} /></label><label>Tên dịch vụ<input required value={priceForm.serviceName} onChange={e => setPriceForm({ ...priceForm, serviceName: e.target.value })} /></label><label>Đơn vị<input required value={priceForm.unit} onChange={e => setPriceForm({ ...priceForm, unit: e.target.value })} /></label><label>Đơn giá<input required inputMode="decimal" value={priceForm.unitPrice} onChange={e => setPriceForm({ ...priceForm, unitPrice: e.target.value })} /></label><label>Thuế (%)<input required inputMode="decimal" value={priceForm.taxRate} onChange={e => setPriceForm({ ...priceForm, taxRate: e.target.value })} /></label><label>Từ ngày<input required type="date" value={priceForm.effectiveFrom} onChange={e => setPriceForm({ ...priceForm, effectiveFrom: e.target.value })} /></label><label>Đến ngày<input required type="date" value={priceForm.effectiveTo} onChange={e => setPriceForm({ ...priceForm, effectiveTo: e.target.value })} /></label>
      </div><button className="b-primary" type="submit">{editingPrice ? 'Lưu thay đổi' : 'Tạo bảng giá'}</button>{editingPrice && <button type="button" onClick={cancelEdit}>Hủy chỉnh sửa</button>}</form>}
      <div className="b-package__table"><table><thead><tr><th>Mã</th><th>Dịch vụ</th><th>Đơn giá</th><th>Hiệu lực</th><th>Trạng thái</th><th>Thao tác</th></tr></thead><tbody>{prices.map(row => <tr key={row.id}><td>{row.code}</td><td>{row.serviceCode}<small>{row.serviceName} · {row.unit}</small></td><td>{row.unitPrice} · VAT {row.taxRate}%</td><td>{row.effectiveFrom} → {row.effectiveTo}</td><td><span className={`b-status b-status--${row.status.toLowerCase()}`}>{row.status}</span></td><td>{canUpdatePrice && (row.status === 'Draft' || row.status === 'RevisionRequested') && <button type="button" onClick={() => startPriceEdit(row)}>Sửa</button>}{canSubmitPrice && (row.status === 'Draft' || row.status === 'RevisionRequested') && <button type="button" onClick={() => void submitPrice(row)}>Trình duyệt</button>}</td></tr>)}{!loading && prices.length === 0 && <tr><td colSpan={6}>Chưa có bảng giá.</td></tr>}</tbody></table></div>
      <Pager page={page} totalCount={totalCount} pageSize={20} onPageChange={setPage} />
    </> : <>
      {canInputVolume && <form className="b-package__form" onSubmit={saveVolume}><h3>{editingVolume ? `Chỉnh sửa ${editingVolume.code}` : 'Ghi nhận sản lượng Draft'}</h3><div className="b-package__grid"><label>Hợp đồng (ID)<input required value={volumeForm.contractId} onChange={e => setVolumeForm({ ...volumeForm, contractId: e.target.value })} /></label><label>Mã dịch vụ<input required value={volumeForm.serviceCode} onChange={e => setVolumeForm({ ...volumeForm, serviceCode: e.target.value })} /></label><label>Tên dịch vụ<input required value={volumeForm.serviceName} onChange={e => setVolumeForm({ ...volumeForm, serviceName: e.target.value })} /></label><label>Đơn vị<input required value={volumeForm.unit} onChange={e => setVolumeForm({ ...volumeForm, unit: e.target.value })} /></label><label>Số lượng<input required inputMode="decimal" value={volumeForm.quantity} onChange={e => setVolumeForm({ ...volumeForm, quantity: e.target.value })} /></label><label>Chứng từ<input value={volumeForm.sourceDocument ?? ''} onChange={e => setVolumeForm({ ...volumeForm, sourceDocument: e.target.value })} /></label><label>Từ ngày<input required type="date" value={volumeForm.periodStart} onChange={e => setVolumeForm({ ...volumeForm, periodStart: e.target.value })} /></label><label>Đến ngày<input required type="date" value={volumeForm.periodEnd} onChange={e => setVolumeForm({ ...volumeForm, periodEnd: e.target.value })} /></label></div><button className="b-primary" type="submit">{editingVolume ? 'Lưu thay đổi' : 'Ghi nhận'}</button>{editingVolume && <button type="button" onClick={cancelEdit}>Hủy chỉnh sửa</button>}</form>}
      <div className="b-package__table"><table><thead><tr><th>Mã</th><th>Dịch vụ</th><th>Kỳ</th><th>Số lượng</th><th>Trạng thái</th><th>Thao tác</th></tr></thead><tbody>{volumes.map(row => <tr key={row.id}><td>{row.code}</td><td>{row.serviceCode}<small>{row.serviceName} · {row.unit}</small></td><td>{row.periodStart} → {row.periodEnd}</td><td>{row.quantity}</td><td><span className={`b-status b-status--${row.status.toLowerCase()}`}>{row.status}</span></td><td>{canInputVolume && row.status === 'Draft' && <button type="button" onClick={() => startVolumeEdit(row)}>Sửa</button>}{canConfirm && row.status === 'Draft' && <button type="button" onClick={() => void volumeAction(row, 'confirm')}>Xác nhận</button>}{canLock && row.status === 'Confirmed' && <button type="button" onClick={() => void volumeAction(row, 'lock')}>Khóa kỳ</button>}{canReopen && row.status === 'Locked' && <button type="button" onClick={() => void volumeAction(row, 'reopen')}>Mở lại kỳ</button>}</td></tr>)}{!loading && volumes.length === 0 && <tr><td colSpan={6}>Chưa có sản lượng.</td></tr>}</tbody></table></div>
      <Pager page={page} totalCount={totalCount} pageSize={20} onPageChange={setPage} />
    </>}
  </section>;
}

function Pager({ page, totalCount, pageSize, onPageChange }: { page: number; totalCount: number; pageSize: number; onPageChange: (page: number) => void }) {
  const pageCount = Math.max(1, Math.ceil(totalCount / pageSize));
  return <div className="b-package__pager"><button type="button" disabled={page <= 1} onClick={() => onPageChange(page - 1)}>Trang trước</button><span>Trang {page}/{pageCount}</span><button type="button" disabled={page >= pageCount} onClick={() => onPageChange(page + 1)}>Trang sau</button></div>;
}

export function PriceListReview({ id, onBack }: { id: string; onBack: () => void }) {
  const [price, setPrice] = useState<PriceList | null>(null); const [approval, setApproval] = useState<Approval | null>(null); const [error, setError] = useState(''); const [busy, setBusy] = useState(false);
  useEffect(() => {
    async function load() {
      const [row, firstPage] = await Promise.all([pricingGateway.getPrice(id), workflowGateway.inbox(1)]);
      let found = (firstPage.items as Approval[]).find(item => item.documentId === id) ?? null;
      const pageCount = Math.ceil(firstPage.totalCount / Math.max(firstPage.pageSize, 1));
      for (let page = 2; !found && page <= pageCount; page += 1) {
        const next = await workflowGateway.inbox(page);
        found = (next.items as Approval[]).find(item => item.documentId === id) ?? null;
      }
      setPrice(row); setApproval(found);
    }
    void load().catch(cause => setError(cause instanceof Error ? cause.message : 'Không thể mở bảng giá.'));
  }, [id]);
  const step = approval?.steps.find(item => item.status === 'Current');
  async function decide(action: 'Approve' | 'Reject' | 'RequestRevision') { if (!approval || !step) return; setBusy(true); setError(''); try { await workflowGateway.decide(approval.id, { stepId: step.id, action, documentVersion: approval.documentVersion, instanceVersion: approval.version, reason: action === 'Approve' ? undefined : 'Xem xét theo nghiệp vụ gói B' }, crypto.randomUUID()); onBack(); } catch (cause) { setError(cause instanceof Error ? cause.message : 'Không thể xử lý quyết định.'); } finally { setBusy(false); } }
  if (!price) return <p role="status">Đang tải bảng giá...</p>;
  return <section className="b-package"><div className="b-package__header"><div><p className="b-package__eyebrow">HỒ SƠ PRICE LIST</p><h2>{price.code}</h2><p>{price.serviceCode} · {price.serviceName} · {price.unit}</p></div><button type="button" onClick={onBack}>Quay lại</button></div>{error && <p className="b-package__error" role="alert">{error}</p>}<div className="b-package__form"><p><strong>Đơn giá:</strong> {price.unitPrice} · VAT {price.taxRate}%</p><p><strong>Hiệu lực:</strong> {price.effectiveFrom} → {price.effectiveTo}</p><p><strong>Trạng thái:</strong> {price.status}</p>{step && <div className="b-package__review-actions"><button className="b-primary" type="button" disabled={busy} onClick={() => void decide('Approve')}>Duyệt</button><button type="button" disabled={busy} onClick={() => void decide('RequestRevision')}>Yêu cầu sửa</button><button type="button" disabled={busy} onClick={() => void decide('Reject')}>Từ chối</button></div>}</div></section>;
}
