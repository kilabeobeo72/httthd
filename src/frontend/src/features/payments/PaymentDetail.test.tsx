import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, expect, it, vi } from 'vitest';
import { PaymentDetail } from './PaymentDetail';
import { paymentGateway, formatDecimal, type Payment } from './paymentGateway';
import { WorkflowApiError } from '../workflow/workflowGateway';

const payment: Payment = {
  id: 'payment',
  code: 'BTT-2026-000001',
  contractId: 'contract',
  contractCode: 'HD-1',
  customerName: 'Khách hàng A',
  ownerAccountId: 'owner',
  kind: 'Original',
  originalId: null,
  replacedById: null,
  openChangeId: null,
  sourceSnapshotId: 'source',
  periodStart: '2026-01-01',
  periodEnd: '2026-01-31',
  currencyCode: 'VND',
  net: '999999999999999.91',
  tax: '0.01',
  total: '999999999999999.92',
  status: 'Draft',
  signingStatus: 'NotRequested',
  version: 1,
  reconciledVersion: null,
  reason: null,
  cancellations: [],
  lines: [
    {
      id: 'line',
      order: 1,
      serviceCode: 'KHO',
      serviceName: 'Kho bãi',
      unit: 'tấn',
      isRequired: true,
      isIncluded: true,
      priceVersion: 'v1',
      volumeRevision: 'sl1',
      originalQuantity: '3',
      originalUnitPrice: '0.05',
      quantity: '3',
      unitPrice: '0.05',
      taxRate: '10',
      net: '0.15',
      tax: '0.02',
      total: '0.17',
    },
  ],
};
afterEach(() => vi.unstubAllGlobals());
function history() {
  vi.stubGlobal('fetch', vi.fn().mockResolvedValue({ ok: true, json: async () => [] }));
}

it('formats money exactly past the safe integer range', () => {
  expect(formatDecimal('999999999999999.92', 2)).toBe('999.999.999.999.999,92');
  expect(formatDecimal('0', 2)).toBe('0,00');
  expect(formatDecimal('3.125')).toBe('3,125');
});

it('shows reconciled financial content after workflow status increments the document version', async () => {
  history();
  const gateway = {
    ...paymentGateway,
    get: vi
      .fn()
      .mockResolvedValue({ ...payment, version: 4, reconciledVersion: 2, status: 'Approved' }),
  };
  render(
    <PaymentDetail
      id="payment"
      accountId="owner"
      permissions={['PAYMENT_VIEW']}
      onBack={() => {}}
      gateway={gateway}
    />
  );
  await screen.findByRole('heading', { name: payment.code });
  expect(screen.getByText(/Đã đối soát nội dung đã trình/)).toBeInTheDocument();
  expect(screen.queryByText(/Chưa đối soát/)).not.toBeInTheDocument();
});

it('saves edited strings with a reason and preserves the retry identity', async () => {
  history();
  const user = userEvent.setup();
  const gateway = {
    ...paymentGateway,
    get: vi.fn().mockResolvedValue(payment),
    update: vi
      .fn()
      .mockRejectedValueOnce(new WorkflowApiError('Mất kết nối', 'NETWORK_ERROR', 0))
      .mockResolvedValueOnce({ ...payment, version: 2 }),
  };
  render(
    <PaymentDetail
      id="payment"
      accountId="owner"
      permissions={['PAYMENT_VIEW', 'PAYMENT_UPDATE']}
      onBack={() => {}}
      gateway={gateway}
    />
  );
  await user.click(await screen.findByRole('button', { name: 'Sửa các dòng' }));
  const input = screen.getByRole('textbox', { name: 'Sản lượng (tấn)' });
  await user.clear(input);
  await user.type(input, '4.125');
  await user.type(screen.getByRole('textbox', { name: 'Lý do sửa' }), 'Đã đối chiếu');
  await user.click(screen.getByRole('button', { name: 'Lưu thay đổi' }));
  await screen.findByText('Mất kết nối');
  await user.click(screen.getByRole('button', { name: 'Lưu thay đổi' }));
  await waitFor(() => expect(gateway.update).toHaveBeenCalledTimes(2));
  expect(gateway.update.mock.calls[0][1]).toEqual({
    version: 1,
    reason: 'Đã đối chiếu',
    lines: expect.arrayContaining([
      expect.objectContaining({ quantity: '4.125', unitPrice: '0.05' }),
    ]),
  });
  expect(gateway.update.mock.calls[0][2]).toBe(gateway.update.mock.calls[1][2]);
});

it('shows correction actions after approval and keeps direct edit hidden', async () => {
  history();
  const user = userEvent.setup();
  const onOpen = vi.fn();
  const gateway = {
    ...paymentGateway,
    get: vi.fn().mockResolvedValue({ ...payment, status: 'Approved', signingStatus: 'Signed' }),
    adjust: vi.fn().mockResolvedValue({ ...payment, id: 'replacement' }),
  };
  render(
    <PaymentDetail
      id="payment"
      accountId="owner"
      permissions={['PAYMENT_VIEW', 'PAYMENT_UPDATE', 'PAYMENT_ADJUST']}
      onBack={() => {}}
      onOpen={onOpen}
      gateway={gateway}
    />
  );
  await screen.findByText(/Đã ký/);
  await user.click(screen.getByRole('button', { name: 'Điều chỉnh' }));
  expect(screen.queryByRole('button', { name: 'Sửa các dòng' })).not.toBeInTheDocument();
  await user.click(screen.getByRole('button', { name: 'Lập bảng thay thế đầy đủ' }));
  await user.type(screen.getByRole('textbox', { name: 'Lý do điều chỉnh' }), 'Sai phí');
  await user.click(screen.getByRole('button', { name: 'Xác nhận' }));
  await waitFor(() => expect(onOpen).toHaveBeenCalledWith('replacement'));
});
