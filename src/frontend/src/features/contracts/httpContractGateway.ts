import type {
  AttachmentItem,
  ContractGateway,
  ContractItem,
  ContractPage,
  CurrencyItem,
} from './contractGateway';
import { ContractApiError } from './contractGateway';

const base = import.meta.env.VITE_API_BASE_URL ?? '';

export const MAX_PDF_BYTES = 10 * 1024 * 1024; // 10 MiB
export const MAX_PDF_FILES = 10;

async function request(path: string, init: RequestInit = {}): Promise<Response> {
  try {
    return await fetch(`${base}${path}`, {
      credentials: 'include',
      ...init,
    });
  } catch {
    throw new ContractApiError('Không thể kết nối máy chủ. Vui lòng kiểm tra kết nối mạng và thử lại.');
  }
}

const fieldErrorMessages: Record<string, Record<string, string>> = {
  customerId: {
    REQUIRED: 'Vui lòng chọn khách hàng.',
    NOT_FOUND: 'Khách hàng không tồn tại hoặc nằm ngoài phạm vi phụ trách của bạn.',
    CUSTOMER_SUSPENDED: 'Khách hàng đang tạm ngưng (Suspended), không thể lập hợp đồng mới.',
    IMMUTABLE: 'Không thể thay đổi khách hàng liên kết sau khi đã lưu hợp đồng nháp.',
  },
  startDate: {
    REQUIRED: 'Vui lòng chọn ngày bắt đầu hiệu lực.',
  },
  endDate: {
    REQUIRED: 'Vui lòng chọn ngày kết thúc hiệu lực.',
    BEFORE_START: 'Ngày kết thúc không được trước ngày bắt đầu.',
  },
  value: {
    REQUIRED: 'Vui lòng nhập giá trị hợp đồng.',
    NOT_INTEGER: 'Giá trị hợp đồng phải là số nguyên, không chứa phần thập phân.',
    MUST_BE_POSITIVE: 'Giá trị hợp đồng phải lớn hơn 0.',
    TOO_LARGE: 'Giá trị hợp đồng vượt quá giới hạn lưu trữ.',
  },
  currencyCode: {
    REQUIRED: 'Vui lòng chọn đồng tiền.',
    UNSUPPORTED: 'Đồng tiền không được hỗ trợ trong danh mục.',
  },
  paymentPeriods: {
    REQUIRED: 'Vui lòng nhập số kỳ thanh toán.',
    NOT_INTEGER: 'Số kỳ thanh toán phải là số nguyên.',
    MUST_BE_POSITIVE: 'Số kỳ thanh toán phải lớn hơn 0.',
    TOO_LARGE: 'Số kỳ thanh toán vượt quá giới hạn cho phép.',
  },
  paymentTerms: {
    REQUIRED: 'Vui lòng nhập điều khoản thanh toán.',
    TOO_LONG: 'Điều khoản thanh toán không được vượt quá 4.000 ký tự.',
  },
  serviceTerms: {
    REQUIRED: 'Vui lòng nhập điều khoản dịch vụ.',
    TOO_LONG: 'Điều khoản dịch vụ không được vượt quá 4.000 ký tự.',
  },
  version: {
    REQUIRED: 'Thiếu thông tin phiên bản hồ sơ. Vui lòng tải lại.',
  },
  file: {
    MISSING: 'Vui lòng chọn tệp PDF để tải lên.',
    EMPTY: 'Tệp PDF không được rỗng (0 byte).',
    TOO_LARGE: 'Tệp vượt quá dung lượng tối đa 10 MB.',
    NOT_PDF: 'Tệp không phải định dạng PDF hợp lệ (yêu cầu PDF thực chuẩn %PDF-).',
  },
  status: {
    INVALID_VALUE: 'Trạng thái lọc không hợp lệ.',
  },
};

export function translateContractFieldError(field: string, code: string): string {
  return fieldErrorMessages[field]?.[code] ?? `Dữ liệu không hợp lệ (${code}).`;
}

function parsePositiveInteger(raw: string | number): { ok: true; value: number } | { ok: false; code: string } {
  const str = String(raw).trim();
  if (!str) return { ok: false, code: 'REQUIRED' };
  if (!/^-?\d+$/.test(str)) {
    if (/^-?\d+[.,]\d+$/.test(str)) return { ok: false, code: 'NOT_INTEGER' };
    return { ok: false, code: 'NOT_INTEGER' };
  }
  const num = Number(str);
  if (!Number.isSafeInteger(num)) return { ok: false, code: 'TOO_LARGE' };
  if (num <= 0) return { ok: false, code: 'MUST_BE_POSITIVE' };
  return { ok: true, value: num };
}

