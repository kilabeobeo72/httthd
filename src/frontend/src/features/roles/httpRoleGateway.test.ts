import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { httpRoleGateway, translateRoleFieldError } from './httpRoleGateway';
import { RoleApiError } from './roleGateway';

describe('httpRoleGateway', () => {
  const originalFetch = globalThis.fetch;

  beforeEach(() => {
    vi.restoreAllMocks();
  });

  afterEach(() => {
    globalThis.fetch = originalFetch;
  });

  it('translates field errors correctly into Vietnamese', () => {
    expect(translateRoleFieldError('code', 'REQUIRED')).toBe('Mã vai trò không được để trống.');
    expect(translateRoleFieldError('code', 'DUPLICATE')).toBe('Mã vai trò này đã tồn tại trong hệ thống.');
    expect(translateRoleFieldError('name', 'REQUIRED')).toBe('Tên vai trò không được để trống.');
  });

  it('listRoles returns list of roles', async () => {
    const rolesPayload = [
      { id: '1', code: 'ADMIN', name: 'Quản trị', description: '', isSystem: true, permissions: ['USER_VIEW'], userCount: 1 },
      { id: '2', code: 'SALES', name: 'Kinh doanh', description: '', isSystem: true, permissions: ['CUSTOMER_VIEW'], userCount: 5 },
    ];
    globalThis.fetch = vi.fn().mockResolvedValue(new Response(JSON.stringify(rolesPayload), { status: 200 }));

    const result = await httpRoleGateway.listRoles();
    expect(result).toHaveLength(2);
    expect(result[0].code).toBe('ADMIN');
    expect(globalThis.fetch).toHaveBeenCalledWith('/api/roles', expect.objectContaining({ method: 'GET' }));
  });

  it('listPermissions returns permissions', async () => {
    const permsPayload = [
      { code: 'USER_VIEW', name: 'Xem người dùng', module: 'Quản trị hệ thống (US)', requiresContext: false },
      { code: 'CUSTOMER_VIEW', name: 'Xem khách hàng', module: 'Khách hàng', requiresContext: true },
    ];
    globalThis.fetch = vi.fn().mockResolvedValue(new Response(JSON.stringify(permsPayload), { status: 200 }));

    const result = await httpRoleGateway.listPermissions();
    expect(result).toHaveLength(2);
    expect(result[0].code).toBe('USER_VIEW');
  });

  it('createRole sends POST and returns created role on 201', async () => {
    const newRole = { id: '3', code: 'WAREHOUSE_LEAD', name: 'Kho', description: '', isSystem: false, permissions: [], userCount: 0 };
    globalThis.fetch = vi.fn().mockResolvedValue(new Response(JSON.stringify(newRole), { status: 201 }));

    const result = await httpRoleGateway.createRole({ code: 'WAREHOUSE_LEAD', name: 'Kho' });
    expect(result.code).toBe('WAREHOUSE_LEAD');
    expect(globalThis.fetch).toHaveBeenCalledWith(
      '/api/roles',
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({ code: 'WAREHOUSE_LEAD', name: 'Kho' }),
      }),
    );
  });

  it('createRole throws RoleApiError on 409 DUPLICATE_FIELD', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ code: 'DUPLICATE_FIELD', fields: { code: 'DUPLICATE' } }), { status: 409 }),
    );

    await expect(httpRoleGateway.createRole({ code: 'SALES', name: 'Kinh doanh' })).rejects.toThrow(RoleApiError);
  });

  it('assignPermissions throws RoleApiError on 403 TARGET_NOT_ALLOWED', async () => {
    globalThis.fetch = vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ code: 'TARGET_NOT_ALLOWED' }), { status: 403 }),
    );

    await expect(httpRoleGateway.assignPermissions('admin-id', ['USER_VIEW'])).rejects.toThrow(
      'Không được phép thao tác trên vai trò Quản trị hệ thống (ADMIN) hoặc chính bạn.',
    );
  });

  it('assignUserRoles dispatches auth:expired on 401 SESSION_INVALID', async () => {
    const expiredSpy = vi.fn();
    window.addEventListener('auth:expired', expiredSpy);

    globalThis.fetch = vi.fn().mockResolvedValue(
      new Response(JSON.stringify({ code: 'SESSION_INVALID' }), { status: 401 }),
    );

    await expect(httpRoleGateway.assignUserRoles('user-id', ['SALES'])).rejects.toThrow(RoleApiError);
    expect(expiredSpy).toHaveBeenCalled();
    window.removeEventListener('auth:expired', expiredSpy);
  });
});
