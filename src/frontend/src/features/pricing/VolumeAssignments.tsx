import { useState } from 'react';
import { pricingGateway, type Operator } from './pricingGateway';

export function VolumeAssignments({ contractId }: { contractId: string }) {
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
      setError(cause instanceof Error ? cause.message : 'Không thể cập nhật phân công.');
    } finally { setBusy(false); }
  }
  return <div>
    <button type="button" className="wf-button" disabled={busy} aria-expanded={!!people}
      onClick={() => people ? setPeople(undefined) : void update()}>
      {people ? 'Đóng phân công' : 'Giao nhập sản lượng'}
    </button>
    {error && <p role="alert">{error}</p>}
    {people?.length === 0 && <p>Chưa có nhân viên Khai thác đủ quyền nhập sản lượng.</p>}
    {people?.map(person => <p key={person.id}>
      {person.fullName} ({person.userName}) · {person.assigned ? 'Đã giao' : 'Chưa giao'}{' '}
      <button type="button" disabled={busy} className="wf-button" onClick={() => void update(person)}>
        {person.assigned ? 'Thu hồi' : 'Giao hợp đồng'}
      </button>
    </p>)}
  </div>;
}