export function validateContractForm(
  input: {
    customerId?: string;
    startDate: string;
    endDate: string;
    value: string | number;
    currencyCode: string;
    paymentTerms: string;
    serviceTerms: string;
    paymentPeriods: string | number;
  },
  requireCustomer: boolean,
): Record<string, string> {
  const errors: Record<string, string> = {};

  if (requireCustomer && !input.customerId?.trim()) {
    errors.customerId = translateContractFieldError('customerId', 'REQUIRED');
  }
  if (!input.startDate.trim()) {
    errors.startDate = translateContractFieldError('startDate', 'REQUIRED');
  }
  if (!input.endDate.trim()) {
    errors.endDate = translateContractFieldError('endDate', 'REQUIRED');
  } else if (input.startDate.trim() && input.startDate.trim() > input.endDate.trim()) {
    errors.endDate = translateContractFieldError('endDate', 'BEFORE_START');
  }

  const valCheck = parsePositiveInteger(input.value);
  if (!valCheck.ok) {
    errors.value = translateContractFieldError('value', valCheck.code);
  }

  if (!input.currencyCode.trim()) {
    errors.currencyCode = translateContractFieldError('currencyCode', 'REQUIRED');
  }

  const periodCheck = parsePositiveInteger(input.paymentPeriods);
  if (!periodCheck.ok) {
    errors.paymentPeriods = translateContractFieldError('paymentPeriods', periodCheck.code);
  } else if (periodCheck.value > 2_147_483_647) {
    errors.paymentPeriods = translateContractFieldError('paymentPeriods', 'TOO_LARGE');
  }

  const payment = input.paymentTerms.trim();
  if (!payment) errors.paymentTerms = translateContractFieldError('paymentTerms', 'REQUIRED');
  else if (payment.length > 4000) {
    errors.paymentTerms = translateContractFieldError('paymentTerms', 'TOO_LONG');
  }

  const service = input.serviceTerms.trim();
  if (!service) errors.serviceTerms = translateContractFieldError('serviceTerms', 'REQUIRED');
  else if (service.length > 4000) {
    errors.serviceTerms = translateContractFieldError('serviceTerms', 'TOO_LONG');
  }

  return errors;
}

export function validatePdfFileClient(file: File | null | undefined): string | null {
  if (!file) return translateContractFieldError('file', 'MISSING');
  if (file.size === 0) return translateContractFieldError('file', 'EMPTY');
  if (file.size > MAX_PDF_BYTES) return translateContractFieldError('file', 'TOO_LARGE');
  const isPdfType = file.type === 'application/pdf';
  const hasPdfExt = file.name.toLowerCase().endsWith('.pdf');
  if (!isPdfType && !hasPdfExt) {
    return translateContractFieldError('file', 'NOT_PDF');
  }
  return null;
}

async function parseError(response: Response): Promise<ContractApiError> {
  if (response.status === 401) {
    window.dispatchEvent(new Event('auth:expired'));
    return new ContractApiError(
      'Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.',
      'SESSION_INVALID',
      undefined,
      401,
    );
  }
  if (response.status === 423) {
    window.dispatchEvent(new Event('auth:expired'));
    return new ContractApiError(
      'Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị hệ thống.',
      'ACCOUNT_LOCKED',
      undefined,
      423,
    );
  }
  if (response.status === 403) {
    const payload = (await response.json().catch(() => null)) as { code?: string } | null;
    if (payload?.code === 'SESSION_RESTRICTED') {
      return new ContractApiError(
        'Phiên làm việc đang bị hạn chế (yêu cầu đổi mật khẩu trước).',
        payload.code,
        undefined,
        403,
      );
    }
    return new ContractApiError(
      'Bạn không có quyền thực hiện thao tác này trên hợp đồng.',
      payload?.code ?? 'FORBIDDEN',
      undefined,
      403,
    );
  }
  if (response.status === 404) {
    const payload = (await response.json().catch(() => null)) as { code?: string } | null;
    if (payload?.code === 'ATTACHMENT_NOT_FOUND') {
      return new ContractApiError(
        'Không tìm thấy tệp PDF đính kèm (có thể đã bị thay thế hoặc gỡ bỏ).',
        'ATTACHMENT_NOT_FOUND',
        undefined,
        404,
      );
    }
    return new ContractApiError(
      'Không tìm thấy hồ sơ hợp đồng hoặc hồ sơ nằm ngoài phạm vi truy cập của bạn.',
      payload?.code ?? 'CONTRACT_NOT_FOUND',
      undefined,
      404,
    );
  }
  if (response.status === 409) {
    const payload = (await response.json().catch(() => null)) as {
      code?: string;
      fields?: Record<string, string>;
    } | null;
    switch (payload?.code) {
      case 'CUSTOMER_SUSPENDED':
        return new ContractApiError(
          'Khách hàng đang ở trạng thái tạm ngưng (Suspended), không thể chỉnh sửa hợp đồng hoặc thay đổi tệp PDF.',
          'CUSTOMER_SUSPENDED',
          undefined,
          409,
        );
      case 'CONTRACT_NOT_EDITABLE':
        return new ContractApiError(
          'Hợp đồng không còn ở trạng thái Draft hoặc Revision Requested nên không thể chỉnh sửa.',
          'CONTRACT_NOT_EDITABLE',
          undefined,
          409,
        );
      case 'CONCURRENT_UPDATE':
        return new ContractApiError(
          'Hồ sơ hợp đồng vừa được cập nhật ở nơi khác. Vui lòng tải lại hồ sơ trước khi lưu.',
          'CONCURRENT_UPDATE',
          undefined,
          409,
        );
      case 'ATTACHMENT_LIMIT':
        return new ContractApiError(
          'Hợp đồng đã đạt tối đa 10 tệp PDF đính kèm. Vui lòng gỡ bớt hoặc sử dụng chức năng Thay PDF.',
          'ATTACHMENT_LIMIT',
          undefined,
          409,
        );
      default:
        return new ContractApiError(
          'Xung đột trạng thái dữ liệu. Vui lòng tải lại trang và thử lại.',
          payload?.code ?? 'CONFLICT',
          payload?.fields,
          409,
        );
    }
  }
  if (response.status === 400) {
    const payload = (await response.json().catch(() => null)) as {
      code?: string;
      fields?: Record<string, string>;
    } | null;
    if (payload?.code === 'INVALID_FILE') {
      const fileErrCode = payload.fields?.file ?? 'NOT_PDF';
      return new ContractApiError(
        translateContractFieldError('file', fileErrCode),
        'INVALID_FILE',
        payload.fields,
        400,
      );
    }
    return new ContractApiError(
      'Dữ liệu hợp đồng chưa hợp lệ. Vui lòng kiểm tra lại các trường thông tin.',
      payload?.code ?? 'INVALID_INPUT',
      payload?.fields,
      400,
    );
  }
  return new ContractApiError(
    `Lỗi máy chủ (${response.status}). Vui lòng thử lại sau.`,
    'SERVER_ERROR',
    undefined,
    response.status,
  );
}

