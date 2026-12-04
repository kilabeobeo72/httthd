import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { PermissionItem, RoleGateway, RoleItem } from './roleGateway';
import { RoleManagement } from './RoleManagement';

const sampleRoles: RoleItem[] = [
  {
    id: 'role-admin-id',
    code: 'ADMIN',
    name: 'Quản trị hệ thống',
    description: 'Toàn quyền quản trị tài khoản, vai trò và phân quyền',
    isSystem: true,
    permissions: ['AUTH_CHANGE_PASSWORD', 'USER_VIEW', 'USER_CREATE', 'ROLE_VIEW', 'ROLE_MANAGE', 'ROLE_ASSIGN', 'PERM_ASSIGN'],
    userCount: 1,
  },
  {
    id: 'role-sales-id',
    code: 'SALES',
    name: 'Phòng Kinh doanh',
    description: 'Quản lý khách hàng, hợp đồng, bảng giá',
    isSystem: true,
    permissions: ['AUTH_CHANGE_PASSWORD', 'CUSTOMER_VIEW', 'CUSTOMER_MANAGE', 'CONTRACT_VIEW', 'CONTRACT_CREATE'],
    userCount: 5,
  },
];

const samplePermissions: PermissionItem[] = [
  { code: 'USER_VIEW', name: 'Xem người dùng', module: 'Quản trị hệ thống (US)', requiresContext: false },
  { code: 'USER_CREATE', name: 'Tạo tài khoản thường', module: 'Quản trị hệ thống (US)', requiresContext: false },
  { code: 'CUSTOMER_VIEW', name: 'Xem khách hàng', module: 'Khách hàng', requiresContext: true },
  { code: 'CUSTOMER_MANAGE', name: 'Quản lý khách hàng', module: 'Khách hàng', requiresContext: true },
  { code: 'CONTRACT_VIEW', name: 'Xem hợp đồng', module: 'Hợp đồng & Phụ lục', requiresContext: true },
  { code: 'CONTRACT_CREATE', name: 'Tạo hợp đồng', module: 'Hợp đồng & Phụ lục', requiresContext: false },
];

function createMockGateway(overrides: Partial<RoleGateway> = {}): RoleGateway {
  return {
    listRoles: vi.fn().mockResolvedValue([...sampleRoles]),
    getRole: vi.fn().mockImplementation(async (id: string) => {
      const found = sampleRoles.find((r) => r.id === id);
      if (!found) throw new Error('Not found');
      return found;
    }),
    listPermissions: vi.fn().mockResolvedValue([...samplePermissions]),
    createRole: vi.fn().mockImplementation(async (data) => ({
      id: 'new-role-id',
      code: data.code,
      name: data.name,
      description: data.description ?? '',
      isSystem: false,
      permissions: [],
      userCount: 0,
    })),
    updateRole: vi.fn().mockImplementation(async (id, data) => {
      const found = sampleRoles.find((r) => r.id === id);
      return {
        ...(found ?? sampleRoles[0]),
        name: data.name,
        description: data.description ?? '',
      };
    }),
    assignPermissions: vi.fn().mockResolvedValue(undefined),
    assignUserRoles: vi.fn().mockResolvedValue(undefined),
    ...overrides,
  };
}

