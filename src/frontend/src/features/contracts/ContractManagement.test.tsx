import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { CustomerGateway, CustomerItem } from '../customers/customerGateway';
import { ContractManagement } from './ContractManagement';
import { ContractApiError } from './contractGateway';
import type { AttachmentItem, ContractGateway, ContractItem, ContractPage } from './contractGateway';

const activeCustomer: CustomerItem = {
  id: 'cust-1',
  code: 'KH-2026-000001',
  name: 'Công ty TNHH An Phát',
  taxCode: '0102345678',
  address: 'Hà Nội',
  representative: 'Trần Hoàng Nam',
  contactEmail: 'nam@anphat.vn',
  contactPhone: '0912345678',
  status: 'Active',
  ownerAccountId: 'user-sales',
  ownerUserName: 'demo.sales',
  createdAtUtc: '2026-11-01T00:00:00Z',
  updatedAtUtc: '2026-11-01T00:00:00Z',
  version: 1,
};

const suspendedCustomer: CustomerItem = {
  ...activeCustomer,
  id: 'cust-2',
  code: 'KH-2026-000002',
  name: 'CTCP Thương mại Bắc Hà',
  taxCode: '0309998887',
  status: 'Suspended',
};

const draftContract: ContractItem = {
  id: 'ctr-1',
  code: 'HD-2026-000001',
  customerId: 'cust-1',
  customerCode: 'KH-2026-000001',
  customerName: 'Công ty TNHH An Phát',
  startDate: '2026-01-01',
  endDate: '2026-12-31',
  value: 1200000000,
  currencyCode: 'VND',
  paymentTerms: 'Thanh toán trong 15 ngày.',
  serviceTerms: 'Vận chuyển theo SLA.',
  paymentPeriods: 12,
  status: 'Draft',
  onHold: false,
  ownerAccountId: 'user-sales',
  ownerUserName: 'demo.sales',
  createdAtUtc: '2026-12-01T01:30:00Z',
  updatedAtUtc: '2026-12-01T02:42:00Z',
  version: 1,
};

const onHoldContract: ContractItem = {
  ...draftContract,
  id: 'ctr-2',
  code: 'HD-2026-000002',
  customerId: 'cust-2',
  customerCode: 'KH-2026-000002',
  customerName: 'CTCP Thương mại Bắc Hà',
  onHold: true,
  version: 2,
};

const sampleAttachments: AttachmentItem[] = [
  {
    id: 'att-1',
    fileName: 'HopDong_v1.pdf',
    contentType: 'application/pdf',
    sizeBytes: 2457600,
    uploadedAtUtc: '2026-12-01T02:00:00Z',
    uploadedByAccountId: 'user-sales',
    uploadedByUserName: 'demo.sales',
  },
];

function createCustomerGatewayMock(): CustomerGateway {
  return {
    list: vi.fn().mockResolvedValue({
      items: [activeCustomer, suspendedCustomer],
      page: 1,
      pageSize: 100,
      totalCount: 2,
    }),
    get: vi.fn(),
    create: vi.fn(),
    update: vi.fn(),
    suspend: vi.fn(),
    reactivate: vi.fn(),
  };
}

function createContractGatewayMock(overrides: Partial<ContractGateway> = {}): ContractGateway {
  const defaultPage: ContractPage = {
    items: [draftContract, onHoldContract],
    page: 1,
    pageSize: 10,
    totalCount: 2,
  };

  return {
    listCurrencies: vi.fn().mockResolvedValue([
      { code: 'VND', name: 'Vietnamese Dong' },
      { code: 'USD', name: 'US Dollar' },
      { code: 'EUR', name: 'Euro' },
    ]),
    list: vi.fn().mockResolvedValue(defaultPage),
    get: vi.fn().mockImplementation(async (id: string) =>
      id === onHoldContract.id ? onHoldContract : draftContract,
    ),
    create: vi.fn().mockImplementation(async (input) => ({
      ...draftContract,
      id: 'ctr-3',
      code: 'HD-2026-000003',
      value: Number(input.value),
      currencyCode: input.currencyCode,
      paymentPeriods: Number(input.paymentPeriods),
      paymentTerms: input.paymentTerms,
      serviceTerms: input.serviceTerms,
    })),
    update: vi.fn().mockImplementation(async (id, input) => ({
      ...(id === onHoldContract.id ? onHoldContract : draftContract),
      ...input,
      value: Number(input.value),
      paymentPeriods: Number(input.paymentPeriods),
      version: input.version + 1,
    })),
    listAttachments: vi.fn().mockResolvedValue([...sampleAttachments]),
    uploadAttachment: vi.fn().mockResolvedValue({
      id: 'att-2',
      fileName: 'PhuLuc.pdf',
      contentType: 'application/pdf',
      sizeBytes: 102400,
      uploadedAtUtc: '2026-12-02T00:00:00Z',
      uploadedByAccountId: 'user-sales',
      uploadedByUserName: 'demo.sales',
    }),
    replaceAttachment: vi.fn().mockResolvedValue({
      ...sampleAttachments[0],
      fileName: 'HopDong_v2.pdf',
      sizeBytes: 2800000,
    }),
    deleteAttachment: vi.fn().mockResolvedValue(undefined),
    downloadAttachmentUrl: vi.fn((cid, fid) => `/api/contracts/${cid}/attachments/${fid}`),
    ...overrides,
  };
}