export const httpContractGateway: ContractGateway = {
  async listCurrencies() {
    const response = await request('/api/currencies');
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as CurrencyItem[];
  },

  async list(query = {}) {
    const params = new URLSearchParams();
    if (query.page) params.set('page', String(query.page));
    if (query.pageSize) params.set('pageSize', String(query.pageSize));
    if (query.search?.trim()) params.set('search', query.search.trim());
    if (query.customerId?.trim()) params.set('customerId', query.customerId.trim());
    if (query.status && query.status !== 'all') params.set('status', query.status);

    const qs = params.toString();
    const response = await request(`/api/contracts${qs ? `?${qs}` : ''}`);
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as ContractPage;
  },

  async get(id) {
    const response = await request(`/api/contracts/${id}`);
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as ContractItem;
  },

  async create(data) {
    const response = await request('/api/contracts', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        customerId: data.customerId,
        startDate: data.startDate,
        endDate: data.endDate,
        value: Number(data.value),
        currencyCode: data.currencyCode.trim().toUpperCase(),
        paymentTerms: data.paymentTerms.trim(),
        serviceTerms: data.serviceTerms.trim(),
        paymentPeriods: Number(data.paymentPeriods),
      }),
    });
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as ContractItem;
  },

  async update(id, data) {
    const body: Record<string, unknown> = {
      version: data.version,
      startDate: data.startDate,
      endDate: data.endDate,
      value: Number(data.value),
      currencyCode: data.currencyCode.trim().toUpperCase(),
      paymentTerms: data.paymentTerms.trim(),
      serviceTerms: data.serviceTerms.trim(),
      paymentPeriods: Number(data.paymentPeriods),
    };
    if (data.customerId) body.customerId = data.customerId;

    const response = await request(`/api/contracts/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    });
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as ContractItem;
  },

  async listAttachments(contractId) {
    const response = await request(`/api/contracts/${contractId}/attachments`);
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as AttachmentItem[];
  },

  async uploadAttachment(contractId, file) {
    const formData = new FormData();
    formData.append('file', file);
    const response = await request(`/api/contracts/${contractId}/attachments`, {
      method: 'POST',
      body: formData,
    });
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as AttachmentItem;
  },

  async replaceAttachment(contractId, fileId, file) {
    const formData = new FormData();
    formData.append('file', file);
    const response = await request(`/api/contracts/${contractId}/attachments/${fileId}`, {
      method: 'PUT',
      body: formData,
    });
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as AttachmentItem;
  },

  async deleteAttachment(contractId, fileId) {
    const response = await request(`/api/contracts/${contractId}/attachments/${fileId}`, {
      method: 'DELETE',
    });
    if (!response.ok) throw await parseError(response);
  },

  downloadAttachmentUrl(contractId, fileId) {
    return `${base}/api/contracts/${contractId}/attachments/${fileId}`;
  },
};
