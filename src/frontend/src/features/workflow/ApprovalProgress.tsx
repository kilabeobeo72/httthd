import { ActionDialog, ConfirmAction } from '../../shared/ui/ActionDialog';
import { PaperButton } from '../papers/PaperButton';
import { approvalTask } from './approvalTask';
import { errorText } from '../userError';
import { personName, workflowName } from '../displayText';
import { useEffect, useRef, useState } from 'react';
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

function stepNote(step: ApprovalStep, mine: boolean) {
  switch (step.status) {
    case 'Current': return mine ? 'Đến lượt bạn' : 'Đang xử lý';
    case 'Rejected': return 'Từ chối';
    case 'RevisionRequested': return 'Yêu cầu chỉnh sửa';
    case 'Skipped': return 'Bỏ qua';
    default: return undefined;
  }
}

const dateTime = (value: string) => new Date(value).toLocaleString('vi-VN');

type Props = {
  contract: {
    code?: string;
    id: string;
    ownerAccountId: string;
    status: string;
    version: number;
    onHold?: boolean;
  };
  onEdit?: () => void;
  submitPermission: string;
  accountId?: string;
  permissions: readonly string[];
  onRefresh: () => Promise<void>;
  gateway?: ApprovalGateway;
};

export type ApprovalGateway = Omit<WorkflowGateway, 'history' | 'submit'> & {
  history: (id: string) => Promise<Approval<unknown>[]>;
  submit: (id: string, version: number, key: string) => Promise<Approval<unknown>>;
};

