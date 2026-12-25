import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { UserGateway, UserListItem, UserPage } from './userGateway';
import { UserApiError } from './userGateway';
import { UserManagement } from './UserManagement';

const sampleUsers: UserListItem[] = [
  {
    id: '11111111-1111-1111-1111-111111111111',
    userName: 'admin',
    fullName: 'Quản trị hệ thống',
    email: 'admin@example.test',
    phoneNumber: '0123456789',
    citizenId: '123456789012',
    roles: ['ADMIN'],
    status: 'Active',
    requiresPasswordChange: false,
    isAdmin: true,
    createdAtUtc: '2026-10-27T00:00:00Z',
  },
  {
    id: '22222222-2222-2222-2222-222222222222',
    userName: 'nguyen.lan',
    fullName: 'Nguyễn Thị Lan',
    email: 'lan@example.test',
    phoneNumber: '0901234567',
    citizenId: '001234567890',
    roles: ['SALES'],
    status: 'Active',
    requiresPasswordChange: false,
    isAdmin: false,
    createdAtUtc: '2026-10-28T00:00:00Z',
  },
  {
    id: '33333333-3333-3333-3333-333333333333',
    userName: 'tran.binh',
    fullName: 'Trần Văn Bình',
    email: 'binh@example.test',
    phoneNumber: '0912345678',
    citizenId: '002345678901',
    roles: ['ACCOUNTING'],
    status: 'Locked',
    requiresPasswordChange: true,
    isAdmin: false,
    createdAtUtc: '2026-10-29T00:00:00Z',
  },
];

function createMockGateway(overrides: Partial<UserGateway> = {}): UserGateway {
  const defaultPage: UserPage = {
    items: [...sampleUsers],
    page: 1,
    pageSize: 10,
    totalCount: sampleUsers.length,
  };

  return {
    list: vi.fn().mockResolvedValue(defaultPage),
    create: vi.fn().mockImplementation(async (data) => ({
      id: '44444444-4444-4444-4444-444444444444',
      userName: data.userName,
      fullName: data.fullName,
      email: data.email,
      phoneNumber: data.phoneNumber,
      citizenId: data.citizenId,
      roles: [],
      status: 'Active',
      requiresPasswordChange: true,
      isAdmin: false,
      createdAtUtc: new Date().toISOString(),
    })),
    resetPassword: vi.fn().mockResolvedValue(undefined),
    lock: vi.fn().mockResolvedValue(undefined),
    unlock: vi.fn().mockResolvedValue(undefined),
    ...overrides,
  };
}

