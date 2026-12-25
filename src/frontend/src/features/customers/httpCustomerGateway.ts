import type {
  CustomerAuditItem,
  CustomerGateway,
  CustomerItem,
  CustomerPage,
} from './customerGateway';
import { CustomerApiError } from './customerGateway';

const base = import.meta.env.VITE_API_BASE_URL ?? '';

async function request(path: string, method = 'GET', body?: object): Promise<Response> {
  try {
    return await fetch(`${base}${path}`, {
      method,
      credentials: 'include',
      headers: body ? { 'Content-Type': 'application/json' } : undefined,
      body: body ? JSON.stringify(body) : undefined,
    });
  } catch {
    throw new CustomerApiError('Không thể kết nối máy chủ.');
  }
}

const fieldErrorMessages: Record<string, Record<string, string>> = {
  name: {
    REQUIRED: 'Tên khách hàng không được để trống.',
    TOO_LONG: 'Tên khách hàng không được vượt quá 200 ký tự.',
  },
  taxCode: {
    REQUIRED: 'Mã số thuế không được để trống.',
    TOO_LONG: 'Mã số thuế không được vượt quá 50 ký tự.',
    DUPLICATE: 'Mã số thuế đã tồn tại',
  },
  address: {
    TOO_LONG: 'Địa chỉ không được vượt quá 500 ký tự.',
  },
  representative: {
    TOO_LONG: 'Tên người đại diện không được vượt quá 200 ký tự.',
  },
  contactEmail: {
    TOO_LONG: 'Thư điện tử không được vượt quá 254 ký tự.',
    INVALID_FORMAT: 'Thư điện tử không đúng định dạng hợp lệ.',
  },
  contactPhone: {
    TOO_LONG: 'Số điện thoại không được vượt quá 30 ký tự.',
  },
  reason: {
    REQUIRED: 'Thiếu lý do kích hoạt lại khách hàng.',
    TOO_LONG: 'Lý do không được vượt quá 500 ký tự.',
  },
  version: {
    REQUIRED: 'Dữ liệu hồ sơ đã thay đổi.',
  },
  status: {
    INVALID_VALUE: 'Trạng thái lọc không hợp lệ.',
  },
};

export function translateCustomerFieldError(field: string, code: string): string {
  return fieldErrorMessages[field]?.[code] ?? 'Thông tin không hợp lệ.';
}

export function normalizeTaxCode(raw: string): string {
  return raw.replace(/\s+/g, '');
}

export function validateCustomerForm(input: {
  name: string;
  taxCode: string;
  address: string;
  representative: string;
  contactEmail: string;
  contactPhone: string;
}): Record<string, string> {
  const errors: Record<string, string> = {};
  const name = input.name.trim();
  const taxCode = normalizeTaxCode(input.taxCode);
  const address = input.address.trim();
  const representative = input.representative.trim();
  const email = input.contactEmail.trim();
  const phone = input.contactPhone.trim();

  if (!name) errors.name = translateCustomerFieldError('name', 'REQUIRED');
  else if (name.length > 200) errors.name = translateCustomerFieldError('name', 'TOO_LONG');

  if (!taxCode) errors.taxCode = translateCustomerFieldError('taxCode', 'REQUIRED');
  else if (taxCode.length > 50) errors.taxCode = translateCustomerFieldError('taxCode', 'TOO_LONG');

  if (address.length > 500) errors.address = translateCustomerFieldError('address', 'TOO_LONG');
  if (representative.length > 200) {
    errors.representative = translateCustomerFieldError('representative', 'TOO_LONG');
  }
  if (email) {
    const atIndex = email.indexOf('@');
    const lastAtIndex = email.lastIndexOf('@');
    if (email.length > 254) {
      errors.contactEmail = translateCustomerFieldError('contactEmail', 'TOO_LONG');
    } else if (
      atIndex <= 0 ||
      atIndex !== lastAtIndex ||
      atIndex === email.length - 1 ||
      /\s/.test(email)
    ) {
      errors.contactEmail = translateCustomerFieldError('contactEmail', 'INVALID_FORMAT');
    }
  }
  if (phone.length > 30) errors.contactPhone = translateCustomerFieldError('contactPhone', 'TOO_LONG');

  return errors;
}

