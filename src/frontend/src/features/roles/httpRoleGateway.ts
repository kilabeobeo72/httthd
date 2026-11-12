import type {
  CreateRoleData,
  PermissionItem,
  RoleGateway,
  RoleItem,
  UpdateRoleData,
} from './roleGateway';
import { RoleApiError } from './roleGateway';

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
    throw new RoleApiError('Không thể kết nối máy chủ. Vui lòng kiểm tra kết nối mạng và thử lại.', 0);
  }
}

const roleFieldErrorMessages: Record<string, Record<string, string>> = {
  code: {
    REQUIRED: 'Mã vai trò không được để trống.',
    INVALID_FORMAT: 'Mã vai trò chỉ gồm chữ in hoa, số và gạch dưới (_), độ dài 2-50 ký tự.',
    DUPLICATE: 'Mã vai trò này đã tồn tại trong hệ thống.',
  },
  name: {
    REQUIRED: 'Tên vai trò không được để trống.',
    TOO_LONG: 'Tên vai trò không được vượt quá 100 ký tự.',
  },
  description: {
    TOO_LONG: 'Mô tả vai trò không được vượt quá 500 ký tự.',
  },
  permissions: {
    INVALID_PERMISSION: 'Danh sách quyền chứa quyền không hợp lệ.',
  },
  roles: {
    INVALID_ROLE: 'Danh sách vai trò chứa vai trò không tồn tại.',
  },
};

export function translateRoleFieldError(field: string, code: string): string {
  return roleFieldErrorMessages[field]?.[code] ?? `Lỗi không hợp lệ (${code})`;
}

async function parseRoleError(response: Response): Promise<RoleApiError> {
  if (response.status === 401) {
    window.dispatchEvent(new Event('auth:expired'));
    return new RoleApiError('Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.', 401, 'SESSION_INVALID');
  }
  if (response.status === 423) {
    window.dispatchEvent(new Event('auth:expired'));
    return new RoleApiError('Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị hệ thống.', 423, 'ACCOUNT_LOCKED');
  }
  if (response.status === 403) {
    const payload = (await response.json().catch(() => null)) as { code?: string } | null;
    if (payload?.code === 'SESSION_RESTRICTED') {
      return new RoleApiError('Phiên làm việc đang bị hạn chế (yêu cầu đổi mật khẩu trước).', 403, payload.code);
    }
    if (payload?.code === 'TARGET_NOT_ALLOWED') {
      return new RoleApiError('Không được phép thao tác trên vai trò Quản trị hệ thống (ADMIN) hoặc chính bạn.', 403, payload.code);
    }
    return new RoleApiError('Bạn không có quyền thực hiện chức năng này.', 403, payload?.code ?? 'FORBIDDEN');
  }
  if (response.status === 404) {
    return new RoleApiError('Không tìm thấy vai trò hoặc tài khoản yêu cầu.', 404, 'NOT_FOUND');
  }
  if (response.status === 409) {
    const payload = (await response.json().catch(() => null)) as { code?: string; fields?: Record<string, string> } | null;
    if (payload?.code === 'DUPLICATE_FIELD') {
      return new RoleApiError('Mã vai trò đã tồn tại trong hệ thống.', 409, payload.code, payload.fields);
    }
    return new RoleApiError('Xung đột dữ liệu vai trò. Vui lòng thử lại.', 409, payload?.code ?? 'CONFLICT', payload?.fields);
  }
  if (response.status === 400) {
    const payload = (await response.json().catch(() => null)) as { code?: string; fields?: Record<string, string> } | null;
    return new RoleApiError('Dữ liệu nhập vào chưa hợp lệ. Vui lòng kiểm tra lại.', 400, payload?.code ?? 'INVALID_INPUT', payload?.fields);
  }
  return new RoleApiError(`Lỗi máy chủ (${response.status}). Vui lòng thử lại sau.`, response.status, 'SERVER_ERROR');
}

export const httpRoleGateway: RoleGateway = {
  async listRoles(): Promise<RoleItem[]> {
    const res = await request('/api/roles');
    if (!res.ok) throw await parseRoleError(res);
    return (await res.json()) as RoleItem[];
  },

  async getRole(id: string): Promise<RoleItem> {
    const res = await request(`/api/roles/${id}`);
    if (!res.ok) throw await parseRoleError(res);
    return (await res.json()) as RoleItem;
  },

  async listPermissions(): Promise<PermissionItem[]> {
    const res = await request('/api/permissions');
    if (!res.ok) throw await parseRoleError(res);
    return (await res.json()) as PermissionItem[];
  },

  async createRole(data: CreateRoleData): Promise<RoleItem> {
    const res = await request('/api/roles', 'POST', data);
    if (!res.ok) throw await parseRoleError(res);
    return (await res.json()) as RoleItem;
  },

  async updateRole(id: string, data: UpdateRoleData): Promise<RoleItem> {
    const res = await request(`/api/roles/${id}`, 'PUT', data);
    if (!res.ok) throw await parseRoleError(res);
    return (await res.json()) as RoleItem;
  },

  async assignPermissions(id: string, permissions: string[]): Promise<void> {
    const res = await request(`/api/roles/${id}/permissions`, 'PUT', { permissions });
    if (!res.ok) throw await parseRoleError(res);
  },

  async assignUserRoles(userId: string, roles: string[]): Promise<void> {
    const res = await request(`/api/users/${userId}/roles`, 'PUT', { roles });
    if (!res.ok) throw await parseRoleError(res);
  },
};
