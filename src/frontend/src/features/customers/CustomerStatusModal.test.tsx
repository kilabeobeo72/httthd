import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { CustomerApiError, type CustomerItem } from './customerGateway';
import { CustomerStatusModal } from './CustomerStatusModal';

const customer: CustomerItem = {
  id: '11111111-1111-1111-1111-111111111111',
  code: 'KH-2026-000001',
  name: 'Khách hàng QA',
  taxCode: '0012345678',
  address: null,
  representative: null,
  contactEmail: null,
  contactPhone: null,
  status: 'Active',
  ownerAccountId: 'aaaa1111-1111-1111-1111-111111111111',
  ownerUserName: 'demo.sales',
  createdAtUtc: '2026-12-04T00:00:00Z',
  updatedAtUtc: '2026-12-04T00:00:00Z',
  version: 1,
};

describe('CustomerStatusModal (US-01)', () => {
  it('matches the Figma suspend dialog and retries after a save failure', async () => {
    const user = userEvent.setup();
    const onConfirm = vi.fn()
      .mockRejectedValueOnce(new CustomerApiError('Lỗi máy chủ (500). Vui lòng thử lại sau.', 'SERVER_ERROR', undefined, 500))
      .mockResolvedValueOnce(undefined);
    const onClose = vi.fn();

    render(
      <CustomerStatusModal
        mode="suspend"
        customer={customer}
        onConfirm={onConfirm}
        onClose={onClose}
        onReloadCustomer={vi.fn()}
      />,
    );

    const dialog = screen.getByRole('dialog');
    expect(within(dialog).queryByLabelText(/Lý do tạm ngưng/i)).not.toBeInTheDocument();
    await user.click(within(dialog).getByRole('button', { name: 'Xác nhận tạm ngưng' }));

    expect(await within(dialog).findByRole('alert')).toHaveTextContent(
      'Không thể lưu trạng thái. Vui lòng thử lại. Dữ liệu bạn nhập được giữ nguyên.',
    );
    expect(onConfirm).toHaveBeenCalledWith('');

    await user.click(within(dialog).getByRole('button', { name: 'Thử lại' }));
    await waitFor(() => expect(onClose).toHaveBeenCalledTimes(1));
  });

  it('keeps the required reactivation reason after a save failure', async () => {
    const user = userEvent.setup();
    const onConfirm = vi.fn()
      .mockRejectedValueOnce(new CustomerApiError('Lỗi máy chủ (500). Vui lòng thử lại sau.', 'SERVER_ERROR', undefined, 500))
      .mockResolvedValueOnce(undefined);
    const onClose = vi.fn();

    render(
      <CustomerStatusModal
        mode="reactivate"
        customer={{ ...customer, status: 'Suspended' }}
        onConfirm={onConfirm}
        onClose={onClose}
        onReloadCustomer={vi.fn()}
      />,
    );

    const dialog = screen.getByRole('dialog');
    const reason = within(dialog).getByLabelText(/Lý do kích hoạt lại/i);
    await user.type(reason, 'Lý do QA giữ lại khi lỗi');
    await user.click(within(dialog).getByRole('button', { name: 'Xác nhận kích hoạt lại' }));

    expect(await within(dialog).findByRole('alert')).toHaveTextContent(
      'Không thể lưu trạng thái. Vui lòng thử lại. Dữ liệu bạn nhập được giữ nguyên.',
    );
    expect(reason).toHaveValue('Lý do QA giữ lại khi lỗi');

    await user.click(within(dialog).getByRole('button', { name: 'Thử lại' }));
    await waitFor(() => expect(onClose).toHaveBeenCalledTimes(1));
  });
});
