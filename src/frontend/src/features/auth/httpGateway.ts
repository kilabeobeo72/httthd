import type { AuthGateway, Session } from './authGateway';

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
    throw new Error('Không thể kết nối máy chủ. Vui lòng thử lại.');
  }
}

function failure(response: Response, context: 'login' | 'protected'): Error {
  if (response.status === 401) {
    if (context === 'login') return new Error('Tên đăng nhập/email hoặc mật khẩu không chính xác.');
    window.dispatchEvent(new Event('auth:expired'));
    return new Error('Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.');
  }
  if (response.status === 423) {
    if (context === 'protected') window.dispatchEvent(new Event('auth:expired'));
    return new Error('Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị hệ thống.');
  }
  return new Error('Không thể xử lý yêu cầu. Vui lòng thử lại hoặc liên hệ IT Helpdesk.');
}

async function changePasswordFailure(response: Response): Promise<Error> {
  if (response.status === 400) {
    const payload: unknown = await response.json().catch(() => null);
    const code = payload && typeof payload === 'object' && 'code' in payload ? payload.code : null;
    if (code === 'INVALID_CURRENT_PASSWORD') return new Error('Mật khẩu hiện tại không chính xác.');
    if (code === 'WEAK_PASSWORD') return new Error('Mật khẩu mới chưa đạt yêu cầu.');
    if (code === 'PASSWORD_UNCHANGED') return new Error('Mật khẩu mới không được trùng mật khẩu hiện tại.');
  }
  return failure(response, 'protected');
}

async function readSession(response: Response, context: 'login' | 'protected'): Promise<Session> {
  if (!response.ok) throw failure(response, context);
  const value: unknown = await response.json();
  if (!value || typeof value !== 'object' || !('kind' in value) || !('displayName' in value) ||
      !('permissions' in value) ||
      (value.kind !== 'normal' && value.kind !== 'restricted') || typeof value.displayName !== 'string' ||
      !Array.isArray(value.permissions) || !value.permissions.every((code) => typeof code === 'string')) {
    throw new Error('Phản hồi phiên làm việc không hợp lệ.');
  }
  return value as Session;
}

export const httpGateway: AuthGateway = {
  async currentSession() {
    const response = await request('/api/auth/session');
    if (response.status === 401) return null;
    return readSession(response, 'protected');
  },
  async login(identifier, password, rememberSession) {
    return readSession(await request('/api/auth/login', 'POST', { identifier, password, rememberSession }), 'login');
  },
  async changePassword(currentPassword, newPassword) {
    const response = await request('/api/auth/change-password', 'POST', { currentPassword, newPassword });
    if (!response.ok) throw await changePasswordFailure(response);
  },
  async logout() {
    const response = await request('/api/auth/logout', 'POST');
    if (!response.ok) throw failure(response, 'protected');
  },
};
