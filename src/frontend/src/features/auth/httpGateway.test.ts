import { afterEach, describe, expect, it, vi } from 'vitest';
import { httpGateway } from './httpGateway';

afterEach(() => vi.unstubAllGlobals());

describe('httpGateway', () => {
  it('sends rememberSession and cookies without persisting the password in browser storage', async () => {
    const fetcher = vi.fn().mockResolvedValue(new Response(JSON.stringify({ kind: 'normal', displayName: 'An', permissions: [] }), { status: 200, headers: { 'Content-Type': 'application/json' } }));
    vi.stubGlobal('fetch', fetcher);
    await httpGateway.login('an', 'Password1', true);
    expect(fetcher).toHaveBeenCalledWith('/api/auth/login', expect.objectContaining({
      method: 'POST', credentials: 'include', body: JSON.stringify({ identifier: 'an', password: 'Password1', rememberSession: true }),
    }));
    expect(localStorage.length).toBe(0);
  });

  it('treats an unauthorized session lookup as signed out', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 401 })));
    expect(await httpGateway.currentSession()).toBeNull();
  });

  it('reads current permissions from the session response', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(JSON.stringify({
      kind: 'normal', displayName: 'An', permissions: ['ROLE_VIEW'],
    }), { status: 200 })));
    expect((await httpGateway.currentSession())?.permissions).toEqual(['ROLE_VIEW']);
  });

  it('reports an expired session instead of bad credentials when change password gets 401', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 401 })));
    const expired = vi.fn();
    window.addEventListener('auth:expired', expired, { once: true });
    await expect(httpGateway.changePassword('Oldpass1', 'Newpass1')).rejects.toThrow('Phiên làm việc đã hết hạn.');
    expect(expired).toHaveBeenCalledOnce();
  });

  it.each([
    ['INVALID_CURRENT_PASSWORD', 'Mật khẩu hiện tại không chính xác.'],
    ['WEAK_PASSWORD', 'Mật khẩu mới chưa đạt yêu cầu.'],
    ['PASSWORD_UNCHANGED', 'Mật khẩu mới không được trùng mật khẩu hiện tại.'],
  ])('maps change-password error %s to its field message', async (code, message) => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(JSON.stringify({ code }), {
      status: 400, headers: { 'Content-Type': 'application/json' },
    })));
    await expect(httpGateway.changePassword('Oldpass1', 'Newpass1')).rejects.toThrow(message);
  });

  it('uses a useful Vietnamese message when the network is unavailable', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')));
    await expect(httpGateway.login('an', 'Password1', false)).rejects.toThrow('Không thể kết nối máy chủ.');
  });
});
