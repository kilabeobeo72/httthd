import { ActionDialog } from '../../shared/ui/ActionDialog';
import { PaperButton } from '../papers/PaperButton';
import { changePaper } from '../papers/businessPapers';
import { errorText } from '../userError';
import { useEffect, useState } from 'react';
import { ApprovalProgress } from '../workflow/ApprovalProgress';
import { useWorkflowCommand } from '../workflow/useWorkflowCommand';
import { DocumentSigningPanel } from '../signing/DocumentSigningPanel';
import { ContractChangeForm } from './ContractChangeForm';
import {
  contractChangeApprovals, contractChangeGateway, contractChangeTitle,
  type ContractChangeInput, type ContractChangeItem, type ContractChangeType,
} from './contractChangeGateway';
import { contractStatusLabel } from './contractStatusLabel';

function ChangeContent({ item }: { item: ContractChangeItem }) {
  return (
    <>
      <dl>
        <dt>Hợp đồng gốc</dt><dd>{item.contractCode}</dd>
        <dt>Ngày dự kiến áp dụng</dt><dd>{item.requestedDate}</dd>
        {item.effectiveDate && <><dt>Ngày áp dụng đã duyệt</dt><dd>{item.effectiveDate}</dd></>}
        {item.endDate && <><dt>Ngày kết thúc mới</dt><dd>{item.endDate}</dd></>}
        {item.paymentTerms && <><dt>Điều khoản thanh toán mới</dt><dd>{item.paymentTerms}</dd></>}
        {item.reason && <><dt>Lý do hủy</dt><dd>{item.reason}</dd></>}
      </dl>
      {item.services.length > 0 && <ul>
        {item.services.map((row) => (
          <li key={`${row.serviceCode}:${row.unit}`}>
            {row.addsService ? 'Bổ sung ' : 'Đổi giá '}
            {row.serviceName ? `${row.serviceName} (${row.serviceCode})` : row.serviceCode} · {row.unit}
            {row.unitPrice !== null && ` · ${row.unitPrice.toLocaleString('vi-VN')} ${item.currencyCode}`}
          </li>
        ))}
      </ul>}
      <details>
        <summary>Điều khoản trên hợp đồng gốc</summary>
        <p>{item.contractStartDate} – {item.contractEndDate}</p>
        <p>{item.contractServiceTerms}</p>
        <p>{item.contractPaymentTerms}</p>
      </details>
    </>
  );
}

export function ContractChangeDetail({ id, type, accountId, permissions, onBack }: {
  id: string;
  type: ContractChangeType;
  accountId?: string;
  permissions: readonly string[];
  onBack: () => void;
}) {
  const [item, setItem] = useState<ContractChangeItem | null>(null);
  const [editing, setEditing] = useState(false);
  const [loadError, setLoadError] = useState('');
  const command = useWorkflowCommand();
  const permission = type === 'ContractAddendum' ? 'ANNEX_CREATE' : 'CONTRACT_CANCEL';

  useEffect(() => {
    let active = true;
    contractChangeGateway.get(type, id)
      .then((row) => { if (active) setItem(row); })
      .catch((error: Error) => { if (active) setLoadError(errorText(error)); });
    return () => { active = false; };
  }, [id, type]);

  async function refresh() {
    setItem(await contractChangeGateway.get(type, id));
  }

  async function save(row: ContractChangeItem, input: ContractChangeInput) {
    const result = await command.execute(`edit:${id}:${row.version}`, () =>
      contractChangeGateway.update(type, id, input, row.version));
    if (result) {
      setItem(result);
      setEditing(false);
    }
  }

  const editable = item && !item.onHold && item.ownerAccountId === accountId && permissions.includes(permission) &&
    (item.status === 'Draft' || item.status === 'RevisionRequested');

  return <section className="wf-panel">
    <div className="wf-panel__heading">
      <h2>{contractChangeTitle(type)}{item && ` · ${item.code}`}</h2>
      {item && <PaperButton paper={() => changePaper(item)} />}
      <button type="button" className="wf-button" onClick={onBack}>Quay lại hồ sơ</button>
    </div>
    {loadError && <p role="alert" className="wf-error">{loadError}</p>}
    {!item && !loadError && <p role="status">Đang tải hồ sơ…</p>}
    {item && <>
      <p>{contractStatusLabel(item.status)}{item.onHold && ' · Khách hàng đang tạm ngưng'}</p>
      {!editing && command.error && <p role="alert" className="wf-error">{command.error}</p>}
      {editing && <ActionDialog title="Chỉnh sửa hồ sơ" busy={command.busy} onClose={() => setEditing(false)}>
        {command.error && <p role="alert" className="wf-error">{command.error}</p>}
        <ContractChangeForm type={type} initial={item} busy={command.busy}
          onSave={(input) => void save(item, input)} onCancel={() => setEditing(false)} />
      </ActionDialog>}
          <ChangeContent item={item} />
          {editable && <button type="button" className="wf-button" onClick={() => setEditing(true)}>Chỉnh sửa hồ sơ</button>}
          <ApprovalProgress contract={item} submitPermission={permission} accountId={accountId} permissions={permissions}
            gateway={contractChangeApprovals[type]} onRefresh={refresh} />
          {type === 'ContractAddendum' && (
            <DocumentSigningPanel
              documentType="ContractAddendum"
              documentId={item.id}
              documentCode={item.code}
              documentStatus={item.status}
              permissions={permissions}
              onChanged={refresh}
            />
          )}

    </>}
  </section>;
}
