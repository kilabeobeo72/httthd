import { AuthApp } from '../auth/AuthApp';
import { act, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { WorkflowManagement } from './WorkflowManagement';
import { workflowGateway, type Approval } from './workflowGateway';
import { paymentGateway } from '../payments/paymentGateway';
import { contractChangeGateway } from '../contracts/contractChangeGateway';

function item(code: string): Approval {
  return {
    id: code,
    documentId: code,
    documentType: 'Contract',
    documentCode: code,
    ownerAccountId: 'owner',
    submittedBy: 'owner',
    submittedByName: 'Người lập',
    round: 1,
    definitionId: 'definition',
    definitionRevision: 1,
    definitionName: 'Duyệt',
    documentVersion: 2,
    status: 'Running',
    version: 1,
    submittedAtUtc: '2026-12-21T01:00:00Z',
    completedAtUtc: null,
    documentSnapshot: {
      code,
      customer: { name: 'ABC' },
      startDate: '',
      endDate: '',
      value: 100,
      currencyCode: 'VND',
      paymentTerms: '',
      serviceTerms: '',
      paymentPeriods: 1,
      attachments: [],
    },
    steps: [],
  };
}

function openWork(permissions: string[]) {
  render(<AuthApp gateway={{
    currentSession: vi.fn().mockResolvedValue({ kind: 'normal', accountId: 'reviewer', displayName: 'An', permissions }),
    login: vi.fn(), logout: vi.fn(), changePassword: vi.fn(),
  }} />);
}

describe('WorkflowManagement inbox', () => {
  afterEach(() => { vi.useRealTimers(); vi.restoreAllMocks(); vi.unstubAllGlobals(); });

  it('tự cập nhật cả hai nhóm công việc sau 30 giây và dừng khi rời trang', async () => {
    vi.useFakeTimers();
    const request = vi.fn(async () => new Response(JSON.stringify([])));
    vi.stubGlobal('fetch', request);
    const inbox = vi.spyOn(workflowGateway, 'inbox').mockResolvedValue({
      page: 1, pageSize: 20, totalCount: 0, items: [],
    });
    const view = render(<WorkflowManagement mode="approvals"
      permissions={['CONTRACT_VIEW', 'APPROVAL_ACTION']} visibleNavItems={['approvals']} onNavigateTab={() => {}} />);
    await act(async () => { await vi.advanceTimersByTimeAsync(29_999); });
    expect(screen.queryByRole('button', { name: 'Tải lại' })).toBeNull();
    expect(request).toHaveBeenCalledTimes(1);
    expect(inbox).toHaveBeenCalledTimes(1);
    inbox.mockResolvedValue({ page: 1, pageSize: 20, totalCount: 1, items: [item('HD-02')] });
    await act(async () => { await vi.advanceTimersByTimeAsync(1); });
    expect(screen.getByRole('button', { name: 'Mở HD-02' })).toBeVisible();
    view.unmount();
    await vi.advanceTimersByTimeAsync(30_000);
    expect(request).toHaveBeenCalledTimes(2);
    expect(inbox).toHaveBeenCalledTimes(2);
  });

  it.each([
    ['VolumeInput', 'Input', 'Nhập sản lượng'],
    ['PaymentInput', 'Bill', 'Lập bảng thanh toán'],
  ])('mở thẳng công việc %s với hợp đồng đã được chọn', async (type, action, heading) => {
    const user = userEvent.setup();
    const request = vi.fn().mockImplementation(async () => new Response(JSON.stringify([
      { type, action, id: 'contract-a', code: 'HD-01', subject: 'Hải Đăng' },
    ])));
    vi.stubGlobal('fetch', request);
    openWork(type === 'VolumeInput' ? ['VOLUME_VIEW', 'VOLUME_INPUT'] : ['PAYMENT_VIEW', 'PAYMENT_CREATE', 'CONTRACT_VIEW']);
    await user.click(await screen.findByRole('button', { name: 'Mở HD-01' }));
    expect(await screen.findByRole('heading', { name: heading })).toBeVisible();
    expect(screen.getByDisplayValue('HD-01 · Hải Đăng')).toBeVisible();
    expect(screen.getByRole('button', { name: type === 'VolumeInput' ? 'Sản lượng' : 'Thanh toán' })).toHaveAttribute('aria-current', 'page');
    expect(screen.queryByRole('button', { name: 'Tìm hợp đồng' })).toBeNull();
    expect(request).toHaveBeenCalledTimes(1);
    expect(request.mock.calls[0][0]).toContain('/api/work-items');
    await user.click(screen.getByRole('button', { name: 'Công việc của tôi' }));
    expect(await screen.findByRole('button', { name: 'Mở HD-01' })).toBeVisible();
    expect(request).toHaveBeenCalledTimes(2);
  });
  it('opens a payment from the approval inbox through the payment reader', async () => {
    const payment = {
      ...item('BTT-2026-000001'),
      documentType: 'PaymentStatement',
      documentId: 'payment-id',
    };
    vi.spyOn(workflowGateway, 'inbox').mockResolvedValue({
      page: 1,
      pageSize: 20,
      totalCount: 1,
      items: [payment],
    });
    const get = vi
      .spyOn(paymentGateway, 'get')
      .mockRejectedValue(new Error('PAYMENT_READ_ERROR'));
    const user = userEvent.setup();
    openWork(['PAYMENT_VIEW', 'APPROVAL_ACTION']);
    await user.click(await screen.findByRole('button', { name: 'Mở BTT-2026-000001' }));
    expect(await screen.findByText('Không thể xử lý yêu cầu.')).toBeInTheDocument();
    expect(get).toHaveBeenCalledWith('payment-id');
  });
  it.each(['ContractAddendum', 'ContractCancellation'] as const)(
    'opens %s through its own reader',
    async (documentType) => {
      vi.spyOn(workflowGateway, 'inbox').mockResolvedValue({
        page: 1, pageSize: 20, totalCount: 1,
        items: [{ ...item('HS-001'), documentType, documentId: 'change-id' }],
      });
      const get = vi.spyOn(contractChangeGateway, 'get').mockRejectedValue(new Error('CONTRACT_READ_ERROR'));
      const payment = vi.spyOn(paymentGateway, 'get');
      const user = userEvent.setup();
      openWork(['CONTRACT_VIEW', 'APPROVAL_ACTION']);
      await user.click(await screen.findByRole('button', { name: 'Mở HS-001' }));
      expect(await screen.findByText('Không thể xử lý yêu cầu.')).toBeInTheDocument();
      expect(get).toHaveBeenCalledWith(documentType, 'change-id');
      expect(screen.getByRole('button', { name: 'Hợp đồng' })).toHaveAttribute('aria-current', 'page');
      expect(screen.queryByText('Quay lại công việc')).toBeNull();
      expect(payment).not.toHaveBeenCalled();
    }
  );
  it('returns to an available page when approvals on the last page disappear', async () => {
    let reduced = false;
    vi.spyOn(workflowGateway, 'inbox').mockImplementation(async (page = 1) => ({
      page,
      pageSize: 20,
      totalCount: reduced ? 20 : 21,
      items: page === 1 ? [item('HD-remaining')] : reduced ? [] : [item('HD-last')],
    }));
    const user = userEvent.setup();
    render(
      <WorkflowManagement
        mode="approvals"
        permissions={['APPROVAL_ACTION', 'CONTRACT_VIEW']}
        visibleNavItems={['approvals']}
        onNavigateTab={() => {}}
      />
    );
    await screen.findByRole('button', { name: 'Mở HD-remaining' });
    await user.click(screen.getByRole('button', { name: 'Trang sau' }));
    await screen.findByRole('button', { name: 'Mở HD-last' });
    reduced = true;
    act(() => window.dispatchEvent(new Event('focus')));
    expect(await screen.findByRole('button', { name: 'Mở HD-remaining' })).toBeInTheDocument();
  });
});
