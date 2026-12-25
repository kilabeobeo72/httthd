import { ActionDialog, ConfirmAction } from '../../shared/ui/ActionDialog';
import { errorText } from '../userError';
// Gói A, mục 4 và 6–8: hành động sửa sau từ chối, phụ lục gia hạn và yêu cầu hủy.
import { VolumeAssignments } from '../pricing/VolumeAssignments';
import { useEffect, useState } from 'react';
import { useWorkflowCommand } from '../workflow/useWorkflowCommand';
import { ContractChangeForm } from './ContractChangeForm';
import {
  contractChangeGateway, contractChangeTitle, type ContractChangeInput, type ContractChangeItem, type ContractChangeType,
} from './contractChangeGateway';
import type { ContractItem, ContractVersionLink } from './contractGateway';
import { contractStatusLabel } from './contractStatusLabel';

export function ContractLifecycleActions({ contract, accountId, permissions, onOpenContract, onSelect }: {
  contract: ContractItem;
  accountId?: string;
  permissions: readonly string[];
  onOpenContract?: (link: ContractVersionLink) => void;
  onSelect: (change: ContractChangeItem) => void;
}) {
  const [items, setItems] = useState<ContractChangeItem[]>([]);
  const [loadError, setLoadError] = useState('');
  const [creating, setCreating] = useState<ContractChangeType | null>(null);
  const command = useWorkflowCommand();
  const ownership = accountId === contract.ownerAccountId && !contract.onHold;
  const showChanges = ['Approved', 'Active', 'Expired', 'Cancelled'].includes(contract.status);
  const canAdd = ownership && permissions.includes('ANNEX_CREATE') &&
    ['Approved', 'Active'].includes(contract.status);
  const canCancel = ownership && contract.status === 'Active' && permissions.includes('CONTRACT_CANCEL');
  const canRevise = ownership && contract.status === 'Rejected' && !contract.revisedBy &&
    permissions.includes('CONTRACT_CREATE');

  useEffect(() => {
    if (!showChanges) return;
    let active = true;
    setLoadError('');
    contractChangeGateway.list(contract.id)
      .then((rows) => { if (active) setItems(rows); })
      .catch((error: Error) => { if (active) setLoadError(errorText(error)); });
    return () => { active = false; };
  }, [contract.id, showChanges, contract.version]);

  async function create(type: ContractChangeType, input: ContractChangeInput) {
    const row = await command.execute(JSON.stringify({ type, input }), (key) =>
      contractChangeGateway.create(contract.id, type, input, key));
    if (row) {
      setCreating(null);
      onSelect(row);
    }
  }

  async function revise() {
    const row = await command.execute(`revision:${contract.id}`, () => contractChangeGateway.revise(contract.id));
    if (row) onOpenContract?.(row);
  }

  if (!showChanges && !canRevise && !contract.revisedFrom && !contract.revisedBy) return null;

  return <section className="wf-panel" aria-label="Xử lý hợp đồng">
    {ownership && contract.status === 'Active' && permissions.includes('CONTRACT_UPDATE') &&
      <VolumeAssignments key={contract.id} contractId={contract.id} contractCode={contract.code} />}
    {contract.revisedFrom && <p>Bản bị từ chối: {onOpenContract ?
      <button className="wf-button" onClick={() => onOpenContract(contract.revisedFrom!)}>{contract.revisedFrom.code}</button> :
      contract.revisedFrom.code}</p>}
    {contract.revisedBy && <p>Bản sửa: {onOpenContract ?
      <button className="wf-button" onClick={() => onOpenContract(contract.revisedBy!)}>{contract.revisedBy.code}</button> :
      contract.revisedBy.code}</p>}
    {canRevise && onOpenContract && <ConfirmAction label="Tạo bản sửa" subject={contract.code}
      className="wf-button" disabled={command.busy} onConfirm={revise} />}
    {(canAdd || canCancel) && <details className="ctr-documents">
      <summary>Thay đổi hợp đồng</summary>
      <div className="contract-change-actions">
        {canAdd && !creating && <button type="button" className="wf-button"
          onClick={() => setCreating('ContractAddendum')}>Lập phụ lục</button>}
        {canCancel && !creating && <button type="button" className="wf-button"
          onClick={() => setCreating('ContractCancellation')}>Đề nghị hủy hợp đồng</button>}
      </div>
      {creating && <ActionDialog title={contractChangeTitle(creating)} busy={command.busy}
        onClose={() => { setCreating(null); command.setError(''); }}>
        {command.error && <p role="alert" className="wf-error">{command.error}</p>}
        <ContractChangeForm type={creating} busy={command.busy} onSave={(input) => void create(creating, input)}
          onCancel={() => { setCreating(null); command.setError(''); }} />
      </ActionDialog>}
    </details>}
    {!creating && (command.error || loadError) && <p role="alert" className="wf-error">{command.error || loadError}</p>}
    {items.length > 0 && <ul className="contract-change-list">
      {items.map((row) => <li key={row.id}>
        <button type="button" className="wf-button" onClick={() => onSelect(row)}>
          {contractChangeTitle(row.documentType)} · {row.code}
        </button>{' '}
        <div>{contractStatusLabel(row.status)}{row.effectiveDate && ` · áp dụng ${row.effectiveDate.split('-').reverse().join('/')}`}</div>
      </li>)}
    </ul>}
  </section>;
}