async function parseError(response: Response): Promise<CustomerApiError> {
  if (response.status === 401) {
    window.dispatchEvent(new Event('auth:expired'));
    return new CustomerApiError(
      'Phiên làm việc đã hết hạn.',
      'SESSION_INVALID',
      undefined,
      401,
    );
  }
  if (response.status === 423) {
    window.dispatchEvent(new Event('auth:expired'));
    return new CustomerApiError(
      'Tài khoản của bạn đã bị khóa.',
      'ACCOUNT_LOCKED',
      undefined,
      423,
    );
  }
  if (response.status === 403) {
    const payload = (await response.json().catch(() => null)) as { code?: string } | null;
    if (payload?.code === 'SESSION_RESTRICTED') {
      return new CustomerApiError(
        'Phiên làm việc đang bị hạn chế (yêu cầu đổi mật khẩu trước).',
        payload.code,
        undefined,
        403,
      );
    }
    return new CustomerApiError(
      'Bạn không có quyền thực hiện thao tác này trên hồ sơ khách hàng.',
      payload?.code ?? 'FORBIDDEN',
      undefined,
      403,
    );
  }
  if (response.status === 404) {
    return new CustomerApiError(
      'Không tìm thấy hồ sơ khách hàng hoặc hồ sơ nằm ngoài phạm vi truy cập của bạn.',
      'CUSTOMER_NOT_FOUND',
      undefined,
      404,
    );
  }
  if (response.status === 409) {
    const payload = (await response.json().catch(() => null)) as {
      code?: string;
      fields?: Record<string, string>;
    } | null;
    if (payload?.code === 'DUPLICATE_FIELD') {
      return new CustomerApiError(
        'Mã số thuế đã tồn tại trong hệ thống.',
        payload.code,
        payload.fields,
        409,
      );
    }
    if (payload?.code === 'CONCURRENT_UPDATE') {
      return new CustomerApiError(
        'Hồ sơ khách hàng vừa được cập nhật ở nơi khác.',
        payload.code,
        undefined,
        409,
      );
    }
    if (payload?.code === 'STATE_CONFLICT') {
      return new CustomerApiError(
        'Trạng thái hồ sơ vừa được thay đổi.',
        payload.code,
        undefined,
        409,
      );
    }
    return new CustomerApiError(
      'Xung đột trạng thái dữ liệu.',
      payload?.code ?? 'CONFLICT',
      payload?.fields,
      409,
    );
  }
  if (response.status === 400) {
    const payload = (await response.json().catch(() => null)) as {
      code?: string;
      fields?: Record<string, string>;
    } | null;
    return new CustomerApiError(
      'Dữ liệu nhập vào chưa hợp lệ.',
      payload?.code ?? 'INVALID_INPUT',
      payload?.fields,
      400,
    );
  }
  return new CustomerApiError(
    'Máy chủ không xử lý được yêu cầu.',
    'SERVER_ERROR',
    undefined,
    response.status,
  );
}

export const httpCustomerGateway: CustomerGateway = {
  async list(query = {}) {
    const params = new URLSearchParams();
    if (query.page) params.set('page', String(query.page));
    if (query.pageSize) params.set('pageSize', String(query.pageSize));
    if (query.search?.trim()) params.set('search', query.search.trim());
    if (query.status && query.status !== 'all') params.set('status', query.status);

    const qs = params.toString();
    const response = await request(`/api/customers${qs ? `?${qs}` : ''}`);
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as CustomerPage;
  },

  async get(id) {
    const response = await request(`/api/customers/${id}`);
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as CustomerItem;
  },

  async create(data) {
    const response = await request('/api/customers', 'POST', {
      name: data.name.trim(),
      taxCode: data.taxCode,
      address: data.address.trim() || null,
      representative: data.representative.trim() || null,
      contactEmail: data.contactEmail.trim() || null,
      contactPhone: data.contactPhone.trim() || null,
    });
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as CustomerItem;
  },

  async update(id, data) {
    const response = await request(`/api/customers/${id}`, 'PUT', {
      version: data.version,
      name: data.name.trim(),
      taxCode: data.taxCode,
      address: data.address.trim() || null,
      representative: data.representative.trim() || null,
      contactEmail: data.contactEmail.trim() || null,
      contactPhone: data.contactPhone.trim() || null,
    });
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as CustomerItem;
  },

  async suspend(id, reason) {
    const trimmed = reason?.trim();
    const response = await request(`/api/customers/${id}/suspend`, 'POST', trimmed ? { reason: trimmed } : {});
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as CustomerItem;
  },

  async reactivate(id, reason) {
    const response = await request(`/api/customers/${id}/reactivate`, 'POST', { reason: reason.trim() });
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as CustomerItem;
  },

  async listAudit(customerId) {
    const params = new URLSearchParams({
      target: customerId,
      page: '1',
      pageSize: '20',
    });
    const response = await request(`/api/audit?${params.toString()}`);
    if (!response.ok) throw await parseError(response);
    const data = (await response.json()) as { items?: CustomerAuditItem[] };
    return data.items ?? [];
  },
};
