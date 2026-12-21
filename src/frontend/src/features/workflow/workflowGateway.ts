export type DocumentType = {
  code: string;
  name: string;
  isEnabled: boolean;
  isSupported: boolean;
  version: number;
};
export type WorkflowRole = { id: string; code: string; name: string };
export type Assignee = { id: string; name: string };
export type DefinitionStep = {
  id?: string;
  order: number;
  name: string;
  roleId: string;
  assigneeId: string;
};
export type Definition = {
  id: string;
  documentType: string;
  name: string;
  revision: number;
  rowVersion: number;
  status: string;
  steps: DefinitionStep[];
};
export type DefinitionInput = {
  documentType: string;
  name: string;
  steps: DefinitionStep[];
  version?: number;
};
export type ApprovalAction = 'Approve' | 'Reject' | 'RequestRevision';
export type ApprovalStep = {
  id: string;
  order: number;
  name: string;
  roleId: string;
  roleName: string;
  assigneeId: string;
  assigneeName: string;
  status: string;
  decision: {
    actorId: string;
    actorName: string;
    action: string;
    reason: string | null;
    occurredAtUtc: string;
  } | null;
  assignments: {
    previousAssigneeId: string | null;
    assigneeId: string;
    assigneeName: string;
    actorId: string;
    actorName: string;
    reason: string | null;
    occurredAtUtc: string;
  }[];
};
export type Approval = {
  id: string;
  documentType: string;
  documentId: string;
  documentCode: string;
  ownerAccountId: string;
  submittedBy: string;
  submittedByName: string;
  round: number;
  definitionId: string;
  definitionRevision: number;
  definitionName: string;
  documentVersion: number;
  status: string;
  version: number;
  submittedAtUtc: string;
  completedAtUtc: string | null;
  documentSnapshot: {
    code: string;
    customer: { name: string };
    startDate: string;
    endDate: string;
    value: number;
    currencyCode: string;
    paymentTerms: string;
    serviceTerms: string;
    paymentPeriods: number;
    attachments: { id: string; fileName: string }[];
  };
  steps: ApprovalStep[];
};
export type ApprovalPage = {
  items: Approval[];
  page: number;
  pageSize: number;
  totalCount: number;
};
export type DecisionInput = {
  stepId: string;
  action: ApprovalAction;
  reason?: string;
  documentVersion: number;
  instanceVersion: number;
};

const messages: Record<string, string> = {
  CONCURRENT_UPDATE: 'Dữ liệu vừa thay đổi. Hãy tải lại tiến độ và thực hiện lại.',
  WORKFLOW_NOT_CONFIGURED: 'Admin cần xuất bản quy trình cho hợp đồng trước khi trình duyệt.',
  ASSIGNEE_UNAVAILABLE:
    'Người xử lý đang bị khóa, cần đổi mật khẩu hoặc thiếu vai trò/quyền. Admin cần kiểm tra phân công.',
  DOCUMENT_TYPE_UNSUPPORTED: 'Loại hồ sơ này đang chờ tích hợp nghiệp vụ.',
  DOCUMENT_TYPE_DISABLED: 'Loại hồ sơ đang tạm dừng trình duyệt mới.',
  DOCUMENT_TYPE_EXISTS: 'Mã loại hồ sơ đã tồn tại.',
  WORKFLOW_IMMUTABLE: 'Phiên bản đã xuất bản được lưu cố định. Hãy tạo phiên bản mới.',
  WORKFLOW_NOT_RUNNING: 'Lượt duyệt đã kết thúc. Hãy tải lại tiến độ.',
  STEP_ALREADY_COMPLETED: 'Chỉ được xử lý bước hiện tại, mỗi bước một lần.',
  CUSTOMER_SUSPENDED:
    'Khách hàng đang tạm ngưng. Hồ sơ sẽ tiếp tục được xử lý sau khi khách hàng hoạt động lại.',
  CONTRACT_NOT_EDITABLE: 'Chỉ trình duyệt hồ sơ Draft hoặc hồ sơ đang được yêu cầu chỉnh sửa.',
  FORBIDDEN: 'Bạn chưa đủ quyền hoặc hồ sơ đang được giao cho người khác.',
  IDEMPOTENCY_KEY_REUSED: 'Yêu cầu đã được dùng cho một thao tác khác. Hãy tải lại tiến độ.',
  INVALID_INPUT: 'Kiểm tra thông tin bắt buộc, tên bước, thứ tự bước và lý do quyết định.',
};