export function ApprovalProgress({
  contract,
  onEdit,
  submitPermission,
  accountId,
  permissions,
  onRefresh,
  gateway = workflowGateway,
}: Props) {
  const [historyOpen, setHistoryOpen] = useState(false);
  const [stepId, setStepId] = useState('');
  const [history, setHistory] = useState<Approval<unknown>[] | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [reason, setReason] = useState('');
  const [opinionOpen, setOpinionOpen] = useState(false);
  const command = useWorkflowCommand();

  useEffect(() => {
    let active = true;
    setLoading(true);
    setOpinionOpen(false);
    setReason('');
    setHistory(null);
    setLoadError('');
    gateway
      .history(contract.id)
      .then((items) => {
        if (active) setHistory(items);
      })
      .catch((cause) => {
        if (active) setLoadError(errorText(cause, 'Không thể tải tiến độ.'));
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
      setStepId('');
      setHistoryOpen(false);
    } catch (cause) {
      setLoadError(errorText(cause, 'Không thể tải tiến độ.'));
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

  async function decide(instance: Approval<unknown>, step: ApprovalStep, action: ApprovalAction) {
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
      setOpinionOpen(false);
      setReason('');
      await refresh();
    }
  }

  const rounds = [...(history ?? [])].sort((a, b) => b.round - a.round);
  const instance = rounds[0];
  const selectedStep = instance?.steps.find(step => step.id === stepId)
    ?? instance?.steps.find(step => step.status === 'Current')
    ?? instance?.steps.filter(step => step.decision).at(-1)
    ?? instance?.steps[0];

  const current = instance?.status === 'Running'
    ? instance.steps.find(step => step.status === 'Current')
    : undefined;
  const myTask = current && accountId && current.assigneeId === accountId &&
    !contract.onHold && permissions.includes('APPROVAL_ACTION') ? current : undefined;

  const canSubmit =
    permissions.includes(submitPermission) &&
    accountId === contract.ownerAccountId &&
    (contract.status === 'Draft' || contract.status === 'RevisionRequested') &&
    !contract.onHold;

  return (
    <section className="wf-panel approval-line" aria-label="Tiến độ phê duyệt">
      {opinionOpen && instance && myTask && selectedStep === myTask && (
        <DecisionDialog instance={instance} step={myTask} busy={command.busy || loading}
          reason={reason} error={command.error} onReason={value => { setReason(value); command.setError(''); }}
          onDismiss={() => { setOpinionOpen(false); command.setError(''); }}
          onDecision={action => void decide(instance, myTask, action)} />
      )}
      {loading && <p role="status">Đang tải tiến độ…</p>}
      {loadError && (
        <p className="wf-error" role="alert">
          {loadError}
        </p>
      )}
      {!opinionOpen && command.error && (
        <p className="wf-error" role="alert">
          {command.error}
        </p>
      )}
      {instance && (
        <article key={instance.id}>
          <div className="approval-steps" role="group" aria-label="Các bước phê duyệt">
            {instance.steps.map((step, index) => (
              <button key={step.id} type="button" disabled={command.busy || loading}
                aria-label={workflowName(step.name)} aria-description={stepNote(step, step === myTask)}
                aria-current={step === current ? 'step' : undefined}
                aria-pressed={step === selectedStep} data-completed={step.status === 'Approved' || undefined}
                onClick={() => setStepId(step.id)}>
                <span aria-hidden="true">{index + 1}.</span> {workflowName(step.name)}
              </button>
            ))}
          </div>
          <ol className="wf-progress">
            {instance.steps.map((step) => {
              if (step !== selectedStep) return null;
              return (
                <li
                  key={step.id}
                  className={step.status === 'Current' ? 'wf-progress__current' : ''}
                >
                  {stepId && !step.decision && step !== myTask && (
                    <p>Người được giao · {personName(step.assigneeName)}</p>
                  )}
                  {step.decision && (stepId || step.status === 'Rejected' || step.status === 'RevisionRequested') && (
                    <p>
                      Người xử lý · {personName(step.decision.actorName)} · {dateTime(step.decision.occurredAtUtc)}
                      {step.decision.reason && ` · ${step.decision.reason}`}
                    </p>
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

        </article>
      )}
        <div className="wf-actions">
          {myTask && selectedStep === myTask && <button type="button" className="wf-primary"
            disabled={loading || command.busy} onClick={() => { command.setError(''); setOpinionOpen(true); }}>
            Cho ý kiến
          </button>}
          {onEdit && <button type="button" onClick={onEdit} disabled={command.busy}>Chỉnh sửa</button>}
          {(loadError || command.error) && <button type="button" onClick={() => void refresh()} disabled={loading || command.busy}>
            Tải lại tiến độ
          </button>}
          {!loading && canSubmit && (
            <ConfirmAction className="wf-primary" disabled={command.busy} onConfirm={submit}
              label="Trình duyệt" subject={contract.code ?? 'Hồ sơ đang xem'} />
          )}
        </div>
      {instance && <div className="approval-record">
        <button type="button" aria-expanded={historyOpen} onClick={() => setHistoryOpen(open => !open)}>
          Lịch sử
        </button>
        {historyOpen && <ApprovalHistory rounds={rounds} />}
      </div>}
    </section>
  );
}

function ApprovalHistory({ rounds }: { rounds: Approval<unknown>[] }) {
  const events = rounds.slice().reverse().flatMap(round => {
    const rows = [{
      time: round.submittedAtUtc, actor: round.submittedByName, role: round.submittedByRoleName ?? '',
      action: round.round === 1 ? 'Trình duyệt' : 'Trình lại', reason: '',
    }];
    for (const step of round.steps) {
      for (const assignment of step.assignments) {
        if (!assignment.previousAssigneeId) continue;
        rows.push({ time: assignment.occurredAtUtc, actor: assignment.actorName, role: '',
          action: 'Chuyển cho ' + personName(assignment.assigneeName) + ' · ' + step.roleName, reason: assignment.reason ?? '' });
      }
      if (step.decision) {
        const decision = step.decision;
        rows.push({ time: decision.occurredAtUtc, actor: decision.actorName, role: step.roleName,
          action: decision.action === 'Approve' ? 'Đã duyệt' : decision.action === 'Reject' ? 'Từ chối' : 'Yêu cầu chỉnh sửa',
          reason: decision.reason ?? '' });
      }
    }
    return rows;
  }).sort((a, b) => Date.parse(a.time) - Date.parse(b.time));

  return <>
    <ol className="approval-history" aria-label="Lịch sử xử lý">
      {events.map((event, index) => (
        <li key={index}>
          <time dateTime={event.time}>{dateTime(event.time)}</time>
          <div><strong>{personName(event.actor)}</strong>{event.role && <span> · {event.role}</span>}</div>
          <div>{event.action}</div>
          {event.reason && <p>{event.reason}</p>}
        </li>
      ))}
    </ol>
    <PaperButton label="Tải phiếu theo dõi" paper={() => ({
      title: 'Phiếu theo dõi phê duyệt', code: rounds[0].documentCode,
      sections: [{ rows: [['Quy trình', workflowName(rounds[0].definitionName)]] }],
      table: { labels: ['Thời điểm', 'Người xử lý', 'Đơn vị, vai trò', 'Kết quả', 'Ý kiến'], widths: [93, 102, 94, 96, 118],
        rows: events.map(e => [dateTime(e.time), personName(e.actor), e.role, e.action, e.reason]) },
      signatures: ['Người lập phiếu', 'Người kiểm tra'],
    })} />
  </>;
}

function DecisionDialog({ instance, step, busy, reason, error, onReason, onDismiss, onDecision }: {
  instance: Approval<unknown>;
  step: ApprovalStep;
  busy: boolean;
  reason: string;
  error: string;
  onReason: (value: string) => void;
  onDismiss: () => void;
  onDecision: (action: ApprovalAction) => void;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const dialog = ref.current!;
    if (dialog.showModal) dialog.showModal();
    else dialog.setAttribute('open', '');
    dialog.querySelector('textarea')?.focus();
    return () => dialog.close?.();
  }, []);

  return <dialog ref={ref} className="wf-opinion" aria-labelledby="decision-title"
    onCancel={event => { event.preventDefault(); if (!busy) onDismiss(); }}>
    <div className="wf-panel__heading">
      <h2 id="decision-title">{approvalTask(instance.documentType)}</h2>
      <button type="button" aria-label="Đóng" disabled={busy} onClick={onDismiss}>×</button>
    </div>
    <p>{instance.documentCode} · {workflowName(step.name)}</p>
    <label>Ý kiến hoặc lý do quyết định
      <textarea value={reason} maxLength={1000} rows={5} disabled={busy}
        onChange={event => onReason(event.target.value)} />
    </label>
    {error && <p className="wf-error" role="alert">{error}</p>}
    <div className="wf-actions">
      <button type="button" className="wf-refuse" disabled={busy} onClick={() => onDecision('Reject')}>Từ chối</button>
      <button type="button" disabled={busy} onClick={() => onDecision('RequestRevision')}>Yêu cầu chỉnh sửa</button>
      <button type="button" className="wf-primary" disabled={busy} onClick={() => onDecision('Approve')}>Duyệt</button>
    </div>
  </dialog>;
}

function ReassignStep({
  instance,
  step,
  gateway,
  onRefresh,
}: {
  instance: Approval<unknown>;
  step: ApprovalStep;
  gateway: ApprovalGateway;
  onRefresh: () => Promise<void>;
}) {
  const [options, setOptions] = useState<Assignee[]>([]);
  const [open, setOpen] = useState(false);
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
          setOptionsError(errorText(cause, 'Không tải được người xử lý.'));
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
    if (result) {
      setOpen(false);
      await onRefresh();
    }
  }
  return (
    <div className="wf-reassign">
      <button type="button" onClick={() => {
        setReason('');
        setAssigneeId('');
        command.setError('');
        setOpen(true);
      }}>Đổi người xử lý</button>
      {open && <ActionDialog title="Đổi người xử lý" busy={command.busy} onClose={() => setOpen(false)}>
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
              {personName(option.name)}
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
      <button type="button" disabled={command.busy} onClick={() => setOpen(false)}>Hủy</button>
      </ActionDialog>}
    </div>
  );
}
