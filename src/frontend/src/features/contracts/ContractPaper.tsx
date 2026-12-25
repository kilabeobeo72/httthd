import { errorText } from '../userError';
import { Notification } from '../../shared/ui/Notification';
import { useEffect, useState } from 'react';
import type { CustomerItem } from '../customers/customerGateway';
import type { ContractItem } from './contractGateway';
import './contractPaper.css';

export const partyFields = {
  name: 'Tên doanh nghiệp', taxCode: 'Mã số thuế', address: 'Địa chỉ',
  representative: 'Người đại diện', title: 'Chức vụ', contactPhone: 'Điện thoại', contactEmail: 'Thư điện tử',
};

export function ContractPaper({ contract, customer, busy, save, savedUrl }: {
  contract: ContractItem;
  customer?: CustomerItem;
  busy: boolean;
  save?: (file: File) => Promise<void>;
  savedUrl?: string;
}) {
  const [working, setWorking] = useState(false);
  const [failure, setFailure] = useState('');

  const [notice, setNotice] = useState('');
  const [created, setCreated] = useState<{ file: File; source: string }>();
  const [preview, setPreview] = useState<{ file: File; url: string }>();
  const source = JSON.stringify([contract.id, contract.code, contract.customerName, contract.status,
    contract.value, contract.currencyCode, contract.startDate, contract.endDate, contract.paymentPeriods,
    contract.paymentTerms, contract.serviceTerms, customer]);
  const current = created?.source === source ? created : undefined;
  const url = savedUrl ?? (current && preview?.file === current.file ? preview.url : undefined);

  useEffect(() => {
    if (!current) return;
    const url = URL.createObjectURL(current.file);
    setPreview({ file: current.file, url });
    return () => URL.revokeObjectURL(url);
  }, [current]);

  async function generate() {
    setNotice('');
    setWorking(true);
    setFailure('');
    try {
      const { createContractPdf } = await import('./contractPdf');
      const file = await createContractPdf(contract, customer);
      if (save) await save(file);
      else setCreated({ file, source });
      setNotice('Đã tạo bản PDF của hợp đồng ' + contract.code + '.');
    } catch (cause) {
      setFailure(errorText(cause, 'Không thể tạo bản hợp đồng.'));
    } finally {
      setWorking(false);
    }
  }

  return <>
    {url ? (
      <a className="ctr-btn ctr-btn--secondary" target="_blank" rel="noopener noreferrer" href={url}>Xem bản PDF</a>
    ) : (
      <button type="button" className="ctr-btn ctr-btn--secondary" disabled={working || busy}
        onClick={() => void generate()}>{working ? 'Đang tạo…' : 'Tạo PDF'}</button>
    )}
    {notice && <Notification message={notice} onClose={() => setNotice('')} />}
    {failure && <Notification message={failure} type="error" onClose={() => setFailure('')} />}
  </>;
}
