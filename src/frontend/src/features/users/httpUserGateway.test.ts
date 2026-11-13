import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { httpUserGateway, translateFieldError } from './httpUserGateway';
import { UserApiError } from './userGateway';

describe('httpUserGateway', () => {
  const originalFetch = globalThis.fetch;

  beforeEach(() => {
    vi.restoreAllMocks();
  });

  afterEach(() => {
    globalThis.fetch = originalFetch;
  });

  it('translates known field error codes correctly', () => {
    expect(translateFieldError('userName', 'REQUIRED')).toBe('Tên đăng nhập không được để trống.');
    expect(translateFieldError('userName', 'DUPLICATE')).toBe('Tên đăng nhập này đã được sử dụng.');
    expect(translateFieldError('citizenId', 'INVALID_FORMAT')).toBe('CCCD phải gồm đúng 12 chữ số.');
    expect(translateFieldError('other', 'UNKNOWN')).toBe('Lỗi không hợp lệ (UNKNOWN)');
  });

  it('sends query parameters and parses user list response', async () => {
    const fakePage = {
      items: [
        {
          id: 'user-1',
          userName: 'test.user',
          fullName: 'Test User',
          email: 'test@example.test',
          phoneNumber: '0123456789',
          citizenId: '123456789012',
          roles: ['SALES'],
          status: 'Active',
          requiresPasswordChange: false,
          isAdmin: false,
          createdAtUtc: '2026-11-01T00:00:00Z',
        },
      ],
      page: 2,
      pageSize: 10,
      totalCount: 15,
    };

    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => fakePage,
    });
    globalThis.fetch = fetchMock;

    const result = await httpUserGateway.list({
      page: 2,
      pageSize: 10,
      search: 'test',
      status: 'active',
      role: 'SALES',
    });

    expect(result).toEqual(fakePage);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    const [url, options] = fetchMock.mock.calls[0];
    expect(url).toContain('/api/users?page=2&pageSize=10&search=test&status=active&role=SALES');
    expect(options.credentials).toBe('include');
  });

  it('sends POST request to create user and handles 201 response', async () => {
    const newUserData = {
      userName: 'new.user',
      fullName: 'New User',
      email: 'new@example.test',
      citizenId: '012345678901',
      phoneNumber: '0987654321',
      password: 'Password1',
    };

    const createdUser = {
      id: 'new-id',
      ...newUserData,
      roles: [],
      status: 'Active',
      requiresPasswordChange: true,
      isAdmin: false,
      createdAtUtc: '2026-11-12T00:00:00Z',
    };

    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      status: 201,
      json: async () => createdUser,
    });
    globalThis.fetch = fetchMock;

    const result = await httpUserGateway.create(newUserData);
    expect(result).toEqual(createdUser);
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/users',
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify(newUserData),
      }),
    );
  });

  it('parses 400 INVALID_INPUT with field errors', async () => {
    const errorBody = {
      code: 'INVALID_INPUT',
      message: 'INVALID_INPUT',
      fields: {
        userName: 'INVALID_FORMAT',
        password: 'WEAK_PASSWORD',
      },
    };

    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 400,
      json: async () => errorBody,
    });

    await expect(
      httpUserGateway.create({
        userName: 'bad@user',
        fullName: 'Bad',
        email: 'b@b.com',
        citizenId: '123',
        phoneNumber: '123',
        password: '123',
      }),
    ).rejects.toThrowError(UserApiError);
  });

  it('parses 409 DUPLICATE_FIELD with duplicate fields', async () => {
    const errorBody = {
      code: 'DUPLICATE_FIELD',
      message: 'DUPLICATE_FIELD',
      fields: {
        userName: 'DUPLICATE',
        citizenId: 'DUPLICATE',
      },
    };

    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 409,
      json: async () => errorBody,
    });

    try {
      await httpUserGateway.create({
        userName: 'dup',
        fullName: 'Dup',
        email: 'dup@b.com',
        citizenId: '123456789012',
        phoneNumber: '0901234567',
        password: 'Password1',
      });
      expect.fail('Should throw');
    } catch (err) {
      expect(err).toBeInstanceOf(UserApiError);
      const apiErr = err as UserApiError;
      expect(apiErr.code).toBe('DUPLICATE_FIELD');
      expect(apiErr.fields).toEqual(errorBody.fields);
    }
  });

  it('dispatches auth:expired on 401 and 423 responses', async () => {
    const dispatchSpy = vi.spyOn(window, 'dispatchEvent');

    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 401,
      json: async () => ({ code: 'SESSION_INVALID' }),
    });

    await expect(httpUserGateway.list()).rejects.toThrowError(UserApiError);
    expect(dispatchSpy).toHaveBeenCalledWith(expect.objectContaining({ type: 'auth:expired' }));

    globalThis.fetch = vi.fn().mockResolvedValue({
      ok: false,
      status: 423,
      json: async () => ({ code: 'ACCOUNT_LOCKED' }),
    });

    await expect(httpUserGateway.list()).rejects.toThrowError(UserApiError);
    expect(dispatchSpy).toHaveBeenCalledTimes(2);
  });

  it('calls reset-password, lock, and unlock endpoints', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      status: 204,
    });
    globalThis.fetch = fetchMock;

    await httpUserGateway.resetPassword('uid-1', 'NewPass1');
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/users/uid-1/reset-password',
      expect.objectContaining({ method: 'POST', body: JSON.stringify({ newPassword: 'NewPass1' }) }),
    );

    await httpUserGateway.lock('uid-1', 'Lý do khóa');
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/users/uid-1/lock',
      expect.objectContaining({ method: 'POST', body: JSON.stringify({ reason: 'Lý do khóa' }) }),
    );

    await httpUserGateway.unlock('uid-1', 'Lý do mở');
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/users/uid-1/unlock',
      expect.objectContaining({ method: 'POST', body: JSON.stringify({ reason: 'Lý do mở' }) }),
    );
  });
});
