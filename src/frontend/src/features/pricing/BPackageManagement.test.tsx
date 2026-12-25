import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, expect, it, vi } from 'vitest';
import { BPackageManagement } from './BPackageManagement';
import { VolumeAssignments } from './VolumeAssignments';
import { pricingGateway, type Volume } from './pricingGateway';

afterEach(() => { vi.restoreAllMocks(); });

it('giao và thu hồi hợp đồng đúng nhân viên', async () => {
  const user = userEvent.setup();
  const person = { id: 'kt1', fullName: 'An', userName: 'an', assigned: false };
  vi.spyOn(pricingGateway, 'operators').mockResolvedValue([person]);
  const assign = vi.spyOn(pricingGateway, 'assign').mockResolvedValueOnce([{ ...person, assigned: true }])
    .mockResolvedValueOnce([person]);
  render(<VolumeAssignments contractId="hd1" />);
  await user.click(screen.getByText('Giao nhập sản lượng'));
  await user.click(await screen.findByText('Giao hợp đồng'));
  expect(assign).toHaveBeenCalledWith('hd1', 'kt1', true);
  await user.click(await screen.findByText('Thu hồi'));
  expect(assign).toHaveBeenLastCalledWith('hd1', 'kt1', false);
});

it('không cho mở lại sản lượng đã lập thanh toán', async () => {
  const item = { id: '1', code: 'SL1', status: 'Locked', reservedPaymentId: 'paid',
    periodStart: '2027-01-01', periodEnd: '2027-01-14', quantity: '14' } as Volume;
  vi.spyOn(pricingGateway, 'volumes').mockResolvedValue({ items: [item], page: 1, pageSize: 15, totalCount: 1 });
  render(<BPackageManagement mode="volume" permissions={['VOLUME_VIEW', 'VOLUME_UNLOCK']} />);
  expect(await screen.findByText('Đã lập thanh toán')).toBeVisible();
  expect(screen.queryByText('Mở lại kỳ')).toBeNull();
});

it('giữ thao tác sửa nháp khi xác nhận bị chặn vì sai đơn vị', async () => {
  const user = userEvent.setup();
  const row = { id: 'vol', code: 'SL2', status: 'Draft', unit: 'kg', quantity: '2', version: 1,
    periodStart: '2027-01-01', periodEnd: '2027-01-02' } as Volume;
  vi.spyOn(pricingGateway, 'volumes').mockResolvedValue({ items: [row], page: 1, pageSize: 15, totalCount: 1 });
  vi.spyOn(globalThis, 'fetch').mockResolvedValueOnce(
    new Response(JSON.stringify({ code: 'PRICELIST_UNIT_MISMATCH' }), { status: 409 })
  );
  render(<BPackageManagement mode="volume" permissions={['VOLUME_VIEW', 'VOLUME_INPUT', 'VOLUME_CONFIRM_SUBMIT']} />);
  await user.click(await screen.findByText('Xác nhận'));
  expect(await screen.findByRole('alert')).toHaveTextContent('Đơn vị sản lượng không khớp');
  expect(screen.queryByText('Đã xác nhận')).toBeNull();
  await user.click(screen.getByText('Sửa'));
  expect(screen.getByLabelText('Đơn vị')).toHaveValue('kg');
});