describe('UserManagement', () => {
  it('hides account mutations when the session only has USER_VIEW', async () => {
    render(<UserManagement gateway={createMockGateway()} permissions={['USER_VIEW']} />);
    await screen.findByText('Nguyễn Thị Lan');
    expect(screen.queryByRole('button', { name: 'Thêm tài khoản mới' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Gán vai trò nguyen.lan' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Đặt lại mật khẩu nguyen.lan' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Khóa tài khoản nguyen.lan' })).not.toBeInTheDocument();
  });
  it('renders user list with masked CCCD and protects admin account', async () => {
    const gateway = createMockGateway();
    render(<UserManagement gateway={gateway} />);

    expect(await screen.findByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    expect(await screen.findByText('Nguyễn Thị Lan')).toBeInTheDocument();
    expect(screen.getByText('******7890')).toBeInTheDocument();

    // Admin has protected label instead of action buttons
    const adminRow = screen.getByRole('row', { name: /admin/i });
    expect(within(adminRow).getByText('Tài khoản hệ thống')).toBeInTheDocument();
    expect(within(adminRow).queryByRole('button')).not.toBeInTheDocument();

    // Ordinary user has reset and lock buttons
    const lanRow = screen.getByRole('row', { name: /nguyen\.lan/i });
    expect(within(lanRow).getByRole('button', { name: 'Đặt lại mật khẩu nguyen.lan' })).toBeInTheDocument();
    expect(within(lanRow).getByRole('button', { name: 'Khóa tài khoản nguyen.lan' })).toBeInTheDocument();
  });

  it('triggers search and filters by status and role', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<UserManagement gateway={gateway} />);

    await screen.findByText('Nguyễn Thị Lan');

    const searchInput = screen.getByRole('searchbox', { name: 'Tìm người dùng' });
    await user.type(searchInput, 'lan');

    await waitFor(() => {
      expect(gateway.list).toHaveBeenCalledWith(
        expect.objectContaining({ search: 'lan', page: 1 }),
      );
    });

    const statusFilter = screen.getByRole('combobox', { name: 'Lọc theo trạng thái' });
    await user.selectOptions(statusFilter, 'locked');

    await waitFor(() => {
      expect(gateway.list).toHaveBeenCalledWith(
        expect.objectContaining({ status: 'locked', page: 1 }),
      );
    });

    const roleFilter = screen.getByRole('combobox', { name: 'Lọc theo vai trò' });
    await user.selectOptions(roleFilter, 'SALES');

    await waitFor(() => {
      expect(gateway.list).toHaveBeenCalledWith(
        expect.objectContaining({ role: 'SALES', page: 1 }),
      );
    });
  });

  it('handles user creation flow including validation and API call', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<UserManagement gateway={gateway} />);

    await screen.findByText('Nguyễn Thị Lan');

    await user.click(screen.getByRole('button', { name: 'Thêm tài khoản mới' }));
    const dialog = screen.getByRole('dialog', { name: 'Thêm tài khoản mới' });
    expect(dialog).toBeInTheDocument();

    // Submit with empty fields triggers local validation
    await user.click(within(dialog).getByRole('button', { name: 'Tạo tài khoản' }));
    expect(await within(dialog).findByText('Tên đăng nhập không được để trống.')).toBeInTheDocument();
    expect(within(dialog).getByText('Họ và tên không được để trống.')).toBeInTheDocument();
    expect(within(dialog).getByText('CCCD không được để trống.')).toBeInTheDocument();

    // Fill valid data
    await user.type(within(dialog).getByRole('textbox', { name: 'Tên đăng nhập' }), 'le.minh');
    await user.type(within(dialog).getByRole('textbox', { name: 'Họ và tên' }), 'Lê Quang Minh');
    await user.type(within(dialog).getByRole('textbox', { name: 'CCCD' }), '012345678901');
    await user.type(within(dialog).getByRole('textbox', { name: 'Số điện thoại' }), '0987654321');
    await user.type(within(dialog).getByRole('textbox', { name: 'Thư điện tử' }), 'minh@example.test');
    await user.type(within(dialog).getByLabelText('Mật khẩu khởi tạo'), 'ValidPass1');

    await user.click(within(dialog).getByRole('button', { name: 'Tạo tài khoản' }));

    await waitFor(() => {
      expect(gateway.create).toHaveBeenCalledWith({
        userName: 'le.minh',
        fullName: 'Lê Quang Minh',
        citizenId: '012345678901',
        phoneNumber: '0987654321',
        email: 'minh@example.test',
        password: 'ValidPass1',
      });
    });

    expect(await screen.findByText(/Đã tạo tài khoản le\.minh thành công/i)).toBeInTheDocument();
  }, 15_000);

  it('displays server validation and duplicate errors in create dialog', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway({
      create: vi.fn().mockRejectedValue(
        new UserApiError('Dữ liệu nhập vào chưa hợp lệ.', 'DUPLICATE_FIELD', {
          userName: 'DUPLICATE',
          citizenId: 'DUPLICATE',
        }, 409),
      ),
    });

    render(<UserManagement gateway={gateway} />);
    await screen.findByText('Nguyễn Thị Lan');

    await user.click(screen.getByRole('button', { name: 'Thêm tài khoản mới' }));
    const dialog = screen.getByRole('dialog', { name: 'Thêm tài khoản mới' });

    await user.type(within(dialog).getByRole('textbox', { name: 'Tên đăng nhập' }), 'nguyen.lan');
    await user.type(within(dialog).getByRole('textbox', { name: 'Họ và tên' }), 'Nguyễn Thị Lan');
    await user.type(within(dialog).getByRole('textbox', { name: 'CCCD' }), '001234567890');
    await user.type(within(dialog).getByRole('textbox', { name: 'Số điện thoại' }), '0901234567');
    await user.type(within(dialog).getByRole('textbox', { name: 'Thư điện tử' }), 'lan@example.test');
    await user.type(within(dialog).getByLabelText('Mật khẩu khởi tạo'), 'ValidPass1');

    await user.click(within(dialog).getByRole('button', { name: 'Tạo tài khoản' }));

    expect(await within(dialog).findByText('Tên đăng nhập này đã được sử dụng.')).toBeInTheDocument();
    expect(within(dialog).getByText('Số CCCD này đã được sử dụng.')).toBeInTheDocument();
  });

  it('handles locking an account with a reason', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<UserManagement gateway={gateway} />);

    await screen.findByText('Nguyễn Thị Lan');
    await user.click(screen.getByRole('button', { name: 'Khóa tài khoản nguyen.lan' }));

    const dialog = screen.getByRole('dialog', { name: 'Khóa tài khoản' });
    expect(dialog).toBeInTheDocument();

    // Reason required
    await user.click(within(dialog).getByRole('button', { name: 'Xác nhận khóa' }));
    expect(await within(dialog).findByText('Lý do không được để trống.')).toBeInTheDocument();

    await user.type(within(dialog).getByRole('textbox', { name: 'Lý do khóa' }), 'Nghỉ việc tạm thời');
    await user.click(within(dialog).getByRole('button', { name: 'Xác nhận khóa' }));

    await waitFor(() => {
      expect(gateway.lock).toHaveBeenCalledWith('22222222-2222-2222-2222-222222222222', 'Nghỉ việc tạm thời');
    });

    expect(await screen.findByText('Đã khóa tài khoản thành công.')).toBeInTheDocument();
  });

  it('handles unlocking a locked account', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<UserManagement gateway={gateway} />);

    await screen.findByText('Trần Văn Bình');
    await user.click(screen.getByRole('button', { name: 'Mở khóa tài khoản tran.binh' }));

    const dialog = screen.getByRole('dialog', { name: 'Mở khóa tài khoản' });
    expect(dialog).toBeInTheDocument();

    await user.click(within(dialog).getByRole('button', { name: 'Xác nhận mở khóa' }));

    await waitFor(() => {
      expect(gateway.unlock).toHaveBeenCalledWith('33333333-3333-3333-3333-333333333333', undefined);
    });

    expect(await screen.findByText('Đã mở khóa tài khoản thành công.')).toBeInTheDocument();
  });

  it('handles resetting user password', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<UserManagement gateway={gateway} />);

    await screen.findByText('Nguyễn Thị Lan');
    await user.click(screen.getByRole('button', { name: 'Đặt lại mật khẩu nguyen.lan' }));

    const dialog = screen.getByRole('dialog', { name: 'Đặt lại mật khẩu' });
    expect(dialog).toBeInTheDocument();

    await user.type(within(dialog).getByLabelText('Mật khẩu tạm mới'), 'NewTempPass1');
    await user.click(within(dialog).getByRole('button', { name: 'Xác nhận đặt lại' }));

    await waitFor(() => {
      expect(gateway.resetPassword).toHaveBeenCalledWith('22222222-2222-2222-2222-222222222222', 'NewTempPass1');
    });

    expect(await screen.findByText(/Đã đặt lại mật khẩu thành công/i)).toBeInTheDocument();
  });

  it('displays error state and provides a retry button when list fetch fails', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway({
      list: vi.fn()
        .mockRejectedValueOnce(new Error('Failed to fetch'))
        .mockResolvedValueOnce({
          items: sampleUsers,
          page: 1,
          pageSize: 10,
          totalCount: sampleUsers.length,
        }),
    });

    render(<UserManagement gateway={gateway} />);

    expect(await screen.findByText('Không tải được danh sách tài khoản')).toBeInTheDocument();
    expect(screen.getByText('Không thể tải danh sách tài khoản.')).toBeInTheDocument();
    expect(screen.queryByText('Failed to fetch')).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Thử lại' }));
    expect(await screen.findByText('Nguyễn Thị Lan')).toBeInTheDocument();
  });
});
