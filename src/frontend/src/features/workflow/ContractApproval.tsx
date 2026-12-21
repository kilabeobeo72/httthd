import { useEffect, useState } from 'react';
import type { ContractItem } from '../contracts/contractGateway';
import { useWorkflowCommand } from './useWorkflowCommand';
import {
  workflowGateway,
  type Approval,
  type ApprovalAction,
  type ApprovalStep,
  type Assignee,
  type WorkflowGateway,
} from './workflowGateway';
import './workflow.css';

const statusLabels: Record<string, string> = {
  Running: 'Đang duyệt',
  Current: 'Đang xử lý',
  Pending: 'Chờ đến lượt',
  Approved: 'Đã duyệt',
  Rejected: 'Đã từ chối',
  RevisionRequested: 'Yêu cầu chỉnh sửa',
  Skipped: 'Kết thúc theo lượt duyệt',
};
const dateTime = (value: string) => new Date(value).toLocaleString('vi-VN');

type Props = {
  contract: ContractItem;
  accountId?: string;
  permissions: readonly string[];
  onRefresh: () => Promise<void>;
  gateway?: WorkflowGateway;
};

export function ContractApproval({
  contract,
  accountId,
  permissions,
  onRefresh,
  gateway = workflowGateway,
}: Props) {
  const [history, setHistory] = useState<Approval[] | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [reason, setReason] = useState('');
  const command = useWorkflowCommand();

  useEffect(() => {
    let active = true;
    setLoading(true);
    setHistory(null);
    setLoadError('');
    gateway
      .history(contract.id)
      .then((items) => {
        if (active) setHistory(items);
      })
      .catch((cause) => {
        if (active) setLoadError(cause instanceof Error ? cause.message : 'Không thể tải tiến độ.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [contract.id, contract.version, gateway]);

  async function refresh() {
    setLoading(true);
    setLoadError('');
    try {
      const [items] = await Promise.all([gateway.history(contract.id), onRefresh()]);
      setHistory(items);
    } catch (cause) {
      setLoadError(cause instanceof Error ? cause.message : 'Không thể tải tiến độ.');
    } finally {
      setLoading(false);
    }
  }

  async function submit() {
    const result = await command.execute(`submit:${contract.id}:${contract.version}`, (key) =>
      gateway.submit(contract.id, contract.version, key)
    );
    if (result) await refresh();
  }

  async function decide(instance: Approval, step: ApprovalStep, action: ApprovalAction) {
    if (action !== 'Approve' && !reason.trim()) {
      command.setError('Cần nhập lý do từ chối hoặc yêu cầu chỉnh sửa.');
      return;
    }
    const input = {
      stepId: step.id,
      action,
      reason: reason.trim(),
      documentVersion: contract.version,
      instanceVersion: instance.version,
    };
    const result = await command.execute(
      `decision:${instance.id}:${JSON.stringify(input)}`,
      (key) => gateway.decide(instance.id, input, key)
    );
    if (result) {
      setReason('');
      await refresh();
    }
  }

  const canSubmit =
    permissions.includes('CONTRACT_SUBMIT') &&
    accountId === contract.ownerAccountId &&
    (contract.status === 'Draft' || contract.status === 'RevisionRequested') &&
    !contract.onHold;

  return (
    <section className="wf-panel" aria-label="Tiến độ phê duyệt">
      <div className="wf-panel__heading">
        <h2>Tiến độ phê duyệt</h2>
        <div className="wf-actions">
          <button type="button" onClick={() => void refresh()} disabled={loading || command.busy}>
            Tải lại tiến độ
          </button>
          {!loading && canSubmit && (
            <button
              type="button"
              className="wf-primary"
              disabled={command.busy}
              onClick={() => void submit()}
            >
              Trình duyệt
            </button>
          )}
        </div>
      </div>
      {loading && <p role="status">Đang tải tiến độ…</p>}
      {loadError && (
        <p className="wf-error" role="alert">
          {loadError}
        </p>
      )}
      {command.error && (
        <p className="wf-error" role="alert">
          {command.error}
        </p>
      )}
      {history?.length === 0 && <p className="wf-muted">Hồ sơ chưa có lượt duyệt.</p>}
      {history?.map((instance) => (
        <article className="wf-round" key={instance.id}>
          <h3>
            Lượt {instance.round} · {statusLabels[instance.status] ?? instance.status}
          </h3>
          <p className="wf-muted">
            {instance.definitionName} · Phiên bản {instance.definitionRevision} ·{' '}
            {instance.submittedByName} · {dateTime(instance.submittedAtUtc)}
          </p>
          <ol className="wf-progress">
            {instance.steps.map((step) => {
              const canDecide =
                !contract.onHold &&
                step.status === 'Current' &&
                instance.status === 'Running' &&
                step.assigneeId === accountId &&
                permissions.includes('APPROVAL_ACTION');
              return (
                <li
                  key={step.id}
                  className={step.status === 'Current' ? 'wf-progress__current' : ''}
                >
                  <div className="wf-step-heading">
                    <strong>{step.name}</strong>
                    <span>{statusLabels[step.status] ?? step.status}</span>
                  </div>
                  <p>
                    {step.assigneeName} · {step.roleName}
                  </p>
                  {step.decision && (
                    <p>
                      {step.decision.actorName} · {dateTime(step.decision.occurredAtUtc)}
                      {step.decision.reason && ` · ${step.decision.reason}`}
                    </p>
                  )}
                  {step.assignments.length > 1 && (
                    <details>
                      <summary>Lịch sử phân công</summary>
                      <ul>
                        {step.assignments.map((assignment, index) => (
                          <li key={`${assignment.occurredAtUtc}:${index}`}>
                            {assignment.assigneeName} · {assignment.actorName} ·{' '}
                            {dateTime(assignment.occurredAtUtc)}
                            {assignment.reason && ` · ${assignment.reason}`}
                          </li>
                        ))}
                      </ul>
                    </details>
                  )}
                  {canDecide && (
                    <div className="wf-decision">
                      <label>
                        Ý kiến hoặc lý do quyết định
                        <textarea
                          value={reason}
                          maxLength={1000}
                          disabled={command.busy || loading}
                          onChange={(event) => setReason(event.target.value)}
                        />
                      </label>
                      <div className="wf-actions">
                        <button
                          type="button"
                          className="wf-primary"
                          disabled={command.busy || loading}
                          onClick={() => void decide(instance, step, 'Approve')}
                        >
                          Duyệt
                        </button>
                        <button
                          type="button"
                          disabled={command.busy || loading}
                          onClick={() => void decide(instance, step, 'Reject')}
                        >
                          Từ chối
                        </button>
                        <button
                          type="button"
                          disabled={command.busy || loading}
                          onClick={() => void decide(instance, step, 'RequestRevision')}
                        >
                          Yêu cầu chỉnh sửa
                        </button>
                      </div>
                    </div>
                  )}
                  {permissions.includes('WORKFLOW_CONFIG') &&
                    instance.status === 'Running' &&
                    ['Current', 'Pending'].includes(step.status) && (
                      <ReassignStep
                        key={`${step.id}:${instance.version}`}
                        instance={instance}
                        step={step}
                        gateway={gateway}
                        onRefresh={refresh}
                      />
                    )}
                </li>
              );
            })}
          </ol>
          <details className="wf-snapshot">
            <summary>Nội dung đã trình</summary>
            <dl>
              <dt>Khách hàng</dt>
              <dd>{instance.documentSnapshot.customer.name}</dd>
              <dt>Thời hạn</dt>
              <dd>
                {instance.documentSnapshot.startDate} – {instance.documentSnapshot.endDate}
              </dd>
              <dt>Giá trị</dt>
              <dd>
                {instance.documentSnapshot.value.toLocaleString('vi-VN')}{' '}
                {instance.documentSnapshot.currencyCode}
              </dd>
              <dt>Điều khoản thanh toán</dt>
              <dd>{instance.documentSnapshot.paymentTerms}</dd>
              <dt>Nội dung dịch vụ</dt>
              <dd>{instance.documentSnapshot.serviceTerms}</dd>
              <dt>Số kỳ thanh toán</dt>
              <dd>{instance.documentSnapshot.paymentPeriods}</dd>
            </dl>
            <ul>
              {instance.documentSnapshot.attachments.map((file) => (
                <li key={file.id}>
                  <a
                    href={gateway.historicalFileUrl(contract.id, instance.id, file.id)}
                    target="_blank"
                    rel="noreferrer"
                  >
                    {file.fileName}
                  </a>
                </li>
              ))}
            </ul>
          </details>
        </article>
      ))}
    </section>
  );
}

function ReassignStep({
  instance,
  step,
  gateway,
  onRefresh,
}: {
  instance: Approval;
  step: ApprovalStep;
  gateway: WorkflowGateway;
  onRefresh: () => Promise<void>;
}) {
  const [options, setOptions] = useState<Assignee[]>([]);
  const [assigneeId, setAssigneeId] = useState(step.assigneeId);
  const [reason, setReason] = useState('');
  const [optionsError, setOptionsError] = useState('');
  const command = useWorkflowCommand();
  useEffect(() => {
    let active = true;
    gateway
      .assignees(instance.documentType, step.roleId)
      .then((rows) => {
        if (active) setOptions(rows);
      })
      .catch((cause) => {
        if (active)
          setOptionsError(cause instanceof Error ? cause.message : 'Không tải được người xử lý.');
      });
    return () => {
      active = false;
    };
  }, [gateway, instance.documentType, step.roleId]);
  async function save() {
    if (!reason.trim()) {
      command.setError('Cần nhập lý do đổi người xử lý.');
      return;
    }
    const input = {
      stepId: step.id,
      assigneeId,
      reason: reason.trim(),
      instanceVersion: instance.version,
    };
    const result = await command.execute(
      `assignment:${instance.id}:${JSON.stringify(input)}`,
      (key) => gateway.reassign(instance.id, input, key)
    );
    if (result) await onRefresh();
  }
  return (
    <details className="wf-reassign">
      <summary>Đổi người xử lý</summary>
      {optionsError && <p role="alert">{optionsError}</p>}
      <label>
        Người xử lý thay thế
        <select
          value={assigneeId}
          onChange={(event) => setAssigneeId(event.target.value)}
          disabled={command.busy}
        >
          <option value="">Chọn người xử lý</option>
          {options.map((option) => (
            <option key={option.id} value={option.id}>
              {option.name}
            </option>
          ))}
        </select>
      </label>
      <label>
        Lý do thay đổi
        <textarea
          value={reason}
          maxLength={1000}
          onChange={(event) => setReason(event.target.value)}
          disabled={command.busy}
        />
      </label>
      {command.error && (
        <p className="wf-error" role="alert">
          {command.error}
        </p>
      )}
      <button
        type="button"
        onClick={() => void save()}
        disabled={command.busy || !assigneeId || assigneeId === step.assigneeId}
      >
        Lưu người xử lý
      </button>
    </details>
  );
}
