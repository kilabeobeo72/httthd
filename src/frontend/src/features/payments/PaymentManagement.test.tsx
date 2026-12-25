import { render, within, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, expect, it, vi } from 'vitest';
import { PaymentManagement } from './PaymentManagement';
import { paymentGateway, type Payment } from './paymentGateway';
import { httpContractGateway } from '../contracts/httpContractGateway';

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

it('previews source amounts, creates a draft and reconciles before submission', async () => {
  const user = userEvent.setup();
  const row: Payment = {
    id: 'payment',
    code: 'BTT-2026-000001',
    contractId: 'contract',
    contractCode: 'HD-2026-000001',
    customerName: 'Khách A',
    ownerAccountId: 'owner',
    kind: 'Original',
    originalId: null,
    replacedById: null,
    openChangeId: null,
    sourceSnapshotId: 'source',
    periodStart: '2026-01-01',
    periodEnd: '2026-01-31',
    currencyCode: 'VND',
    net: '0.15',
    tax: '0.02',
    total: '0.17',
    status: 'Draft',
    signingStatus: 'NotRequested',
    version: 1,
    reconciledVersion: null,
    reason: null,
    lines: [],
    cancellations: [],
  };
  vi.spyOn(paymentGateway, 'list').mockResolvedValue({
    items: [],
    page: 1,
    pageSize: 20,
    totalCount: 0,
  });
  vi.spyOn(httpContractGateway, 'list').mockResolvedValue({
    items: [{ id: 'contract', code: 'HD-2026-000001', customerName: 'Khách A' } as never],
    page: 1,
    pageSize: 100,
    totalCount: 1,
  });
  const preview = vi
    .spyOn(paymentGateway, 'preview')
    .mockResolvedValue({
      sourceSnapshotId: 'source',
      currencyCode: 'VND',
      lines: [],
      net: '0.15',
      tax: '0.02',
      total: '0.17',
    });
  const create = vi.spyOn(paymentGateway, 'create').mockResolvedValue(row);
  vi.spyOn(paymentGateway, 'get').mockResolvedValue(row);
  const reconcile = vi
    .spyOn(paymentGateway, 'reconcile')
    .mockResolvedValue({ ...row, version: 2, reconciledVersion: 2 });
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue({ ok: true, json: async () => [] }));
  render(
    <PaymentManagement
      accountId="owner"
      permissions={['PAYMENT_VIEW', 'PAYMENT_CREATE', 'PAYMENT_UPDATE', 'PAYMENT_SUBMIT']}
    />
  );
  await user.click(screen.getByRole('button', { name: 'Lập bảng thanh toán' }));
  await screen.findByRole('option', { name: /HD-2026-000001/ });
  await user.selectOptions(screen.getByRole('combobox', { name: 'Hợp đồng' }), 'contract');
  await user.type(screen.getByLabelText('Từ ngày'), '2026-01-01');
  await user.type(screen.getByLabelText('Đến ngày'), '2026-01-31');
  await user.click(screen.getByRole('button', { name: 'Lấy nguồn tính phí' }));
  await screen.findByText('Tổng dự kiến 0,17 VND');
  expect(preview).toHaveBeenCalledWith({
    contractId: 'contract',
    periodStart: '2026-01-01',
    periodEnd: '2026-01-31',
  });
  await user.click(screen.getByRole('button', { name: 'Tạo bản nháp' }));
  await user.click(await screen.findByRole('button', { name: 'Xác nhận đối soát' }));
  await user.click(within(await screen.findByRole('dialog')).getByRole('button', { name: 'Xác nhận đối soát' }));
  await waitFor(() =>
    expect(screen.getByRole('button', { name: 'Phê duyệt' })).toHaveAttribute('aria-current', 'step')
  );
  expect(screen.queryByRole('button', { name: 'Xác nhận đối soát' })).not.toBeInTheDocument();
  await user.click(screen.getByRole('button', { name: 'Nội dung thanh toán' }));
  expect(screen.getByRole('button', { name: 'Xác nhận đối soát' })).toBeDisabled();
  expect(reconcile).toHaveBeenCalledWith('payment', 1, expect.any(String));
  expect(create).toHaveBeenCalledWith(
    { contractId: 'contract', periodStart: '2026-01-01', periodEnd: '2026-01-31' },
    expect.any(String)
  );
});
