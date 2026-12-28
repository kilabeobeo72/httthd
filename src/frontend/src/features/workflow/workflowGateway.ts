import { UserError } from '../userError';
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
export type ContractSnapshot = {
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
export type Approval<TSnapshot = ContractSnapshot> = {
  id: string;
  documentType: string;
  documentId: string;
  documentCode: string;
  ownerAccountId: string;
  submittedBy: string;
  submittedByName: string;
  submittedByRoleName?: string | null;
  round: number;
  definitionId: string;
  definitionRevision: number;
  definitionName: string;
  documentVersion: number;
  status: string;
  version: number;
  submittedAtUtc: string;
  completedAtUtc: string | null;
  documentSnapshot: TSnapshot;
  steps: ApprovalStep[];
};
export type ApprovalPage = {
  items: Approval<unknown>[];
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
  VOLUME_NOT_ASSIGNED: 'Bạn chưa được giao nhập sản lượng cho hợp đồng này.',
  VOLUME_SPLIT_REQUIRED: 'Chưa có sản lượng xác nhận riêng cho từng kỳ thanh toán và từng khoảng giá.',
  VOLUME_OUTSIDE_CONTRACT: 'Kỳ sản lượng nằm ngoài thời hạn hợp đồng.',
  VOLUME_NOT_CONFIRMED: 'Chưa có sản lượng được xác nhận trong kỳ này.',
  VOLUME_ALREADY_BILLED: 'Sản lượng đã được dùng để lập thanh toán.',
  PRICELIST_NOT_FOUND: 'Chưa có bảng giá cơ sở đã duyệt để xác định thuế suất.',
  PRICELIST_UNIT_MISMATCH: 'Đơn vị sản lượng không khớp với bảng giá đã duyệt.',
  PRICELIST_EFFECTIVE_OVERLAP: 'Thời hạn này trùng với bảng giá đã duyệt hoặc đang trình duyệt.',
  PRICELIST_VERSION_INVALID: 'Phiên bản hoặc thời hạn của bảng giá mới không phù hợp với bảng giá trước.',
  BILLING_SOURCE_UNAVAILABLE: 'Chưa có dữ liệu tính phí.',
  BILLING_SOURCE_STALE: 'Nguồn tính phí vừa thay đổi.',
  BILLING_SOURCE_INVALID: 'Nguồn tính phí chưa đủ điều kiện hoặc chưa xác nhận sản lượng.',
  PAYMENT_SOURCE_ALREADY_USED: 'Nguồn tính phí này đã được lập bảng thanh toán.',
  CONTRACT_NOT_ACTIVE: 'Hợp đồng cần có hiệu lực để lập bảng thanh toán.',
  PAYMENT_NOT_RECONCILED: 'Cần xác nhận đối soát trước khi trình duyệt.',
  PAYMENT_REQUIRED_SERVICE_MISSING: 'Cần đủ các dịch vụ bắt buộc và có ít nhất một dòng tính phí.',
  PAYMENT_NOT_EDITABLE: 'Bảng thanh toán đã kết thúc giai đoạn chỉnh sửa trực tiếp.',
  PAYMENT_SUPERSEDED: 'Bảng này đã có bảng thay thế được duyệt.',
  PAYMENT_CHANGE_IN_PROGRESS: 'Đang có hồ sơ điều chỉnh hoặc yêu cầu hủy chờ xử lý.',
  PAYMENT_CHANGE_STALE: 'Hồ sơ điều chỉnh hoặc hủy đã thay đổi.',
  ASSISTANT_UNAVAILABLE:
    'Trợ lý chưa thể trả lời.',
  CONCURRENT_UPDATE: 'Dữ liệu vừa thay đổi.',
  WORKFLOW_NOT_CONFIGURED: 'Loại hồ sơ này chưa có quy trình duyệt đang áp dụng.',
  ASSIGNEE_UNAVAILABLE:
    'Người xử lý đang bị khóa, cần đổi mật khẩu hoặc thiếu vai trò/quyền.',
  DOCUMENT_TYPE_UNSUPPORTED: 'Loại hồ sơ này chưa khả dụng.',
  DOCUMENT_TYPE_DISABLED: 'Loại hồ sơ đang tạm dừng trình duyệt mới.',
  DOCUMENT_TYPE_EXISTS: 'Loại hồ sơ đã tồn tại.',
  WORKFLOW_IMMUTABLE: 'Quy trình đang áp dụng không thể sửa trực tiếp.',
  WORKFLOW_NOT_RUNNING: 'Hồ sơ đã kết thúc phê duyệt.',
  STEP_ALREADY_COMPLETED: 'Chỉ được xử lý bước hiện tại, mỗi bước một lần.',
  CUSTOMER_SUSPENDED:
    'Khách hàng đang tạm ngưng. Hồ sơ sẽ tiếp tục được xử lý sau khi khách hàng hoạt động lại.',
  CONTRACT_NOT_EDITABLE: 'Hợp đồng không còn ở trạng thái bản nháp hoặc yêu cầu chỉnh sửa.',
  CONTRACT_APPROVAL_PERIOD_ENDED: 'Hợp đồng đã qua ngày kết thúc.',
  CONTRACT_CHANGE_NOT_EDITABLE: 'Hồ sơ này đã khóa chỉnh sửa.',
  CONTRACT_CHANGE_PARENT_INELIGIBLE: 'Hợp đồng gốc đã kết thúc hoặc chưa đủ điều kiện xử lý hồ sơ.',
  CONTRACT_CANCELLATION_PENDING: 'Hợp đồng đã có yêu cầu hủy đang xử lý hoặc đã được duyệt.',
  CONTRACT_ADDENDUM_PENDING: 'Chưa thể trình hủy hợp đồng khi phụ lục còn chờ duyệt.',
  CONTRACT_CANCELLATION_DATE_INVALID: 'Ngày hủy nằm ngoài thời hạn hiệu lực của hợp đồng.',
  CONTRACT_ADDENDUM_DATE_INVALID: 'Ngày áp dụng phụ lục hoặc ngày kết thúc mới chưa phù hợp với thời hạn hợp đồng.',
  CONTRACT_ADDENDUM_CONFLICT: 'Thay đổi này trùng với phụ lục đã duyệt.',
  CONTRACT_RENEWAL_REQUIRES_ACTIVE: 'Chỉ gia hạn hợp đồng đang có hiệu lực.',
  CONTRACT_REVISION_REQUIRES_REJECTED: 'Chỉ tạo bản sửa từ hợp đồng đã bị từ chối.',
  FORBIDDEN: 'Bạn chưa đủ quyền hoặc hồ sơ đang được giao cho người khác.',
  IDEMPOTENCY_KEY_REUSED: 'Yêu cầu đã được dùng cho một thao tác khác.',
  INVALID_INPUT: 'Thông tin chưa đầy đủ hoặc không hợp lệ.',
  DOCUMENT_NOT_APPROVED: 'Hồ sơ phải ở trạng thái đã duyệt nội bộ mới được gửi ký điện tử.',
  UNSUPPORTED_DOCUMENT_TYPE: 'Loại hồ sơ này chưa hỗ trợ ký điện tử.',
  UNSUPPORTED_SIGNING_PROVIDER: 'Nhà cung cấp ký điện tử không được hỗ trợ.',
  SIGNING_ALREADY_ACTIVE: 'Hồ sơ đang có một phiên ký đang chờ hoặc đang xử lý.',
  SIGNING_ALREADY_SIGNED: 'Hồ sơ này đã được ký điện tử thành công.',
  SIGNING_RETRY_REQUIRES_FAILED: 'Chỉ được gửi lại đối với phiên ký bị thất bại.',
  SIGNING_CANNOT_CANCEL: 'Chỉ được hủy phiên ký đang chờ gửi hoặc đang ký.',
  SIGNING_NOT_COMPLETED: 'Chỉ được phát hành chính thức khi hồ sơ đã ký điện tử thành công.',
  ISSUANCE_ALREADY_EXISTS: 'Hồ sơ này đã được phát hành và lưu trữ bản chính thức.',
  ESIGN_PROVIDER_UNAVAILABLE: 'Dịch vụ ký điện tử tạm thời gián đoạn, hồ sơ đã duyệt vẫn được bảo toàn.',
  INVALID_SIGNER_NAME: 'Tên người ký không hợp lệ hoặc vượt quá độ dài cho phép.',
  INVALID_SIGNER_EMAIL: 'Email người ký không hợp lệ.',
  SIGNER_INFO_INCOMPLETE: 'Vui lòng nhập đầy đủ tên và email người ký.',
  REASON_REQUIRED: 'Vui lòng nhập lý do trước khi thực hiện thao tác.',
  SIGNING_ALREADY_COMPLETED: 'Phiên ký đã ở trạng thái kết thúc.',
};

export class WorkflowApiError extends UserError {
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

export async function workflowRequest<T>(
  path: string,
  method = 'GET',
  body?: object,
  key?: string
): Promise<T> {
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
      'Không thể kết nối máy chủ.',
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
        : 'Không thể xử lý yêu cầu.';
    throw new WorkflowApiError(messages[code] ?? fallback, code, response.status, payload.fields);
  }
  return (await response.json()) as T;
}

export const workflowGateway = {
  types: () => workflowRequest<DocumentType[]>('/api/workflow/document-types'),
  saveType: (
    input: { code: string; name: string; isEnabled: boolean; version?: number },
    existing = false
  ) =>
    workflowRequest<DocumentType>(
      `/api/workflow/document-types${existing ? `/${encodeURIComponent(input.code)}` : ''}`,
      existing ? 'PUT' : 'POST',
      input
    ),
  roles: () => workflowRequest<WorkflowRole[]>('/api/workflow/roles'),
  assignees: (documentType: string, roleId: string) =>
    workflowRequest<Assignee[]>(
      `/api/workflow/assignee-options?${new URLSearchParams({ documentType, roleId })}`
    ),
  definitions: (documentType: string) =>
    workflowRequest<Definition[]>(
      `/api/workflow/definitions?${new URLSearchParams({ documentType })}`
    ),
  saveDefinition: (input: DefinitionInput, id?: string) =>
    workflowRequest<Definition>(
      `/api/workflow/definitions${id ? `/${id}` : ''}`,
      id ? 'PUT' : 'POST',
      input
    ),
  publish: (id: string, version: number) =>
    workflowRequest<Definition>(`/api/workflow/definitions/${id}/publish`, 'POST', { version }),
  history: (id: string) => workflowRequest<Approval[]>(`/api/contracts/${id}/approval-history`),
  submit: (id: string, documentVersion: number, key: string) =>
    workflowRequest<Approval>(`/api/contracts/${id}/submit`, 'POST', { documentVersion }, key),
  inbox: (page = 1) =>
    workflowRequest<ApprovalPage>(`/api/approvals/inbox?page=${page}&pageSize=20`),
  decide: (id: string, input: DecisionInput, key: string) =>
    workflowRequest<Approval>(`/api/approvals/${id}/decisions`, 'POST', input, key),
  reassign: (
    id: string,
    input: { stepId: string; assigneeId: string; reason: string; instanceVersion: number },
    key: string
  ) => workflowRequest<Approval>(`/api/approvals/${id}/assignments`, 'POST', input, key),
  historicalFileUrl: (documentId: string, instanceId: string, fileId: string) =>
    `${base}/api/contracts/${documentId}/approval-history/${instanceId}/attachments/${fileId}`,
};

export type WorkflowGateway = typeof workflowGateway;
