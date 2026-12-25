import { act, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { AuthApp } from './AuthApp';
import type { AuthGateway } from './authGateway';

const adminSession = {
  kind: 'normal',
  displayName: 'An',
  permissions: ['USER_VIEW', 'USER_CREATE', 'USER_RESET_PASSWORD', 'USER_LOCK', 'ROLE_VIEW', 'ROLE_MANAGE', 'ROLE_ASSIGN', 'PERM_ASSIGN'],
};

function gateway(overrides: Partial<AuthGateway> = {}): AuthGateway {
  return {
    currentSession: vi.fn().mockResolvedValue(null),
    login: vi.fn().mockResolvedValue(adminSession),
    changePassword: vi.fn().mockResolvedValue(undefined),
    logout: vi.fn().mockResolvedValue(undefined),
    ...overrides,
  };
}

describe('AuthApp', () => {
  it('opens personal work first and allows switching to customer and contract management', async () => {
    const user = userEvent.setup();
    const customerGateway = {
      list: vi.fn().mockResolvedValue({ items: [], page: 1, pageSize: 10, totalCount: 0 }),
      get: vi.fn(),
      create: vi.fn(),
      update: vi.fn(),
      suspend: vi.fn(),
      reactivate: vi.fn(),
    };
    const contractGateway = {
      listCurrencies: vi.fn().mockResolvedValue([{ code: 'VND', name: 'VND' }]),
      list: vi.fn().mockResolvedValue({ items: [], page: 1, pageSize: 10, totalCount: 0 }),
      get: vi.fn(),
      create: vi.fn(),
      update: vi.fn(),
      listAttachments: vi.fn().mockResolvedValue([]),
      uploadAttachment: vi.fn(),
      replaceAttachment: vi.fn(),
      deleteAttachment: vi.fn(),
      downloadAttachmentUrl: vi.fn(),
    };
    const api = gateway({ currentSession: vi.fn().mockResolvedValue({
      kind: 'normal', displayName: 'Minh Anh', permissions: ['CUSTOMER_VIEW', 'CUSTOMER_MANAGE', 'CONTRACT_VIEW', 'CONTRACT_CREATE'],
    }) });
    render(<AuthApp gateway={api} customerGateway={customerGateway} contractGateway={contractGateway} />);
    expect(await screen.findByRole('button', { name: 'Công việc của tôi' }, { timeout: 5000 })).toHaveAttribute('aria-current', 'page');
    expect(screen.getAllByText('Công việc của tôi')).toHaveLength(1);
    await user.click(screen.getByRole('button', { name: 'Khách hàng' }));
    expect(await screen.findByRole('heading', { name: 'Quản lý thông tin khách hàng' }, { timeout: 5_000 })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Quản lý người dùng' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Vai trò & phân quyền' })).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Hợp đồng' }));
    expect(await screen.findByRole('heading', { name: 'Quản lý Hợp đồng' }, { timeout: 5_000 })).toBeInTheDocument();
  }, 15_000);

  it('opens only role management for an account with ROLE_VIEW', async () => {
    const api = gateway({ currentSession: vi.fn().mockResolvedValue({
      kind: 'normal', displayName: 'An', permissions: ['ROLE_VIEW'],
    }) });
    render(<AuthApp gateway={api} />);
    expect(await screen.findByRole('heading', { name: 'Quản lý Vai trò Hệ thống' }, { timeout: 5_000 })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Quản lý tài khoản người dùng' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Quản lý người dùng' })).not.toBeInTheDocument();
  }, 15_000);

  it('refreshes management rights when the tab regains focus', async () => {
    const currentSession = vi.fn()
      .mockResolvedValueOnce({ kind: 'normal', displayName: 'An', permissions: ['ROLE_VIEW'] })
      .mockResolvedValueOnce({ kind: 'normal', displayName: 'An', permissions: [] })
      .mockResolvedValueOnce({ kind: 'normal', displayName: 'An', permissions: ['ROLE_VIEW'] });
    render(<AuthApp gateway={gateway({ currentSession })} />);
    expect(await screen.findByRole('heading', { name: 'Quản lý Vai trò Hệ thống' })).toBeInTheDocument();

    await act(async () => { window.dispatchEvent(new Event('focus')); });
    expect(await screen.findByText('Bạn chưa có quyền sử dụng chức năng quản trị hệ thống.')).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Quản lý Vai trò Hệ thống' })).not.toBeInTheDocument();

    await act(async () => { window.dispatchEvent(new Event('focus')); });
    expect(await screen.findByRole('heading', { name: 'Quản lý Vai trò Hệ thống' })).toBeInTheDocument();
    expect(currentSession).toHaveBeenCalledTimes(3);
  }, 15_000);

  it('shows a safe empty state when no US management permission is granted', async () => {
    const api = gateway({ currentSession: vi.fn().mockResolvedValue({
      kind: 'normal', displayName: 'An', permissions: [],
    }) });
    render(<AuthApp gateway={api} />);
    expect(await screen.findByText('Bạn chưa có quyền sử dụng chức năng quản trị hệ thống.')).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Quản lý tài khoản người dùng' })).not.toBeInTheDocument();
  });
  it('sends the unchecked remember choice by default and enters the app', async () => {
    const user = userEvent.setup();
    const api = gateway();
    render(<AuthApp gateway={api} />);
    await user.type(await screen.findByLabelText('Tên đăng nhập hoặc thư điện tử'), 'an@example.com');
    await user.type(screen.getByLabelText('Mật khẩu'), 'Password1');
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));
    await waitFor(() => expect(api.login).toHaveBeenCalledWith('an@example.com', 'Password1', false));
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' }, { timeout: 5000 })).toBeInTheDocument();
    expect(screen.getAllByText('An').length).toBeGreaterThan(0);
  });

  it('sends the selected remember choice', async () => {
    const user = userEvent.setup();
    const api = gateway();
    render(<AuthApp gateway={api} />);
    await user.type(await screen.findByLabelText('Tên đăng nhập hoặc thư điện tử'), 'an');
    await user.type(screen.getByLabelText('Mật khẩu'), 'Password1');
    await user.click(screen.getByRole('checkbox', { name: 'Ghi nhớ phiên làm việc' }));
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));
    await waitFor(() => expect(api.login).toHaveBeenCalledWith('an', 'Password1', true));
  });

  it('exposes the password validation error on the password field', async () => {
    const user = userEvent.setup();
    const api = gateway();
    render(<AuthApp gateway={api} />);
    await user.click(await screen.findByRole('button', { name: 'Đăng nhập' }));

    const password = screen.getByLabelText('Mật khẩu');
    expect(password).toHaveAttribute('aria-invalid', 'true');
    expect(password).toHaveAccessibleDescription('Thiếu mật khẩu');
    expect(api.login).not.toHaveBeenCalled();
  });

  it('keeps account actions available from the signed-in management preview', async () => {
    const user = userEvent.setup();
    const api = gateway({ currentSession: vi.fn().mockResolvedValue(adminSession) });
    render(<AuthApp gateway={api} />);
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Đổi mật khẩu' }));
    expect(screen.getByRole('dialog', { name: 'Đổi mật khẩu' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Hủy' }));
    await user.click(screen.getByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Xác nhận đăng xuất' }));
    expect(await screen.findByRole('heading', { name: 'Đăng nhập hệ thống' })).toBeInTheDocument();
    expect(api.logout).toHaveBeenCalledTimes(1);
  }, 15_000);

  it('keeps a restricted account in the mandatory password change flow', async () => {
    const user = userEvent.setup();
    const api = gateway({ login: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An', permissions: [] }) });
    render(<AuthApp gateway={api} />);
    await user.type(await screen.findByLabelText('Tên đăng nhập hoặc thư điện tử'), 'an');
    await user.type(screen.getByLabelText('Mật khẩu'), 'TempPass1');
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));
    expect(await screen.findByRole('heading', { name: 'Đổi mật khẩu lần đầu' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Quản lý tài khoản người dùng' })).not.toBeInTheDocument();
  });

  it('rejects an invalid new password before calling the API', async () => {
    const user = userEvent.setup();
    const api = gateway({ currentSession: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An', permissions: [] }) });
    render(<AuthApp gateway={api} />);
    await user.type(await screen.findByLabelText('Mật khẩu hiện tại'), 'TempPass1');
    await user.type(screen.getByLabelText('Mật khẩu mới'), 'weak');
    await user.type(screen.getByLabelText('Xác nhận mật khẩu mới'), 'weak');
    await user.click(screen.getByRole('button', { name: 'Xác nhận đổi mật khẩu' }));
    expect(api.changePassword).not.toHaveBeenCalled();
    expect(screen.getByText('Mật khẩu mới chưa đạt yêu cầu.')).toBeInTheDocument();
  });

  it('keeps the session visible when logout cannot be confirmed by the server', async () => {
    const user = userEvent.setup();
    const api = gateway({
      currentSession: vi.fn().mockResolvedValue(adminSession),
      logout: vi.fn().mockRejectedValue(new Error('INTERNAL_SERVER_ERROR')),
    });
    render(<AuthApp gateway={api} />);
    await user.click(await screen.findByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Xác nhận đăng xuất' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Không thể đăng xuất.');
    expect(screen.getByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
  });
  it('shows logout failure inside the mandatory change dialog', async () => {
    const user = userEvent.setup();
    const api = gateway({
      currentSession: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An', permissions: [] }),
      logout: vi.fn().mockRejectedValue(new Error('INTERNAL_SERVER_ERROR')),
    });
    render(<AuthApp gateway={api} />);
    await user.click(await screen.findByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Xác nhận đăng xuất' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Không thể đăng xuất.');
    expect(screen.getByRole('heading', { name: 'Đổi mật khẩu lần đầu' })).toBeInTheDocument();
  });
  it('returns to login when the server no longer recognizes a previously active session', async () => {
    const user = userEvent.setup();
    const currentSession = vi.fn()
      .mockResolvedValueOnce(adminSession)
      .mockResolvedValueOnce(null);
    render(<AuthApp gateway={gateway({ currentSession })} />);
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Đăng xuất' }));
    expect(screen.getByRole('dialog', { name: 'Xác nhận đăng xuất' })).toBeInTheDocument();
    await act(async () => { window.dispatchEvent(new Event('focus')); });
    expect(await screen.findByRole('heading', { name: 'Đăng nhập hệ thống' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Phiên làm việc đã hết hạn.');
    await user.type(screen.getByLabelText('Tên đăng nhập hoặc thư điện tử'), 'an');
    await user.type(screen.getByLabelText('Mật khẩu'), 'Password1');
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    expect(screen.queryByRole('dialog', { name: 'Xác nhận đăng xuất' })).not.toBeInTheDocument();
  });

  it('asks for confirmation before logout and lets the user cancel', async () => {
    const user = userEvent.setup();
    const api = gateway({ currentSession: vi.fn().mockResolvedValue(adminSession) });
    render(<AuthApp gateway={api} />);
    await user.click(await screen.findByRole('button', { name: 'Đăng xuất' }));
    expect(api.logout).not.toHaveBeenCalled();
    expect(screen.getByRole('dialog', { name: 'Xác nhận đăng xuất' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Hủy' }));
    expect(screen.queryByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    expect(api.logout).not.toHaveBeenCalled();
  });

  it('keeps the password draft when mandatory logout confirmation is cancelled', async () => {
    const user = userEvent.setup();
    render(<AuthApp gateway={gateway({ currentSession: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An', permissions: [] }) })} />);
    const current = await screen.findByLabelText('Mật khẩu hiện tại');
    await user.type(current, 'TempPass1');
    await user.click(screen.getByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Hủy' }));
    expect(screen.getByLabelText('Mật khẩu hiện tại')).toHaveValue('TempPass1');
  });

  it('traps keyboard focus in the mandatory password dialog', async () => {
    const user = userEvent.setup();
    render(<AuthApp gateway={gateway({ currentSession: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An', permissions: [] }) })} />);
    const first = await screen.findByLabelText('Mật khẩu hiện tại');
    await waitFor(() => expect(first).toHaveFocus());
    await user.tab({ shift: true });
    expect(screen.getByRole('button', { name: 'Xác nhận đổi mật khẩu' })).toHaveFocus();
  });

  it('clears the screen when a protected request reports session expiry', async () => {
    render(<AuthApp gateway={gateway({ currentSession: vi.fn().mockResolvedValue(adminSession) })} />);
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    await act(async () => { window.dispatchEvent(new Event('auth:expired')); });
    expect(await screen.findByRole('heading', { name: 'Đăng nhập hệ thống' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Phiên làm việc đã hết hạn.');
  });

  it('clears an old logout error when the session expires', async () => {
    const user = userEvent.setup();
    render(<AuthApp gateway={gateway({
      currentSession: vi.fn().mockResolvedValue(adminSession),
      logout: vi.fn().mockRejectedValue(new Error('INTERNAL_SERVER_ERROR')),
    })} />);
    await user.click(await screen.findByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Xác nhận đăng xuất' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Không thể đăng xuất.');
    await act(async () => { window.dispatchEvent(new Event('auth:expired')); });
    await user.type(screen.getByLabelText('Tên đăng nhập hoặc thư điện tử'), 'an');
    await user.type(screen.getByLabelText('Mật khẩu'), 'Password1');
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    expect(screen.queryByText('Không thể đăng xuất.')).not.toBeInTheDocument();
  });
});
