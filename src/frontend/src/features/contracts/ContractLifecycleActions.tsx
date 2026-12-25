// Gói A, mục 4 và 6–8: hành động sửa sau từ chối, phụ lục gia hạn và yêu cầu hủy.
import { VolumeAssignments } from '../pricing/VolumeAssignments';
import { useEffect, useState } from 'react';
import { useWorkflowCommand } from '../workflow/useWorkflowCommand';
import { ContractChangeDetail } from './ContractChangeDetail';
import { ContractChangeForm } from './ContractChangeForm';
import {
  contractChangeGateway, contractChangeTitle, type ContractChangeInput, type ContractChangeItem, type ContractChangeType,
} from './contractChangeGateway';
import type { ContractItem, ContractVersionLink } from './contractGateway';
import { contractStatusLabel } from './contractStatusLabel';

export function ContractLifecycleActions({ contract, accountId, permissions, onOpenContract, onRefresh }: {
  contract: ContractItem;
  accountId?: string;
  permissions: readonly string[];
  onOpenContract?: (link: ContractVersionLink) => void;
  onRefresh: () => Promise<void>;
}) {
  const [items, setItems] = useState<ContractChangeItem[]>([]);
  const [loadError, setLoadError] = useState('');
  const [selected, setSelected] = useState<{ id: string; documentType: ContractChangeType } | null>(null);
  const [creating, setCreating] = useState<ContractChangeType | null>(null);
  const [reload, setReload] = useState(0);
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
      .catch((error: Error) => { if (active) setLoadError(error.message); });
    return () => { active = false; };
  }, [contract.id, reload, showChanges, contract.version]);

  async function create(type: ContractChangeType, input: ContractChangeInput) {
    const row = await command.execute(JSON.stringify({ type, input }), (key) =>
      contractChangeGateway.create(contract.id, type, input, key));
    if (row) {
      setCreating(null);
      setSelected(row);
    }
  }

  async function revise() {
    const row = await command.execute(`revision:${contract.id}`, () => contractChangeGateway.revise(contract.id));
    if (row) onOpenContract?.(row);
  }

  async function closeChange() {
    setSelected(null);
    setReload((value) => value + 1);
    try {
      await onRefresh();
    } catch (error) {
      setLoadError(error instanceof Error ? error.message : 'Không thể tải lại hợp đồng.');
    }
  }

  if (selected) return <ContractChangeDetail key={selected.id} id={selected.id} type={selected.documentType}
    accountId={accountId} permissions={permissions} onBack={() => void closeChange()} />;
  if (!showChanges && !canRevise && !contract.revisedFrom && !contract.revisedBy) return null;

  return <section className="wf-panel" aria-label="Vòng đời hợp đồng">
    <h2>Vòng đời hợp đồng</h2>
    {ownership && contract.status === 'Active' && permissions.includes('CONTRACT_UPDATE') &&
      <VolumeAssignments key={contract.id} contractId={contract.id} />}
    {contract.effectiveFrom && contract.effectiveTo &&
      <p>Thời hạn áp dụng: {contract.effectiveFrom} – {contract.effectiveTo}</p>}
    {contract.revisedFrom && <p>Bản bị từ chối: {onOpenContract ?
      <button className="wf-button" onClick={() => onOpenContract(contract.revisedFrom!)}>{contract.revisedFrom.code}</button> :
      contract.revisedFrom.code}</p>}
    {contract.revisedBy && <p>Bản sửa: {onOpenContract ?
      <button className="wf-button" onClick={() => onOpenContract(contract.revisedBy!)}>{contract.revisedBy.code}</button> :
      contract.revisedBy.code}</p>}
    <div className="contract-change-actions">
      {canRevise && onOpenContract && <button type="button" className="wf-button" disabled={command.busy}
        onClick={() => void revise()}>Tạo bản sửa</button>}
      {canAdd && !creating && <button type="button" className="wf-button"
        onClick={() => setCreating('ContractAddendum')}>Lập phụ lục</button>}
      {canCancel && !creating && <button type="button" className="wf-button"
        onClick={() => setCreating('ContractCancellation')}>Đề nghị hủy hợp đồng</button>}
    </div>
    {(command.error || loadError) && <p role="alert" className="wf-error">{command.error || loadError}</p>}
    {creating && <>
      <h3>{contractChangeTitle(creating)}</h3>
      <ContractChangeForm type={creating} busy={command.busy} onSave={(input) => void create(creating, input)}
        onCancel={() => { setCreating(null); command.setError(''); }} />
    </>}
    {items.length > 0 && <ul className="contract-change-list">
      {items.map((row) => <li key={row.id}>
        <button type="button" className="wf-button" onClick={() => setSelected(row)}>
          {contractChangeTitle(row.documentType)} · {row.code}
        </button>{' '}
        {contractStatusLabel(row.status)}{row.effectiveDate && ` · áp dụng ${row.effectiveDate}`}
      </li>)}
    </ul>}
  </section>;
}
