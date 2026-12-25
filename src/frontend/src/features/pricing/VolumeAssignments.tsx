import { ConfirmAction } from '../../shared/ui/ActionDialog';
import { PaperButton } from '../papers/PaperButton';
import { errorText } from '../userError';
import { personName } from '../displayText';
import { useState } from 'react';
import { pricingGateway, type Operator } from './pricingGateway';

export function VolumeAssignments({ contractId, contractCode }: { contractId: string; contractCode?: string }) {
  const [people, setPeople] = useState<Operator[]>();
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  async function update(person?: Operator) {
    setBusy(true);
    setError('');
    try {
      setPeople(await (person ? pricingGateway.assign(contractId, person.id, !person.assigned)
        : pricingGateway.operators(contractId)));
    } catch (cause) {
      setError(errorText(cause, 'Không thể cập nhật phân công.'));
    } finally { setBusy(false); }
  }
  return <div>
    <button type="button" className="wf-button" disabled={busy} aria-expanded={!!people}
      onClick={() => people ? setPeople(undefined) : void update()}>
      {people ? 'Đóng phân công' : 'Phân công nhập sản lượng'}
    </button>
    {error && <p role="alert">{error}</p>}
    {people?.length === 0 && <p>Chưa có nhân viên Khai thác đủ quyền nhập sản lượng.</p>}
    {people && <PaperButton label="Tải phiếu phân công" paper={() => ({
      title: 'Phiếu giao nhập sản lượng', code: contractCode,
      sections: [{ rows: [['Ngày giao', '', 'Ngày giao'], ['Người giao', '', 'Người giao']] }],
      table: { labels: ['Nhân viên Khai thác', 'Phân công'], widths: [300, 203],
        rows: people.filter(p => p.assigned).map(p => [personName(p.fullName), 'Nhập sản lượng']) },
      signatures: ['Người giao', 'Đại diện Khai thác'],
    })} />}
    {people?.map(person => <p key={person.id}>
      {personName(person.fullName)} ({person.userName}) · {person.assigned ? 'Đã giao' : 'Chưa giao'}{' '}
      <ConfirmAction disabled={busy} className="wf-button" onConfirm={() => update(person)}
        subject={[contractCode, personName(person.fullName)].filter(Boolean).join(' · ')} label={person.assigned ? 'Thu hồi' : 'Giao hợp đồng'} />
    </p>)}
  </div>;
}
