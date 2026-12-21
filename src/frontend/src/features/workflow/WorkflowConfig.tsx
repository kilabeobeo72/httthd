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
        if (active) setError(cause instanceof Error ? cause.message : 'Không tải được cấu hình.');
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
      setError(cause instanceof Error ? cause.message : 'Không thể lưu cấu hình.');
    } finally {
      setBusy(false);
    }
  }

  function editDefinition(row: Definition, copy: boolean) {
    setEditing(copy ? null : row);
    setName(row.name);
    setSteps(row.steps.map((step) => ({ ...step })));
    setError('');
    setNotice('');
  }

  async function saveDefinition() {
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
      }
      setNotice('Đã xuất bản quy trình cho các lượt trình duyệt mới.');
    });
  }

  function moveStep(index: number, direction: number) {
    const next = [...steps];
    [next[index], next[index + direction]] = [next[index + direction], next[index]];
    setSteps(next);
  }

  return (
    <>
      {loading && <p role="status">Đang tải cấu hình…</p>}
      {error && (
        <p role="alert" className="wf-error">
          {error}
        </p>
      )}
      {notice && (
        <p role="status" className="wf-success">
          {notice}
        </p>
      )}
      <section className="wf-panel">
        <h2>Loại hồ sơ</h2>
        <div className="wf-actions">
          {types.map((type) => (
            <button
              key={type.code}
              type="button"
              disabled={busy}
              onClick={() => {
                setEditingType(type);
                setTypeCode(type.code);
                setTypeName(type.name);
                setTypeEnabled(type.isEnabled);
              }}
            >
              {type.name} · {type.isEnabled ? 'Đang dùng' : 'Tạm dừng'}
              {!type.isSupported && ' · Chờ tích hợp'}
            </button>
          ))}
        </div>
        <form
          onSubmit={(event) => {
            event.preventDefault();
            void action(async () => {
              await gateway.saveType(
                {
                  code: typeCode,
                  name: typeName,
                  isEnabled: typeEnabled,
                  version: editingType?.version,
                },
                !!editingType
              );
              setTypes(await gateway.types());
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
              Mã loại hồ sơ
              <input
                required
                pattern="[A-Za-z][A-Za-z0-9]{0,39}"
                maxLength={40}
                value={typeCode}
                disabled={busy || !!editingType}
                onChange={(event) => setTypeCode(event.target.value)}
              />
            </label>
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
            {editingType && (
              <button
                type="button"
                disabled={busy}
                onClick={() => {
                  setEditingType(null);
                  setTypeCode('');
                  setTypeName('');
                }}
              >
                Tạo loại khác
              </button>
            )}
          </div>
        </form>
      </section>
      <section className="wf-panel">
        <h2>Quy trình phê duyệt</h2>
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
        {definitions.map((row) => (
          <div className="wf-definition" key={row.id}>
            <div>
              <strong>{row.name}</strong>
              <p className="wf-muted">
                Phiên bản {row.revision} ·{' '}
                {row.status === 'Published'
                  ? 'Đang áp dụng'
                  : row.status === 'Draft'
                    ? 'Bản nháp'
                    : 'Đã thay thế'}{' '}
                · {row.steps.length} bước
              </p>
            </div>
            <div className="wf-actions">
              {row.status === 'Draft' ? (
                <>
                  <button type="button" disabled={busy} onClick={() => editDefinition(row, false)}>
                    Sửa bản nháp
                  </button>
                  <button
                    type="button"
                    className="wf-primary"
                    disabled={busy}
                    onClick={() => void publish(row)}
                  >
                    Xuất bản phiên bản {row.revision}
                  </button>
                </>
              ) : (
                <button type="button" disabled={busy} onClick={() => editDefinition(row, true)}>
                  Tạo phiên bản từ bản {row.revision}
                </button>
              )}
            </div>
          </div>
        ))}
      </section>
      <section className="wf-panel">
        <h2>
          {editing ? `Sửa bản nháp phiên bản ${editing.revision}` : 'Tạo phiên bản quy trình'}
        </h2>
        <form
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
            {steps.map((step, index) => (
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
                    onClick={() =>
                      setSteps((current) => current.filter((_, position) => position !== index))
                    }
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
                onClick={() => setSteps((current) => [...current, blankStep()])}
              >
                Thêm bước
              </button>
              <button type="submit" className="wf-primary">
                Lưu bản nháp
              </button>
              {editing && (
                <button
                  type="button"
                  onClick={() => {
                    setEditing(null);
                    setName('');
                    setSteps([blankStep()]);
                  }}
                >
                  Tạo bản nháp khác
                </button>
              )}
            </div>
          </fieldset>
        </form>
      </section>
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
            setError(cause instanceof Error ? cause.message : 'Không tải được người xử lý.');
        });
    return () => {
      active = false;
    };
  }, [documentType, step.roleId, gateway]);
  return (
    <>
      <h3>Bước {index + 1}</h3>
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
                {option.name}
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