export class WorkflowApiError extends Error {
  constructor(
    message: string,
    public readonly code: string,
    public readonly status: number,
    public readonly fields?: Record<string, string>
  ) {
    super(message);
  }
}

const base = import.meta.env.VITE_API_BASE_URL ?? '';

async function request<T>(path: string, method = 'GET', body?: object, key?: string): Promise<T> {
  let response: Response;
  try {
    const headers = new Headers();
    if (body) headers.set('Content-Type', 'application/json');
    if (key) headers.set('Idempotency-Key', key);
    response = await fetch(`${base}${path}`, {
      method,
      credentials: 'include',
      headers,
      body: body ? JSON.stringify(body) : undefined,
    });
  } catch {
    throw new WorkflowApiError(
      'Không thể kết nối máy chủ. Có thể thử lại cùng thao tác.',
      'NETWORK_ERROR',
      0
    );
  }
  if (!response.ok) {
    if (response.status === 401 || response.status === 423)
      window.dispatchEvent(new Event('auth:expired'));
    const payload = (await response.json().catch(() => ({}))) as {
      code?: string;
      fields?: Record<string, string>;
    };
    const code = payload.code ?? 'SERVER_ERROR';
    const fallback =
      response.status === 404
        ? 'Không tìm thấy hồ sơ trong phạm vi truy cập của bạn.'
        : 'Không thể xử lý yêu cầu. Hãy thử lại.';
    throw new WorkflowApiError(messages[code] ?? fallback, code, response.status, payload.fields);
  }
  return (await response.json()) as T;
}

export const workflowGateway = {
  types: () => request<DocumentType[]>('/api/workflow/document-types'),
  saveType: (
    input: { code: string; name: string; isEnabled: boolean; version?: number },
    existing = false
  ) =>
    request<DocumentType>(
      `/api/workflow/document-types${existing ? `/${encodeURIComponent(input.code)}` : ''}`,
      existing ? 'PUT' : 'POST',
      input
    ),
  roles: () => request<WorkflowRole[]>('/api/workflow/roles'),
  assignees: (documentType: string, roleId: string) =>
    request<Assignee[]>(
      `/api/workflow/assignee-options?${new URLSearchParams({ documentType, roleId })}`
    ),
  definitions: (documentType: string) =>
    request<Definition[]>(`/api/workflow/definitions?${new URLSearchParams({ documentType })}`),
  saveDefinition: (input: DefinitionInput, id?: string) =>
    request<Definition>(
      `/api/workflow/definitions${id ? `/${id}` : ''}`,
      id ? 'PUT' : 'POST',
      input
    ),
  publish: (id: string, version: number) =>
    request<Definition>(`/api/workflow/definitions/${id}/publish`, 'POST', { version }),
  history: (id: string) => request<Approval[]>(`/api/contracts/${id}/approval-history`),
  submit: (id: string, documentVersion: number, key: string) =>
    request<Approval>(`/api/contracts/${id}/submit`, 'POST', { documentVersion }, key),
  inbox: (page = 1) => request<ApprovalPage>(`/api/approvals/inbox?page=${page}&pageSize=20`),
  decide: (id: string, input: DecisionInput, key: string) =>
    request<Approval>(`/api/approvals/${id}/decisions`, 'POST', input, key),
  reassign: (
    id: string,
    input: { stepId: string; assigneeId: string; reason: string; instanceVersion: number },
    key: string
  ) => request<Approval>(`/api/approvals/${id}/assignments`, 'POST', input, key),
  historicalFileUrl: (documentId: string, instanceId: string, fileId: string) =>
    `${base}/api/contracts/${documentId}/approval-history/${instanceId}/attachments/${fileId}`,
};

export type WorkflowGateway = typeof workflowGateway;
