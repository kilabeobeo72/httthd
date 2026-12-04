import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { CustomerManagement } from './CustomerManagement';
import type { CustomerAuditItem, CustomerGateway, CustomerItem, CustomerPage } from './customerGateway';
import { CustomerApiError } from './customerGateway';

const activeCustomer: CustomerItem = {
  id: '11111111-1111-1111-1111-111111111111',
  code: 'KH-2026-000001',
  name: 'Công ty TNHH Vận tải Biển Đông',
  taxCode: '0301234567',
  address: '128 Nguyễn Tất Thành, Quận 4, TP. HCM',
  representative: 'Trần Minh Hải',
  contactEmail: 'contact@biendong.vn',
  contactPhone: '028 3940 6789',
  status: 'Active',
  ownerAccountId: 'aaaa1111-1111-1111-1111-111111111111',
  ownerUserName: 'demo.sales',
  createdAtUtc: '2026-05-26T02:00:00Z',
  updatedAtUtc: '2026-05-28T07:20:00Z',
  version: 2,
};

const suspendedCustomer: CustomerItem = {
  id: '22222222-2222-2222-2222-222222222222',
  code: 'KH-2026-000002',
  name: 'Công ty TNHH Minh Long',
  taxCode: '0201987654',
  address: '28 Lê Hồng Phong, Hải Phòng',
  representative: 'Phạm Đức Minh',
  contactEmail: 'minh@minhlong.vn',
  contactPhone: '0903 456 782',
  status: 'Suspended',
  ownerAccountId: 'aaaa1111-1111-1111-1111-111111111111',
  ownerUserName: 'demo.sales',
  createdAtUtc: '2026-05-20T03:00:00Z',
  updatedAtUtc: '2026-05-29T08:00:00Z',
  version: 4,
};

const sampleAudit: CustomerAuditItem[] = [
  {
    id: 'audit-1',
    occurredAtUtc: '2026-05-28T07:20:00Z',
    actorAccountId: 'aaaa1111-1111-1111-1111-111111111111',
    actorUserName: 'demo.sales',
    targetType: 'Customer',
    targetId: activeCustomer.id,
    action: 'CUSTOMER_REACTIVATE',
    before: '{"status":"Suspended"}',
    after: '{"status":"Active"}',
    reason: 'Đã hoàn tất đối soát công nợ',
  },
];

function createMockGateway(overrides: Partial<CustomerGateway> = {}): CustomerGateway {
  const defaultPage: CustomerPage = {
    items: [activeCustomer, suspendedCustomer],
    page: 1,
    pageSize: 10,
    totalCount: 2,
  };

  return {
    list: vi.fn().mockResolvedValue(defaultPage),
    get: vi.fn().mockImplementation(async (id: string) =>
      id === suspendedCustomer.id ? suspendedCustomer : activeCustomer,
    ),
    create: vi.fn().mockImplementation(async (input) => ({
      ...activeCustomer,
      id: '33333333-3333-3333-3333-333333333333',
      code: 'KH-2026-000003',
      name: input.name,
      taxCode: input.taxCode.replace(/\s+/g, ''),
      address: input.address || null,
      representative: input.representative || null,
      contactEmail: input.contactEmail || null,
      contactPhone: input.contactPhone || null,
      version: 1,
    })),
    update: vi.fn().mockImplementation(async (id, input) => ({
      ...(id === suspendedCustomer.id ? suspendedCustomer : activeCustomer),
      ...input,
      version: input.version + 1,
    })),
    suspend: vi.fn().mockResolvedValue({ ...activeCustomer, status: 'Suspended', version: 3 }),
    reactivate: vi.fn().mockResolvedValue({ ...suspendedCustomer, status: 'Active', version: 5 }),
    listAudit: vi.fn().mockResolvedValue(sampleAudit),
    ...overrides,
  };
}