describe('ContractManagement (US-03)', () => {
  it('distinguishes current payment terms from the original contract', async () => {
    const user = userEvent.setup();
    const gw = createContractGatewayMock({
      get: vi.fn().mockResolvedValue({
        ...draftContract, status: 'Active', effectiveFrom: draftContract.startDate,
        effectiveTo: draftContract.endDate, paymentTerms: '30 ngày', effectivePaymentTerms: '45 ngày',
      }),
    });
    render(<ContractManagement gateway={gw} customerGateway={createCustomerGatewayMock()} permissions={['CONTRACT_VIEW']} />);
    await user.click(await screen.findByRole('button', { name: draftContract.code }));
    expect((await screen.findByText('Điều khoản thanh toán đang áp dụng')).nextElementSibling).toHaveTextContent('45 ngày');
    expect(screen.getByText('Điều khoản thanh toán trên hợp đồng gốc').nextElementSibling).toHaveTextContent('30 ngày');
  });

  it('renders contract list with KPI counts, onHold badge, and hides edit on held contract', async () => {
    const gw = createContractGatewayMock();
    const custGw = createCustomerGatewayMock();

    render(
      <ContractManagement
        gateway={gw}
        customerGateway={custGw}
        permissions={['CONTRACT_VIEW', 'CONTRACT_CREATE', 'CONTRACT_UPDATE']}
      />,
    );

    expect(await screen.findByText('HD-2026-000001')).toBeInTheDocument();
    expect(screen.getByText('HD-2026-000002')).toBeInTheDocument();
    expect(screen.getByText('Tạm dừng (KH Suspended)')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Sửa HD-2026-000001' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Sửa HD-2026-000002' })).not.toBeInTheDocument();
  });

  it('enforces read-only mode for Admin (CONTRACT_VIEW only)', async () => {
    const user = userEvent.setup();
    const gw = createContractGatewayMock();
    const custGw = createCustomerGatewayMock();

    render(
      <ContractManagement
        gateway={gw}
        customerGateway={custGw}
        permissions={['CONTRACT_VIEW']}
      />,
    );

    expect(await screen.findByText('HD-2026-000001')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Lập hợp đồng/i })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Sửa/i })).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'HD-2026-000001' }));
    expect(await screen.findByText('HopDong_v1.pdf')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Chỉnh sửa' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Tải PDF lên/i })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Thay PDF' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Xóa' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Xem/Tải' })).toHaveAttribute(
      'href',
      '/api/contracts/ctr-1/attachments/att-1',
    );
  });

  it('validates create draft form, lists only Active customers, and creates contract', async () => {
    const user = userEvent.setup();
    const gw = createContractGatewayMock();
    const custGw = createCustomerGatewayMock();

    render(
      <ContractManagement
        gateway={gw}
        customerGateway={custGw}
        permissions={['CONTRACT_VIEW', 'CONTRACT_CREATE', 'CONTRACT_UPDATE']}
      />,
    );

    await screen.findByText('HD-2026-000001');
    await user.click(screen.getByRole('button', { name: /Lập hợp đồng/i }));

    expect(screen.getByRole('heading', { name: 'Lập hợp đồng nháp' })).toBeInTheDocument();
    const custSelect = screen.getByRole('combobox', { name: /^Khách hàng/ });
    expect(within(custSelect).getByText(/KH-2026-000001/)).toBeInTheDocument();
    expect(within(custSelect).queryByText(/KH-2026-000002/)).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Lưu bản nháp (Draft)' }));
    expect(screen.getByText('Vui lòng chọn khách hàng.')).toBeInTheDocument();
    expect(gw.create).not.toHaveBeenCalled();

    await user.selectOptions(custSelect, 'cust-1');
    await user.type(screen.getByLabelText(/Ngày bắt đầu/i), '2026-01-01');
    await user.type(screen.getByLabelText(/Ngày kết thúc/i), '2026-12-31');
    await user.type(screen.getByLabelText(/Giá trị/i), '500000000');
    await user.type(screen.getByLabelText(/Số kỳ thanh toán/i), '6');
    await user.type(screen.getByLabelText(/Điều khoản thanh toán/i), 'Thanh toán theo quý');
    await user.type(screen.getByLabelText(/Điều khoản dịch vụ/i), 'Vận tải đường bộ');

    await user.click(screen.getByRole('button', { name: 'Lưu bản nháp (Draft)' }));
    await waitFor(() => expect(gw.create).toHaveBeenCalledTimes(1));
    expect(await screen.findByRole('heading', { name: 'Hợp đồng HD-2026-000003' })).toBeInTheDocument();
  });

  it('finds an eligible customer beyond the first customer page for draft and filter', async () => {
    const user = userEvent.setup();
    const olderCustomer = {
      ...activeCustomer,
      id: 'cust-101',
      code: 'KH-2026-000101',
      name: 'Công ty Cũ',
    };
    const custGw = createCustomerGatewayMock();
    const gw = createContractGatewayMock();
    custGw.list = vi.fn().mockImplementation(async (query) => ({
      items: query?.search ? [olderCustomer] : [activeCustomer],
      page: 1,
      pageSize: 100,
      totalCount: query?.search ? 1 : 101,
    }));

    render(
      <ContractManagement
        gateway={gw}
        customerGateway={custGw}
        permissions={['CONTRACT_VIEW', 'CONTRACT_CREATE', 'CONTRACT_UPDATE']}
      />,
    );

    await screen.findByText('HD-2026-000001');
    await user.type(screen.getByRole('searchbox', { name: 'Tìm khách hàng để lọc' }), 'Công ty Cũ');
    expect(await screen.findByRole('option', { name: /KH-2026-000101/ })).toBeInTheDocument();
    await user.selectOptions(screen.getByRole('combobox', { name: 'Lọc theo khách hàng' }), 'cust-101');

    await user.click(screen.getByRole('button', { name: /Lập hợp đồng/i }));
    await user.type(screen.getByRole('searchbox', { name: 'Tìm khách hàng để lập hợp đồng' }), 'Công ty Cũ');
    expect(
      await within(screen.getByRole('combobox', { name: /^Khách hàng/ })).findByText(/KH-2026-000101/),
    ).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Hủy' }));
    expect(screen.getByRole('combobox', { name: 'Lọc theo khách hàng' })).toHaveValue('all');
    await waitFor(() =>
      expect(gw.list).toHaveBeenLastCalledWith(expect.objectContaining({ customerId: undefined })),
    );
  });

  it('locks customer field on edit draft and submits version', async () => {
    const user = userEvent.setup();
    const gw = createContractGatewayMock();
    const custGw = createCustomerGatewayMock();

    render(
      <ContractManagement
        gateway={gw}
        customerGateway={custGw}
        permissions={['CONTRACT_VIEW', 'CONTRACT_CREATE', 'CONTRACT_UPDATE']}
      />,
    );

    await screen.findByText('HD-2026-000001');
    await user.click(screen.getByRole('button', { name: 'Sửa HD-2026-000001' }));

    expect(await screen.findByRole('heading', { name: 'Sửa hợp đồng HD-2026-000001' })).toBeInTheDocument();
    expect(screen.getByText('Đã khóa')).toBeInTheDocument();
    expect(screen.getByText('Không thể đổi khách hàng sau khi lưu Draft')).toBeInTheDocument();

    const valueInput = screen.getByLabelText(/Giá trị/i);
    await user.clear(valueInput);
    await user.type(valueInput, '1500000000');
    await user.click(screen.getByRole('button', { name: 'Lưu thay đổi' }));

    await waitFor(() =>
      expect(gw.update).toHaveBeenCalledWith(
        'ctr-1',
        expect.objectContaining({ version: 1, value: 1500000000 }),
      ),
    );
  });

  it('keeps a revision-requested contract labeled with its actual status while editing', async () => {
    const user = userEvent.setup();
    const revision = { ...draftContract, status: 'RevisionRequested' as const };
    const gw = createContractGatewayMock({
      list: vi.fn().mockResolvedValue({ items: [revision], page: 1, pageSize: 10, totalCount: 1 }),
      get: vi.fn().mockResolvedValue(revision),
      update: vi.fn().mockResolvedValue(revision),
    });

    render(
      <ContractManagement
        gateway={gw}
        customerGateway={createCustomerGatewayMock()}
        permissions={['CONTRACT_VIEW', 'CONTRACT_UPDATE']}
      />,
    );

    await user.click(await screen.findByRole('button', { name: 'Sửa HD-2026-000001' }));
    expect(await screen.findByRole('heading', { name: 'Sửa hợp đồng HD-2026-000001' })).toBeInTheDocument();
    expect(screen.getByText('Revision Requested')).toBeInTheDocument();
    expect(screen.queryByText(/lưu ở trạng thái Draft/)).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Lưu thay đổi' }));
    expect(await screen.findByRole('heading', { name: 'Hợp đồng HD-2026-000001' })).toBeInTheDocument();
    expect(screen.getByText('Revision Requested')).toBeInTheDocument();
  });

  it('reloads current fields after a concurrent update before allowing another save', async () => {
    const user = userEvent.setup();
    const freshContract = {
      ...draftContract,
      value: 1700000000,
      paymentTerms: 'Điều khoản mới từ người sửa khác',
      version: 2,
    };
    const gw = createContractGatewayMock({
      get: vi.fn().mockResolvedValueOnce(draftContract).mockResolvedValueOnce(freshContract),
      update: vi.fn().mockRejectedValueOnce(
        new ContractApiError('Hồ sơ vừa được cập nhật.', 'CONCURRENT_UPDATE', undefined, 409),
      ),
    });

    render(
      <ContractManagement
        gateway={gw}
        customerGateway={createCustomerGatewayMock()}
        permissions={['CONTRACT_VIEW', 'CONTRACT_CREATE', 'CONTRACT_UPDATE']}
      />,
    );

    await screen.findByText('HD-2026-000001');
    await user.click(screen.getByRole('button', { name: 'Sửa HD-2026-000001' }));
    const valueInput = await screen.findByLabelText(/Giá trị/i);
    expect(valueInput).toHaveValue('1200000000');

    await user.click(screen.getByRole('button', { name: 'Lưu thay đổi' }));
    await user.click(await screen.findByRole('button', { name: /Tải lại hồ sơ/i }));

    expect(await screen.findByLabelText(/Giá trị/i)).toHaveValue('1700000000');
    expect(screen.getByLabelText(/Điều khoản thanh toán/i)).toHaveValue(
      'Điều khoản mới từ người sửa khác',
    );
  });

  it('handles PDF upload, replace modal, delete modal, and disables mutations when onHold is true', async () => {
    const user = userEvent.setup();
    const gw = createContractGatewayMock();
    const custGw = createCustomerGatewayMock();

    render(
      <ContractManagement
        gateway={gw}
        customerGateway={custGw}
        permissions={['CONTRACT_VIEW', 'CONTRACT_CREATE', 'CONTRACT_UPDATE']}
      />,
    );

    // Open active contract detail
    await screen.findByText('HD-2026-000001');
    await user.click(screen.getByRole('button', { name: 'HD-2026-000001' }));
    expect(await screen.findByText('HopDong_v1.pdf')).toBeInTheDocument();

    // Replace PDF modal
    await user.click(screen.getByRole('button', { name: 'Thay PDF' }));
    const replaceDialog = screen.getByRole('dialog', { name: 'Thay tệp PDF' });
    const newPdf = new File(['%PDF-1.4 new'], 'HopDong_v2.pdf', { type: 'application/pdf' });
    const replaceInput = within(replaceDialog).getByLabelText('Chọn PDF mới');
    await user.upload(replaceInput, newPdf);
    await user.click(within(replaceDialog).getByRole('button', { name: 'Xác nhận thay' }));
    await waitFor(() =>
      expect(gw.replaceAttachment).toHaveBeenCalledWith('ctr-1', 'att-1', newPdf),
    );
    expect(await screen.findByText('HopDong_v2.pdf')).toBeInTheDocument();

    // Delete PDF modal
    await user.click(screen.getByRole('button', { name: 'Xóa' }));
    const deleteDialog = screen.getByRole('dialog', { name: 'Xóa tệp PDF' });
    await user.click(within(deleteDialog).getByRole('button', { name: 'Xác nhận xóa' }));
    await waitFor(() => expect(gw.deleteAttachment).toHaveBeenCalledWith('ctr-1', 'att-1'));
    expect(screen.queryByText('HopDong_v2.pdf')).not.toBeInTheDocument();

    // Go back and open onHold contract: mutations disabled, download still enabled
    await user.click(screen.getByRole('button', { name: /Danh sách hợp đồng/i }));
    await user.click(await screen.findByRole('button', { name: 'HD-2026-000002' }));
    expect(await screen.findByText(/Khách hàng đang tạm ngưng/i)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Chỉnh sửa' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Tải PDF lên/i })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Xem/Tải' })).toBeInTheDocument();
  });
});
