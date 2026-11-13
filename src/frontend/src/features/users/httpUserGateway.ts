import type { CreateUserData, UserGateway, UserListItem, UserListQuery, UserPage } from './userGateway';
import { UserApiError } from './userGateway';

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
    throw new UserApiError('Không thể kết nối máy chủ. Vui lòng kiểm tra kết nối mạng và thử lại.');
  }
}

const fieldErrorMessages: Record<string, Record<string, string>> = {
  userName: {
    REQUIRED: 'Tên đăng nhập không được để trống.',
    TOO_LONG: 'Tên đăng nhập không được vượt quá 100 ký tự.',
    INVALID_FORMAT: 'Tên đăng nhập không được chứa khoảng trắng hoặc ký tự @.',
    DUPLICATE: 'Tên đăng nhập này đã được sử dụng.',
  },
  email: {
    REQUIRED: 'Email không được để trống.',
    TOO_LONG: 'Email không được vượt quá 254 ký tự.',
    INVALID_FORMAT: 'Email không đúng định dạng hợp lệ.',
    DUPLICATE: 'Email này đã được sử dụng.',
  },
  fullName: {
    REQUIRED: 'Họ và tên không được để trống.',
    TOO_LONG: 'Họ và tên không được vượt quá 200 ký tự.',
  },
  citizenId: {
    REQUIRED: 'CCCD không được để trống.',
    INVALID_FORMAT: 'CCCD phải gồm đúng 12 chữ số.',
    DUPLICATE: 'Số CCCD này đã được sử dụng.',
  },
  phoneNumber: {
    REQUIRED: 'Số điện thoại không được để trống.',
    INVALID_FORMAT: 'Số điện thoại phải gồm đúng 10 chữ số.',
    DUPLICATE: 'Số điện thoại này đã được sử dụng.',
  },
  password: {
    REQUIRED: 'Mật khẩu khởi tạo không được để trống.',
    WEAK_PASSWORD: 'Mật khẩu phải có ít nhất 8 ký tự, gồm chữ hoa, chữ thường và chữ số.',
  },
  newPassword: {
    REQUIRED: 'Mật khẩu mới không được để trống.',
    WEAK_PASSWORD: 'Mật khẩu phải có ít nhất 8 ký tự, gồm chữ hoa, chữ thường và chữ số.',
  },
  reason: {
    REQUIRED: 'Lý do không được để trống.',
    TOO_LONG: 'Lý do không được vượt quá 500 ký tự.',
  },
};

export function translateFieldError(field: string, code: string): string {
  return fieldErrorMessages[field]?.[code] ?? `Lỗi không hợp lệ (${code})`;
}

async function parseError(response: Response): Promise<UserApiError> {
  if (response.status === 401) {
    window.dispatchEvent(new Event('auth:expired'));
    return new UserApiError('Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.', 'SESSION_INVALID', undefined, 401);
  }
  if (response.status === 423) {
    window.dispatchEvent(new Event('auth:expired'));
    return new UserApiError('Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị hệ thống.', 'ACCOUNT_LOCKED', undefined, 423);
  }
  if (response.status === 403) {
    const payload = (await response.json().catch(() => null)) as { code?: string } | null;
    if (payload?.code === 'SESSION_RESTRICTED') {
      return new UserApiError('Phiên làm việc đang bị hạn chế (yêu cầu đổi mật khẩu trước).', payload.code, undefined, 403);
    }
    if (payload?.code === 'TARGET_NOT_ALLOWED') {
      return new UserApiError('Không được phép thao tác trên tài khoản Quản trị hệ thống hoặc chính mình.', payload.code, undefined, 403);
    }
    return new UserApiError('Bạn không có quyền thực hiện chức năng này.', payload?.code ?? 'FORBIDDEN', undefined, 403);
  }
  if (response.status === 404) {
    return new UserApiError('Không tìm thấy tài khoản người dùng yêu cầu.', 'USER_NOT_FOUND', undefined, 404);
  }
  if (response.status === 409) {
    const payload = (await response.json().catch(() => null)) as { code?: string; fields?: Record<string, string> } | null;
    if (payload?.code === 'ACCOUNT_STATE_CONFLICT') {
      return new UserApiError('Trạng thái tài khoản không phù hợp với thao tác (ví dụ: tài khoản đã bị khóa hoặc đang hoạt động).', payload.code, undefined, 409);
    }
    if (payload?.code === 'DUPLICATE_FIELD') {
      return new UserApiError('Thông tin tài khoản bị trùng lặp với người dùng khác.', payload.code, payload.fields, 409);
    }
    return new UserApiError('Xung đột trạng thái dữ liệu. Vui lòng thử lại.', payload?.code ?? 'CONFLICT', payload?.fields, 409);
  }
  if (response.status === 400) {
    const payload = (await response.json().catch(() => null)) as { code?: string; fields?: Record<string, string> } | null;
    return new UserApiError('Dữ liệu nhập vào chưa hợp lệ. Vui lòng kiểm tra lại các trường thông tin.', payload?.code ?? 'INVALID_INPUT', payload?.fields, 400);
  }
  return new UserApiError(`Lỗi máy chủ (${response.status}). Vui lòng thử lại sau.`, 'SERVER_ERROR', undefined, response.status);
}

export const httpUserGateway: UserGateway = {
  async list(query = {}) {
    const params = new URLSearchParams();
    if (query.page) params.set('page', String(query.page));
    if (query.pageSize) params.set('pageSize', String(query.pageSize));
    if (query.search?.trim()) params.set('search', query.search.trim());
    if (query.status && query.status !== 'all') params.set('status', query.status);
    if (query.role && query.role !== 'all') params.set('role', query.role);

    const qs = params.toString();
    const url = `/api/users${qs ? `?${qs}` : ''}`;
    const response = await request(url);
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as UserPage;
  },

  async create(data) {
    const response = await request('/api/users', 'POST', data);
    if (!response.ok) throw await parseError(response);
    return (await response.json()) as UserListItem;
  },

  async resetPassword(id, newPassword) {
    const response = await request(`/api/users/${id}/reset-password`, 'POST', { newPassword });
    if (!response.ok) throw await parseError(response);
  },

  async lock(id, reason) {
    const response = await request(`/api/users/${id}/lock`, 'POST', { reason });
    if (!response.ok) throw await parseError(response);
  },

  async unlock(id, reason) {
    const response = await request(`/api/users/${id}/unlock`, 'POST', { reason });
    if (!response.ok) throw await parseError(response);
  },
};
