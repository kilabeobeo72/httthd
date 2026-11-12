import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { RoleItem } from './roleGateway';
import type { UserListItem } from '../users/userGateway';
import { UserRoleAssignDrawer } from './UserRoleAssignDrawer';

const sampleRoles: RoleItem[] = [
  {
    id: 'role-admin-id',
    code: 'ADMIN',
    name: 'Quản trị hệ thống',
    description: 'Toàn quyền',
    isSystem: true,
    permissions: ['USER_VIEW', 'ROLE_MANAGE'],
    userCount: 1,
  },
  {
    id: 'role-sales-id',
    code: 'SALES',
    name: 'Kinh doanh',
    description: 'Quản lý khách hàng, hợp đồng',
    isSystem: true,
    permissions: ['CUSTOMER_VIEW', 'CONTRACT_CREATE'],
    userCount: 5,
  },
  {
    id: 'role-ops-id',
    code: 'OPERATIONS',
    name: 'Khai thác',
    description: 'Ghi nhận sản lượng',
    isSystem: true,
    permissions: ['VOLUME_INPUT', 'CUSTOMER_VIEW'],
    userCount: 3,
  },
];

const sampleUser: UserListItem = {
  id: 'user-1',
  userName: 'nguyen.van.a',
  fullName: 'Nguyễn Văn A',
  email: 'a@example.com',
  phoneNumber: '0123456789',
  citizenId: '123456789012',
  roles: ['SALES'],
  status: 'Active',
  requiresPasswordChange: false,
  isAdmin: false,
  createdAtUtc: '2026-10-27T00:00:00Z',
};

describe('UserRoleAssignDrawer Component', () => {
  it('renders drawer with user info and excludes ADMIN role from assignable options', () => {
    const handleClose = vi.fn();
    const handleSave = vi.fn().mockResolvedValue(undefined);

    render(
      <UserRoleAssignDrawer
        user={sampleUser}
        roles={sampleRoles}
        onClose={handleClose}
        onSave={handleSave}
      />,
    );

    expect(screen.getByText('Gán vai trò: Nguyễn Văn A (nguyen.van.a)')).toBeInTheDocument();
    expect(screen.getByText('Active')).toBeInTheDocument();
    expect(screen.getByText('Kinh doanh (SALES)')).toBeInTheDocument();
    expect(screen.getByText('Khai thác (OPERATIONS)')).toBeInTheDocument();
    expect(screen.queryByText('Quản trị hệ thống (ADMIN)')).not.toBeInTheDocument();
  });

  it('updates union permission preview when toggling roles', async () => {
    const user = userEvent.setup();
    const handleClose = vi.fn();
    const handleSave = vi.fn().mockResolvedValue(undefined);

    render(
      <UserRoleAssignDrawer
        user={sampleUser}
        roles={sampleRoles}
        onClose={handleClose}
        onSave={handleSave}
      />,
    );

    // Initial role is SALES -> CUSTOMER_VIEW and CONTRACT_CREATE
    expect(screen.getByText('CONTRACT_CREATE')).toBeInTheDocument();
    expect(screen.getByText('CUSTOMER_VIEW')).toBeInTheDocument();
    expect(screen.queryByText('VOLUME_INPUT')).not.toBeInTheDocument();

    // Check OPERATIONS role
    const opsCheckbox = screen.getByLabelText(/Khai thác \(OPERATIONS\)/);
    await user.click(opsCheckbox);

    // Now union includes VOLUME_INPUT as well
    expect(screen.getByText('VOLUME_INPUT')).toBeInTheDocument();
    expect(screen.getByText('Đã chọn 2 vai trò')).toBeInTheDocument();
  });

  it('saves selected roles and shows success notification', async () => {
    const user = userEvent.setup();
    const handleClose = vi.fn();
    const handleSave = vi.fn().mockResolvedValue(undefined);

    render(
      <UserRoleAssignDrawer
        user={sampleUser}
        roles={sampleRoles}
        onClose={handleClose}
        onSave={handleSave}
      />,
    );

    const opsCheckbox = screen.getByLabelText(/Khai thác \(OPERATIONS\)/);
    await user.click(opsCheckbox);

    const saveBtn = screen.getByRole('button', { name: 'Lưu gán vai trò' });
    await user.click(saveBtn);

    expect(handleSave).toHaveBeenCalledWith('user-1', ['SALES', 'OPERATIONS']);

    await waitFor(() => {
      expect(
        screen.getByText('Cập nhật thành công! Hiệu lực tức thì với phiên đăng nhập.'),
      ).toBeInTheDocument();
    });
  });
});