describe('RoleManagement Component', () => {
  it('shows role data without mutations when the session only has ROLE_VIEW', async () => {
    render(<RoleManagement gateway={createMockGateway()} grantedPermissions={['ROLE_VIEW']} />);
    expect(await screen.findByText('Phòng Kinh doanh (SALES)')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Tạo vai trò mới/ })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Cấu hình phân quyền' })).not.toBeInTheDocument();
    expect(screen.queryByTitle('Sửa thông tin vai trò Phòng Kinh doanh')).not.toBeInTheDocument();
  });
  it('renders role catalog grid with roles and statistics', async () => {
    const gateway = createMockGateway();
    render(<RoleManagement gateway={gateway} />);

    await waitFor(() => {
      expect(screen.getByText('Quản lý Vai trò Hệ thống')).toBeInTheDocument();
    });

    expect(screen.getByText('Quản trị hệ thống (ADMIN)')).toBeInTheDocument();
    expect(screen.getByText('Phòng Kinh doanh (SALES)')).toBeInTheDocument();
    expect(screen.getByText('1 nhân sự | 7 quyền')).toBeInTheDocument();
    expect(screen.getByText('5 nhân sự | 5 quyền')).toBeInTheDocument();
  });

  it('filters roles by search term', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<RoleManagement gateway={gateway} />);

    await waitFor(() => {
      expect(screen.getByText('Quản lý Vai trò Hệ thống')).toBeInTheDocument();
    });

    const searchInput = screen.getByLabelText('Tìm theo tên hoặc mã vai trò');
    await user.type(searchInput, 'SALES');

    expect(screen.getByText('Phòng Kinh doanh (SALES)')).toBeInTheDocument();
    expect(screen.queryByText('Quản trị hệ thống (ADMIN)')).not.toBeInTheDocument();
  });

  it('opens and submits create role modal with validation', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<RoleManagement gateway={gateway} />);

    await waitFor(() => {
      expect(screen.getByRole('button', { name: /Tạo vai trò mới/ })).toBeInTheDocument();
    });

    await user.click(screen.getByRole('button', { name: /Tạo vai trò mới/ }));

    expect(screen.getByRole('dialog', { name: 'Tạo vai trò mới' })).toBeInTheDocument();

    const codeInput = screen.getByLabelText(/Mã vai trò/);
    const nameInput = screen.getByLabelText(/Tên vai trò/);
    const descInput = screen.getByLabelText('Mô tả chức năng');

    // Fill form
    await user.type(codeInput, 'WAREHOUSE_LEAD');
    await user.type(nameInput, 'Điều phối kho bãi');
    await user.type(descInput, 'Quản lý nghiệp vụ kho');

    await user.click(screen.getByRole('button', { name: 'Lưu vai trò' }));

    await waitFor(() => {
      expect(gateway.createRole).toHaveBeenCalledWith({
        code: 'WAREHOUSE_LEAD',
        name: 'Điều phối kho bãi',
        description: 'Quản lý nghiệp vụ kho',
      });
    });
  });

  it('opens edit role modal with read-only code', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<RoleManagement gateway={gateway} />);

    await waitFor(() => {
      expect(screen.getByText('Phòng Kinh doanh (SALES)')).toBeInTheDocument();
    });

    const editBtn = screen.getByTitle('Sửa thông tin vai trò Phòng Kinh doanh');
    await user.click(editBtn);

    expect(screen.getByRole('dialog', { name: 'Sửa vai trò' })).toBeInTheDocument();
    expect(screen.getByText('Mã vai trò không thể thay đổi sau khi tạo.')).toBeInTheDocument();

    const nameInput = screen.getByLabelText(/Tên vai trò/);
    await user.clear(nameInput);
    await user.type(nameInput, 'Phòng Kinh Doanh & Tiếp Thị');

    await user.click(screen.getByRole('button', { name: 'Cập nhật' }));

    await waitFor(() => {
      expect(gateway.updateRole).toHaveBeenCalledWith('role-sales-id', {
        name: 'Phòng Kinh Doanh & Tiếp Thị',
        description: 'Quản lý khách hàng, hợp đồng, bảng giá',
      });
    });
  });

  it('configures permissions with matrix, search and confirmation modal', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<RoleManagement gateway={gateway} />);

    await waitFor(() => {
      expect(screen.getByText('Cấu hình phân quyền')).toBeInTheDocument();
    });

    await user.click(screen.getByText('Cấu hình phân quyền'));

    // Matrix view rendered
    expect(screen.getByText('Cấu hình Phân quyền Vai trò SALES')).toBeInTheDocument();
    expect(screen.getByText('Quản trị hệ thống (US)')).toBeInTheDocument();
    expect(screen.getAllByText('Khách hàng').length).toBeGreaterThanOrEqual(2);
    expect(screen.getByText('Hợp đồng & Phụ lục')).toBeInTheDocument();

    // Click "Lưu phân quyền"
    const saveBtn = screen.getByRole('button', { name: 'Lưu phân quyền' });
    await user.click(saveBtn);

    // Confirmation modal should appear
    expect(screen.getByRole('dialog', { name: 'Xác nhận lưu phân quyền' })).toBeInTheDocument();
    expect(screen.getByText('Áp dụng ngay cho 5 tài khoản đang giữ vai trò SALES?')).toBeInTheDocument();

    // Confirm save
    await user.click(screen.getByRole('button', { name: 'Xác nhận áp dụng' }));

    await waitFor(() => {
      expect(gateway.assignPermissions).toHaveBeenCalledWith('role-sales-id', expect.any(Array));
    });
  });

  it('navigates back to catalog grid from matrix breadcrumb', async () => {
    const user = userEvent.setup();
    const gateway = createMockGateway();
    render(<RoleManagement gateway={gateway} />);

    await waitFor(() => {
      expect(screen.getByText('Cấu hình phân quyền')).toBeInTheDocument();
    });

    await user.click(screen.getByText('Cấu hình phân quyền'));
    expect(screen.getByText('Cấu hình Phân quyền Vai trò SALES')).toBeInTheDocument();

    // Click back button
    const backBtn = screen.getByRole('button', { name: 'Quay lại danh mục vai trò' });
    await user.click(backBtn);

    expect(screen.getByText('Quản lý Vai trò Hệ thống')).toBeInTheDocument();
  });
});
