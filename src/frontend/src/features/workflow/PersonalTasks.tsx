import { watchWork } from './watchWork';
import { useEffect, useState } from 'react';
import { errorText } from '../userError';
import { workflowRequest } from './workflowGateway';

export type WorkItem = {
  id: string;
  type: string;
  code: string;
  subject: string;
  action: string;
  start?: string;
  end?: string;
};

const subjects: Record<string, string> = {
  Contract: 'hợp đồng', ContractAddendum: 'phụ lục hợp đồng', ContractCancellation: 'yêu cầu hủy hợp đồng',
  PaymentStatement: 'bảng thanh toán', PaymentAdjustment: 'bảng điều chỉnh thanh toán',
  PaymentCancellation: 'yêu cầu hủy thanh toán', PriceList: 'bảng giá', Volume: 'sản lượng',
};
const verbs: Record<string, string> = {
  Submit: 'Trình duyệt', Revise: 'Chỉnh sửa theo yêu cầu', Complete: 'Hoàn thiện',
  Reconcile: 'Đối soát', Confirm: 'Xác nhận', Lock: 'Khóa kỳ',
};
const date = (v: string) => v.split('-').reverse().join('/');
function title(item: WorkItem) {
  if (item.action === 'Recreate') return 'Tạo bản sửa hợp đồng bị từ chối';
  if (item.action === 'Bill') return 'Lập bảng thanh toán từ sản lượng chưa tính phí';
  if (item.action === 'Input') return 'Nhập sản lượng';
  const subject = subjects[item.type] || 'hồ sơ';
  if (item.action === 'Revise') return 'Sửa ' + subject + ' theo yêu cầu';
  return (verbs[item.action] || 'Xử lý') + ' ' + subject;
}

export function PersonalTasks({ open, hasApprovals }: {
  open: (item: WorkItem) => void;
  hasApprovals: boolean;
}) {
  const [items, setItems] = useState<WorkItem[]>();
  const [failure, setFailure] = useState('');
  useEffect(() => watchWork(
    () => workflowRequest<WorkItem[]>('/api/work-items'),
    rows => { setItems(rows); setFailure(''); },
    cause => setFailure(errorText(cause, 'Không thể tải công việc.')),
  ), []);
  if (failure) return <p role="alert">{failure}</p>;
  if (!items) return <p role="status">Đang tải công việc…</p>;
  if (!items.length) return hasApprovals ? null : <p className="wf-muted">Bạn không có công việc đang chờ.</p>;

  return <>
    {['Hồ sơ cần xử lý', 'Hợp đồng được giao nhập sản lượng'].map((heading, i) => {
      const rows = items.filter(row => (row.type === 'VolumeInput') === (i === 1));
      return rows.length > 0 && <section className="my-work" key={heading}>
        <h2>{heading} ({rows.length})</h2>
        <ul className="wf-inbox">
          {rows.map(row => <li key={row.type + row.id}>
            <div>
              <strong>{title(row)} · {row.code}</strong>
              <div>{row.subject}{row.start && row.end && ' · ' + date(row.start) + ' – ' + date(row.end)}</div>
            </div>
            <button type="button" className="wf-primary" aria-label={'Mở ' + row.code}
              onClick={() => open(row)}>Mở</button>
          </li>)}
        </ul>
      </section>;
    })}
  </>;
}
