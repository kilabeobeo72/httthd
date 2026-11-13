import { act, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { AuthApp } from './AuthApp';
import type { AuthGateway } from './authGateway';

function gateway(overrides: Partial<AuthGateway> = {}): AuthGateway {
  return {
    currentSession: vi.fn().mockResolvedValue(null),
    login: vi.fn().mockResolvedValue({ kind: 'normal', displayName: 'An' }),
    changePassword: vi.fn().mockResolvedValue(undefined),
    logout: vi.fn().mockResolvedValue(undefined),
    ...overrides,
  };
}

describe('AuthApp', () => {
  it('sends the unchecked remember choice by default and enters the app', async () => {
    const user = userEvent.setup();
    const api = gateway();
    render(<AuthApp gateway={api} />);
    await user.type(await screen.findByLabelText('Tên đăng nhập hoặc Email'), 'an@example.com');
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
    await user.type(await screen.findByLabelText('Tên đăng nhập hoặc Email'), 'an');
    await user.type(screen.getByLabelText('Mật khẩu'), 'Password1');
    await user.click(screen.getByRole('checkbox', { name: 'Ghi nhớ phiên làm việc' }));
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));
    await waitFor(() => expect(api.login).toHaveBeenCalledWith('an', 'Password1', true));
  });

  it('keeps account actions available from the signed-in management preview', async () => {
    const user = userEvent.setup();
    const api = gateway({ currentSession: vi.fn().mockResolvedValue({ kind: 'normal', displayName: 'An' }) });
    render(<AuthApp gateway={api} />);
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Đổi mật khẩu' }));
    expect(screen.getByRole('dialog', { name: 'Đổi mật khẩu' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Hủy' }));
    await user.click(screen.getByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Xác nhận đăng xuất' }));
    expect(await screen.findByRole('heading', { name: 'Đăng nhập hệ thống' })).toBeInTheDocument();
    expect(api.logout).toHaveBeenCalledTimes(1);
  });

  it('keeps a restricted account in the mandatory password change flow', async () => {
    const user = userEvent.setup();
    const api = gateway({ login: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An' }) });
    render(<AuthApp gateway={api} />);
    await user.type(await screen.findByLabelText('Tên đăng nhập hoặc Email'), 'an');
    await user.type(screen.getByLabelText('Mật khẩu'), 'TempPass1');
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));
    expect(await screen.findByRole('heading', { name: 'Đổi mật khẩu lần đầu' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Quản lý tài khoản người dùng' })).not.toBeInTheDocument();
  });

  it('rejects an invalid new password before calling the API', async () => {
    const user = userEvent.setup();
    const api = gateway({ currentSession: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An' }) });
    render(<AuthApp gateway={api} />);
    await user.type(await screen.findByLabelText('Mật khẩu hiện tại (mật khẩu tạm do Admin cấp)'), 'TempPass1');
    await user.type(screen.getByLabelText('Mật khẩu mới'), 'weak');
    await user.type(screen.getByLabelText('Xác nhận mật khẩu mới'), 'weak');
    await user.click(screen.getByRole('button', { name: 'Xác nhận đổi mật khẩu' }));
    expect(api.changePassword).not.toHaveBeenCalled();
    expect(screen.getByText('Mật khẩu mới chưa đạt yêu cầu.')).toBeInTheDocument();
  });

  it('keeps the session visible when logout cannot be confirmed by the server', async () => {
    const user = userEvent.setup();
    const api = gateway({
      currentSession: vi.fn().mockResolvedValue({ kind: 'normal', displayName: 'An' }),
      logout: vi.fn().mockRejectedValue(new Error('Máy chủ chưa xác nhận đăng xuất.')),
    });
    render(<AuthApp gateway={api} />);
    await user.click(await screen.findByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Xác nhận đăng xuất' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Máy chủ chưa xác nhận đăng xuất.');
    expect(screen.getByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
  });
  it('shows logout failure inside the mandatory change dialog', async () => {
    const user = userEvent.setup();
    const api = gateway({
      currentSession: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An' }),
      logout: vi.fn().mockRejectedValue(new Error('Chưa thể đăng xuất.')),
    });
    render(<AuthApp gateway={api} />);
    await user.click(await screen.findByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Xác nhận đăng xuất' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Chưa thể đăng xuất.');
    expect(screen.getByRole('heading', { name: 'Đổi mật khẩu lần đầu' })).toBeInTheDocument();
  });
  it('returns to login when the server no longer recognizes a previously active session', async () => {
    const user = userEvent.setup();
    const currentSession = vi.fn()
      .mockResolvedValueOnce({ kind: 'normal', displayName: 'An' })
      .mockResolvedValueOnce(null);
    render(<AuthApp gateway={gateway({ currentSession })} />);
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Đăng xuất' }));
    expect(screen.getByRole('dialog', { name: 'Xác nhận đăng xuất' })).toBeInTheDocument();
    await act(async () => { window.dispatchEvent(new Event('focus')); });
    expect(await screen.findByRole('heading', { name: 'Đăng nhập hệ thống' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.');
    await user.type(screen.getByLabelText('Tên đăng nhập hoặc Email'), 'an');
    await user.type(screen.getByLabelText('Mật khẩu'), 'Password1');
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    expect(screen.queryByRole('dialog', { name: 'Xác nhận đăng xuất' })).not.toBeInTheDocument();
  });

  it('asks for confirmation before logout and lets the user cancel', async () => {
    const user = userEvent.setup();
    const api = gateway({ currentSession: vi.fn().mockResolvedValue({ kind: 'normal', displayName: 'An' }) });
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
    render(<AuthApp gateway={gateway({ currentSession: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An' }) })} />);
    const current = await screen.findByLabelText('Mật khẩu hiện tại (mật khẩu tạm do Admin cấp)');
    await user.type(current, 'TempPass1');
    await user.click(screen.getByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Hủy' }));
    expect(screen.getByLabelText('Mật khẩu hiện tại (mật khẩu tạm do Admin cấp)')).toHaveValue('TempPass1');
  });

  it('traps keyboard focus in the mandatory password dialog', async () => {
    const user = userEvent.setup();
    render(<AuthApp gateway={gateway({ currentSession: vi.fn().mockResolvedValue({ kind: 'restricted', displayName: 'An' }) })} />);
    const first = await screen.findByLabelText('Mật khẩu hiện tại (mật khẩu tạm do Admin cấp)');
    await waitFor(() => expect(first).toHaveFocus());
    await user.tab({ shift: true });
    expect(screen.getByRole('button', { name: 'Xác nhận đổi mật khẩu' })).toHaveFocus();
  });

  it('clears the screen when a protected request reports session expiry', async () => {
    render(<AuthApp gateway={gateway({ currentSession: vi.fn().mockResolvedValue({ kind: 'normal', displayName: 'An' }) })} />);
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    await act(async () => { window.dispatchEvent(new Event('auth:expired')); });
    expect(await screen.findByRole('heading', { name: 'Đăng nhập hệ thống' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.');
  });

  it('clears an old logout error when the session expires', async () => {
    const user = userEvent.setup();
    render(<AuthApp gateway={gateway({
      currentSession: vi.fn().mockResolvedValue({ kind: 'normal', displayName: 'An' }),
      logout: vi.fn().mockRejectedValue(new Error('Lỗi đăng xuất cũ.')),
    })} />);
    await user.click(await screen.findByRole('button', { name: 'Đăng xuất' }));
    await user.click(screen.getByRole('button', { name: 'Xác nhận đăng xuất' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Lỗi đăng xuất cũ.');
    await act(async () => { window.dispatchEvent(new Event('auth:expired')); });
    await user.type(screen.getByLabelText('Tên đăng nhập hoặc Email'), 'an');
    await user.type(screen.getByLabelText('Mật khẩu'), 'Password1');
    await user.click(screen.getByRole('button', { name: 'Đăng nhập' }));
    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    expect(screen.queryByText('Lỗi đăng xuất cũ.')).not.toBeInTheDocument();
  });
});
