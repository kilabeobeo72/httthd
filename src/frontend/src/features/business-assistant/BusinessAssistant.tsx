import { useEffect, useRef, useState } from 'react';
import { workflowRequest } from '../workflow/workflowGateway';
import { httpContractGateway } from '../contracts/httpContractGateway';
import { ContractDetailView } from '../contracts/ContractDetailView';
import type { ContractItem } from '../contracts/contractGateway';
import { PaymentDetail, CancellationDetail } from '../payments/PaymentDetail';
import { paymentStatus } from '../payments/paymentGateway';
import './businessAssistant.css';

export type AssistantSource = {
  sourceId: string;
  documentType: string;
  documentId: string;
  code: string;
};
type ContextItem = AssistantSource & { status: string; currentHandler: string | null };
type Context = { items: ContextItem[]; totalCount: number; truncated: boolean };
type Answer = {
  answer: string;
  sources: AssistantSource[];
  totalCount: number;
  truncated: boolean;
  retrievedAtUtc: string;
};
export const assistantGateway = {
  context: (filter: string, search: string) =>
    workflowRequest<Context>(
      `/api/business-assistant/context?${new URLSearchParams({ filter, search })}`
    ),
  ask: (question: string, filter: string, search: string, source?: AssistantSource) =>
    workflowRequest<Answer>('/api/business-assistant/ask', 'POST', {
      question,
      filter,
      search: search || undefined,
      documentType: source?.documentType,
      documentId: source?.documentId,
    }),
};