describe('CustomerManagement (US-01)', () => {
  it('renders customer list, supports search and segmented status filtering', async () => {
    const user = userEvent.setup();
    const gw = createMockGateway();

    render(
      <CustomerManagement
        gateway={gw}
        permissions={['CUSTOMER_VIEW', 'CUSTOMER_MANAGE']}
      />,
    );

    expect(await screen.findByText('KH-2026-000001')).toBeInTheDocument();
    expect(screen.getByText('Công ty TNHH Vận tải Biển Đông')).toBeInTheDocument();
    expect(screen.getByText('0301234567')).toBeInTheDocument();
    expect(screen.getByText(/Tổng trong phạm vi:/)).toHaveTextContent('Tổng trong phạm vi: 2');

    await user.click(screen.getByRole('button', { name: 'Suspended' }));
    await waitFor(() =>
      expect(gw.list).toHaveBeenCalledWith(
        expect.objectContaining({ status: 'suspended', page: 1 }),
      ),
    );

    await user.type(screen.getByRole('searchbox', { name: /Tìm mã KH/i }), '0301');
    await waitFor(() =>
      expect(gw.list).toHaveBeenCalledWith(
        expect.objectContaining({ search: '0301', status: 'suspended', page: 1 }),
      ),
    );
  });

  it('enforces read-only mode for Admin (CUSTOMER_VIEW + AUDIT_VIEW, no CUSTOMER_MANAGE)', async () => {
    const user = userEvent.setup();
    const gw = createMockGateway();

    render(
      <CustomerManagement
        gateway={gw}
        permissions={['CUSTOMER_VIEW', 'AUDIT_VIEW']}
      />,
    );

    expect(await screen.findByText('KH-2026-000001')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Tạo khách hàng/i })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Sửa KH-2026-000001/i })).not.toBeInTheDocument();
    expect(screen.getByRole('note')).toHaveTextContent(/chế độ chỉ đọc/i);

    // Open detail view and verify read-only banner + server audit log loaded
    await user.click(screen.getByRole('button', { name: 'KH-2026-000001' }));
    expect(await screen.findByRole('heading', { name: 'Thông tin khách hàng' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Chỉnh sửa' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Tạm ngưng' })).not.toBeInTheDocument();
    expect(await screen.findByText('Kích hoạt lại khách hàng')).toBeInTheDocument();
    expect(screen.getByText('Đã hoàn tất đối soát công nợ')).toBeInTheDocument();
    expect(gw.listAudit).toHaveBeenCalledWith(activeCustomer.id);
  });

  it('validates create customer form, handles 409 duplicate tax code, and creates successfully', async () => {
    const user = userEvent.setup();
    const createMock = vi
      .fn()
      .mockRejectedValueOnce(
        new CustomerApiError('Mã số thuế đã tồn tại trong hệ thống.', 'DUPLICATE_FIELD', {
          taxCode: 'DUPLICATE',
        }, 409),
      )
      .mockResolvedValueOnce({
        ...activeCustomer,
        id: '33333333-3333-3333-3333-333333333333',
        code: 'KH-2026-000003',
        name: 'Công ty TNHH An Phát',
        taxCode: '0012345678',
      });
    const gw = createMockGateway({ create: createMock });

    render(
      <CustomerManagement
        gateway={gw}
        permissions={['CUSTOMER_VIEW', 'CUSTOMER_MANAGE']}
      />,
    );

    await screen.findByText('KH-2026-000001');
    await user.click(screen.getByRole('button', { name: /Tạo khách hàng/i }));

    const dialog = screen.getByRole('dialog', { name: 'Tạo khách hàng' });
    await user.click(within(dialog).getByRole('button', { name: 'Lưu khách hàng' }));
    expect(within(dialog).getByText('Tên khách hàng không được để trống.')).toBeInTheDocument();
    expect(within(dialog).getByText('Mã số thuế không được để trống.')).toBeInTheDocument();
    expect(createMock).not.toHaveBeenCalled();

    await user.type(within(dialog).getByLabelText(/Tên khách hàng/i), 'Công ty TNHH An Phát');
    await user.type(within(dialog).getByLabelText(/Mã số thuế/i), '00 123 456 78');
    await user.click(within(dialog).getByRole('button', { name: 'Lưu khách hàng' }));

    expect(await within(dialog).findByText('Mã số thuế đã tồn tại')).toBeInTheDocument();

    // Retry submit succeeds
    await user.click(within(dialog).getByRole('button', { name: 'Lưu khách hàng' }));
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(screen.getByRole('status')).toHaveTextContent('Đã tạo khách hàng KH-2026-000003');
  });

  it('shows suspended warning on edit and handles 409 CONCURRENT_UPDATE with reload action', async () => {
    const user = userEvent.setup();
    const updateMock = vi.fn().mockRejectedValueOnce(
      new CustomerApiError(
        'Hồ sơ khách hàng vừa được cập nhật ở nơi khác. Tải lại hồ sơ để xem dữ liệu mới nhất trước khi tiếp tục.',
        'CONCURRENT_UPDATE',
        undefined,
        409,
      ),
    );
    const gw = createMockGateway({ update: updateMock });

    render(
      <CustomerManagement
        gateway={gw}
        permissions={['CUSTOMER_VIEW', 'CUSTOMER_MANAGE']}
      />,
    );

    await screen.findByText('KH-2026-000002');
    await user.click(screen.getByRole('button', { name: 'Sửa KH-2026-000002' }));

    const dialog = screen.getByRole('dialog', { name: 'Cập nhật khách hàng' });
    expect(within(dialog).getByLabelText('Mã KH')).toBeDisabled();
    expect(within(dialog).getByText('Sửa thông tin không tự kích hoạt lại.')).toBeInTheDocument();

    await user.click(within(dialog).getByRole('button', { name: 'Lưu thay đổi' }));
    expect(updateMock).toHaveBeenCalledWith(
      suspendedCustomer.id,
      expect.objectContaining({ version: 4 }),
    );
    expect(
      await within(dialog).findByRole('button', { name: 'Tải lại hồ sơ' }),
    ).toBeInTheDocument();

    await user.click(within(dialog).getByRole('button', { name: 'Tải lại hồ sơ' }));
    await waitFor(() => expect(gw.get).toHaveBeenCalledWith(suspendedCustomer.id));
  });

  it('suspends active customer and enforces mandatory reason + conflict handling on reactivate', async () => {
    const user = userEvent.setup();
    const reactivateMock = vi
      .fn()
      .mockRejectedValueOnce(
        new CustomerApiError(
          'Trạng thái hồ sơ vừa được thay đổi. Tải lại hồ sơ để xem dữ liệu mới nhất trước khi tiếp tục.',
          'STATE_CONFLICT',
          undefined,
          409,
        ),
      )
      .mockResolvedValueOnce({ ...suspendedCustomer, status: 'Active', version: 5 });

    const gw = createMockGateway({ reactivate: reactivateMock });

    render(
      <CustomerManagement
        gateway={gw}
        permissions={['CUSTOMER_VIEW', 'CUSTOMER_MANAGE']}
      />,
    );

    // 1. Open Active customer detail and suspend
    await screen.findByText('KH-2026-000001');
    await user.click(screen.getByRole('button', { name: 'KH-2026-000001' }));
    await screen.findByRole('button', { name: 'Tạm ngưng' });
    await user.click(screen.getByRole('button', { name: 'Tạm ngưng' }));

    const suspendDialog = screen.getByRole('dialog', { name: 'Tạm ngưng: KH-2026-000001' });
    await user.click(within(suspendDialog).getByRole('button', { name: 'Xác nhận tạm ngưng' }));
    await waitFor(() => expect(gw.suspend).toHaveBeenCalledWith(activeCustomer.id, undefined));
    expect(screen.getByRole('status')).toHaveTextContent('Đã tạm ngưng khách hàng KH-2026-000001');

    // 2. Return to list, open Suspended customer detail, test mandatory reason + conflict
    await user.click(screen.getByRole('button', { name: /Danh sách khách hàng/i }));
    await user.click(await screen.findByRole('button', { name: 'KH-2026-000002' }));
    await user.click(await screen.findByRole('button', { name: 'Kích hoạt lại' }));

    const reactivateDialog = screen.getByRole('dialog', { name: 'Kích hoạt lại: KH-2026-000002' });
    await user.click(
      within(reactivateDialog).getByRole('button', { name: 'Xác nhận kích hoạt lại' }),
    );
    expect(
      within(reactivateDialog).getByText('Vui lòng nhập lý do kích hoạt lại khách hàng.'),
    ).toBeInTheDocument();
    expect(reactivateMock).not.toHaveBeenCalled();

    await user.type(
      within(reactivateDialog).getByLabelText(/Lý do kích hoạt lại/i),
      'Khách hàng đã hoàn tất đối soát công nợ.',
    );
    await user.click(
      within(reactivateDialog).getByRole('button', { name: 'Xác nhận kích hoạt lại' }),
    );
    expect(
      await within(reactivateDialog).findByRole('button', { name: 'Tải lại hồ sơ' }),
    ).toBeInTheDocument();
  });
});
