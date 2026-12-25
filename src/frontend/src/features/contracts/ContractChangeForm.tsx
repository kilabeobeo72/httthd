import { useState, type FormEvent } from 'react';
import type { ContractChangeInput, ContractChangeType, ServiceChange } from './contractChangeGateway';
import './contractChanges.css';

type ServiceRow = Omit<ServiceChange, 'unitPrice'> & { key: number; price: string };

export function ContractChangeForm({ type, initial, busy, onSave, onCancel }: {
  type: ContractChangeType;
  initial?: ContractChangeInput;
  busy: boolean;
  onSave: (input: ContractChangeInput) => void;
  onCancel: () => void;
}) {
  const [rows, setRows] = useState<ServiceRow[]>(() =>
    initial?.services.map((row, key) => ({ ...row, key, price: row.unitPrice?.toString() ?? '' })) ?? []);
  const [nextKey, setNextKey] = useState(rows.length);
  const addendum = type === 'ContractAddendum';

  function updateService(key: number, change: Partial<ServiceRow>) {
    setRows((current) => current.map((row) => row.key === key ? { ...row, ...change } : row));
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const read = (key: string) => String(data.get(key) ?? '').trim();
    onSave({
      requestedDate: read('requestedDate'),
      endDate: read('endDate') || null,
      paymentTerms: read('paymentTerms') || null,
      reason: read('reason') || null,
      services: rows.map((row) => ({
        serviceCode: row.serviceCode.trim(), serviceName: row.addsService ? row.serviceName?.trim() || null : null,
        unit: row.unit.trim(), unitPrice: row.price === '' ? null : Number(row.price), addsService: row.addsService,
      })),
    });
  }

  return (
    <form className="contract-change-form" onSubmit={submit}>
      <fieldset disabled={busy}>
        <label>Ngày dự kiến áp dụng
          <input name="requestedDate" type="date" required defaultValue={initial?.requestedDate} />
        </label>
        <small>Ngày áp dụng chính thức được xác định khi duyệt xong.</small>
        {addendum ? (
          <>
            <label>Ngày kết thúc mới
              <input name="endDate" type="date" defaultValue={initial?.endDate ?? ''} />
            </label>
            <label>Điều khoản thanh toán mới
              <textarea name="paymentTerms" maxLength={4000} defaultValue={initial?.paymentTerms ?? ''} />
            </label>
            <p>Điền ngày kết thúc mới để gia hạn. Để trống trường không thay đổi.</p>
            {rows.map((row, index) => (
              <fieldset className="contract-change-service" key={row.key}>
                <legend>Dịch vụ {index + 1}</legend>
                <label>Mã dịch vụ
                  <input required maxLength={80} value={row.serviceCode}
                    onChange={(event) => updateService(row.key, { serviceCode: event.target.value })} />
                </label>
                <label>Đơn vị tính
                  <input required maxLength={40} value={row.unit}
                    onChange={(event) => updateService(row.key, { unit: event.target.value })} />
                </label>
                <label className="contract-change-check">
                  <input type="checkbox" checked={row.addsService}
                    onChange={(event) => updateService(row.key, { addsService: event.target.checked })} />
                  Bổ sung dịch vụ
                </label>
                {row.addsService && <label>Tên dịch vụ
                  <input required maxLength={200} value={row.serviceName ?? ''}
                    onChange={(event) => updateService(row.key, { serviceName: event.target.value })} />
                </label>}
                <label>Đơn giá mới
                  <input type="number" step="any" min="0" required={!row.addsService} value={row.price}
                    onChange={(event) => updateService(row.key, { price: event.target.value })} />
                </label>
                <button type="button" className="wf-button" onClick={() => setRows(rows.filter((item) => item.key !== row.key))}>
                  Bỏ dòng dịch vụ {index + 1}
                </button>
              </fieldset>
            ))}
            <button type="button" className="wf-button" disabled={rows.length >= 200} onClick={() => {
              setRows([...rows, { key: nextKey, serviceCode: '', serviceName: null, unit: '', price: '', addsService: false }]);
              setNextKey(nextKey + 1);
            }}>Thêm thay đổi dịch vụ</button>
          </>
        ) : (
          <label>Lý do hủy
            <textarea name="reason" required maxLength={1000} defaultValue={initial?.reason ?? ''} />
          </label>
        )}
        <div className="contract-change-actions">
          <button className="wf-button" type="submit">{busy ? 'Đang lưu…' : 'Lưu hồ sơ'}</button>
          <button className="wf-button" type="button" onClick={onCancel}>Quay lại</button>
        </div>
      </fieldset>
    </form>
  );
}