export function BusinessAssistant({
  accountId,
  permissions,
  gateway = assistantGateway,
}: {
  accountId?: string;
  permissions: readonly string[];
  gateway?: typeof assistantGateway;
}) {
  const [filter, setFilter] = useState('visible');
  const [search, setSearch] = useState('');
  const [query, setQuery] = useState('');
  const [context, setContext] = useState<Context | null>(null);
  const [selected, setSelected] = useState('');
  const [question, setQuestion] = useState('');
  const [exchanges, setExchanges] = useState<{ question: string; response: Answer }[]>([]);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [asking, setAsking] = useState(false);
  const [opened, setOpened] = useState<AssistantSource | null>(null);
  const generation = useRef(0);
  const permissionKey = permissions.join(',');
  useEffect(() => {
    generation.current++;
    setExchanges([]);
    setOpened(null);
    setAsking(false);
    return () => {
      generation.current++;
    };
  }, [permissionKey, accountId]);
  useEffect(() => {
    let active = true;
    setLoading(true);
    setContext(null);
    setSelected('');
    setError('');
    gateway
      .context(filter, query)
      .then((result) => {
        if (active) setContext(result);
      })
      .catch((cause) => {
        if (active) setError(cause.message);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [gateway, filter, query, permissionKey]);
  if (opened)
    return (
      <AssistantDocument
        source={opened}
        accountId={accountId}
        permissions={permissions}
        onBack={() => setOpened(null)}
      />
    );
  return (
    <section className="wf-panel assistant-panel">
      <h2>Tra cứu tiến độ hồ sơ</h2>
      <p>
        Hỏi trạng thái, người đang xử lý hoặc lý do trả sửa, từ chối. Nguồn hồ sơ được gửi đến dịch
        vụ AI đã cấu hình khi bạn gửi câu hỏi.
      </p>
      <form
        className="wf-actions"
        onSubmit={(event) => {
          event.preventDefault();
          setQuery(search);
        }}
      >
        <label>
          Phạm vi
          <select value={filter} onChange={(e) => setFilter(e.target.value)} disabled={asking}>
            <option value="visible">Hồ sơ được xem</option>
            <option value="mine">Tôi phụ trách</option>
            {permissions.includes('APPROVAL_ACTION') && (
              <option value="inbox">Việc tôi đang duyệt</option>
            )}
          </select>
        </label>
        <label>
          Tìm mã hồ sơ
          <input
            value={search}
            maxLength={100}
            onChange={(e) => setSearch(e.target.value)}
            disabled={asking}
          />
        </label>
        <button disabled={loading || asking}>Lọc nguồn</button>
      </form>
      {loading && <p role="status">Đang tải nguồn được phép xem…</p>}
      {context && (
        <>
          <label>
            Hồ sơ cụ thể
            <select
              value={selected}
              onChange={(e) => setSelected(e.target.value)}
              disabled={asking}
            >
              <option value="">Tự tìm theo câu hỏi</option>
              {context.items.map((item) => (
                <option key={item.sourceId} value={item.sourceId}>
                  {item.code} · {paymentStatus[item.status] ?? item.status}
                </option>
              ))}
            </select>
          </label>
          <p className="wf-muted">
            Đã tải {context.items.length} / {context.totalCount} hồ sơ.
            {context.truncated && ' Dữ liệu đang được giới hạn, có thể tìm bằng mã hồ sơ cụ thể.'}
          </p>
        </>
      )}
      <div className="assistant-exchanges" aria-live="polite">
        {exchanges.map((entry, index) => (
          <article key={index}>
            <h3>{entry.question}</h3>
            <p className="assistant-answer">{entry.response.answer}</p>
            {entry.response.retrievedAtUtc && (
              <p className="wf-muted">
                Dữ liệu nạp lúc {new Date(entry.response.retrievedAtUtc).toLocaleString('vi-VN')}
              </p>
            )}
            <div className="wf-actions">
              {entry.response.sources.map((source) => (
                <button key={source.sourceId} onClick={() => setOpened(source)}>
                  Mở {source.code}
                </button>
              ))}
            </div>
          </article>
        ))}
      </div>
      <form
        onSubmit={async (event) => {
          event.preventDefault();
          if (asking || !question.trim()) return;
          const requestGeneration = generation.current;
          const text = question.trim();
          setError('');
          setAsking(true);
          try {
            const response = await gateway.ask(
              text,
              filter,
              query,
              context?.items.find((item) => item.sourceId === selected)
            );
            if (requestGeneration === generation.current) {
              setExchanges((rows) => [...rows, { question: text, response }]);
              setQuestion('');
            }
          } catch (cause) {
            if (requestGeneration === generation.current)
              setError(cause instanceof Error ? cause.message : 'Không lấy được câu trả lời.');
          } finally {
            if (requestGeneration === generation.current) setAsking(false);
          }
        }}
      >
        <label>
          Câu hỏi
          <textarea
            required
            maxLength={2000}
            value={question}
            disabled={asking}
            onChange={(e) => setQuestion(e.target.value)}
            placeholder="Hồ sơ HD-2026-000001 đang ở bước nào?"
          />
        </label>
        <button className="wf-primary" disabled={asking || loading || !question.trim()}>
          {asking ? 'Đang tra cứu…' : 'Gửi câu hỏi'}
        </button>
      </form>
      {error && (
        <p role="alert" className="wf-error">
          {error}
        </p>
      )}
    </section>
  );
}

function AssistantDocument({
  source,
  accountId,
  permissions,
  onBack,
}: {
  source: AssistantSource;
  accountId?: string;
  permissions: readonly string[];
  onBack: () => void;
}) {
  const [contract, setContract] = useState<ContractItem | null>(null);
  const [error, setError] = useState('');
  const readPermissions = permissions.filter((permission) => permission.endsWith('_VIEW'));
  useEffect(() => {
    if (source.documentType !== 'Contract') return;
    let active = true;
    setContract(null);
    setError('');
    httpContractGateway
      .get(source.documentId)
      .then((row) => {
        if (active) setContract(row);
      })
      .catch((cause) => {
        if (active) setError(cause.message);
      });
    return () => {
      active = false;
    };
  }, [source]);
  if (source.documentType === 'PaymentCancellation')
    return (
      <CancellationDetail
        id={source.documentId}
        accountId={accountId}
        permissions={readPermissions}
        onBack={onBack}
      />
    );
  if (source.documentType !== 'Contract')
    return (
      <PaymentDetail
        key={source.documentId}
        id={source.documentId}
        accountId={accountId}
        permissions={readPermissions}
        onBack={onBack}
      />
    );
  return contract ? (
    <ContractDetailView
      contract={contract}
      gateway={httpContractGateway}
      canUpdate={false}
      accountId={accountId}
      permissions={readPermissions}
      onBack={onBack}
      onEdit={() => {}}
      onRefreshContract={async () => setContract(await httpContractGateway.get(source.documentId))}
      onBanner={() => {}}
    />
  ) : (
    <section className="wf-panel">
      <button onClick={onBack}>Quay lại trợ lý</button>
      {error ? <p role="alert">{error}</p> : <p role="status">Đang mở nguồn hồ sơ…</p>}
    </section>
  );
}
