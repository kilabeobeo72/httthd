import { ActionDialog, ConfirmAction } from '../../shared/ui/ActionDialog';
import { Notification } from '../../shared/ui/Notification';
import { PaperButton } from '../papers/PaperButton';
import { StepBar } from '../../shared/ui/StepBar';
import { errorText } from '../userError';
import { internalCode, personName, workflowName } from '../displayText';
import { useEffect, useState } from 'react';
import {
  workflowGateway,
  type Assignee,
  type Definition,
  type DefinitionStep,
  type DocumentType,
  type WorkflowGateway,
  type WorkflowRole,
} from './workflowGateway';

const blankStep = (): DefinitionStep => ({ order: 1, name: '', roleId: '', assigneeId: '' });

export function WorkflowConfig({ gateway = workflowGateway }: { gateway?: WorkflowGateway }) {
  const [configDialog, setConfigDialog] = useState<'type' | 'definition'>();
  const [position, setPosition] = useState(0);
  const [page, setPage] = useState(0);
  const [types, setTypes] = useState<DocumentType[]>([]);
  const [roles, setRoles] = useState<WorkflowRole[]>([]);
  const [definitions, setDefinitions] = useState<Definition[]>([]);
  const [documentType, setDocumentType] = useState('Contract');
  const [name, setName] = useState('');
  const [steps, setSteps] = useState<DefinitionStep[]>([blankStep()]);
  const [editing, setEditing] = useState<Definition | null>(null);
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [typeCode, setTypeCode] = useState('');
  const [typeName, setTypeName] = useState('');
  const [typeEnabled, setTypeEnabled] = useState(true);
  const [editingType, setEditingType] = useState<DocumentType | null>(null);

  useEffect(() => {
    let active = true;
    setLoading(true);
    Promise.all([gateway.types(), gateway.roles(), gateway.definitions(documentType)])
      .then(([typeRows, roleRows, rows]) => {
        if (active) {
          setTypes(typeRows);
          setRoles(roleRows);
          setDefinitions(rows);
        }
      })
      .catch((cause) => {
        if (active) setError(errorText(cause, 'Không tải được cấu hình.'));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [documentType, gateway]);

  async function action(work: () => Promise<void>) {
    if (busy) return;
    setBusy(true);
    setError('');
    setNotice('');
    try {
      await work();
    } catch (cause) {
      setError(errorText(cause, 'Không thể lưu cấu hình.'));
    } finally {
      setBusy(false);
    }
  }

  function editDefinition(row: Definition, copy: boolean) {
    setConfigDialog('definition');
    setEditing(copy ? null : row);
    setName(row.name);
    setPosition(0);
    setSteps(row.steps.map((step) => ({ ...step })));
    setError('');
    setNotice('');
  }

  async function saveDefinition() {
    const incomplete = steps.findIndex(step => !step.name.trim() || !step.roleId || !step.assigneeId);
    if (incomplete >= 0) {
      setPosition(incomplete);
      setError('Bước ' + (incomplete + 1) + ' thiếu tên, vai trò hoặc người xử lý.');
      return;
    }
    await action(async () => {
      const result = await gateway.saveDefinition(
        {
          documentType,
          name: name.trim(),
          version: editing?.rowVersion,
          steps: steps.map((step, index) => ({
            order: index + 1,
            name: step.name.trim(),
            roleId: step.roleId,
            assigneeId: step.assigneeId,
          })),
        },
        editing?.id
      );
      setEditing(result);
      setConfigDialog(undefined);
      setPage(1);
      setDefinitions(await gateway.definitions(documentType));
      setNotice('Đã lưu bản nháp quy trình.');
    });
  }

  async function publish(row: Definition) {
    await action(async () => {
      await gateway.publish(row.id, row.rowVersion);
      setDefinitions(await gateway.definitions(documentType));
      if (editing?.id === row.id) {
        setEditing(null);
        setName('');
        setSteps([blankStep()]);
      setPosition(0);
      }
      setNotice('Đã áp dụng quy trình cho hồ sơ trình duyệt từ thời điểm này.');
    });
  }

  function closeConfig() {
    setConfigDialog(undefined);
    setError('');
  }

  function newDefinition() {
    setEditing(null);
    setName('');
    setSteps([blankStep()]);
    setPosition(0);
    setError('');
    setConfigDialog('definition');
  }

  function moveStep(index: number, direction: number) {
    const next = [...steps];
    [next[index], next[index + direction]] = [next[index + direction], next[index]];
    setSteps(next);
    setPosition(index + direction);
  }

  return (
    <>
      {loading && <p role="status">Đang tải cấu hình…</p>}
      {!configDialog && error && (
        <p role="alert" className="wf-error">
          {error}
        </p>
      )}
      {notice && <Notification message={notice} onClose={() => setNotice('')} />}
      <StepBar current={page} onChange={setPage} disabled={busy || loading} steps={[
        { title: 'Loại hồ sơ' },
        { title: 'Quy trình' },

      ]} />
      <section className="wf-panel step-page" hidden={page !== 0}>
        <div className="wf-actions">
          <PaperButton paper={() => ({
            title: 'Danh mục loại hồ sơ', sections: [{ rows: [['Ngày lập', '', 'Ngày lập']] }],
            table: { labels: ['Loại hồ sơ', 'Trạng thái'], widths: [300, 203],
              rows: types.map(t => [t.name, !t.isSupported ? 'Chưa khả dụng' : t.isEnabled ? 'Đang dùng' : 'Tạm dừng']) },
            signatures: ['Người lập', 'Người kiểm tra'],
          })} />
          {types.map((type) => (
            <button
              key={type.code}
              type="button"
              disabled={busy}
              onClick={() => {
                setError('');
                setConfigDialog('type');
                setEditingType(type);
                setTypeCode(type.code);
                setTypeName(type.name);
                setTypeEnabled(type.isEnabled);
              }}
            >
              {type.name} · {!type.isSupported ? 'Chưa khả dụng' : type.isEnabled ? 'Đang dùng' : 'Tạm dừng'}
            </button>
          ))}
        </div>
        <button type="button" disabled={busy} onClick={() => {
          setError('');
          setEditingType(null);
          setTypeCode('');
          setTypeName('');
          setTypeEnabled(true);
          setConfigDialog('type');
        }}>Tạo loại hồ sơ</button>
        {configDialog === 'type' && <ActionDialog compact title={editingType ? 'Sửa loại hồ sơ' : 'Tạo loại hồ sơ'}
          busy={busy} onClose={closeConfig}>
          {error && <p role="alert" className="wf-error">{error}</p>}
        <form
          onSubmit={(event) => {
            event.preventDefault();
            void action(async () => {
              await gateway.saveType(
                {
                    code: editingType ? typeCode : internalCode('T'),
                  name: typeName,
                  isEnabled: typeEnabled,
                  version: editingType?.version,
                },
                !!editingType
              );
              setTypes(await gateway.types());
              setConfigDialog(undefined);
              setEditingType(null);
              setTypeCode('');
              setTypeName('');
              setTypeEnabled(true);
              setNotice('Đã lưu loại hồ sơ.');
            });
          }}
        >
          <div className="wf-grid">
            <label>
              Tên loại hồ sơ
              <input
                required
                maxLength={200}
                value={typeName}
                disabled={busy}
                onChange={(event) => setTypeName(event.target.value)}
              />
            </label>
          </div>
          <label className="wf-checkbox">
            <input
              type="checkbox"
              checked={typeEnabled}
              disabled={busy}
              onChange={(event) => setTypeEnabled(event.target.checked)}
            />
            Cho phép trình duyệt mới
          </label>
          <div className="wf-actions">
            <button type="submit" disabled={busy}>
              Lưu loại hồ sơ
            </button>
            <button type="button" disabled={busy} onClick={closeConfig}>Hủy</button>
          </div>
        </form>
        </ActionDialog>}

      </section>
      <section className="wf-panel step-page" hidden={page !== 1}>
        <label>
          Áp dụng cho
          <select
            value={documentType}
            disabled={busy}
            onChange={(event) => {
              setDocumentType(event.target.value);
              setEditing(null);
              setName('');
              setSteps([blankStep()]);
              setPosition(0);
              setError('');
              setNotice('');
            }}
          >
            {types.map((type) => (
              <option key={type.code} value={type.code}>
                {type.name}
              </option>
            ))}
          </select>
        </label>
        <button type="button" disabled={busy || loading || !types.find(type => type.code === documentType)?.isSupported}
          onClick={newDefinition}>Tạo quy trình</button>
        {definitions.map((row) => (
          <div className="wf-definition" key={row.id}>
            <div>
              <strong>{workflowName(row.name)}</strong>
              <p className="wf-muted">
                {row.status === 'Published'
                  ? 'Đang áp dụng'
                  : row.status === 'Draft'
                    ? 'Bản nháp'
                    : 'Đã thay thế'}{' '}
                · {row.steps.length} bước
              </p>
            </div>
            <div className="wf-actions">
              <PaperButton paper={() => ({
                title: 'Quy trình phê duyệt',
                status: row.status === 'Published' ? 'Đang áp dụng' : row.status === 'Draft' ? 'Bản nháp' : 'Đã thay thế',
                sections: [{ rows: [['Loại hồ sơ', types.find(t => t.code === row.documentType)?.name],
                  ['Quy trình', workflowName(row.name)], ['Phiên bản', String(row.revision)], ['Ngày ký', '', 'Ngày ký']] }],
                table: { labels: ['Thứ tự', 'Bước xử lý', 'Vai trò'], widths: [60, 230, 213],
                  rows: row.steps.map(s => [String(s.order), workflowName(s.name), roles.find(r => r.id === s.roleId)?.name || '—']) },
                signatures: ['Người lập', 'Người phê duyệt'],
              })} />
              {row.status === 'Draft' ? (
                <>
                  <button type="button" disabled={busy} onClick={() => editDefinition(row, false)}>
                    Sửa bản nháp
                  </button>
                  <ConfirmAction label="Áp dụng quy trình" subject={row.name} disabled={busy}
                    className="wf-primary" onConfirm={() => publish(row)} />
                </>
              ) : (
                <button type="button" disabled={busy} onClick={() => editDefinition(row, true)}>
                  Sao chép để chỉnh sửa
                </button>
              )}
            </div>
          </div>
        ))}
      </section>
      {configDialog === 'definition' && <ActionDialog title={editing ? 'Sửa quy trình' : 'Tạo quy trình'} onClose={closeConfig} busy={busy}>
        {error && <p role="alert" className="wf-error">{error}</p>}
        <h2>{types.find(type => type.code === documentType)?.name ?? 'Chưa chọn loại hồ sơ'}</h2>
        <form className="wf-panel wf-definition-form"
          onSubmit={(event) => {
            event.preventDefault();
            void saveDefinition();
          }}
        >
          <fieldset
            disabled={
              busy || loading || !types.find((type) => type.code === documentType)?.isSupported
            }
          >
            <label>
              Tên quy trình
              <input
                required
                maxLength={200}
                value={name}
                onChange={(event) => setName(event.target.value)}
              />
            </label>
            {steps.length > 1 && <StepBar label="Thứ tự phê duyệt"
              current={position} onChange={setPosition} steps={steps.map((step, index) => ({
                title: step.name || 'Bước ' + (index + 1),
                note: roles.find(role => role.id === step.roleId)?.name ?? 'Chưa phân công',
              }))} />}
            {steps.map((step, index) => index === position && (
              <div className="wf-step-editor" key={index}>
                <StepEditor
                  step={step}
                  index={index}
                  documentType={documentType}
                  roles={roles}
                  gateway={gateway}
                  onChange={(value) =>
                    setSteps((current) =>
                      current.map((row, position) => (position === index ? value : row))
                    )
                  }
                />
                <div className="wf-actions">
                  <button type="button" disabled={index === 0} onClick={() => moveStep(index, -1)}>
                    Lên
                  </button>
                  <button
                    type="button"
                    disabled={index === steps.length - 1}
                    onClick={() => moveStep(index, 1)}
                  >
                    Xuống
                  </button>
                  <button
                    type="button"
                    disabled={steps.length === 1}
                    onClick={() => {
                      setSteps(current => current.filter((_, i) => i !== index));
                      setPosition(Math.min(index, steps.length - 2));
                      setError('');
                    }}
                  >
                    Xóa bước {index + 1}
                  </button>
                </div>
              </div>
            ))}
            <div className="wf-actions">
              <button
                type="button"
                disabled={steps.length >= 30}
                onClick={() => {
                  setPosition(steps.length);
                  setSteps(current => [...current, blankStep()]);
                }}
              >
                Thêm bước
              </button>
              <button type="submit" className="wf-primary">
                Lưu bản nháp
              </button>
              <button type="button" disabled={busy} onClick={closeConfig}>Hủy</button>
            </div>
          </fieldset>
        </form>
      </ActionDialog>}
    </>
  );
}

function StepEditor({
  step,
  index,
  documentType,
  roles,
  gateway,
  onChange,
}: {
  step: DefinitionStep;
  index: number;
  documentType: string;
  roles: WorkflowRole[];
  gateway: WorkflowGateway;
  onChange: (step: DefinitionStep) => void;
}) {
  const [options, setOptions] = useState<Assignee[]>([]);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    setOptions([]);
    setError('');
    if (step.roleId)
      gateway
        .assignees(documentType, step.roleId)
        .then((rows) => {
          if (active) setOptions(rows);
        })
        .catch((cause) => {
          if (active)
            setError(errorText(cause, 'Không tải được người xử lý.'));
        });
    return () => {
      active = false;
    };
  }, [documentType, step.roleId, gateway]);
  return (
    <>
      <label>
        Tên bước {index + 1}
        <input
          required
          maxLength={200}
          value={step.name}
          onChange={(event) => onChange({ ...step, name: event.target.value })}
        />
      </label>
      <div className="wf-grid">
        <label>
          Vai trò bước {index + 1}
          <select
            required
            value={step.roleId}
            onChange={(event) => onChange({ ...step, roleId: event.target.value, assigneeId: '' })}
          >
            <option value="">Chọn vai trò</option>
            {roles.map((role) => (
              <option key={role.id} value={role.id}>
                {role.name}
              </option>
            ))}
          </select>
        </label>
        <label>
          Người xử lý bước {index + 1}
          <select
            required
            value={step.assigneeId}
            onChange={(event) => onChange({ ...step, assigneeId: event.target.value })}
          >
            <option value="">Chọn tài khoản đủ quyền</option>
            {options.map((option) => (
              <option key={option.id} value={option.id}>
                {personName(option.name)}
              </option>
            ))}
          </select>
        </label>
      </div>
      {error && (
        <p className="wf-error" role="alert">
          {error}
        </p>
      )}
    </>
  );
}
